from . import sidebar_panel, bridge_panel

def register():
    sidebar_panel.register()
    bridge_panel.register()


def unregister():
    # Tear down UI classes in the reverse ownership order.
    bridge_panel.unregister()
    sidebar_panel.unregister()
