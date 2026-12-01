from typing import Optional

import asyncio
import json
import uuid
import traceback
import bpy
import time
from functools import partial

from ..lib.websockets.server import serve
from ..lib.websockets.exceptions import ConnectionClosed
from .logger import logger
from .bind_errors import (
    MSG_BIND_DENIED,
    MSG_PORT_IN_USE,
    BindAccessDenied,
    is_access_denied_error,
    is_retryable_bind_error,
)
from .status_manager import status
from .file_transfer import FileTransferManager, validate_chunk, MAX_CHUNK_BYTES
from .import_tasks import ImportTaskManager, ImportJob
from .model_loader import loader

MAX_MESSAGE_BYTES = MAX_CHUNK_BYTES + 64 * 1024


def _plugin_version() -> str:
    """Installed addon version from bl_info, formatted as '1.0.32'."""
    try:
        from .. import bl_info
        parts = bl_info.get("version") or ()
        text = ".".join(str(part) for part in parts)
        return text or "unknown"
    except Exception:
        return "unknown"


class Server:
    """
    Blender WebSocket server.

    Responsibilities:
    - Manage WebSocket connections
    - Handle client messages (handshake, heartbeat, file transfer)
    - Maintain client state
    """
    _host = "127.0.0.1"
    _port = 60600
    _server = None
    _PORT_RETRY_INTERVAL = 3.0
    _ACCESS_DENIED_RETRY_INTERVAL = 5.0
    _ACCESS_DENIED_RETRIES = 3
    
    def __init__(self, port=None):
        self.host = self._host
        self.port = port or self._port
        self._sockets = {}
        self._handlers = {}
        self._binary_handlers = {}
        self.stop_event = asyncio.Event()
        self._import_tasks = ImportTaskManager(bpy.app.timers, logger=logger)

        self._transfer_manager = None
        self._client_info = {}
        self._last_ping_time = {}
        self._heartbeat_timeout = 120
        self._heartbeat_task = None

        # Register message handlers
        self.reg_handler("_default", self._default) 
        self.reg_handler("ping", self._ping)
        self.reg_handler("handshake", self._handshake)
        self.reg_binary_handler("file_transfer", self._handle_file_transfer_blob)

    def reg_handler(self, event_type, handler):
        self._handlers[event_type] = handler
    
    def reg_binary_handler(self, event_type, handler):
        self._binary_handlers[event_type] = handler

    def run(self):
        """Run the WebSocket server (called in a separate thread)"""
        self.loop = asyncio.new_event_loop()
        asyncio.set_event_loop(self.loop)
        last_log = "Server stopped"
        last_params = {}
        try:
            self.loop.run_until_complete(self._main())
        except BindAccessDenied as e:
            logger.error(f"Error in event loop: {e}")
            last_log = MSG_BIND_DENIED
            last_params = {"port": e.port}
        except Exception as e:
            logger.error(f"Error in event loop: {e}")
            last_log = "Server error: {error}"
            last_params = {"error": str(e)[:50]}
        finally:
            self._import_tasks.cancel_pending()
            try:
                self.loop.close()
                logger.info("Event loop closed")
            except Exception as e:
                logger.error(f"Error closing event loop: {e}")
            status.set_disconnected()
            if last_log == MSG_BIND_DENIED:
                status.set_connection_issue(last_log, **last_params)
            else:
                status.set_log(last_log, **last_params)

    def _direct_close(self):
        """Compatibility wrapper; lifecycle owners should use request_stop()."""
        return self.request_stop()

    def request_stop(self):
        """Cancel queued imports and request shutdown from the main thread."""
        cancelled = self._import_tasks.cancel_pending()
        if cancelled:
            logger.info("Cancelled %s queued model import(s)", cancelled)
        if not hasattr(self, "loop"):
            self.stop_event.set()
            return
            
        try:
            if self.loop and not self.loop.is_closed():
                self.loop.call_soon_threadsafe(self.stop_event.set)
                logger.info("Stopping WebSocket server...")
        except Exception as e:
            logger.error(f"Error during server shutdown: {e}")

    def has_pending_imports(self):
        """Whether a queued or currently running main-thread import exists."""
        return self._import_tasks.has_pending()

    def pending_import_count(self):
        return self._import_tasks.pending_count()

    def has_connections(self):
        """Return whether at least one client is currently connected."""
        return bool(self._sockets)

    def transfer_snapshot(self):
        """Return a defensive transfer snapshot for UI consumers."""
        manager = self._transfer_manager
        if manager is None:
            return {'phase': 'idle', 'file_id': None, 'percent': 0,
                    'error': '', 'revision': 0}
        return dict(manager.progress_snapshot())

    def _schedule_ui_update(self, message, **params):
        """Schedule UI update on the main thread"""
        bpy.app.timers.register(
            partial(self._update_status_log, message, **params), first_interval=0
        )
    
    def _update_status_log(self, message, **params):
        """Update status log on the main thread"""
        # A successful retry can precede this queued callback. Never restore a
        # stale bind error after the listener has recovered or been stopped.
        if not self.stop_event.is_set() and status.state.value == 'disconnected':
            status.set_connection_issue(message, **params)
            logger.warning(message.format(**params))
        return None

    # ==================== Core ====================

    async def _main(self):
        # Keep trying to bind until we succeed or a stop is requested. This lets
        # the server recover on its own once whatever was holding the port (e.g.
        # another Blender instance) is closed - instead of dying on the first
        # "address already in use" and staying stuck forever.
        # Occupancy (10048) retries until the port frees. Access-denied (10013)
        # is announced once, retried `_ACCESS_DENIED_RETRIES` times, then
        # raised as BindAccessDenied so run() can keep that UI hint.
        announced_port_conflict = False
        announced_access_denied = False
        access_denied_retries = 0
        while not self.stop_event.is_set():
            bound = False
            try:
                async with serve(self.handle, self.host, self.port,
                                 max_size=MAX_MESSAGE_BYTES, max_queue=4) as server:
                    bound = True
                    Server._server = server
                    logger.info(f"WebSocket server running on ws://{self.host}:{self.port}")
                    status.set_listening()
                    status.set_log("Server running on port:{port}", port=self.port)
                    announced_port_conflict = False
                    announced_access_denied = False
                    access_denied_retries = 0

                    # Start the heartbeat monitor task.
                    self._heartbeat_task = asyncio.create_task(self._check_heartbeat())
                    logger.info(f"Heartbeat monitoring started (timeout: {self._heartbeat_timeout}s)")

                    await self.stop_event.wait()

                    # Cancel the heartbeat monitor task.
                    if self._heartbeat_task:
                        self._heartbeat_task.cancel()
                        try:
                            await self._heartbeat_task
                        except asyncio.CancelledError:
                            pass

                    # Cancel all pending tasks.
                    pending = [task for task in asyncio.all_tasks(self.loop)
                               if task is not asyncio.current_task() and not task.done()]
                    for task in pending:
                        task.cancel()
                    if pending:
                        try:
                            await asyncio.wait(pending, timeout=2.0)
                            logger.info(f"Cancelled {len(pending)} pending tasks")
                        except asyncio.CancelledError:
                            logger.debug("Tasks cancelled during shutdown")
                            pass
                # serve() exited cleanly -> stop was requested -> leave the loop.
                break

            except OSError as e:
                if bound or not is_retryable_bind_error(e):
                    raise  # runtime or unexpected bind failure → don't retry
                retry_after = self._PORT_RETRY_INTERVAL
                if is_access_denied_error(e):
                    access_denied_retries += 1
                    retry_after = self._ACCESS_DENIED_RETRY_INTERVAL
                    logger.error(
                        f"Port {self.port} bind denied (errno {getattr(e, 'errno', '?')}): "
                        "OS refused the socket (Windows: reserved range / Hyper-V or Docker "
                        "exclusion / security software; elsewhere: sandbox or policy). "
                        "It is not a plain port conflict."
                    )
                    if not announced_access_denied:
                        announced_access_denied = True
                        self._schedule_ui_update(MSG_BIND_DENIED, port=self.port)
                    if access_denied_retries >= self._ACCESS_DENIED_RETRIES:
                        raise BindAccessDenied(self.port, e)
                elif not announced_port_conflict:
                    announced_port_conflict = True
                    self._schedule_ui_update(
                        MSG_PORT_IN_USE,
                        port=self.port,
                    )
                # Sleep between retries but wake immediately on a stop request.
                try:
                    await asyncio.wait_for(
                        self.stop_event.wait(), timeout=retry_after
                    )
                except asyncio.TimeoutError:
                    pass

    async def handle(self, websocket, path):
        """Handle a single WebSocket connection"""
        sid = str(uuid.uuid4())
        client_id = id(websocket)
        
        # Close all existing connections, keep only the newest
        if self._sockets:
            logger.info(f"Closing {len(self._sockets)} existing client(s) to accept new connection")
            status.set_log("Closing {count} existing connection(s)", count=len(self._sockets))
            old_sockets = list(self._sockets.items())
            self._sockets.clear()
            for old_sid, old_ws in old_sockets:
                try:
                    old_client_id = id(old_ws)
                    self._last_ping_time.pop(old_client_id, None)
                    await old_ws.close(1000, "New client connected")
                except Exception as e:
                    logger.warning(f"Error closing old websocket: {e}")
        
        self._sockets[sid] = websocket
        self._last_ping_time[client_id] = time.time()
        logger.info(f"Client connected: {sid} (client_id: {client_id})")

        try:
            client_ip = websocket.remote_address[0] if websocket.remote_address else "Unknown"
            status.set_connected(f"{client_ip} ({sid[:8]})")
            status.set_log("Client connected successfully.")
        except Exception as e:
            logger.warning(f"Failed to set status: {e}")

        try:
            async for message in websocket:
                try:
                    # Unified processing: convert message to bytes, parse JSON header
                    data_bytes = message if isinstance(message, (bytes, bytearray)) else message.encode('utf-8')
                    
                    # Parse JSON part
                    json_end = self._find_json_end(data_bytes)
                    if json_end == -1:
                        logger.error("No valid JSON found in message")
                        continue
                    
                    # Parse JSON metadata
                    json_bytes = data_bytes[0:json_end]
                    parsed_data = json.loads(json_bytes.decode('utf-8'))
                    msg_type = parsed_data.get('type', '_default')
                    
                    # Dispatch based on type
                    if msg_type in self._binary_handlers:
                        await self._binary_handlers[msg_type](websocket, data_bytes)
                    else:
                        if msg_type != "ping":
                            status.set_log("Received {event} event", event=msg_type)
                        await self._handlers.get(msg_type, self._default)(websocket, parsed_data)
                except ConnectionClosed:
                    logger.debug(f"Connection closed while handling message for client {sid}")
                    raise
                except Exception as e:
                    logger.error(f"Error handling message: {e}")
                    traceback.print_exc()
                    if isinstance(e, (asyncio.CancelledError, KeyboardInterrupt)):
                        raise
        except ConnectionClosed as e:
            logger.info(f"Client disconnected: {sid} (code: {e.code}, reason: {e.reason})")
            status.set_log("Client disconnected")
        except Exception as e:
            logger.error(f"WebSocket error for client {sid}: {e}")
            traceback.print_exc()
            status.set_log("Connection error: {error}", error=str(e)[:50])
        finally:
            # Clean up connections and update status
            self._sockets.pop(sid, None)
            client_id = id(websocket)
            self._client_info.pop(client_id, None)
            self._last_ping_time.pop(client_id, None)
            
            if not self._sockets and not self.stop_event.is_set():
                if self._transfer_manager is not None:
                    if self._transfer_manager.clear_incomplete():
                        snapshot = self._transfer_manager.progress_snapshot()
                        logger.warning('File transfer interrupted: %s at %s%% - %s',
                                       snapshot['file_id'], snapshot['percent'], snapshot['error'])
                status.set_listening()
                status.set_log("All connections closed")
                logger.info("No active connections remaining")

    # ==================== Message Handlers ====================
    
    async def _handshake(self, websocket, event):
        payload = event.get("payload", {})
        client_name = payload.get("clientName", "Unknown")
        protocol_version = payload.get("protocolVersion", "1.0.0")
        
        logger.info(f"Handshake from {client_name}, protocol version: {protocol_version}")
        
        # Save client information
        client_id = id(websocket)
        self._client_info[client_id] = {
            "clientName": client_name,
            "protocolVersion": protocol_version
        }
        
        # Respond to handshake confirmation
        response = {
            "type": "handshake_ack",
            "payload": {
                "success": True,
                "clientName": "Blender",
                "dccVersion": bpy.app.version_string,
                "pluginVersion": _plugin_version(),
                "protocolVersion": "1.0.0"
            }
        }
        if await self._safe_send(websocket, response, "handshake_ack"):
            status.set_log("Connected with {client}", client=client_name)

    async def _ping(self, websocket, event):
        client_id = id(websocket)
        current_time = time.time()
        self._last_ping_time[client_id] = current_time
        # logger.debug(f"Received ping from client {client_id} at {time.strftime('%H:%M:%S', time.localtime(current_time))}")
        await self._safe_send(websocket, {"type": "pong"}, "pong response")

    async def _default(self, websocket, message):
        logger.warning(f"Default handler: {message}")
        await self._safe_send(websocket, {"type": "default", "data": message}, "default response")

    async def _check_heartbeat(self):
        while not self.stop_event.is_set():
            try:
                await asyncio.sleep(5)  # Check every 5 seconds
                
                current_time = time.time()
                if self._transfer_manager is not None:
                    self._transfer_manager.cleanup_expired()
                disconnected_clients = []
                
                for sid, websocket in list(self._sockets.items()):
                    client_id = id(websocket)
                    last_ping = self._last_ping_time.get(client_id)
                    
                    if last_ping is None:
                        logger.warning(f"Client {sid} has no ping record")
                        continue
                    
                    # Check for timeout
                    elapsed = current_time - last_ping
                    if elapsed > self._heartbeat_timeout:
                        logger.warning(f"Client {sid} heartbeat timeout ({elapsed:.1f}s > {self._heartbeat_timeout}s)")
                        disconnected_clients.append((sid, websocket))
                
                # Disconnect timed-out clients
                for sid, websocket in disconnected_clients:
                    try:
                        await websocket.close(1001, "Heartbeat timeout")
                        logger.info(f"Closed connection for client {sid} due to heartbeat timeout")
                        status.set_log("Client timeout, closing connection")
                    except Exception as e:
                        logger.error(f"Error closing timed-out websocket {sid}: {e}")
                    finally:
                        self._sockets.pop(sid, None)
                        client_id = id(websocket)
                        self._last_ping_time.pop(client_id, None)
                        self._client_info.pop(client_id, None)
                
                # If there are timed-out clients and no remaining connections, update status
                if disconnected_clients and not self._sockets and not self.stop_event.is_set():
                    status.set_listening()
                    status.set_log("Client disconnected (heartbeat timeout)")
                    
            except asyncio.CancelledError:
                break
            except Exception as e:
                logger.error(f"Error in heartbeat check: {e}")
                traceback.print_exc()

    # ==================== Helper Methods ====================
    
    async def _safe_send(self, websocket, message_dict, error_context="", timeout=5.0):
        """Safely send a message, handling connection closures and other exceptions"""
        try:
            if hasattr(websocket, 'close_code') and websocket.close_code is not None:
                logger.debug(f"Websocket already closed (code: {websocket.close_code}), skipping send")
                return False
            
            await asyncio.wait_for(
                websocket.send(json.dumps(message_dict)),
                timeout=timeout
            )
            return True
        except asyncio.TimeoutError:
            logger.warning(f"Timeout sending {error_context} (>{timeout}s)")
            return False
        except ConnectionClosed as e:
            logger.debug(f"Connection closed while sending {error_context}: {e}")
            return False
        except Exception as e:
            logger.warning(f"Failed to send {error_context}: {e}")
            return False

    def _find_json_end(self, data_bytes: bytes) -> int:
        """Find the end position of JSON"""
        json_end = -1
        brace_count = 0
        in_string = False
        escape = False
        
        for i, byte in enumerate(data_bytes):
            char = chr(byte) if byte < 128 else None
            if char is None:
                continue
            if escape:
                escape = False
                continue
            if char == '\\':
                escape = True
                continue
            if char == '"':
                in_string = not in_string
                continue
            if not in_string:
                if char == '{':
                    brace_count += 1
                elif char == '}':
                    brace_count -= 1
                    if brace_count == 0:
                        json_end = i + 1
                        break
        
        return json_end

    async def _handle_file_transfer_blob(self, websocket, data: bytes):
        file_id, chunk_index = None, 0
        acknowledged = False
        try:
            json_end = self._find_json_end(data)
            
            if json_end == -1:
                await self._send_file_transfer_error(websocket, None, 0, 1001, "Invalid blob format: JSON not found")
                return
            
            json_bytes = data[0:json_end]
            metadata = json.loads(json_bytes.decode('utf-8'))
            
            # Get the actual data from the payload
            payload = metadata.get('payload', {})
            file_type = payload.get('fileType')
            file_id = payload.get('fileId')
            file_name = payload.get('fileName')
            chunk_total = payload.get('chunkTotal')
            chunk_index = payload.get('chunkIndex')
            chunk_size = payload.get('chunkSize')
            
            # Get the binary data portion
            blob_data = data[json_end:]

            file_id, file_type, chunk_total, chunk_index, chunk_size, file_name = validate_chunk(
                payload, len(blob_data)
            )
            logger.info(f"Received file chunk: {file_id}, index {chunk_index}/{chunk_total}, type: {file_type}, size: {len(blob_data)} (expected: {chunk_size})")
            
            # Initialize the transfer manager
            if self._transfer_manager is None:
                self._transfer_manager = FileTransferManager()
            
            # Add the chunk
            session = self._transfer_manager.get_or_create_session(
                file_id, chunk_total, file_type, file_name
            )
            session.add_chunk(chunk_index, blob_data)
            if self._transfer_manager.record_progress(file_id):
                status.request_redraw()
            
            # Send acknowledgment
            await self._send_file_transfer_ack(websocket, file_id, chunk_index, True)
            acknowledged = True

            # Check whether the transfer is complete
            if session.is_complete():
                logger.info(f"File transfer complete for {file_id}, assembling...")
                assembled_data = session.assemble()
                
                model_name = session.file_name
                logger.info(f"Received complete model name: {model_name}")
                status.set_log("receive model: {model}", model=model_name)
                
                file_path = None
                scheduled = False
                try:
                    # Save the temporary file
                    # The protocol id remains metadata; never use it as a path
                    # component. The cache owns the generated filename.
                    temp_filename = f"{uuid.uuid4().hex}.{file_type}"
                    file_path = loader.cache_manager.save_file(temp_filename, assembled_data)
                    self._transfer_manager.set_phase(file_id, 'importing')
                    status.request_redraw()
                    logger.info('Importing model: %s (%s)', model_name, file_id)

                    # Send the file-transfer-complete message
                    await self._safe_send(websocket, {
                        "type": "file_transfer_complete",
                        "payload": {
                            "fileId": file_id,
                            "status": "importing",
                            "message": "File transfer complete, importing model..."
                        }
                    }, "file_transfer_complete")
                    
                    def notify(result):
                        loop = getattr(self, 'loop', None)
                        if loop is None or loop.is_closed():
                            logger.warning('Event loop closed, cannot send import_complete')
                            return
                        message = self._safe_send(websocket, result, 'import_complete')
                        try:
                            asyncio.run_coroutine_threadsafe(message, loop)
                        except Exception:
                            message.close()
                            raise

                    job = ImportJob(
                        file_id=file_id, path=file_path, file_type=file_type,
                        model_name=model_name, loader=loader, transfers=self._transfer_manager,
                        redraw=status.request_redraw, notify=notify, logger=logger)
                    # Allow Blender to paint the importing state before blocking work.
                    self._import_tasks.submit(job.run, on_cancel=job.cancel, delay=.25)
                    scheduled = True
                    
                    # Clean up the session
                    self._transfer_manager.remove_session(file_id)
                    
                except Exception as e:
                    logger.error(f"Failed to process complete file {file_id}: {e}")
                    await self._send_file_transfer_error(websocket, file_id, chunk_index, 1002, str(e), acknowledged=acknowledged)
                    self._transfer_manager.remove_session(file_id)
                finally:
                    # Until submit succeeds, this coroutine owns the cache,
                    # including cancellation at the completion-message await.
                    if file_path is not None and not scheduled:
                        try:
                            loader.cache_manager.cleanup_file(file_path)
                        except Exception as cleanup_error:
                            logger.warning('Could not clean unscheduled cache: %s', cleanup_error)
                    
        except Exception as e:
            logger.error(f"Error in _handle_file_transfer_blob: {e}")
            traceback.print_exc()
            await self._send_file_transfer_error(websocket, file_id, chunk_index, 1002, str(e), acknowledged=acknowledged)

    async def _send_file_transfer_ack(self, websocket, file_id: Optional[str], file_index: int, success: bool, code: Optional[int] = None):
        response = {
            "type": "file_transfer_ack",
            "payload": {
                "success": success,
                "fileId": file_id,
                "fileIndex": file_index
            }
        }
        if code is not None:
            response["payload"]["code"] = code
        
        await self._safe_send(websocket, response, "file_transfer_ack")

    async def _send_file_transfer_error(self, websocket, file_id: Optional[str], file_index: int, code: int, message: str = "", *, acknowledged=False):
        if not isinstance(file_id, str):
            file_id = None
        if self._transfer_manager is None:
            self._transfer_manager = FileTransferManager()
        self._transfer_manager.fail_transfer(file_id, message or f'Transfer error {code}')
        status.request_redraw()
        response = {
            "type": "file_transfer_ack",
            "payload": {
                "success": False,
                "fileId": file_id,
                "fileIndex": file_index,
                "code": code
            }
        }
        if acknowledged:
            # Receipt was already acknowledged. Report the terminal processing
            # failure rather than contradicting it with a second chunk ACK.
            response = {'type': 'import_complete', 'payload': {
                'fileId': file_id, 'success': False, 'message': message, 'code': code}}
        await self._safe_send(websocket, response, "file_transfer_error")
        if message:
            logger.error(f"File transfer error: {code} - {message}")


