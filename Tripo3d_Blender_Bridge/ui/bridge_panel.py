"""Pixel-based sidebar matching the supplied TRIPO DCC Bridge design.

Host callbacks, redraw timers and UI actions are assembled here. Layout,
drawing primitives and resources live in their respective UI modules; bridge
and update controllers own connection, transfers and installation.
"""
from collections import deque
from datetime import datetime
import logging
import math
import os
import time

import bpy
import gpu
from bpy.app.handlers import persistent

from .. import bl_info
from ..core import auto_update, task
from ..core.status_manager import status, ConnectionState
from ..core.model_loader import loader
from ..core.logger import logger, clean_log_message
from .panel_geometry import layout_from_binary, SchemaError
from .panel_events import PanelState, handle_event
from .panel_painter import Painter as BasePainter, _panel_origin
from .panel_painter import (YELLOW, WHITE, TEXT, MUTED, DIM, SEPARATOR,
                            ACTION_BUTTON_SIZE, ACTION_ICON_SIZE, CONTENT_PADDING, tr)
from . import panel_resources, panel_layout

# Keep unfinished presentation/interaction code available for later API work.
# These sections are deliberately absent from the public panel for now.
SHOW_ACCOUNT_SECTION = False
SHOW_CLOUD_ASSETS_SECTION = False
SHOW_SETTINGS_SECTION = False
DEMO_ASSETS = (
    ('Cyberpunk Mecha Unit', 'H3.1', 'GLB', '42.5k', True),
    ('Gothic Arch Column', 'P2.0', 'FBX', '12.8k', False),
    ('Floating Bonsai Island', 'H3.1', 'USD', '85.2k', False),
    ('Sci-Fi Generator Core', 'P2.0', 'GLB', '124k', True),
)
_sessions = {}
_handles = []
_running = False
_generation = globals().get('_generation', 0)
_log_handler = None
_records = deque(maxlen=200)
_native_expanded = {}
_panel_layout = None


def _action_column_x(width):
    """Shared right-hand button column for help, log clearing and updates."""
    return width - CONTENT_PADDING - ACTION_BUTTON_SIZE


class _LogHandler(logging.Handler):
    def emit(self, record):
        _records.append((datetime.fromtimestamp(record.created).strftime('%H:%M:%S'),
                         clean_log_message(record.getMessage()), record.levelno))


class Painter(BasePainter):
    """Supply the public or preview layout height to the drawing primitives."""
    def __init__(self, region, state, *, follow_panel=True):
        preview = any((SHOW_ACCOUNT_SECTION, SHOW_CLOUD_ASSETS_SECTION, SHOW_SETTINGS_SECTION))
        super().__init__(region, state, follow_panel=follow_panel,
                         initial_height=1057 if preview else 468)


def _live_info():
    server=task.task_manager.ws_server if task.task_manager else None
    port=server.port if server else 60600
    progress=0
    if server:
        progress=server.transfer_snapshot()['percent']
    return port, progress


def _transfer_info():
    server=getattr(getattr(task,'task_manager',None),'ws_server',None)
    if server is None:
        return {'phase':'idle','token':None}
    snapshot=server.transfer_snapshot()
    snapshot['token']=(id(server),snapshot['revision'])
    return snapshot


def _draw_main(p, s):
    panel_layout.draw_main(
        p, s, status=status, connection_states=ConnectionState,
        port_progress=_live_info(), transfer=_transfer_info(), metadata=bl_info,
        records=tuple(_records),
        cache_dir=loader.cache_manager.cache_dir if SHOW_SETTINGS_SECTION else '',
        preview=(SHOW_ACCOUNT_SECTION, SHOW_CLOUD_ASSETS_SECTION, SHOW_SETTINGS_SECTION),
        demo_assets=DEMO_ASSETS, draw_footer=_draw_update_footer)


def _update_ready():
    return bool(auto_update.status.get('manual') and auto_update.status.get('checked')
                and not auto_update.status.get('checking') and auto_update.notice.get('available')
                and not auto_update.notice.get('error')
                and auto_update.state.get('phase') != 'failed')


def _draw_update_footer(p,y):
    w=p.w
    left=CONTENT_PADDING
    p.rect(left,y,w-2*left,1,SEPARATOR)
    label_width=p.text(left,y+13,tr('Version'),11,DIM,mono=True,box_height=28)
    version_x=left+label_width+12
    version_width=p.text(version_x,y+13,'.'.join(map(str,bl_info['version'])),11,TEXT,mono=True,box_height=28)
    phase=auto_update.state.get('phase')
    checking=auto_update.status.get('checking')
    disabled=auto_update.status.get('disabled')
    busy=phase in ('downloading','installed') or checking or disabled
    ready=_update_ready() and auto_update.notice.get('auto_install') and not busy
    if phase=='installed':label=tr('Restart Blender')
    elif phase=='downloading':
        label=tr('Updating {progress}%').format(progress=round(auto_update.state.get('progress',0)*100))
    elif checking:label=tr('Checking for updates…')
    elif disabled:label=tr('Update checks are disabled')
    elif phase=='failed':label=tr('Update failed. Click to retry')
    elif auto_update.notice.get('error'):label=tr('Check failed. Click to retry')
    elif auto_update.notice.get('available'):
        label=tr('Install v{version}' if ready else 'Update available: v{version}').format(version=auto_update.notice['latest'])
    elif auto_update.status.get('checked'):label=tr('Check for updates')
    else:label=tr('Check for updates')
    # Only this icon is interactive. Share the exact right edge with clear_logs.
    button_x=_action_column_x(w)
    row_y=y+15
    if auto_update.notice.get('available') and phase not in ('downloading','installed'):
        hint_width=max(0,button_x-8-(version_x+version_width+12))
        p.text(button_x-8,y+13,tr('New version'),11,TEXT,
               width=hint_width,align='right',box_height=28)
    p.state.update_hint=(button_x,row_y,ACTION_BUTTON_SIZE,ACTION_BUTTON_SIZE,label)
    p.state.tooltip_hints['refresh_update']=p.state.update_hint
    rotation=(time.monotonic()%1.0)*math.tau if checking else 0
    p.button('refresh_update',button_x,row_y,ACTION_BUTTON_SIZE,ACTION_BUTTON_SIZE,icon='download' if ready else 'refresh',selected=ready,disabled=busy,icon_size=ACTION_ICON_SIZE,fit_icon=True,icon_rotation=rotation,icon_color=MUTED)
    return 62


def _draw_tooltip(p,s):
    hint=s.tooltip_hints.get(s.tooltip_key)
    if (not hint or s.modal or s.button_pressed
            or s.log_selection.dragging or time.monotonic()-s.tooltip_started < .4
            or not bpy.context.preferences.view.show_tooltips):
        return
    x,y,w,h,label=hint
    width=min(max(1,p.w-2*CONTENT_PADDING),p.text_layout(label,11)[2]+16)
    height=28
    x=max(CONTENT_PADDING,min(x+w-width,p.w-CONTENT_PADDING-width))
    top=p.offset-p.origin_y/p.scale+6
    y=max(top,y-height-8)
    theme=bpy.context.preferences.themes[0].user_interface.wcol_tooltip
    previous_blend=gpu.state.blend_get()
    try:
        gpu.state.blend_set('ALPHA')
        p.rect(x,y,width,height,theme.inner,height*theme.roundness,theme.outline)
        p.text(x+8,y,label,11,theme.text,width=max(0,width-16),box_height=height)
    finally:
        gpu.state.blend_set(previous_blend)


def _draw_modal(p,s):
    if not s.modal:return
    allowed=(s.modal in ('account','login') and SHOW_ACCOUNT_SECTION) or (s.modal=='upload' and SHOW_CLOUD_ASSETS_SECTION)
    if not allowed:
        s.modal='';s.focus=''
        return
    # Local UI dialogs; authentication/cloud/export actions deliberately have no API calls.
    p.rect(0,s.page_scroll,p.w,p.h,'#222225')
    p.offset=0
    s.hits=[]
    w=p.w
    titles={'login':'Sign In to TRIPO AI','account':'TRIPO Account','upload':'Upload model to Tripo'}
    p.rect(0,0,w,54,'#1c1c1f')
    p.icon_label('upload' if s.modal=='upload' else 'user' if s.modal in ('login','account') else 'circle-arrow-up',20,14,titles[s.modal],14,WHITE,height=28,icon_size=16,gap=10,bold=True,icon_color=YELLOW)
    p.button('close_modal',w-47,14,28,icon='x')
    if s.modal=='account':
        p.image(w/2-32,94,64,64,'avatar.png')
        p.text(w/2,176,'Art Director',18,WHITE,True,align='center')
        p.text(w/2,211,tr('PRO · {credits} Credits · {assets} Assets').format(credits=2450,assets=14),11,MUTED,align='center')
        p.text(w/2,250,tr('Reference account data for UI preview'),12,DIM,align='center')
        p.button('show_login',20,295,w-40,34,'Sign In to TRIPO AI','log-in',accent=True)
        p.button('sign_out_preview',20,340,w-40,30,'Preview signed-out view')
    elif s.modal=='login':
        p.text(w/2,91,tr('Welcome back'),22,WHITE,True,align='center')
        p.text(w/2,131,tr('Sign in to sync your 3D assets'),12,MUTED,align='center')
        for key,y,label in (('email',188,'Email address'),('password',269,'Password')):
            p.text(24,y,tr(label),12,MUTED)
            p.rect(24,y+25,w-48,38,'#18181b',5,YELLOW if s.focus==key else '#38383e')
            value=getattr(s,key)
            p.text(36,y+36,('•'*len(value) if key=='password' else value)+('|' if s.focus==key else ''),12,TEXT,width=w-75)
            p.hit(key,24,y+25,w-48,38)
        p.button('login_stub',24,363,w-48,38,'Sign In','log-in',accent=True)
        p.text(w/2,426,tr('or continue with'),11,DIM,align='center')
        p.button('login_stub_google',24,458,w-48,36,'Google')
        p.text(w/2,522,tr('Authentication is not connected yet.'),11,DIM,align='center')
    elif s.modal=='upload':
        y=79
        p.text(20,y,tr('Model source'),12,MUTED)
        p.button('source_selection',20,y+29,(w-48)/2,46,'Selected DCC objects','layers',selected=s.upload_source=='selection')
        p.button('source_file',28+(w-48)/2,y+29,(w-48)/2,46,'Import local file','file-up',selected=s.upload_source=='local_file')
        p.text(20,184,tr('Asset name'),12,MUTED)
        p.rect(20,211,w-40,34,'#18181b',4,YELLOW if s.focus=='upload_name' else '#38383e')
        p.text(31,219,s.upload_name+('|' if s.focus=='upload_name' else ''),12,TEXT,mono=True,width=w-64)
        p.hit('upload_name',20,211,w-40,34)
        p.text(20,267,tr('Format'),12,MUTED)
        for i,fmt in enumerate(('GLB','FBX','OBJ')):
            p.button('format_'+fmt,20+i*(w-32)/3,296,(w-56)/3,32,fmt,'box',selected=s.upload_format==fmt)
        p.rect(20,350,w-40,96,'#19191c',7,'#303035')
        p.button('bake',30,363,22,22,icon='check' if s.bake else '',selected=s.bake)
        p.text(62,366,tr('Pack baked materials and textures'),12,TEXT)
        p.text(30,408,tr('Texture resolution'),11,MUTED)
        for i,res in enumerate(('1K','2K','4K')):p.button('resolution_'+res,w-155+i*43,400,38,26,res,selected=s.resolution==res)
        p.text(20,473,tr('Optional Tripo AI processing'),12,MUTED)
        for i,(key,label) in enumerate((('none','Keep original model'),('remesh','AI quad remesh'),('rig','AI auto rigging'),('texture','AI retexture'))):
            p.button('pipeline_'+key,20+i%2*(w-32)/2,505+i//2*52,(w-48)/2,44,label,selected=s.pipeline==key)
        p.text(20,632,tr('Upload is not connected yet.'),11,DIM)
        p.button('upload_stub',20,668,w-40,38,'Export and upload','upload',accent=True)
    p.offset=s.page_scroll


def native_header(context, panel):
    """The native header is drawn even when the user collapses the panel."""
    if context.region:
        key = context.region.as_pointer()
        _native_expanded[key] = False
        state = _sessions.setdefault(key, PanelState())
        pointer = panel.as_pointer()
        if state.native_pointer != pointer:
            state.native_anchor = None
            state.native_pointer = pointer
        # Only read native memory while Blender owns this live Panel callback.
        # Neither the RNA object nor its pointer is dereferenced across frames.
        state.native_geometry = _snapshot_panel(panel)


def _snapshot_panel(panel):
    global _panel_layout
    if not _running:return None
    if _panel_layout is None:
        try:
            # Lazy, once per binary: opening Blender without this tab no longer
            # scans the executable. Unsupported schemas use the native panel.
            _panel_layout=layout_from_binary(bpy.app.binary_path)
        except (OSError,SchemaError) as error:
            logger.warning('TRIPO custom panel unavailable; using native controls: %s',error)
            unregister_draw()
            return None
    return _panel_layout.read(panel)


def native_body(context, panel):
    region = context.region
    key = region.as_pointer()
    _native_expanded[key] = True
    state = _sessions.setdefault(key, PanelState())
    state.native_geometry = _snapshot_panel(panel)
    # Layout is still being measured here. Capture the native anchor only in
    # POST_PIXEL, after Blender has finished positioning/sizing the panel.
    painter = Painter(region, state, follow_panel=False)
    # Reserve real layout height so Blender draws its themed panel all the way
    # to the footer and supplies normal sidebar scrolling / resize action zones.
    spacer = panel.layout.column()
    spacer.ui_units_y = painter.h / ACTION_BUTTON_SIZE
    spacer.label(text="")


def draw():
    if not _running:return
    context=bpy.context
    region=context.region
    if not region or region.type!='UI' or region.active_panel_category!='Tripo':return
    if not _native_expanded.get(region.as_pointer(), False):return
    s=_sessions.setdefault(region.as_pointer(),PanelState())
    s.area,s.region=context.area,region
    blend=gpu.state.blend_get()
    scissor=gpu.state.scissor_get()
    try:
        gpu.state.blend_set('ALPHA')
        p=Painter(region,s)
        p.apply_clip()
        s.tooltip_hints.clear()
        _draw_main(p,s)
        if (s.progress.active or auto_update.status.get('checking')) and not bpy.app.timers.is_registered(_animate_progress):
            bpy.app.timers.register(_animate_progress,first_interval=1/60)
        _draw_modal(p,s)
        _draw_tooltip(p,s)
        if s.toast_until>time.monotonic():
            old=p.offset;p.offset=0
            p.rect(12,p.h-66,p.w-24,46,'#1c1c20',7,'#8a7024')
            p.text(24,p.h-52,tr(s.toast),12,YELLOW,width=p.w-48)
            p.offset=old
    except Exception:
        # A single resource/driver failure must leave the native fallback usable.
        import traceback
        logger.error('TRIPO panel draw failed: %s',traceback.format_exc())
        unregister_draw()
    finally:
        gpu.state.scissor_set(*scissor)
        gpu.state.scissor_test_set(False)
        gpu.state.blend_set(blend)


def _action(key,s,context):
    s.focus=''
    if key in ('assets','settings','logs'):
        attr={'assets':'assets_open','settings':'settings_open','logs':'log_open'}[key]
        setattr(s,attr,not getattr(s,attr));s.page_scroll=0
    elif key in ('grid','list'):s.grid=key=='grid';s.asset_scroll=0
    elif key in ('search','email','password','upload_name'):s.focus=key
    elif key=='clear_logs':
        _records.clear();s.log_scroll=s.log_max_scroll=0
        s.log_selection.clear();s.log_focused=False
    elif key=='copy_logs':
        if _records:
            context.window_manager.clipboard='\n'.join(
                f'{timestamp} [{logging.getLevelName(level)}] {clean_log_message(message)}'
                for timestamp,message,level in list(_records))
    elif key=='refresh_update':
        if auto_update.status.get('checking') or auto_update.status.get('disabled') or auto_update.state.get('phase') in ('downloading','installed'):
            return
        # The first explicit refresh only checks, even if the startup check
        # already found a release. A second click starts that release's update.
        ready=_update_ready()
        if ready:
            if auto_update.notice.get('auto_install'):auto_update.start()
            else:s.message('This release requires a manual download from Tripo Web.')
        elif auto_update.request_check():
            auto_update.state.clear()
    elif key in ('check_update','check_update_main'):
        auto_update.request_check()
    elif key=='install_update':
        if auto_update.notice.get('auto_install'):auto_update.start();s.modal=''
        else:s.message('This release requires a manual download from Tripo Web.')
    elif key=='account':s.modal='account'
    elif key in ('login','show_login'):s.modal='login'
    elif key=='sign_out_preview':s.logged_in=False;s.modal=''
    elif key=='upload':s.modal='upload';s.upload_name=context.active_object.name if context.active_object else 'Selected_Mesh'
    elif key=='close_modal':s.modal='';s.password=''
    elif key.startswith('format_'):s.upload_format=key[7:]
    elif key.startswith('source_'):s.upload_source='selection' if key=='source_selection' else 'local_file'
    elif key.startswith('resolution_'):s.resolution=key[11:]
    elif key.startswith('pipeline_'):s.pipeline=key[9:]
    elif key=='bake':s.bake=not s.bake
    elif key in ('login_stub','login_stub_google'):s.message('Authentication is not connected yet.');s.password=''
    elif key in ('upload_stub','refresh_assets') or key.startswith('asset:'):s.message('Cloud assets are not connected yet.')
    elif key in ('edit_cache','clean_cache'):s.message('Cache settings are not connected yet.')
    elif key=='open_cache':bpy.ops.wm.path_open(filepath=str(loader.cache_manager.cache_dir))
    elif key in ('web','tutorial'):
        from .sidebar_panel import STUDIO_URL
        bpy.ops.wm.url_open(url=bl_info['doc_url'] if key=='tutorial' else STUDIO_URL)


class TRIPO_OT_design_events(bpy.types.Operator):
    bl_idname='tripo.design_events'
    bl_label='TRIPO DCC Bridge'
    bl_options={'INTERNAL'}

    def invoke(self,context,event):
        self.area_ptr=context.area.as_pointer()
        self.generation=_generation
        context.window_manager.modal_handler_add(self)
        return {'RUNNING_MODAL'}

    def modal(self,context,event):
        if not _running or self.generation!=_generation:return {'FINISHED'}
        area=next((a for a in context.window.screen.areas if a.as_pointer()==self.area_ptr),None)
        if not area or area.type!='VIEW_3D':return {'FINISHED'}
        region=next((r for r in area.regions if r.type=='UI'),None)
        if not region or region.active_panel_category!='Tripo':return {'PASS_THROUGH'}
        if not _native_expanded.get(region.as_pointer(), False):return {'PASS_THROUGH'}
        s=_sessions.get(region.as_pointer())
        if not s:return {'PASS_THROUGH'}
        return handle_event(s, event, context, region, redraw=area.tag_redraw,
                            action=_action, panel_origin=_panel_origin)



_event_areas=set()


def _animate_progress():
    """Redraw visible progress interpolation and update-check icon rotation at 60 Hz."""
    if not _running:return None
    active=False
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type!='VIEW_3D':continue
            for region in area.regions:
                state=_sessions.get(region.as_pointer())
                if (region.type=='UI' and region.active_panel_category=='Tripo' and
                        _native_expanded.get(region.as_pointer(),False) and state and
                        (state.progress.active or auto_update.status.get('checking'))):
                    area.tag_redraw()
                    active=True
    return 1/60 if active else None


def _tick():
    if not _running:return None
    if bpy.app.background:return None
    live_areas=set()
    live_regions=set()
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type!='VIEW_3D':continue
            region=next((r for r in area.regions if r.type=='UI'),None)
            if not region:continue
            live_regions.add(region.as_pointer())
            key=(window.as_pointer(),area.as_pointer())
            live_areas.add(key)
            if key not in _event_areas:
                with bpy.context.temp_override(window=window,area=area,region=region):
                    bpy.ops.tripo.design_events('INVOKE_DEFAULT')
                _event_areas.add(key)
            if region.active_panel_category=='Tripo':region.tag_redraw()
    _event_areas.intersection_update(live_areas)
    # Drop RNA panel references when their editor/region has been closed.
    for key in set(_sessions)-live_regions:
        _sessions.pop(key,None)
        _native_expanded.pop(key,None)
    return .3


@persistent
def _load_post(_unused):
    global _generation
    _generation+=1
    _event_areas.clear();_sessions.clear();panel_resources.clear_textures();_native_expanded.clear()
    if _running and not bpy.app.timers.is_registered(_tick):
        bpy.app.timers.register(_tick,first_interval=.3,persistent=True)


def unregister_draw():
    global _running
    _running=False
    if bpy.app.timers.is_registered(_animate_progress):
        bpy.app.timers.unregister(_animate_progress)
    for handle in _handles:bpy.types.SpaceView3D.draw_handler_remove(handle,'UI')
    _handles.clear()


def register():
    global _running,_generation,_log_handler,_panel_layout
    bpy.utils.register_class(TRIPO_OT_design_events)
    if os.environ.get('TRIPO_CUSTOM_UI')=='0':
        _running=False
        return
    _running=True;_generation+=1
    _log_handler=_LogHandler();logger.addHandler(_log_handler)
    if status.last_log:
        _records.append((datetime.now().strftime('%H:%M:%S'),clean_log_message(status.last_log.format(**status.last_log_params)),logging.INFO))
    if not bpy.app.background:
        _handles.append(bpy.types.SpaceView3D.draw_handler_add(draw,(),'UI','POST_PIXEL'))
        bpy.app.timers.register(_tick,first_interval=.3,persistent=True)
        bpy.app.handlers.load_post.append(_load_post)


def release_resources():
    """Release open asset files before replacing the add-on on Windows.

    Keep presentation state/handlers intact: a failed install can lazily reload
    the old assets on the next redraw without losing the user's panel state.
    Must run on the main thread, immediately before the installation swap.
    """
    panel_resources.release()


def unregister():
    global _log_handler,_generation,_panel_layout
    unregister_draw();_generation+=1
    if bpy.app.timers.is_registered(_tick):bpy.app.timers.unregister(_tick)
    if _load_post in bpy.app.handlers.load_post:bpy.app.handlers.load_post.remove(_load_post)
    if _log_handler:logger.removeHandler(_log_handler);_log_handler=None
    release_resources()
    _sessions.clear();_event_areas.clear();_records.clear();_native_expanded.clear()
    _panel_layout=None
    bpy.utils.unregister_class(TRIPO_OT_design_events)
