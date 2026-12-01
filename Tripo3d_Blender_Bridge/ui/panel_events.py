"""Panel interaction reducer with injected actions, geometry and redraw.

The Blender Operator owns region discovery and lifecycle. This module consumes
its event/context adapters without importing bpy or retaining editor references.
"""


import time

from .log_text import LogSelection
from .panel_progress import TransferProgress


class PanelState:
    def __init__(self):
        self.assets_open = self.settings_open = self.log_open = True
        self.grid = True
        self.search = ''
        self.focus = ''
        self.asset_scroll = self.page_scroll = 0
        self.log_scroll = 0
        self.log_max_scroll = 0
        self.log_selection = LogSelection()
        self.log_focused = False
        self.log_layout_key = None
        self.log_lines = []
        self.hover = ''
        self.update_hint = None
        self.tooltip_key = ''
        self.tooltip_hints = {}
        self.tooltip_started = 0
        self.hits = []
        self.toast = ''
        self.toast_until = 0
        self.modal = ''
        self.email = ''
        self.password = ''
        self.upload_name = 'Selected_Mesh'
        self.upload_format = 'GLB'
        self.upload_source = 'selection'
        self.bake = True
        self.resolution = '2K'
        self.pipeline = 'none'
        self.logged_in = True  # Reference data only; never claims a real session.
        self.area = None
        self.region = None
        self.scale = 1
        self.height = 0
        self.content_height = 0
        self.asset_clip = None
        self.log_clip = None
        self.origin_x = self.origin_y = 0
        self.width = 0
        self.native_geometry = None
        self.native_pointer = 0
        self.native_anchor = None
        self.button_pressed = False
        self.pressed_key = ''
        self.progress = TransferProgress()

    def message(self, text):
        self.toast, self.toast_until = text, time.monotonic() + 4

    def hit(self, x, y):
        return next((key for key, rect in reversed(self.hits)
                     if rect[0] <= x <= rect[0]+rect[2] and rect[1] <= y <= rect[1]+rect[3]), '')

    def set_tooltip(self, key):
        if key == self.tooltip_key:
            return False
        self.tooltip_key = key
        self.tooltip_started = time.monotonic() if key else 0
        return True


def handle_event(s, event, context, region, *, redraw, action, panel_origin):
    if event.type=='LEFTMOUSE' and event.value=='RELEASE':
        consumed=s.button_pressed or s.log_selection.dragging
        s.log_selection.dragging=False
        s.button_pressed=False
        s.pressed_key=''
        if consumed:redraw()
        return {'RUNNING_MODAL'} if consumed else {'PASS_THROUGH'}
    # The operator receives window-wide events, while drawing is clipped
    # to this UI region. Never activate offscreen controls over another
    # editor (for example the timeline underneath a short 3D View).
    region_x,region_y=event.mouse_x-region.x,event.mouse_y-region.y
    s.origin_x,s.origin_y=panel_origin(region,s,context.preferences.system.ui_scale)
    x=(region_x-s.origin_x)/s.scale
    y=(region.height-region_y-s.origin_y)/s.scale
    selection=s.log_selection
    log_inside=bool(s.log_open and not s.modal and s.log_clip and
                    s.log_clip[0]<=x<=s.log_clip[0]+s.log_clip[2] and
                    s.log_clip[1]<=y+s.page_scroll<=s.log_clip[1]+s.log_clip[3])
    if event.type=='LEFTMOUSE' and event.value=='PRESS' and not log_inside:
        selection.clear();s.log_focused=False;redraw()
    if event.type=='LEFTMOUSE' and event.value=='PRESS' and s.set_tooltip(''):
        redraw()
    if selection.dragging and event.type=='MOUSEMOVE':
        if s.log_clip:
            top=s.log_clip[1]+7
            bottom=s.log_clip[1]+s.log_clip[3]-7
            if y<top:s.log_scroll=min(s.log_max_scroll,s.log_scroll+18)
            elif y>bottom:s.log_scroll=max(0,s.log_scroll-18)
        selection.caret=selection.hit(x,y+s.page_scroll)
        redraw()
        return {'RUNNING_MODAL'}
    if (event.type=='C' and event.value=='PRESS' and (event.ctrl or event.oskey)
            and s.log_focused and s.log_open and selection.selected_text):
        context.window_manager.clipboard=selection.selected_text
        return {'RUNNING_MODAL'}
    if event.type=='MOUSEMOVE':
        key=''
        if not s.modal and 0<=region_x<region.width and 0<=region_y<region.height:
            key=next((key for key,hint in s.tooltip_hints.items()
                      if hint[0]<=x<=hint[0]+hint[2] and hint[1]<=y<=hint[1]+hint[3]),'')
        if s.set_tooltip(key):redraw()
    if not (0<=region_x<region.width and 0<=region_y<region.height):
        if event.type=='MOUSEMOVE' and s.hover:
            s.hover='';redraw()
        return {'PASS_THROUGH'}
    inside=0<=x<s.width and 0<=y<=s.height
    if not inside or x*s.scale<6:return {'PASS_THROUGH'}
    if event.type in ('MIDDLEMOUSE','TRACKPADPAN','TRACKPADZOOM'):
        return {'PASS_THROUGH'}
    if event.type=='MOUSEMOVE':
        hover=s.hit(x,y+(0 if s.modal else s.page_scroll))
        if hover!=s.hover:s.hover=hover;redraw()
        return {'PASS_THROUGH'}
    if log_inside and event.value=='PRESS':
        if event.type=='LEFTMOUSE':
            selection.begin(selection.hit(x,y+s.page_scroll),getattr(event,'shift',False))
            s.log_focused=True;s.focus=''
            redraw()
            return {'RUNNING_MODAL'}
        if event.type=='A' and (event.ctrl or event.oskey):
            selection.select_all();s.log_focused=True
            redraw()
            return {'RUNNING_MODAL'}
        if event.type=='ESC' and selection.active:
            selection.clear();s.log_focused=False
            redraw()
            return {'RUNNING_MODAL'}
    if (event.type=='C' and event.value=='PRESS' and (event.ctrl or event.oskey)
            and not s.focus and s.log_open and s.log_clip):
        lx,ly,lw,lh=s.log_clip
        if lx<=x<=lx+lw and ly<=y+s.page_scroll<=ly+lh:
            action('copy_logs',s,context)
            redraw()
            return {'RUNNING_MODAL'}
    if event.type in ('WHEELUPMOUSE','WHEELDOWNMOUSE') and event.value=='PRESS':
        if s.modal:return {'RUNNING_MODAL'}
        delta=-32 if event.type=='WHEELUPMOUSE' else 32
        if s.asset_clip and s.assets_open and s.asset_clip[1]<=y+s.page_scroll<=s.asset_clip[1]+s.asset_clip[3]:s.asset_scroll+=delta
        elif s.log_clip and s.log_open and s.log_clip[1]<=y+s.page_scroll<=s.log_clip[1]+s.log_clip[3]:s.log_scroll-=delta
        else:return {'PASS_THROUGH'}  # Native View2D scrolls the whole panel.
        redraw();return {'RUNNING_MODAL'}
    if event.type=='LEFTMOUSE':
        if event.value=='PRESS':
            key=s.hit(x,y+(0 if s.modal else s.page_scroll))
            s.button_pressed=bool(key)
            s.pressed_key=key
            if key:action(key,s,context)
            else:
                s.focus=''
                redraw()
                return {'PASS_THROUGH'}  # Let Blender drag the native background.
            redraw()
            return {'RUNNING_MODAL'}
        return {'PASS_THROUGH'}
    if event.type=='ESC' and event.value=='PRESS' and (s.modal or s.focus):
        if s.focus:s.focus=''
        else:s.modal='';s.password=''
        redraw();return {'RUNNING_MODAL'}
    if s.focus:
        if event.value=='PRESS':
            value=getattr(s,s.focus)
            if event.type=='BACK_SPACE':setattr(s,s.focus,value[:-1])
            elif event.type in ('RET','NUMPAD_ENTER'):s.focus=''
            elif event.type=='V' and (event.ctrl or event.oskey):setattr(s,s.focus,(value+context.window_manager.clipboard)[:120])
            elif event.type=='A' and (event.ctrl or event.oskey):setattr(s,s.focus,'')
            elif event.unicode and not event.ctrl and not event.oskey:setattr(s,s.focus,(value+event.unicode)[:120])
            else:return {'PASS_THROUGH'}
            redraw()
            return {'RUNNING_MODAL'}
        return {'PASS_THROUGH'}
    # Global shortcuts and context menus keep Blender's native behavior.
    return {'PASS_THROUGH'}
