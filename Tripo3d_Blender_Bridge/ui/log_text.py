"""Source offsets for wrapped log lines and mouse selections; no Blender API."""
from dataclasses import dataclass


@dataclass(frozen=True)
class LogLine:
    timestamp: str
    message: str
    level: int
    stamp_start: int
    message_start: int


def layout_logs(records, width, measure, *, continuation_width=None):
    text = []
    lines = []
    offset = 0
    for timestamp, message, level in records:
        prefix = timestamp + ' '
        text.append(prefix + message)
        message_start = offset + len(prefix)
        paragraph_start = 0
        first = True
        for paragraph in message.split('\n'):
            start = 0
            while start < len(paragraph) or (not paragraph and start == 0):
                line_width = width if first or continuation_width is None else continuation_width
                low, high = start + 1, len(paragraph)
                end = min(low, high)
                while low <= high:
                    middle = (low + high) // 2
                    if measure(paragraph[start:middle]) <= line_width:
                        end = middle
                        low = middle + 1
                    else:
                        high = middle - 1
                lines.append(LogLine(timestamp if first else '', paragraph[start:end],
                                     level, offset, message_start + paragraph_start + start))
                first = False
                if not paragraph:
                    break
                start = end
            paragraph_start += len(paragraph) + 1
        offset += len(prefix) + len(message) + 1
    return '\n'.join(text), lines


class LogSelection:
    def __init__(self):
        self.text = ''
        self.anchor = self.caret = None
        self.dragging = False
        self.rows = []

    def clear(self):
        self.anchor = self.caret = None
        self.dragging = False

    def sync(self, text):
        # Appending logs preserves offsets. A clear or eviction invalidates them.
        if not text.startswith(self.text):
            self.clear()
        self.text = text

    @property
    def bounds(self):
        if self.anchor is None or self.caret is None:
            return 0, 0
        return min(self.anchor, self.caret), max(self.anchor, self.caret)

    @property
    def selected_text(self):
        start, end = self.bounds
        return self.text[start:end]

    @property
    def active(self):
        return self.dragging or bool(self.selected_text)

    def begin(self, index, extend=False):
        if not extend or self.anchor is None:
            self.anchor = index
        self.caret = index
        self.dragging = True

    def hit(self, x, y):
        if not self.rows:
            return 0
        _, edges = min(self.rows, key=lambda row: abs(y - (row[0] + 9)))
        return min(edges, key=lambda edge: abs(x - edge[0]))[1]

    def select_all(self):
        self.anchor, self.caret = 0, len(self.text)
        self.dragging = False
