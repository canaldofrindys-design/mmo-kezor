"""Lifecycle tracking for Blender-main-thread import timers.

The websocket loop runs in a worker thread while model import must run on
Blender's main thread.  Keeping the timer handles here gives shutdown and
update code one small, thread-safe boundary for cancelling work that has not
started yet.
"""

import threading
import uuid


class ImportTaskManager:
    """Register, run, and cancel deferred main-thread import callbacks."""

    def __init__(self, timer_api, logger=None):
        self._timers = timer_api
        self._logger = logger
        self._lock = threading.RLock()
        self._generation = 0
        self._closed = False
        self._jobs = {}

    def submit(self, callback, *, on_cancel=None, delay=0.25):
        """Schedule *callback* and return an opaque job id.

        ``on_cancel`` is called only when a queued callback is discarded before
        it starts.  A callback that has started is allowed to finish, because
        Blender import operators cannot be safely interrupted from another
        thread.
        """
        job_id = uuid.uuid4().hex
        with self._lock:
            if self._closed:
                raise RuntimeError("Import task manager is closed")
            if len(self._jobs) >= 4:
                raise RuntimeError("Too many pending model imports")
            generation = self._generation
            job = {"generation": generation, "state": "queued", "timer": None,
                   "on_cancel": on_cancel}
            self._jobs[job_id] = job

        def run():
            with self._lock:
                current = self._jobs.get(job_id)
                if current is None:
                    # The timer was unregistered during shutdown.  Its
                    # callable may still be retained by a test or host queue,
                    # but cancellation cleanup has already run.
                    return None
                if current["state"] != "queued":
                    return None
                if generation != self._generation:
                    self._jobs.pop(job_id, None)
                    cancelled = True
                else:
                    current["state"] = "running"
                    cancelled = False
            if cancelled:
                self._call_cancel(on_cancel)
                return None
            try:
                callback()
            finally:
                with self._lock:
                    self._jobs.pop(job_id, None)
            return None

        try:
            self._timers.register(run, first_interval=delay)
        except Exception:
            with self._lock:
                self._jobs.pop(job_id, None)
            raise
        with self._lock:
            current = self._jobs.get(job_id)
            if current is not None:
                current["timer"] = run
            else:
                # Shutdown can race with timer registration.  Do not leave a
                # callback behind after cancellation has already completed.
                try:
                    if self._is_registered(run):
                        self._timers.unregister(run)
                except Exception as exc:
                    self._log("Could not unregister raced import timer: %s", exc)
        return job_id

    def has_pending(self):
        with self._lock:
            return bool(self._jobs)

    def pending_count(self):
        with self._lock:
            return len(self._jobs)

    def cancel_pending(self):
        """Cancel queued timers and invalidate the current scheduling generation."""
        with self._lock:
            self._closed = True
            self._generation += 1
            jobs = list(self._jobs.items())
            queued = [(job_id, job) for job_id, job in jobs if job["state"] == "queued"]
            for job_id, _job in queued:
                self._jobs.pop(job_id, None)

        for _job_id, job in queued:
            timer = job.get("timer")
            try:
                if timer is not None and self._is_registered(timer):
                    self._timers.unregister(timer)
            except Exception as exc:
                self._log("Could not unregister import timer: %s", exc)
            self._call_cancel(job.get("on_cancel"))
        return len(queued)

    def _is_registered(self, timer):
        checker = getattr(self._timers, "is_registered", None)
        return True if checker is None else checker(timer)

    def _call_cancel(self, callback):
        if callback is None:
            return
        try:
            callback()
        except Exception as exc:
            self._log("Import cancellation cleanup failed: %s", exc)

    def _log(self, message, *args):
        if self._logger is not None:
            self._logger.warning(message, *args)


class ImportJob:
    def __init__(self, *, file_id, path, file_type, model_name, loader,
                 transfers, redraw, notify, logger):
        self.file_id, self.path = file_id, path
        self.file_type, self.model_name = file_type, model_name
        self.loader, self.transfers = loader, transfers
        self.redraw, self.notify, self.logger = redraw, notify, logger

    def cleanup(self):
        try:
            self.loader.cache_manager.cleanup_file(self.path)
        except Exception as error:
            self.logger.warning('Could not clean imported cache file %s: %s', self.path, error)

    def run(self):
        try:
            try:
                self.loader._import_model_file(self.path, self.file_type, self.model_name)
            except Exception as error:
                success, message = False, str(error)
                self.transfers.set_phase(self.file_id, 'import_failed', message)
                self.logger.error('Failed to import %s: %s', self.file_id, error)
            else:
                success, message = True, 'Model imported successfully'
                self.transfers.set_phase(self.file_id, 'complete')
                self.logger.info('Successfully imported %s', self.file_id)
            self.redraw()
            # A notification failure must not relabel a successful scene import.
            try:
                self.notify({'type': 'import_complete', 'payload': {
                    'fileId': self.file_id, 'success': success, 'message': message}})
            except Exception as error:
                self.logger.warning('Could not notify import result: %s', error)
        finally:
            self.cleanup()

    def cancel(self):
        try:
            self.transfers.set_phase(self.file_id, 'import_cancelled',
                                     'Import cancelled because the bridge stopped')
            self.redraw()
            self.logger.warning('Import cancelled because the bridge stopped: %s', self.file_id)
        finally:
            self.cleanup()
