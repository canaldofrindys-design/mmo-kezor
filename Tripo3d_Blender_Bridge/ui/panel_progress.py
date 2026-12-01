"""Transfer progress UI: measured-progress animation, phase label and bar."""
import time


class TransferProgress:
    DURATION = .22

    def __init__(self):
        self.token = None
        self.value = self.target = self.start_value = 0.0
        self.started = 0.0

    @property
    def active(self):
        return self.value < self.target

    def sample(self, target, token, *, failed=False, now=None):
        now = time.monotonic() if now is None else now
        target = min(100.0, max(0.0, float(target)))
        if token != self.token:
            self.token = token
            self.value = self.target = self.start_value = 0.0
            self.started = now
        elapsed = min(1.0, max(0.0, (now-self.started)/self.DURATION))
        self.value = self.start_value + (self.target-self.start_value) * (1-(1-elapsed)**3)
        if failed or target < self.target:
            self.value = self.target = self.start_value = target
            self.started = now
        elif target != self.target:
            self.start_value, self.target, self.started = self.value, target, now
        return self.value


def draw_transfer_progress(p, animation, transfer, *, left, top, width, fallback_percent=0):
    """Draw one transfer block; the caller owns its placement and redraw timer."""
    # Keep the state usable without loading Blender/GPU until actual drawing.
    from .panel_painter import GREEN, YELLOW, MUTED, tr

    right = left + width
    content_width = width
    progress = fallback_percent
    progress=transfer.get('percent',progress)
    phase=transfer['phase']
    failed=phase in ('transfer_failed','import_failed','import_cancelled')
    displayed=animation.sample(progress,transfer['token'],failed=failed)
    progress_label={'importing':'Importing model…','complete':'Import complete',
                    'transfer_failed':'Transfer failed; see log',
                    'import_failed':'Import failed; see log',
                    'import_cancelled':'Import failed; see log'}.get(phase,'Transfer')
    progress_color='#fb7185' if failed else GREEN if phase=='complete' else YELLOW if phase=='importing' else MUTED
    p.text(left,top,tr(progress_label),11,progress_color,mono=True,box_height=28,width=max(0,content_width-55))
    p.text(right,top,str(int(displayed))+'%',11,progress_color,mono=True,align='right',box_height=28)
    p.rect(left,top+30,content_width,8,'#202023',3,'#fb7185' if failed else '#2b2b2f')
    if displayed:p.rect(left+1,top+31,(content_width-2)*displayed/100,6,progress_color,2)
