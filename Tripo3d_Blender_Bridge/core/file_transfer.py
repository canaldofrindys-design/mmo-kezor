import threading
import time

MAX_SESSIONS = 4
SESSION_TIMEOUT = 15 * 60
MAX_TRANSFER_BYTES = 512 * 1024 * 1024


class FileTransferManager:
    def __init__(self):
        self._sessions = {}  # file_id -> FileTransferSession
        self._lock = threading.Lock()
        self._progress_percent = 0
        self._progress_file_id = None
        self._progress_phase = 'idle'
        self._progress_error = ''
        self._progress_revision = 0
    
    def get_or_create_session(self, file_id: str, total_chunks: int, file_type: str, file_name: str = None):
        with self._lock:
            self._remove_expired_locked()
            if file_id not in self._sessions:
                if len(self._sessions) >= MAX_SESSIONS:
                    raise ValueError('Too many active file transfers')
                self._sessions[file_id] = FileTransferSession(file_id, total_chunks, file_type, file_name)
                self._progress_file_id = file_id
                self._progress_percent = 0
                self._progress_phase = 'receiving'
                self._progress_error = ''
                self._progress_revision += 1
            elif (self._sessions[file_id].total_chunks != total_chunks or
                  self._sessions[file_id].file_type != file_type):
                raise ValueError('Chunk metadata changed during transfer')
            return self._sessions[file_id]

    def _remove_expired_locked(self):
        cutoff = time.time() - SESSION_TIMEOUT
        for file_id, session in list(self._sessions.items()):
            if session.created_at < cutoff:
                self._sessions.pop(file_id, None)

    def cleanup_expired(self):
        with self._lock:
            self._remove_expired_locked()
    
    def get_session(self, file_id: str):
        with self._lock:
            return self._sessions.get(file_id)
    
    def remove_session(self, file_id: str):
        with self._lock:
            self._sessions.pop(file_id, None)

    def record_progress(self, file_id: str) -> bool:
        """Keep receipt progress independent of temporary chunk buffers."""
        with self._lock:
            session = self._sessions.get(file_id)
            if session is None or file_id != self._progress_file_id:
                return False
            with session._lock:
                received = len(session.chunks)
                total = session.total_chunks
            # Floor incomplete transfers so rounding cannot announce 100% early.
            percent = min(100, 100 * received // max(1, total))
            changed = percent != self._progress_percent or self._progress_phase != 'receiving'
            self._progress_percent = percent
            self._progress_phase = 'receiving'
            self._progress_error = ''
            return changed

    def progress_percent(self) -> int:
        with self._lock:
            return self._progress_percent

    def progress_snapshot(self):
        with self._lock:
            return {'file_id': self._progress_file_id, 'percent': self._progress_percent,
                    'phase': self._progress_phase, 'error': self._progress_error,
                    'revision': self._progress_revision}

    def set_phase(self, file_id, phase, error=''):
        """An older import callback must not replace a newer transfer's status."""
        with self._lock:
            if file_id != self._progress_file_id:
                return
            self._progress_phase = phase
            self._progress_error = error

    def fail_transfer(self, file_id, error):
        # Malformed traffic without an identity cannot fail another file's
        # active receipt/import. The handler still logs and rejects the frame.
        if file_id is None:
            return
        with self._lock:
            if file_id is not None and file_id != self._progress_file_id:
                self._progress_file_id = file_id
                self._progress_percent = 0
                self._progress_revision += 1
            self._progress_phase = 'transfer_failed'
            self._progress_error = error

    def clear_incomplete(self):
        """Release chunks and retain interruption evidence at the received percentage."""
        with self._lock:
            self._sessions.clear()
            interrupted = self._progress_phase == 'receiving' and self._progress_percent < 100
            if interrupted:
                self._progress_phase = 'transfer_failed'
                self._progress_error = 'Connection closed before all chunks were received'
            return interrupted


class FileTransferSession:
    def __init__(self, file_id: str, total_chunks: int, file_type: str, file_name: str = None):
        self.file_id = file_id
        self.total_chunks = total_chunks
        self.file_type = file_type
        self.file_name = file_name or file_id
        self.chunks = {}  # index -> data
        self._lock = threading.Lock()
        self.created_at = time.time()
        self.received_bytes = 0
    
    def add_chunk(self, index: int, data: bytes):
        with self._lock:
            if type(index) is not int or not 0 <= index < self.total_chunks:
                raise ValueError('Chunk index is outside the transfer range')
            size = self.received_bytes - len(self.chunks.get(index, b'')) + len(data)
            if size > MAX_TRANSFER_BYTES:
                raise ValueError('Transfer exceeds the size limit')
            self.chunks[index] = data
            self.received_bytes = size
    
    def is_complete(self) -> bool:
        with self._lock:
            return len(self.chunks) == self.total_chunks
    
    def assemble(self) -> bytes:
        with self._lock:
            chunks = []
            for i in range(self.total_chunks):
                if i not in self.chunks:
                    raise ValueError(f"Missing chunk {i}")
                chunks.append(self.chunks[i])
            return b''.join(chunks)


SUPPORTED_TYPES = frozenset({"obj", "fbx", "glb", "gltf", "usdz", "stl"})
MAX_CHUNKS = 8192
MAX_CHUNK_BYTES = 64 * 1024 * 1024

def validate_chunk(payload, blob_length):
    if not isinstance(payload, dict):
        raise ValueError("Missing transfer payload")
    file_id = payload.get("fileId")
    file_type = payload.get("fileType")
    total = payload.get("chunkTotal")
    index = payload.get("chunkIndex")
    size = payload.get("chunkSize")
    if not isinstance(file_id, str) or not file_id:
        raise ValueError("Missing fileId")
    if not isinstance(file_type, str) or file_type.lower() not in SUPPORTED_TYPES:
        raise ValueError("Unsupported file type")
    if type(total) is not int or total < 1:
        raise ValueError("chunkTotal must be a positive integer")
    if total > MAX_CHUNKS:
        raise ValueError("chunkTotal exceeds the transfer limit")
    if type(index) is not int or not 0 <= index < total:
        raise ValueError("chunkIndex is outside the transfer range")
    if type(size) is not int or size != blob_length:
        raise ValueError("Chunk size does not match the received data")
    if blob_length > MAX_CHUNK_BYTES:
        raise ValueError("Chunk exceeds the transfer limit")
    return file_id, file_type.lower(), total, index, size, payload.get("fileName")
