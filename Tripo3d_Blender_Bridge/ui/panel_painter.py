"""Drawing primitives and coordinate transforms for the native sidebar."""
import math
import bpy
import blf
import gpu
from gpu_extras.batch import batch_for_shader
from .panel_geometry import panel_displacement
from .panel_resources import texture as _texture, font as _font, _icon_bounds
import colorsys

YELLOW = '#FFC700'
WHITE = '#f4f4f5'
TEXT = '#d4d4d8'
MUTED = '#a1a1aa'
DIM = '#71717a'
GREEN = '#34d399'
BG = '#363639'
TEXT_SCALE = 1.15
SEPARATOR = '#48484e'
ACTION_BUTTON_SIZE = 24
ACTION_ICON_SIZE = 16
ACTION_LABEL_GAP = 10
CONTENT_PADDING = 8

def rgba(value):
    if not isinstance(value, str):
        color = tuple(value)
        return color if len(color) == 4 else color + (1.0,)
    return tuple(int(value[i:i+2], 16) / 255 for i in (1, 3, 5)) + (1.0,)


def _button_style(*, selected=False, hovered=False, disabled=False):
    """Resolve operator-button colors from the current Blender theme, never cache RNA."""
    theme = bpy.context.preferences.themes[0].user_interface.wcol_tool
    background = rgba(theme.inner_sel if selected else theme.inner)
    foreground = rgba(theme.text_sel if selected else theme.text)
    outline = rgba(getattr(theme, 'outline_sel', theme.outline) if selected else theme.outline)
    if hovered and not selected and not disabled:
        # Match Blender's widget_active_color: HSL highlight for dark/light themes.
        def highlight(color, lightness):
            hue, light, saturation = colorsys.rgb_to_hls(*color[:3])
            return colorsys.hls_to_rgb(hue, min(1, light * lightness),
                                      min(1, saturation * 1.15)) + color[3:]
        weights = (.2126, .7152, .0722)
        dark = sum(c*w for c,w in zip(foreground, weights)) > sum(c*w for c,w in zip(background, weights))
        background = highlight(background, 1.2 if dark else 1.1)
        foreground = highlight(foreground, 1.25 if dark else .8)
        selected_outline = rgba(getattr(theme, 'outline_sel', theme.outline))
        outline = tuple((a+b)/2 for a,b in zip(outline, selected_outline))
    if disabled:
        background = background[:3] + (background[3] * .5,)
        foreground = foreground[:3] + (foreground[3] * .5,)
        outline = outline[:3] + (outline[3] * .5,)
    return background, outline, foreground, theme.roundness


def tr(message):
    # A generic msgid such as "Log" otherwise resolves Blender's mathematical
    # translation before the add-on's label. Keep all custom UI in our context.
    return bpy.app.translations.pgettext_iface(message, 'Tripo bridge')


def _native_text_size():
    """Convert Blender's label size to the painter's design units."""
    styles = getattr(bpy.context.preferences, 'ui_styles', ())
    points = styles[0].widget.points if styles else 11
    return points * ACTION_BUTTON_SIZE / (20 * TEXT_SCALE)


def _panel_origin(region, state, ui_scale, *, follow_panel=True):
    """Share the live native-panel transform between drawing and hit testing."""
    _, native_top = region.view2d.view_to_region(0, 0, clip=False)
    native_scale=ui_scale*_view_zoom(region)
    x, y = 12 * native_scale, region.height - native_top + 36 * native_scale
    geometry=state.native_geometry
    if follow_panel and geometry is not None:
        if state.native_anchor is None:
            state.native_anchor = (geometry.x, geometry.top)
        dx, dy = panel_displacement(geometry, state.native_anchor, region.view2d)
        x += dx
        y -= dy  # Painter's Y axis points down; native View2D points up.
    return x, y


def _view_zoom(region):
    """Use Blender's panel zoom rather than shrinking to fit a reference width."""
    left,_=region.view2d.region_to_view(0,0)
    right,_=region.view2d.region_to_view(region.width,0)
    return region.width/max(1e-6,right-left) if region.width else 1.0


class Painter:
    """Top-left CSS pixel coordinates mapped into Blender's UI region."""
    def __init__(self, region, state, *, follow_panel=True, initial_height=468):
        self.region, self.state = region, state
        ui_scale = bpy.context.preferences.system.ui_scale
        self.origin_x, self.origin_y = _panel_origin(region, state, ui_scale,
                                                    follow_panel=follow_panel)
        # Moving a panel must translate its contents, never rescale them.
        native_scale=ui_scale*_view_zoom(region)
        available = max(1, region.width - 28 - 24 * native_scale)
        # The native panel can be narrower than its region during zoom/resize.
        # Use only the immutable geometry captured by Blender's layout callback.
        geometry=state.native_geometry
        panel_right,panel_bottom=region.width,0
        if geometry is not None and hasattr(geometry, 'width'):
            panel_right,panel_bottom=region.view2d.view_to_region(
                geometry.x+geometry.width,geometry.y,clip=False)
            available=max(1,min(available,panel_right-self.origin_x-4*native_scale))
        # A 24-unit design button maps to Blender's native 20-unit widget.
        # Sidebar resizing changes available width, never font/icon sizes.
        self.scale = native_scale * 20 / ACTION_BUTTON_SIZE
        self.w = available / self.scale
        self.h = max(state.content_height or initial_height, 760 if state.modal else 0)
        self.offset = 0
        clip_left=max(0,math.ceil(self.origin_x))
        clip_bottom=max(0,math.ceil(panel_bottom))
        clip_right=min(region.width,math.floor(panel_right),math.floor(self.origin_x+available))
        clip_top=min(region.height,math.floor(region.height-self.origin_y))
        self._panel_clip=(clip_left,clip_bottom,max(0,clip_right-clip_left),max(0,clip_top-clip_bottom))
        self._clips=[]
        self.shader = gpu.shader.from_builtin('UNIFORM_COLOR')
        self.image_shader = gpu.shader.from_builtin('IMAGE_COLOR')
        state.hits = []
        state.scale, state.height = self.scale, self.h
        state.origin_x, state.origin_y = self.origin_x, self.origin_y
        state.width = self.w

    def pos(self, x, y):
        return (self.origin_x + x*self.scale,
                self.region.height - self.origin_y - (y-self.offset)*self.scale)

    def poly(self, points, color):
        self.shader.bind()
        self.shader.uniform_float('color', rgba(color))
        batch_for_shader(self.shader, 'TRI_FAN', {'pos':[self.pos(x,y) for x,y in points]}).draw(self.shader)

    def rect(self, x, y, w, h, color=BG, radius=0, border=None):
        if w<=0 or h<=0:return
        if border:
            self.rect(x,y,w,h,border,radius)
            self.rect(x+1,y+1,w-2,h-2,color,max(0,radius-1))
            return
        r=min(radius,w/2,h/2)
        if not r:
            self.poly([(x,y),(x+w,y),(x+w,y+h),(x,y+h)], color)
            return
        points=[]
        for cx,cy,start in ((x+r,y+r,180),(x+w-r,y+r,270),(x+w-r,y+h-r,0),(x+r,y+h-r,90)):
            points.extend((cx+r*math.cos(math.radians(start+i*90/8)),cy+r*math.sin(math.radians(start+i*90/8))) for i in range(9))
        self.poly(points,color)

    def text_layout(self, value, size=12, bold=False, mono=False, width=None):
        """Measure drawing glyphs; size=None uses Blender's native label style."""
        if size is None:
            font, size = 0, _native_text_size()
        else:
            font=_font('JetBrainsMono-400.ttf' if mono else 'PlusJakartaSans-700.ttf' if bold else 'PlusJakartaSans-400.ttf')
        value=str(value)
        # Blender's bundled font supplies CJK glyphs when the reference font cannot.
        if any(ord(c)>0x2ff for c in value if c!='…'):font=0
        blf.size(font, size*TEXT_SCALE*self.scale)
        if width is not None and blf.dimensions(font,value)[0]>max(0,width)*self.scale:
            available=max(0,width)*self.scale
            if blf.dimensions(font,'…')[0]>available:
                value=''
            else:
                lower,upper=0,len(value)
                while lower<upper:
                    middle=(lower+upper+1)//2
                    if blf.dimensions(font,value[:middle]+'…')[0]<=available:lower=middle
                    else:upper=middle-1
                value=value[:lower]+'…'
        return font,value,blf.dimensions(font,value)[0]/self.scale

    def text(self, x, y, value, size=12, color=TEXT, bold=False, mono=False, width=None, align='left', box_height=None):
        available=(x-CONTENT_PADDING if align=='right' else
                   2*min(x-CONTENT_PADDING,self.w-CONTENT_PADDING-x) if align=='center' else
                   self.w-CONTENT_PADDING-x)
        width=max(0,min(available,width) if width is not None else available)
        font,value,tw=self.text_layout(value,size,bold,mono,width)
        if align=='right':x-=tw
        if align=='center':x-=tw/2
        baseline=y+(_native_text_size() if size is None else size)*TEXT_SCALE
        if box_height is not None:
            cap_height=blf.dimensions(font,'H')[1]/self.scale
            baseline=y+box_height/2+cap_height/2
        px,py=self.pos(x,baseline)
        blf.position(font,px,py,0)
        blf.color(font,*rgba(color))
        blf.draw(font,value)
        return tw

    def text_edges(self, value, size, *, mono=False):
        font,value,_=self.text_layout(value,size,mono=mono)
        return [blf.dimensions(font,value[:index])[0]/self.scale
                for index in range(len(value)+1)]

    def wrapped_text(self, x, y, value, size, color, width, line_height=18):
        """Keep actionable error text readable in narrow sidebars, including CJK."""
        lines=[]
        line=''
        for character in value:
            if line and self.text_layout(line+character,size)[2] > width:
                lines.append(line)
                line=''
            line+=character
        lines.append(line)
        for index,line in enumerate(lines):
            self.text(x,y+index*line_height,line,size,color)
        return len(lines)*line_height

    def image(self, x, y, w, h, name, color='#ffffff', *, fit_content=False, rotation=0):
        texture=_texture(name)
        # object-fit: cover, with the same centered crop as the HTML reference.
        ratio=texture.width/texture.height
        desired=w/h
        u0,v0,u1,v1=0.,0.,1.,1.
        if fit_content and name in _icon_bounds:
            u0,v0,u1,v1 = _icon_bounds[name]
            ratio = texture.width*(u1-u0)/(texture.height*(v1-v0))
            if ratio>desired:
                fitted_height=w/ratio
                y+=(h-fitted_height)/2;h=fitted_height
            else:
                fitted_width=h*ratio
                x+=(w-fitted_width)/2;w=fitted_width
        elif ratio>desired:
            span=desired/ratio;u0=(1-span)/2;u1=1-u0
        else:
            span=ratio/desired;v0=(1-span)/2;v1=1-v0
        points=[self.pos(x,y+h),self.pos(x+w,y+h),self.pos(x+w,y),self.pos(x,y)]
        if rotation:
            cx,cy=self.pos(x+w/2,y+h/2)
            cosine,sine=math.cos(rotation),math.sin(rotation)
            points=[(cx+(px-cx)*cosine-(py-cy)*sine,
                     cy+(px-cx)*sine+(py-cy)*cosine) for px,py in points]
        elif name.startswith('icon-'):
            # Keep small glyph quads on physical pixel edges at fractional UI zoom.
            points=[(round(px),round(py)) for px,py in points]
        sh=self.image_shader
        # BLF text drawing resets GPU blending to NONE. Establish blending for
        # every image; transparent texels must preserve the native panel/button
        # beneath them instead of replacing the sidebar framebuffer's alpha.
        previous_blend = gpu.state.blend_get()
        try:
            gpu.state.blend_set('ALPHA')
            sh.bind();sh.uniform_sampler('image',texture);sh.uniform_float('color',rgba(color))
            batch_for_shader(sh,'TRI_FAN',{'pos':points,'texCoord':[(u0,v0),(u1,v0),(u1,v1),(u0,v1)]}).draw(sh)
        finally:
            gpu.state.blend_set(previous_blend)

    def icon(self, name, x, y, size=14, color=MUTED, *, fit_content=False, rotation=0):
        if name=='copy':
            # Two document outlines, drawn at the same scale as the action glyphs.
            unit=size/14
            previous_blend=gpu.state.blend_get()
            try:
                gpu.state.blend_set('ALPHA')
                # Non-overlapping strokes keep the shared opacity even at corners.
                for dx,dy,w,h in ((0,0,10,1.3),(0,1.3,1.3,8.7),(1.3,8.7,1.7,1.3),
                                  (8.7,1.3,1.3,1.7),(4,4,10,1.3),(4,5.3,1.3,8.7),
                                  (5.3,12.7,8.7,1.3),(12.7,5.3,1.3,7.4)):
                    self.rect(x+dx*unit,y+dy*unit,w*unit,h*unit,color)
            finally:
                gpu.state.blend_set(previous_blend)
            return
        self.image(x,y,size,size,'icon-'+name+'.png',color,fit_content=fit_content,rotation=rotation)

    def icon_label(self, name, x, y, text, size=12, color=TEXT, *, height=28, icon_size=14, gap=6, bold=False, mono=False, icon_color=None, width=None):
        self.icon(name,x,y+(height-icon_size)/2,icon_size,icon_color or color)
        text_width=self.text(x+icon_size+gap,y,tr(text),size,color,bold,mono,width=width,box_height=height)
        return icon_size+gap+text_width

    def badge(self, x, y, text, color=MUTED, background='#1c1c1f', border='#343438', size=8.5, height=14):
        text=tr(text)
        _,label,text_width=self.text_layout(text,size,mono=True)
        width=math.ceil(text_width+8)
        self.rect(x,y,width,height,background,2,border)
        self.text(x+width/2,y,label,size,color,mono=True,align='center',box_height=height)
        return width

    def hit(self, key, x, y, w, h):
        self.state.hits.append((key,(x,y,w,h)))

    def button(self, key, x, y, w, h=28, text='', icon='', accent=False, selected=False, danger=False, disabled=False, icon_size=14, icon_opacity=1.0, fit_icon=False, icon_rotation=0, icon_color=None):
        text=tr(text)
        hovered=self.state.hover==key and not disabled
        pressed=self.state.pressed_key==key and hovered
        bg,border,fg,roundness=_button_style(selected=selected or accent or pressed,
                                            hovered=hovered,disabled=disabled)
        if danger and not disabled:fg=rgba('#ff4d6d')
        previous_blend=gpu.state.blend_get()
        try:
            gpu.state.blend_set('ALPHA')
            self.rect(x,y,w,h,bg,h*roundness,border)
        finally:
            gpu.state.blend_set(previous_blend)
        icon_size=icon_size if icon else 0
        gap=6 if icon and text else 0
        text_limit=max(0,w-16-icon_size-gap)
        _,label,text_width=self.text_layout(text,12,bold=accent,width=text_limit)
        gap=6 if icon and label else 0
        total=text_width+icon_size+gap
        left=x+(w-total)/2
        if icon:
            tint=rgba(icon_color) if icon_color is not None else fg
            alpha=tint[3]*icon_opacity*(.5 if disabled and icon_color is not None else 1)
            self.icon(icon,left,y+(h-icon_size)/2,icon_size,tint[:3]+(alpha,),fit_content=fit_icon,rotation=icon_rotation)
        if label:self.text(left+icon_size+gap,y,text,12,fg,bold=accent,width=text_limit,box_height=h)
        if not disabled:self.hit(key,x,y,w,h)

    def clip(self,x,y,w,h):
        x0,y0=self.pos(x,y+h)
        parent=self._clips[-1] if self._clips else self._panel_clip
        left=max(parent[0],math.ceil(x0))
        bottom=max(parent[1],math.ceil(y0))
        right=min(parent[0]+parent[2],math.floor(x0+max(0,w)*self.scale))
        top=min(parent[1]+parent[3],math.floor(y0+max(0,h)*self.scale))
        self._clips.append((left,bottom,max(0,right-left),max(0,top-bottom)))
        self.apply_clip()

    def apply_clip(self):
        gpu.state.scissor_set(*(self._clips[-1] if self._clips else self._panel_clip))
        gpu.state.scissor_test_set(True)

    def unclip(self):
        if self._clips:self._clips.pop()
        self.apply_clip()

    def section(self, key, y, label, icon, opened):
        left=CONTENT_PADDING
        self.rect(left,y,self.w-2*left,1,SEPARATOR)
        self.icon(icon,left,y+17,16)
        # All public headings use Blender's native label font and size.
        end=left+32+self.text(left+24,y+7,tr(label),None,box_height=36)
        self.icon('chevron-down' if opened else 'chevron-right',
                  end,y+7+(36-ACTION_ICON_SIZE)/2,ACTION_ICON_SIZE,MUTED)
        self.hit(key,left,y+5,max(120,end-left),36)

