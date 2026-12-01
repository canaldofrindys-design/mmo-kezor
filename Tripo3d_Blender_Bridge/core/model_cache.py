"""Temporary file storage for model transfers, independent of scene import logic."""
import json
import time
from pathlib import Path, PurePath

import bpy
from .logger import logger


class ModelCacheManager:
    """Manages the temporary cache directory used for in-flight model files."""

    def __init__(self, cache_dir=None):
        self.cache_dir = Path(cache_dir) if cache_dir else Path(bpy.app.tempdir)

    def save_file(self, filename, content):
        """Write *content* to the cache directory and return the resulting path."""
        if (not isinstance(filename, str) or not filename or
                any(char in filename for char in ('/', '\\', ':')) or
                filename != PurePath(filename).as_posix()):
            raise ValueError('Cache filename must be a single relative path component')
        if PurePath(filename).name != filename or filename in ('.', '..'):
            raise ValueError('Cache filename must be a single relative path component')
        self.cache_dir.mkdir(parents=True, exist_ok=True)
        root = self.cache_dir.resolve()
        file_path = (root / filename).resolve()
        if file_path.parent != root:
            raise ValueError('Cache filename escapes the cache directory')
        with file_path.open('xb') as stream:
            stream.write(content)
        return file_path

    def cleanup_file(self, file_path, max_retries=5):
        """Delete a cached file, retrying on transient PermissionError."""
        for attempt in range(max_retries):
            try:
                Path(file_path).unlink(missing_ok=True)
                break
            except PermissionError:
                if attempt < max_retries - 1:
                    time.sleep(0.1)
                else:
                    logger.warning(f"Could not delete cache file: {file_path}")

    def save_event_cache(self, event_data):
        """Persist event data to the cache directory as JSON."""
        self.cache_dir.mkdir(parents=True, exist_ok=True)
        cache_file = self.cache_dir / "model_event_cache.json"
        cache_file.write_text(json.dumps(event_data, indent=2))
        return cache_file


