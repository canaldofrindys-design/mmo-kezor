"""Core service lifecycle; importing a helper does not load the service graph."""


def register():
    from . import task
    task.register()


def unregister():
    from . import task
    task.unregister()
