"""Main-thread ownership of panel GPU textures and open BLF font files."""
from array import array
from pathlib import Path

import bpy
import gpu
import blf

ASSETS = Path(__file__).resolve().parents[1] / 'assets' / 'bridge_ui'
_textures = {}
_icon_bounds = {}
_fonts = {}


def texture(name):
    if name not in _textures:
        image = bpy.data.images.load(str(ASSETS / name), check_existing=False)
        try:
            image.colorspace_settings.name = 'Non-Color'
            image.alpha_mode = 'STRAIGHT'
            width,height=image.size
            pixels=array('f',[0.0])*(width*height*4)
            image.pixels.foreach_get(pixels)
            if name.startswith('icon-'):
                # Align visible artwork, rather than each asset's transparent canvas.
                occupied = [i for i in range(width*height) if pixels[i*4+3] > .01]
                if occupied:
                    xs = [i % width for i in occupied]
                    ys = [i // width for i in occupied]
                    _icon_bounds[name] = (min(xs)/width, min(ys)/height,
                                          (max(xs)+1)/width, (max(ys)+1)/height)
            # Own the GPU allocation, rather than sharing the Image ID's
            # texture. The temporary decoder ID can then be removed at once.
            buffer=gpu.types.Buffer('FLOAT',len(pixels),pixels)
            _textures[name]=gpu.types.GPUTexture((width,height),format='RGBA32F',data=buffer)
        finally:
            bpy.data.images.remove(image)
    return _textures[name]


def font(name):
    if name not in _fonts:
        _fonts[name] = blf.load(str(ASSETS / name))
    return _fonts[name]


def clear_textures():
    _textures.clear()
    _icon_bounds.clear()


def release():
    """Release file handles before addon replacement; leave panel state intact."""
    clear_textures()
    for name in _fonts:
        blf.unload(str(ASSETS / name))
    _fonts.clear()
