"""Classify OSError from a failed WebSocket bind.

Occupancy is EADDRINUSE / WSAEADDRINUSE (10048). A refused bind is
EACCES / WSAEACCES (10013); websockets often wraps the latter as
Errno 13 plus "[winerror 10013]" in the message. Those are not the
same user action.

Callers that have already confirmed the failure happened at bind time
should raise BindAccessDenied instead of re-sniffing errno on every
exception that later escapes the event loop.
"""
from __future__ import annotations

import errno

MSG_PORT_IN_USE = (
    "Port {port} is already in use, please close other running Blender instances"
)

MSG_BIND_DENIED = (
    "Port {port} was refused by the system (access denied). "
    "It is not another Blender instance; check reserved ports or "
    "security software, then reload the addon."
)


class BindAccessDenied(Exception):
    """Bind failed because the OS refused the socket (not occupancy)."""

    def __init__(self, port: int, cause: BaseException | None = None):
        super().__init__(f"bind access denied on port {port}")
        self.port = port
        if cause is not None:
            self.__cause__ = cause


def is_port_in_use_error(e: BaseException) -> bool:
    """True if *e* is an 'address already in use' bind failure."""
    err_no = getattr(e, "errno", None)
    if err_no in (errno.EADDRINUSE, 10048):  # 10048 = WSAEADDRINUSE
        return True
    msg = str(e).lower()
    return "10048" in msg or "address already in use" in msg


def is_access_denied_error(e: BaseException) -> bool:
    """True if *e* looks like a 'permission denied' bind failure.

    Only call this on the OSError that came out of serve()/bind().
    Do not apply it to arbitrary event-loop exceptions — errno 13
    also means a file or directory was not writable.
    """
    err_no = getattr(e, "errno", None)
    if err_no in (errno.EACCES, 10013):  # 10013 = WSAEACCES
        return True
    msg = str(e).lower()
    return "10013" in msg or ("access" in msg and "socket" in msg)


def is_retryable_bind_error(e: BaseException) -> bool:
    """True if *e* is a bind failure worth retrying (in-use or access-denied)."""
    return is_port_in_use_error(e) or is_access_denied_error(e)
