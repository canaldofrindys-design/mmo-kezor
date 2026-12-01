import threading

from .ws_server import Server
from .logger import logger

task_manager = None


class TaskManager:

    def __init__(self):
        self.ws_server = None
        self.ws_thread = None

    def start(self):
        """Start on the main thread; never replace a live service owner."""
        if self.ws_thread and self.ws_thread.is_alive():
            return False
        # A failed/exited service can still own queued import timers.
        if self.ws_server and not self.stop():
            return False
        server = Server(port=60600)
        thread = threading.Thread(target=server.run, daemon=True)
        self.ws_server, self.ws_thread = server, thread
        try:
            thread.start()
        except Exception:
            self.ws_thread = None
            self.stop()
            raise
        logger.info("WebSocket server started on port 60600")
        return True

    def stop(self):
        """Return True only after cleanup and thread exit; retain ownership otherwise."""
        try:
            if self.ws_server:
                self.ws_server.request_stop()
                logger.info("WebSocket server stop requested")
            if self.ws_thread and self.ws_thread.is_alive():
                self.ws_thread.join(timeout=2.0)
                if self.ws_thread.is_alive():
                    logger.warning("WebSocket thread did not exit cleanly (timeout)")
                    return False
        except Exception as exc:
            logger.error(f"Error stopping WebSocket server: {exc}")
            return False
        self.ws_server = None
        self.ws_thread = None
        return True


def register():
    global task_manager
    if task_manager is None:
        task_manager = TaskManager()
    task_manager.start()


def unregister():
    global task_manager
    if task_manager and task_manager.stop():
        task_manager = None