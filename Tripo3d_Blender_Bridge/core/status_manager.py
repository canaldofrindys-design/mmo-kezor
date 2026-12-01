import bpy
import time
from enum import Enum
from typing import Callable, List


class ConnectionState(Enum):
    DISCONNECTED = "disconnected"
    LISTENING = "listening"
    CONNECTED = "connected"


class TripoBridge3DStatus:
    def __init__(self):
        self.state = ConnectionState.DISCONNECTED
        self.client_name = "None"
        self.last_log = ""
        self.last_log_params = {}
        self.connection_issue = ''
        self.connection_issue_params = {}
        self._callbacks: List[Callable[[], None]] = []
        self._last_notify_time = 0
        self._notify_interval = 0.1
        self._pending_notify = False

    def register_callback(self, fn: Callable[[], None]):
        """Register a UI callback that will be called on the main thread to refresh the UI"""
        if fn not in self._callbacks:
            self._callbacks.append(fn)

    def unregister_callback(self, fn: Callable[[], None]):
        if fn in self._callbacks:
            self._callbacks.remove(fn)

    def _notify(self):
        """Call callbacks on the main thread and trigger Blender UI redraw (via bpy.app.timers)"""
        # Debounce: avoid too frequent UI updates causing main thread blocking
        current_time = time.time()
        if current_time - self._last_notify_time < self._notify_interval:
            # If the time since the last notification is too short, mark as pending but do not notify immediately
            if not self._pending_notify:
                self._pending_notify = True
                # Delay notification until the interval has passed
                def _delayed_notify():
                    self._pending_notify = False
                    self._do_notify_now()
                    return None
                try:
                    bpy.app.timers.register(_delayed_notify, first_interval=self._notify_interval)
                except Exception:
                    pass
            return
        
        self._do_notify_now()
    
    def _do_notify_now(self):
        """Immediately perform notification"""
        self._last_notify_time = time.time()
        
        def _do_notify():
            try:
                # Call registered callbacks
                for cb in list(self._callbacks):
                    try:
                        cb()
                    except Exception:
                        pass
                # Force redraw of all window areas
                for window in bpy.context.window_manager.windows:
                    screen = window.screen
                    if not screen:
                        continue
                    for area in screen.areas:
                        try:
                            area.tag_redraw()
                        except Exception:
                            pass
            except Exception:
                pass
            return None

        # Ensure execution on the main thread
        try:
            bpy.app.timers.register(_do_notify, first_interval=0)
        except Exception:
            # Registration may fail in certain contexts; ignore to maintain stability
            pass

    def set_connected(self, client_name):
        self.connection_issue = ''
        self.connection_issue_params = {}
        self.state = ConnectionState.CONNECTED
        self.client_name = client_name
        self._notify()

    def set_listening(self):
        self.connection_issue = ''
        self.connection_issue_params = {}
        self.state = ConnectionState.LISTENING
        self.client_name = "None"
        self._notify()

    def set_disconnected(self):
        self.connection_issue = ''
        self.connection_issue_params = {}
        self.state = ConnectionState.DISCONNECTED
        self.client_name = "None"
        self._notify()

    def set_connection_issue(self, message, **params):
        """Keep the actionable connection error independent of subsequent log lines."""
        self.connection_issue = message
        self.connection_issue_params = params
        self.set_log(message, **params)

    def set_log(self, msg: str, **params):
        """Record the latest log line.

        *msg* is an English key present in the i18n dictionary; *params* fill its
        ``{placeholder}`` fields. Translation happens at draw time so the panel
        follows Blender's language setting.
        """
        self.last_log = msg
        self.last_log_params = params
        self._notify()

    def request_redraw(self):
        """Coalesce transfer updates through the existing main-thread notifier."""
        self._notify()

status = TripoBridge3DStatus()
