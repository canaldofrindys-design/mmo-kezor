"""Material post-processing independent of file-format import dispatch."""
from .logger import logger


def fix_material_colorspaces(objects):
    """Correct color-space settings on all image textures connected to imported materials."""
    COLOR_INPUTS = {"Base Color", "Emission"}
    DATA_INPUTS = {"Roughness", "Metallic", "Normal", "Alpha", "Specular"}

    def find_image_node(socket, visited=None):
        """Recursively walk upstream links to find the TEX_IMAGE node driving *socket*."""
        if visited is None:
            visited = set()

        if not socket or not socket.is_linked:
            return None

        link = socket.links[0]
        node = link.from_node

        if node in visited:
            return None
        visited.add(node)

        if node.type == 'TEX_IMAGE':
            return node

        # Recurse into the node's inputs
        for inp in node.inputs:
            img_node = find_image_node(inp, visited)
            if img_node:
                return img_node

        return None

    for obj in objects:
        if not obj.data or not hasattr(obj.data, 'materials'):
            continue

        for mat in obj.data.materials:
            if not mat or not mat.use_nodes or not mat.node_tree:
                continue

            principled_node = next(
                (n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'),
                None
            )

            if not principled_node:
                continue

            # Walk each Principled BSDF input and correct color-space
            for socket in principled_node.inputs:
                img_node = find_image_node(socket)
                if not img_node or not img_node.image:
                    continue

                img = img_node.image
                socket_name = socket.name

                if socket_name in COLOR_INPUTS:
                    if img.colorspace_settings.name != 'sRGB':
                        img.colorspace_settings.name = 'sRGB'
                        logger.info(f"  {socket_name} → {img.name}: sRGB")
                elif socket_name in DATA_INPUTS:
                    if img.colorspace_settings.name != 'Non-Color':
                        img.colorspace_settings.name = 'Non-Color'
                        logger.info(f"  {socket_name} → {img.name}: Non-Color")

