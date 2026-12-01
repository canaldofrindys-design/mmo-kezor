"""Model loading, format-specific import and imported-asset post-processing."""
import shutil
import tempfile
import uuid

import bpy

from pathlib import Path
from .logger import logger
from .model_cache import ModelCacheManager  # Preserve the existing public import path.


class _ImportTransaction:
    # Remove object owners first, then orphaned geometry/material dependencies.
    COLLECTIONS = ('objects', 'collections', 'meshes', 'curves', 'armatures',
                   'cameras', 'lights', 'materials', 'textures', 'images', 'actions')

    def __init__(self, data):
        self.data = data
        self.before = {name: set(getattr(data, name)) for name in self.COLLECTIONS
                       if hasattr(data, name)}
        self.workspaces = []

    def rollback(self):
        for name, previous in self.before.items():
            collection = getattr(self.data, name)
            for item in set(collection) - previous:
                try:
                    # Never unlink a resource retained by a pre-existing datablock.
                    if name == 'objects' or getattr(item, 'users', 0) == 0:
                        collection.remove(item, do_unlink=True)
                except Exception as error:
                    logger.warning('Could not roll back imported %s: %s', name, error)

    def cleanup(self):
        for workspace in self.workspaces:
            workspace.cleanup(self.data.images)


class TextureWorkspace:
    """Own one extraction directory; retain it while an image needs disk data."""

    def __init__(self, parent):
        self.parent = Path(parent).resolve()
        self.path = Path(tempfile.mkdtemp(prefix='tripo-textures-', dir=self.parent)).resolve()

    def cleanup(self, images):
        # Only this newly created direct child is eligible for recursive removal.
        if self.path.parent != self.parent or self.path.is_symlink():
            return False
        try:
            for image in images:
                if not image.filepath:
                    continue
                path = Path(bpy.path.abspath(image.filepath)).resolve()
                if self.path in path.parents and (
                        not getattr(image, 'packed_file', None) or
                        getattr(image, 'source', 'FILE') in {'TILED', 'SEQUENCE', 'MOVIE'}):
                    logger.warning("Keeping texture directory required by image %s: %s", image.name, self.path)
                    return False
            shutil.rmtree(self.path)
            return True
        except (OSError, ValueError, ReferenceError) as error:
            logger.warning("Could not clean texture directory %s: %s", self.path, error)
            return False


class ModelImporter:
    """Imports 3D model files in various formats."""
    
    SUPPORTED_FORMATS = {
        'obj', 'fbx', 'glb', 'gltf', 'usdz', 'stl'
    }
    
    IMAGE_FORMATS = {
        'png', 'jpg', 'jpeg', 'tga', 'bmp', 'tiff', 'exr'
    }
    
    @classmethod
    def import_model(cls, file_path, file_format, model_name=None):
        """Import a model file according to its format."""
        file_path = Path(file_path)
        
        if not file_path.exists():
            raise FileNotFoundError(f"Model file does not exist: {file_path}")
        
        # Record objects present before the import
        previous_objects = set(bpy.data.objects)
        previous_images = set(bpy.data.images)
        
        transaction = _ImportTransaction(bpy.data)
        try:
            if file_format == "obj":
                bpy.ops.wm.obj_import(filepath=str(file_path))
            elif file_format in {"gltf", "glb"}:
                bpy.ops.import_scene.gltf(filepath=str(file_path))
            elif file_format == "fbx":
                cls._import_fbx_safe(file_path, previous_objects)
            elif file_format == "stl":
                bpy.ops.wm.stl_import(filepath=str(file_path))
            elif file_format == "usdz":
                cls._import_usdz_safe(file_path, previous_objects, previous_images, transaction)
            else:
                raise ValueError(f"Unsupported format: {file_format}")
                
            new_objects = list(set(bpy.data.objects) - previous_objects)
            new_images = list(set(bpy.data.images) - previous_images)
            if not new_objects:
                raise RuntimeError('Model import produced no objects')
            cls._rename_imported_root(new_objects, model_name)
            cls._fix_material_colorspaces(new_objects)
            return new_objects, new_images
        except Exception as error:
            transaction.rollback()
            logger.error(f"Failed to import model {file_path}: {error}")
            raise
        finally:
            transaction.cleanup()

    @classmethod
    def _rename_imported_root(cls, objects, model_name):
        """Rename the imported wrapper root node to the model name provided by the frontend."""
        if not isinstance(model_name, str) or not model_name.strip():
            logger.warning(f"Skipping imported root rename: invalid model name {model_name!r}")
            return

        desired_name = model_name.strip()
        imported_objects = set(objects)
        root_objects = [
            obj for obj in objects
            if obj.parent is None or obj.parent not in imported_objects
        ]

        def is_parent_node(obj):
            return obj.name == "ParentNode" or obj.name.startswith("ParentNode.")

        parent_node_roots = [obj for obj in root_objects if is_parent_node(obj)]
        parent_nodes = [obj for obj in objects if is_parent_node(obj)]

        logger.info(
            f"Resolving imported root name {desired_name!r}: "
            f"objects={[obj.name for obj in objects]}, "
            f"top-level={[obj.name for obj in root_objects]}"
        )

        if len(parent_node_roots) == 1:
            root = parent_node_roots[0]
        elif len(root_objects) == 1:
            root = root_objects[0]
        elif len(parent_nodes) == 1:
            root = parent_nodes[0]
            logger.warning(
                f"Using non-top-level ParentNode as imported root: {root.name}"
            )
        else:
            logger.warning(
                "Could not identify a unique imported root node; "
                f"keeping original names for {len(root_objects)} top-level objects"
            )
            return

        original_name = root.name
        root.name = desired_name
        logger.info(
            f"Renamed imported root: {original_name!r} -> {root.name!r} "
            f"(requested: {desired_name!r})"
        )
    
    @classmethod
    def _import_fbx_safe(cls, fbx_path, previous_objects):
        """Import an FBX file safely, shrinking empty-node display sizes."""

        bpy.ops.import_scene.fbx(filepath=str(fbx_path))
        
        new_objects = list(set(bpy.data.objects) - previous_objects)
        
        for obj in new_objects:
            if obj.type == 'EMPTY':
                obj.empty_display_size = 0.0001
                logger.debug(f"Set empty display size to 0.0001 for: {obj.name}")
    
    @classmethod
    def _import_usdz_safe(cls, usdz_path, previous_objects, previous_images, transaction=None):
        """Import a USDZ file safely, removing spurious empty objects."""
        # Save the current environment texture
        original_env = cls._get_current_environment_texture()

        workspace = TextureWorkspace(usdz_path.parent)
        if transaction is not None:
            transaction.workspaces.append(workspace)
        try:
            # Blender 4.1 predates World material import and this option.
            options = {}
            if 'create_world_material' in bpy.ops.wm.usd_import.get_rna_type().properties:
                options['create_world_material'] = False
            result = bpy.ops.wm.usd_import(
                filepath=str(usdz_path),
                import_textures_mode="IMPORT_COPY",
                import_textures_dir=str(workspace.path),
                **options,
            )
            if result != {'FINISHED'}:
                raise RuntimeError('USDZ import did not finish')
            new_images = list(set(bpy.data.images) - previous_images)
            new_objects = list(set(bpy.data.objects) - previous_objects)
            cls._cleanup_imported_scene(original_env, new_objects, new_images)
        finally:
            # Check every image: a reused datablock may also depend on extraction.
            if transaction is None:
                workspace.cleanup(bpy.data.images)

    @classmethod
    def _get_current_environment_texture(cls):
        """Return the environment texture currently used by any scene world, or None."""
        for scene in bpy.data.scenes:
            if scene.world and scene.world.use_nodes and scene.world.node_tree:
                for node in scene.world.node_tree.nodes:
                    if node.type == 'TEX_ENVIRONMENT' and node.image:
                        return node.image
        return None

    @classmethod
    def _cleanup_imported_scene(cls, original_env_texture, new_objects=None, new_images=None):
        """Clean up the imported scene: remove empty objects and process textures."""
        # Only touch objects created by this import. Scanning all scene objects
        # can delete a user's pre-existing empty controls or markers.
        imported_objects = list(new_objects or ())

        for obj in imported_objects[:]:
            if obj.type == 'EMPTY' and not obj.children:
                logger.info(f"Removing empty object: {obj.name}")
                bpy.data.objects.remove(obj, do_unlink=True)

        # Process newly imported textures
        cls._process_imported_textures(original_env_texture, new_images)

    @classmethod
    def _process_imported_textures(cls, original_env_texture, new_images=None):
        """Process imported texture assets: rename files and pack into the blend."""
        # Missing ownership information must never broaden processing to the scene.
        images_to_process = new_images if new_images is not None else ()
        pack_images = []

        for image in images_to_process:
            if not image.filepath:
                continue

            # Skip the environment texture
            if image == original_env_texture:
                continue

            # Handle HDR files
            if image.filepath.lower().endswith('.hdr'):
                cls._handle_hdr_texture(image, original_env_texture)
                continue

            # Rename other textures to avoid name conflicts
            cls._rename_texture_file(image)
            pack_images.append(image)

        # Pack only assets introduced by this import. Packing the entire Blend
        # file here would mutate unrelated user images and requires a global
        # file operator context.
        for image in pack_images:
            if image.filepath and hasattr(image, 'pack'):
                try:
                    image.pack()
                except Exception as error:
                    logger.warning("Could not pack imported image %s: %s", image.name, error)
        logger.info("Imported assets packaged into Blend file")

    @classmethod
    def _handle_hdr_texture(cls, hdr_image, original_env):
        """Remove an imported HDR texture that should not override the existing environment."""
        if hdr_image != original_env:
            logger.info(f"Removing imported HDR texture: {hdr_image.name}")
            # Clear material references before removing the image
            for material in bpy.data.materials:
                if material.use_nodes and material.node_tree:
                    for node in material.node_tree.nodes:
                        if node.type == 'TEX_ENVIRONMENT' and node.image == hdr_image:
                            node.image = None
            bpy.data.images.remove(hdr_image)

    @classmethod
    def _rename_texture_file(cls, image):
        """Rename a texture file with a short UUID prefix to avoid name collisions."""
        import re

        try:
            original_path = Path(bpy.path.abspath(image.filepath))

            # Skip paths that are too long to rename safely
            if len(str(original_path)) > 240:
                logger.warning(f"Path too long, skipping rename: {original_path.name}")
                return

            if not original_path.exists():
                logger.warning(f"Texture file does not exist, skipping: {original_path.name}")
                return

            # Already renamed: filename starts with 8 hex chars + underscore
            if re.match(r'^[0-9a-f]{8}_', original_path.name):
                logger.debug(f"Texture already renamed, skipping: {original_path.name}")
                return

            # Generate a new name using an 8-char short UUID prefix
            new_name = f"{uuid.uuid4().hex[:8]}_{original_path.name}"
            new_path = original_path.parent / new_name

            # Preserve the source: other image datablocks may reference the same file.
            # Exclusive creation also avoids overwriting an existing texture.
            with original_path.open("rb") as source, new_path.open("xb") as target:
                shutil.copyfileobj(source, target)
            image.filepath = str(new_path)
            image.name = new_name
            image.reload()

            logger.info(f"Texture renamed: {original_path.name} → {new_name}")

        except OSError as e:
            logger.error(f"File system error, rename failed for {image.name}: {e}")
        except Exception as e:
            logger.error(f"Failed to rename texture {image.name}: {e}")

    @classmethod
    def _fix_material_colorspaces(cls, objects):
        """Compatibility wrapper for material post-processing."""
        from .material_processing import fix_material_colorspaces
        return fix_material_colorspaces(objects)

class ModelLoader:
    """Top-level loader: routes files to the right importer and manages the cache."""

    def __init__(self, cache_manager=None):
        self.cache_manager = cache_manager or ModelCacheManager()

    def _import_model_file(self, file_path, file_format, model_name=None):
        """Import a model file and return the first resulting object."""
        objects, _images = ModelImporter.import_model(file_path, file_format, model_name)
        if objects:
            return objects[0]
        raise RuntimeError('Model import produced no objects')

    def _import_image_file(self, file_path):
        """Load an image into Blender's data block."""
        try:
            return bpy.data.images.load(str(file_path))
        except Exception as e:
            logger.error(f"Failed to load image {file_path}: {e}")
            return None

    def _is_model_file(self, file_data):
        """Return True if *file_data* describes a supported model format."""
        fmt = file_data['format'].lower()
        return fmt in ModelImporter.SUPPORTED_FORMATS

    def _is_image_file(self, file_data):
        """Return True if *file_data* describes a supported image format."""
        fmt = file_data['format'].lower()
        return fmt in ModelImporter.IMAGE_FORMATS

    def load_from_bytes(self, data_bytes: bytes, filename: str, file_format: str, md5_hex: str | None = None):
        """Load a model from raw bytes.

        Must be called from the Blender main thread (schedule via
        bpy.app.timers.register). Writes the data to the cache then delegates
        to the existing import logic.
        """
        file_path = None
        try:
            # Write to the cache directory
            file_path = self.cache_manager.save_file(filename, data_bytes)

            # Optional MD5 integrity check
            if md5_hex:
                import hashlib
                if hashlib.md5(data_bytes).hexdigest() != md5_hex:
                    raise ValueError("MD5 mismatch for binary payload")

            file_format = file_format.lower()
            if file_format not in ModelImporter.SUPPORTED_FORMATS:
                raise ValueError(f"Unsupported format: {file_format}")

            ModelImporter.import_model(file_path, file_format)

        except Exception as e:
            logger.error(f"load_from_bytes failed for {filename}: {e}")
            raise
        finally:
            # Clean up the temporary cache file
            if file_path is not None:
                try:
                    self.cache_manager.cleanup_file(file_path)
                except Exception:
                    pass

loader = ModelLoader()
