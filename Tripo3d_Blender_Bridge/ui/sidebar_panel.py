import bpy
import bpy.utils.previews
import os
from ..core.status_manager import status, ConnectionState
from ..core.bind_errors import MSG_PORT_IN_USE
from ..core.logger import logger
from ..utils.text_wrap import wrap_text
from .. import bl_info
from ..core.auto_update import notice
from ..core import auto_update

# Native Blender label metrics at UI scale 1.0; only this adapter estimates pixels.
CHAR_WIDTH_PX = 6.8
ICON_WIDTH_PX = 20.0


def units_for_width(width_px, ui_scale=1.0):
    """Return how many narrow glyphs fit into *width_px*."""
    return max(1, int(width_px / (CHAR_WIDTH_PX * ui_scale)))


def draw_wrapped_label(layout, text, width_px, ui_scale=1.0, icon='NONE'):
    """Draw *text* as one label per line, wrapped to *width_px*.

    Continuation lines of an icon label are indented with a blank icon so the
    text keeps a single left edge.
    """
    available_px = width_px
    if icon != 'NONE':
        available_px -= ICON_WIDTH_PX * ui_scale

    column = layout.column(align=True)
    for index, line in enumerate(wrap_text(text, units_for_width(available_px, ui_scale))):
        if icon == 'NONE':
            column.label(text=line)
        else:
            column.label(text=line, icon=icon if index == 0 else 'BLANK1')
    return column


STUDIO_URL = "https://studio.tripo3d.ai/workspace/generate"
TUTORIAL_URL = bl_info.get("doc_url", "")

# Sidebar chrome that eats into the width available to a label: the region
# margins the panel layout reserves plus the inset a box() draws with.
PANEL_MARGIN_PX = 28.0
BOX_INSET_PX = 14.0

_custom_icons = None


def _content_width_px(context):
    """Return the pixel width a label inside a panel box can use."""
    region = context.region
    ui_scale = context.preferences.system.ui_scale
    width = region.width if region else 200
    return max(40.0, width - (PANEL_MARGIN_PX + BOX_INSET_PX) * ui_scale)


class TRIPO_OT_check_update(bpy.types.Operator):
    bl_idname = "tripo.check_update"
    bl_label = "Check for updates"
    bl_description = "Check for the latest plugin version"

    def execute(self, context):
        return {'FINISHED'} if auto_update.request_check() else {'CANCELLED'}


class TRIPO_OT_install_update(bpy.types.Operator):
    bl_idname = "tripo.install_update"
    bl_label = "Download and install"
    bl_description = "Install the verified update; restart Blender afterwards"

    def execute(self, context):
        return {'FINISHED'} if auto_update.start() else {'CANCELLED'}


class VIEW3D_PT_TripoPanel(bpy.types.Panel):
    bl_label = "Tripo bridge"
    bl_idname = "VIEW3D_PT_tripo"
    bl_space_type = 'VIEW_3D'         # Space type: 3D Viewport
    bl_region_type = 'UI'             # Region type: Sidebar
    bl_category = "Tripo"             # Tab name (right-side panel label)

    def draw_header(self, context):
        from . import bridge_panel
        bridge_panel.native_header(context, self)

    def draw(self, context):
        from . import bridge_panel
        if bridge_panel._running:
            # Blender owns the panel frame, title, collapse and scroll geometry.
            bridge_panel.native_body(context, self)
            return
        layout = self.layout
        ui_scale = context.preferences.system.ui_scale
        content_px = _content_width_px(context)
        translate = bpy.app.translations.pgettext

        installed = auto_update.state.get('phase') == 'installed'
        if installed:
            box = layout.box()
            draw_wrapped_label(box, translate("Plugin installed. Restart Blender."), content_px, ui_scale, icon='CHECKMARK')
        else:
            box = layout.box()
            draw_wrapped_label(box, translate("Current version") + " · " + '.'.join(map(str, bl_info['version'])), content_px, ui_scale)
            row = box.row()
            row.enabled = not auto_update.status['checking'] and not auto_update.status.get('disabled') and auto_update.state.get('phase') != 'downloading'
            row.operator("tripo.check_update", text=translate("Checking for updates…") if auto_update.status['checking'] else translate("Check for updates"), icon='FILE_REFRESH')
            if not auto_update.status['checking'] and auto_update.status['checked']:
                if notice.get('error'):
                    draw_wrapped_label(box, translate("Update check failed") + ": " + notice['error'], content_px, ui_scale, icon='ERROR')
                elif auto_update.status.get('disabled'):
                    draw_wrapped_label(box, translate("Update checks are disabled"), content_px, ui_scale)
                elif not notice.get('available'):
                    draw_wrapped_label(box, translate("You are up to date"), content_px, ui_scale, icon='CHECKMARK')

        if notice.get("available") and not installed:
            box = layout.box()
            translate = bpy.app.translations.pgettext
            draw_wrapped_label(box, translate("Update available"), content_px, ui_scale, icon='INFO')
            draw_wrapped_label(box, "%s → %s" % (notice["current"], notice["latest"]), content_px, ui_scale)
            if notice.get("notes"):
                draw_wrapped_label(box, translate("What's new") + " · " + notice["feature_version"], content_px, ui_scale)
                draw_wrapped_label(box, notice["notes"], content_px, ui_scale)
            row = box.row(align=True)
            phase = auto_update.state.get('phase')
            if phase == 'downloading':
                row.enabled = False
                row.label(text=translate("Downloading and verifying") + " %d%%" % (auto_update.state.get('progress', 0) * 100))
            else:
                if notice.get('auto_install'):
                    row.enabled = not auto_update.status['checking']
                    row.operator("tripo.install_update", text=translate("Download and install"), icon='IMPORT')
                else:
                    row.operator("wm.url_open", text=translate("Download update"), icon='URL').url = STUDIO_URL
                if phase == 'failed':
                    draw_wrapped_label(box, translate("Update failed. See details below."), content_px, ui_scale, icon='ERROR')
                    draw_wrapped_label(box, auto_update.state.get('error', ''), content_px, ui_scale)

        # Tripo Studio link
        box = layout.box()
        row = box.row(align=True)

        global _custom_icons
        if _custom_icons and "tripo_icon" in _custom_icons:
            icon = _custom_icons["tripo_icon"].icon_id
            op = row.operator("wm.url_open", text=bpy.app.translations.pgettext("Open Tripo Studio"), icon_value=icon)
        else:
            op = row.operator("wm.url_open", text=bpy.app.translations.pgettext("Open Tripo Studio"), icon='WORLD')
        op.url = STUDIO_URL  # type: ignore

        # Connection status
        box = layout.box()
        draw_wrapped_label(
            box, bpy.app.translations.pgettext("Connection Status:"), content_px, ui_scale
        )
        row = box.row(align=True)
        row.alignment = 'LEFT'
        if status.state == ConnectionState.CONNECTED:
            row.alert = False
            state_text = bpy.app.translations.pgettext_iface("Connected", "Tripo bridge")
            state_icon = 'WORLD_DATA'
        elif status.state == ConnectionState.LISTENING:
            row.alert = False
            state_text = bpy.app.translations.pgettext_iface("Waiting for connection", "Tripo bridge")
            state_icon = 'REC'
        else:
            row.alert = True
            issue = status.connection_issue
            state_text = bpy.app.translations.pgettext_iface(
                "Port in use" if issue == MSG_PORT_IN_USE else "Connection error" if issue else "Disconnected", "Tripo bridge")
            state_icon = 'CANCEL'
        status_content_px = content_px - 24 * ui_scale if TUTORIAL_URL else content_px
        draw_wrapped_label(row, state_text, status_content_px, ui_scale, icon=state_icon)
        if TUTORIAL_URL:
            op = row.operator("wm.url_open", text="", icon='QUESTION')
            op.url = TUTORIAL_URL

        if status.connection_issue:
            issue_text = bpy.app.translations.pgettext_iface(status.connection_issue, "Tripo bridge").format(
                **status.connection_issue_params)
            draw_wrapped_label(box, issue_text, content_px, ui_scale, icon='ERROR')

        if status.last_log and status.last_log != status.connection_issue:
            draw_wrapped_label(
                box, bpy.app.translations.pgettext("Last Log:"), content_px, ui_scale
            )
            log_text = bpy.app.translations.pgettext_iface(
                status.last_log, "Tripo bridge"
            ).format(**status.last_log_params)[:240]
            draw_wrapped_label(box, log_text, content_px, ui_scale)

classes = (
    TRIPO_OT_check_update,
    TRIPO_OT_install_update,
    VIEW3D_PT_TripoPanel,
)


def register():
    global _custom_icons
    _custom_icons = bpy.utils.previews.new()
    
    addon_dir = os.path.dirname(os.path.dirname(__file__))
    icons_dir = os.path.join(addon_dir, "assets")
    icon_path = os.path.join(icons_dir, "logo.png")
    
    if os.path.exists(icon_path):
        _custom_icons.load("tripo_icon", icon_path, 'IMAGE')
        logger.debug(f"Custom icon loaded: {icon_path}")
    else:
        logger.warning(f"Icon file not found: {icon_path}")
    
    for cls in classes:
        bpy.utils.register_class(cls)
    logger.debug("Sidebar panel registered.")


def unregister():
    global _custom_icons
    if _custom_icons:
        bpy.utils.previews.remove(_custom_icons)
        _custom_icons = None
    
    for cls in reversed(classes):
        bpy.utils.unregister_class(cls)
    logger.debug("Sidebar panel unregistered.")
