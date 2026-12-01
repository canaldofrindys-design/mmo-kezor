"""Unicode display-width estimation and greedy text wrapping; no UI policy."""
import unicodedata


def char_units(ch):
    """Return the display width of *ch* in units of one narrow glyph."""
    if unicodedata.combining(ch):
        return 0
    return 2 if unicodedata.east_asian_width(ch) in ("W", "F") else 1


def display_units(text):
    """Return the display width of *text* in units of one narrow glyph."""
    return sum(char_units(ch) for ch in text)


def _split_units(text, max_units):
    """Split *text* so the first part is at most *max_units* wide."""
    used = 0
    for index, ch in enumerate(text):
        width = char_units(ch)
        if used + width > max_units and index:
            return text[:index], text[index:]
        used += width
    return text, ""


def _tokenize(text):
    """Break *text* into atomic pieces greedy wrapping may place on a line.

    Runs of narrow non-space characters stay together so latin words are not
    split, wide characters become individual tokens because CJK text carries no
    spaces to break on, and spaces are emitted as their own separators.
    """
    tokens = []
    word = ""
    for ch in text:
        if ch.isspace():
            if word:
                tokens.append(word)
                word = ""
            tokens.append(" ")
        elif char_units(ch) == 2:
            if word:
                tokens.append(word)
                word = ""
            tokens.append(ch)
        else:
            word += ch
    if word:
        tokens.append(word)
    return tokens


def _wrap_paragraph(text, max_units):
    lines = []
    current = ""
    for token in _tokenize(text):
        if token == " ":
            # A trailing space is only worth keeping when the next token can
            # still follow it on this line.
            if current and display_units(current) + 1 <= max_units:
                current += " "
            elif current:
                lines.append(current)
                current = ""
            continue

        if display_units(current) + display_units(token) <= max_units:
            current += token
            continue

        if current:
            lines.append(current.rstrip())
            current = ""
        while display_units(token) > max_units:
            head, token = _split_units(token, max_units)
            lines.append(head)
        current = token

    if current:
        lines.append(current.rstrip())
    return lines or [""]


def wrap_text(text, max_units):
    """Wrap *text* to lines at most *max_units* narrow glyphs wide."""
    lines = []
    for paragraph in text.split("\n"):
        lines.extend(_wrap_paragraph(paragraph, max_units))
    return lines
