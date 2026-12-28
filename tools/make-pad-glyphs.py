"""Draws the control pictures: tools/pad-glyphs.png and Assets/Amherst/UI/Resources/Glyphs/atlas.json.

Run: uv run --offline -q --no-project --with pillow python tools/make-pad-glyphs.py [a folder for sheet.png]
Then make the game's font from them: -executeMethod BuildPadGlyphs.Batch (Assets/Editor/BuildPadGlyphs.cs).

Every shape is our own drawing. The letters are Barlow ExtraBold, the game's own
Assets/Resources/barlow800.ttf, SIL Open Font License 1.1 (Assets/Resources/barlow.txt).

atlas.json: a list of {name, unicode, x, y, w, h, base}. x, y is the cell's top left corner
with y counted from the top; base is the text baseline, also counted from the TOP of the cell.
The names after "key_" are Input System control names (the part after <Keyboard>/).

Code points are fixed for good: append to a family, never reorder. A key is U+E200 plus
its value in the Key enum.
"""
import json
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

ASSETS = Path(__file__).resolve().parent.parent / "Assets"
HERE = ASSETS / "Amherst" / "UI" / "Resources" / "Glyphs"
# the sheet is read by the editor only, so it stays out of the game's Resources
SHEET = Path(__file__).resolve().parent / "pad-glyphs.png"
FONT = ASSETS / "Resources" / "barlow800.ttf"

S = 8               # drawn this many times larger, then averaged down
H = 96              # cell height
PAD = 4             # empty border inside each cell
BASE = 72           # baseline from the top: a cap height of 48 px is centred on the middle
ATLAS_W = 1024
CAP = 0.7           # Barlow's cap height in em

FILL = (13, 14, 17)
SHEEN = (66, 68, 76)
RIM = (128, 132, 142)
LIGHT = (242, 245, 250)
DPAD = (84, 90, 104)
PINK = (241, 138, 204)
GREEN = (0, 226, 142)
BLUE = (104, 146, 224)
RED = (255, 28, 52)
XB_GREEN = (96, 212, 72)
XB_RED = (255, 74, 72)
XB_BLUE = (72, 156, 255)
XB_YELLOW = (255, 200, 32)


def sc(*v):
    return [x * S for x in v]


class Cell:
    """One picture. All coordinates are in final pixels."""

    def __init__(self, w):
        self.w = w
        self.im = Image.new("RGBA", (w * S, H * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)
        self.gloss = None

    # ---- bodies

    def mask(self):
        return Image.new("L", self.im.size, 0)

    def body(self, mask, rim=3.5, sheen=True, face_color=FILL):
        """Fills a silhouette: rim colour, then the near black face with a soft sheen low down."""
        # Pillow's shapes include their far edge: keep that pixel out of the empty border
        keep = self.mask()
        keep.paste(255, (PAD * S, PAD * S, (self.w - PAD) * S, (H - PAD) * S))
        mask = ImageChops.darker(mask, keep)
        self.im.paste(RIM + (255,), (0, 0), mask)
        inner = erode(mask, rim * S)
        box = mask.getbbox()
        face = Image.new("RGBA", self.im.size, face_color + (255,))
        if sheen:
            self.gloss = curve(self.im.size, box, inner)
            face = Image.composite(Image.new("RGBA", self.im.size, SHEEN + (255,)), face, self.gloss)
        self.im.paste(face, (0, 0), inner)
        self.d = ImageDraw.Draw(self.im)

    def disc(self, cy=48, r=44):
        m = self.mask()
        cx = self.w / 2
        ImageDraw.Draw(m).ellipse(sc(cx - r, cy - r, cx + r, cy + r), fill=255)
        self.body(m)

    def rrect(self, x0, y0, x1, y1, r, **kw):
        m = self.mask()
        ImageDraw.Draw(m).rounded_rectangle(sc(x0, y0, x1, y1), radius=r * S, fill=255)
        self.body(m, **kw)

    def poly(self, points, **kw):
        m = self.mask()
        ImageDraw.Draw(m).polygon([(x * S, y * S) for x, y in points], fill=255)
        self.body(m, **kw)

    # ---- marks

    def line(self, pts, width, color=LIGHT, closed=False):
        p = [(x * S, y * S) for x, y in pts]
        if closed:
            p += p[:2]
        self.d.line(p, fill=color + (255,), width=int(width * S), joint="curve")
        if not closed:
            r = width * S / 2
            for x, y in (p[0], p[-1]):
                self.d.ellipse((x - r, y - r, x + r, y + r), fill=color + (255,))

    def fill(self, pts, color=LIGHT):
        self.d.polygon([(x * S, y * S) for x, y in pts], fill=color + (255,))

    def dot(self, x, y, r, color=LIGHT):
        self.d.ellipse(sc(x - r, y - r, x + r, y + r), fill=color + (255,))

    def ring(self, x, y, r, width, color=LIGHT):
        self.d.ellipse(sc(x - r, y - r, x + r, y + r), outline=color + (255,), width=int(width * S))

    def box(self, x0, y0, x1, y1, width, color=LIGHT, r=0):
        self.d.rounded_rectangle(sc(x0, y0, x1, y1), radius=r * S, outline=color + (255,),
                                 width=int(width * S))

    def arrow(self, cx, cy, way, size, color=LIGHT):
        """A filled triangle pointing up, down, left or right; size is half its base."""
        dx, dy = {"up": (0, -1), "down": (0, 1), "left": (-1, 0), "right": (1, 0)}[way]
        tip = (cx + dx * size * 0.65, cy + dy * size * 0.65)
        bx, by = cx - dx * size * 0.55, cy - dy * size * 0.55
        self.fill([tip, (bx - dy * size, by + dx * size), (bx + dy * size, by - dx * size)], color)

    def text(self, s, cap, color=LIGHT, cx=None, cy=48):
        """Letters with capital height `cap`, their capitals centred on (cx, cy)."""
        f = font(cap)
        cx = self.w / 2 if cx is None else cx
        self.d.text((cx * S, (cy + cap / 2) * S), s, font=f, fill=color + (255,), anchor="ms")

    def mark(self, s, cap, cy, color=LIGHT):
        """Punctuation: its own ink centred on height cy."""
        # draw once aside to find the ink: the font's own box always reaches the baseline
        ink = Image.new("L", (H * 4 * S, H * 4 * S), 0)
        ImageDraw.Draw(ink).text((ink.width / 2, ink.height / 2), s, font=font(cap), fill=255, anchor="ms")
        ink = ink.crop(ink.getbbox())
        self.im.paste(color + (255,), (self.w * S // 2 - ink.width // 2, cy * S - ink.height // 2), ink)
        self.d = ImageDraw.Draw(self.im)

    def done(self):
        if self.gloss is not None:          # the shine lies lightly over the symbol too
            shine = Image.new("RGBA", self.im.size, (255, 255, 255, 0))
            shine.putalpha(self.gloss.point(lambda v: v * 26 // 255))
            self.im.alpha_composite(shine)
        return self.im.convert("RGBa").reduce(S).convert("RGBA")


def curve(size, box, within):
    """The sheen: what lies under a wide arc across the lower half of a body, brighter towards the bottom."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    top = y0 + int(h * 0.56)
    arc = Image.new("L", size, 0)
    ImageDraw.Draw(arc).ellipse((x0 - w * 0.3, top, x1 + w * 0.3, top + h * 1.2), fill=255)
    ramp = Image.new("L", (1, size[1]), 0)
    for i in range(top, y1):
        ramp.putpixel((0, i), int(150 + 105 * (i - top) / max(1, y1 - 1 - top)))
    return ImageChops.multiply(ImageChops.darker(arc, within), ramp.resize(size))


def font(cap):
    return ImageFont.truetype(str(FONT), round(cap / CAP * S))


def text_width(s, cap):
    return font(cap).getlength(s) / S


def erode(mask, by):
    """Shrinks a silhouette by `by` supersampled pixels."""
    out = mask
    n = 32
    for i in range(n):
        a = 2 * math.pi * i / n
        moved = Image.new("L", mask.size, 0)
        moved.paste(mask, (round(by * math.cos(a)), round(by * math.sin(a))))
        out = ImageChops.darker(out, moved)
    return out


# ---------------------------------------------------------------- controller faces

def disc_cell():
    c = Cell(96)
    c.disc()
    return c


def stencil(c, color, outer, inner=None):
    """A flat shape with sharp corners: the outer polygon, less the inner one."""
    m = c.mask()
    d = ImageDraw.Draw(m)
    d.polygon([(x * S, y * S) for x, y in outer], fill=255)
    if inner:
        d.polygon([(x * S, y * S) for x, y in inner], fill=0)
    c.im.paste(color + (255,), (0, 0), m)
    c.d = ImageDraw.Draw(c.im)


def ps_face(kind):
    """The proportions of the owner's example, as parts of the disc (88 across), with lines a little heavier."""
    c = disc_cell()
    line = 8.4
    if kind == "cross":
        reach, half = 26.5, line / 2 / math.sqrt(2)      # half: the line's half width along each axis
        d = reach - half
        for way in (1, -1):
            stencil(c, BLUE, [(48 + way * x, 48 + y) for x, y in (
                (-d + half, -d - half), (d + half, d - half), (d - half, d + half), (-d - half, -d + half))])
    elif kind == "circle":
        c.ring(48, 48, 35, line, RED)
    elif kind == "square":
        def square(r):
            return [(48 - r, 48 - r), (48 + r, 48 - r), (48 + r, 48 + r), (48 - r, 48 + r)]
        stencil(c, PINK, square(26.5), square(26.5 - line))
    else:
        outer = [(48, 12), (78, 64), (18, 64)]
        sides = [math.dist(outer[1], outer[2]), math.dist(outer[2], outer[0]), math.dist(outer[0], outer[1])]
        ix = sum(s * p[0] for s, p in zip(sides, outer)) / sum(sides)
        iy = sum(s * p[1] for s, p in zip(sides, outer)) / sum(sides)
        k = 1 - line / (64 - iy)                          # the same width along all three sides
        stencil(c, GREEN, outer, [(ix + (x - ix) * k, iy + (y - iy) * k) for x, y in outer])
    return c


def letter_face(letter, color):
    c = disc_cell()
    c.text(letter, 50, color)
    return c


# ---------------------------------------------------------------- shoulders

def shoulder_points(x0, y0, x1, y1, outer, small):
    """A box whose top left corner has radius `outer` and whose other corners have `small`."""
    pts = []
    for cx, cy, r, a0 in ((x0 + outer, y0 + outer, outer, 180), (x1 - small, y0 + small, small, 270),
                          (x1 - small, y1 - small, small, 0), (x0 + small, y1 - small, small, 90)):
        for i in range(25):
            a = math.radians(a0 + 90 * i / 24)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def bumper(label, left):
    c = Cell(128)
    pts = shoulder_points(4, 14, 124, 82, 40, 10)
    if not left:
        pts = [(128 - x, y) for x, y in pts]
    c.poly(pts)
    c.text(label, 42, cx=67 if left else 61, cy=49)
    return c


def trigger(label, left):
    # taller than wide-bar bumpers, with a big rounded outer top and a narrower foot
    c = Cell(104)
    pts = [(10, 92)]
    pts += [(4, 46)]
    for i in range(33):                                    # outer shoulder
        a = math.radians(180 + 90 * i / 32)
        pts.append((48 + 44 * math.cos(a), 46 + 42 * math.sin(a)))
    for i in range(17):                                    # inner top corner
        a = math.radians(270 + 90 * i / 16)
        pts.append((86 + 14 * math.cos(a), 18 + 14 * math.sin(a)))
    pts += [(100, 80)]
    for i in range(17):
        a = math.radians(90 * i / 16)
        pts.append((88 + 12 * math.cos(a), 80 + 12 * math.sin(a)))
    if not left:
        pts = [(104 - x, y) for x, y in pts]
    c.poly(pts)
    c.text(label, 40, cy=54)
    return c


# ---------------------------------------------------------------- small buttons and sticks

def pill(kind):
    c = Cell(112)
    c.rrect(4, 12, 108, 84, 36)
    if kind == "options":
        for y in (32, 48, 64):
            c.line([(38, y), (74, y)], 8)
    else:                                                  # create: three strokes fanning out
        c.line([(56, 27), (56, 61)], 9)
        c.line([(30, 34), (42, 63)], 9)
        c.line([(82, 34), (70, 63)], 9)
    return c


def touch():
    c = Cell(128)
    c.poly([(4, 18), (10, 14), (118, 14), (124, 18), (112, 76), (104, 82), (24, 82), (16, 76)])
    c.ring(64, 48, 18, 6)
    c.dot(64, 48, 7)
    return c


def stick_click(label):
    """A stick pushed in: a smaller disc with an arrow pressing down on it from above."""
    c = Cell(96)
    c.disc(cy=56, r=36)
    c.text(label, 34, cy=56)
    c.fill([(34, 5), (62, 5), (48, 18)])
    return c


def view():
    c = disc_cell()
    c.box(20, 23, 58, 57, 8, r=3)
    c.d.rounded_rectangle(sc(31, 33, 79, 79), radius=6 * S, fill=FILL + (255,))
    c.d.rounded_rectangle(sc(37, 39, 75, 73), radius=3 * S, fill=LIGHT + (255,))
    return c


def menu():
    c = disc_cell()
    for y in (31, 48, 65):
        c.line([(29, y), (67, y)], 9)
    return c


def plus_minus(plus):
    c = disc_cell()
    c.line([(26, 48), (70, 48)], 12)
    if plus:
        c.line([(48, 26), (48, 70)], 12)
    return c


def stick(letter):
    """A stick seen from above: the rim of its cap, and which one."""
    c = Cell(104)                                          # room beside it: a colon often follows
    c.disc()
    c.ring(52, 48, 36, 6)
    c.text(letter, 42)
    return c


def dpad(lit):
    c = Cell(96)
    m = c.mask()
    d = ImageDraw.Draw(m)
    d.rounded_rectangle(sc(25, 4, 71, 92), radius=8 * S, fill=255)
    d.rounded_rectangle(sc(4, 25, 92, 71), radius=8 * S, fill=255)
    c.body(m, sheen=False, face_color=DPAD if lit else FILL)
    # a whole arm, from its end to the middle of the cross
    arms = {"up": (30, 9, 66, 54), "down": (30, 42, 66, 87), "left": (9, 30, 54, 66), "right": (42, 30, 87, 66)}
    if lit:
        c.d.rounded_rectangle(sc(*arms[lit]), radius=5 * S, fill=LIGHT + (255,))
    else:
        for way, x, y in (("up", 48, 19), ("down", 48, 77), ("left", 19, 48), ("right", 77, 48)):
            c.arrow(x, y, way, 14)
    return c


# ---------------------------------------------------------------- mouse

def mouse_body(c, x0, x1, lit=None):
    """A mouse from y 4 to 92 between x0 and x1; `lit` paints one button."""
    w = x1 - x0
    m = c.mask()
    d = ImageDraw.Draw(m)
    d.rounded_rectangle(sc(x0, 4, x1, 92), radius=w / 2 * S * 0.92, fill=255)
    c.body(m)
    mid = (x0 + x1) / 2
    if lit in ("left", "right"):
        part = c.mask()
        half = (0, 0, mid - 4, 45) if lit == "left" else (mid + 4, 0, c.w, 45)
        ImageDraw.Draw(part).rectangle(sc(*half), fill=255)
        c.im.paste(LIGHT + (255,), (0, 0), ImageChops.darker(part, erode(m, 7 * S)))
        c.d = ImageDraw.Draw(c.im)
    c.line([(x0 + 4, 48), (x1 - 4, 48)], 4, RIM)
    c.line([(mid, 8), (mid, 46)], 4, RIM)


def mouse(kind):
    if kind in ("left", "right"):
        c = Cell(76)
        mouse_body(c, 6, 70, kind)
    elif kind == "middle":
        c = Cell(76)
        mouse_body(c, 6, 70)
        c.d.rounded_rectangle(sc(28, 9, 48, 44), radius=10 * S, fill=LIGHT + (255,))
    elif kind == "wheel":
        c = Cell(112)
        mouse_body(c, 6, 70)
        c.d.rounded_rectangle(sc(29, 12, 47, 42), radius=9 * S, fill=LIGHT + (255,))
        # the arrows sit outside the body, on a dark chip so they show on light ground
        c.rrect(76, 8, 108, 88, 14, rim=3, sheen=False)
        c.arrow(92, 28, "up", 12)
        c.arrow(92, 68, "down", 12)
        c.dot(92, 48, 4)
    elif kind in ("back", "forward"):                     # a button on the side under the thumb
        c = Cell(76)
        mouse_body(c, 6, 70)
        c.rrect(8, 52, 30, 78, 8, rim=3, sheen=False)
        c.arrow(19, 65, "left" if kind == "back" else "right", 8)
        c.arrow(47, 68, "left" if kind == "back" else "right", 13)
    else:
        c = Cell(128)
        mouse_body(c, 40, 88)
        for way, x in (("left", 19), ("right", 109)):
            c.rrect(x - 15, 28, x + 15, 68, 13, rim=3, sheen=False)
            c.arrow(x, 48, way, 14)
    return c


# ---------------------------------------------------------------- keyboard

def cap_cell(width):
    c = Cell(width + 2 * PAD)
    c.rrect(4, 4, width + 4, 92, 17, sheen=False)
    # the lower edge of the cap: a lighter lip
    face = c.mask()
    ImageDraw.Draw(face).rounded_rectangle(sc(8, 8, width, 88), radius=13 * S, fill=255)
    top = c.mask()
    ImageDraw.Draw(top).rounded_rectangle(sc(8, 8, width, 77), radius=13 * S, fill=255)
    c.im.paste((66, 72, 86, 255), (0, 0), ImageChops.subtract(face, top))
    c.d = ImageDraw.Draw(c.im)
    return c


def word_key(label, cap=38):
    c = cap_cell(max(88, math.ceil((text_width(label, cap) + 34) / 4) * 4))
    c.text(label, cap, cy=44)
    return c


def mark_key(name):
    c = cap_cell(88)
    if name == "period":
        c.dot(48, 61, 9)
    elif name == "comma":
        c.dot(50, 55, 9)
        c.fill([(59, 55), (54, 68), (41, 76), (39, 71), (47, 64), (48, 59)])
    elif name == "quote":
        c.line([(48, 23), (48, 40)], 11)
    elif name == "backquote":
        c.line([(39, 24), (55, 40)], 11)
    else:
        label, cap, cy = MARKS[name]
        c.mark(label, cap, cy)
    return c


def arrow_key(way):
    c = cap_cell(88)
    tail, head = {"up": ((48, 66), (48, 36)), "down": ((48, 22), (48, 52)),
                  "left": ((70, 44), (40, 44)), "right": ((26, 44), (56, 44))}[way]
    c.line([tail, head], 12)
    at = {"up": (48, 30), "down": (48, 58), "left": (34, 44), "right": (62, 44)}[way]
    c.arrow(at[0], at[1], way, 19)
    return c


def media_key(kind):
    c = cap_cell(88)
    if kind == "playpause":
        c.fill([(19, 27), (19, 61), (45, 44)])
        c.line([(56, 30), (56, 58)], 9)
        c.line([(72, 30), (72, 58)], 9)
    else:
        way = "left" if kind == "rewind" else "right"
        c.arrow(34, 44, way, 19)
        c.arrow(62, 44, way, 19)
    return c


def context_key():
    c = cap_cell(88)
    c.box(26, 18, 70, 70, 6, r=5)
    for y in (32, 44, 56):
        c.line([(37, y), (59, y)], 5)
    return c


# character, cap height that sizes it, height of its middle; None: drawn by hand
MARKS = {"backquote": None, "quote": None, "comma": None, "period": None,
         "semicolon": (";", 56, 46), "slash": ("/", 46, 44), "backslash": ("\\", 46, 44),
         "leftBracket": ("[", 42, 44), "rightBracket": ("]", 42, 44), "minus": ("-", 76, 44),
         "equals": ("=", 66, 44)}
LETTERS = [chr(c) for c in range(ord("a"), ord("z") + 1)]

# The Key enum of com.unity.inputsystem, in order, from value 1.
KEYS = (["space", "enter", "tab", "backquote", "quote", "semicolon", "comma", "period", "slash",
         "backslash", "leftBracket", "rightBracket", "minus", "equals"] + LETTERS
        + list("1234567890")
        + ["leftShift", "rightShift", "leftAlt", "rightAlt", "leftCtrl", "rightCtrl", "leftMeta",
           "rightMeta", "contextMenu", "escape", "leftArrow", "rightArrow", "upArrow", "downArrow",
           "backspace", "pageDown", "pageUp", "home", "end", "insert", "delete", "capsLock",
           "numLock", "printScreen", "scrollLock", "pause", "numpadEnter", "numpadDivide",
           "numpadMultiply", "numpadPlus", "numpadMinus", "numpadPeriod", "numpadEquals"]
        + [f"numpad{i}" for i in range(10)] + [f"f{i}" for i in range(1, 13)]
        + [f"oem{i}" for i in range(1, 6)] + [None]        # None: IMESelected, not a real key
        + [f"f{i}" for i in range(13, 25)] + ["mediaPlayPause", "mediaRewind", "mediaForward"])

WORDS = {"space": "SPACE", "enter": "ENTER", "tab": "TAB", "leftShift": "SHIFT", "rightShift": "R SHIFT",
         "leftAlt": "ALT", "rightAlt": "R ALT", "leftCtrl": "CTRL", "rightCtrl": "R CTRL",
         "leftMeta": "WIN", "rightMeta": "R WIN", "escape": "ESC", "backspace": "BKSP",
         "pageDown": "PgDn", "pageUp": "PgUp", "home": "Home", "end": "End", "insert": "Ins",
         "delete": "Del", "capsLock": "Caps", "numLock": "NumLk", "printScreen": "PrtSc",
         "scrollLock": "ScrLk", "pause": "Pause", "numpadEnter": "Num Enter", "numpadDivide": "Num /",
         "numpadMultiply": "Num *", "numpadPlus": "Num +", "numpadMinus": "Num -",
         "numpadPeriod": "Num .", "numpadEquals": "Num ="}


def round_key(zero):
    """The letter O is wide and round, the zero narrow with a stroke through it: the two differ when small."""
    c = cap_cell(88)
    if zero:
        c.d.ellipse(sc(32, 20, 64, 68), outline=LIGHT + (255,), width=8 * S)
        c.line([(37, 62), (59, 26)], 6)
    else:
        c.ring(48, 44, 25, 9.5)
    return c


def key(name):
    if name in ("o", "0"):
        return round_key(name == "0")
    if name in MARKS:
        return mark_key(name)
    if len(name) == 1:
        return word_key(name.upper(), 46)
    if name.endswith("Arrow"):
        return arrow_key(name[:-5])
    if name == "contextMenu":
        return context_key()
    if name.startswith("media"):
        return media_key(name[5:].lower())
    if name in WORDS:
        return word_key(WORDS[name])
    if name.startswith("numpad"):
        return word_key("Num " + name[6:])
    return word_key(name.upper(), 40)                       # F1..F24, OEM1..5


# ---------------------------------------------------------------- the list

def family(start, items):
    return [(name, start + i, draw) for i, (name, draw) in enumerate(items)]


def pictures():
    out = []
    out += family(0xE000, [
        ("ps_cross", lambda: ps_face("cross")), ("ps_circle", lambda: ps_face("circle")),
        ("ps_square", lambda: ps_face("square")), ("ps_triangle", lambda: ps_face("triangle")),
        ("ps_l1", lambda: bumper("L1", True)), ("ps_r1", lambda: bumper("R1", False)),
        ("ps_l2", lambda: trigger("L2", True)), ("ps_r2", lambda: trigger("R2", False)),
        ("ps_l3", lambda: stick_click("L3")), ("ps_r3", lambda: stick_click("R3")),
        ("ps_create", lambda: pill("create")), ("ps_options", lambda: pill("options")),
        ("ps_touch", touch)])
    out += family(0xE040, [
        ("xb_a", lambda: letter_face("A", XB_GREEN)), ("xb_b", lambda: letter_face("B", XB_RED)),
        ("xb_x", lambda: letter_face("X", XB_BLUE)), ("xb_y", lambda: letter_face("Y", XB_YELLOW)),
        ("xb_lb", lambda: bumper("LB", True)), ("xb_rb", lambda: bumper("RB", False)),
        ("xb_lt", lambda: trigger("LT", True)), ("xb_rt", lambda: trigger("RT", False)),
        ("xb_ls", lambda: stick_click("LS")), ("xb_rs", lambda: stick_click("RS")),
        ("xb_view", view), ("xb_menu", menu)])
    out += family(0xE080, [
        ("sw_a", lambda: letter_face("A", LIGHT)), ("sw_b", lambda: letter_face("B", LIGHT)),
        ("sw_x", lambda: letter_face("X", LIGHT)), ("sw_y", lambda: letter_face("Y", LIGHT)),
        ("sw_l", lambda: bumper("L", True)), ("sw_r", lambda: bumper("R", False)),
        ("sw_zl", lambda: trigger("ZL", True)), ("sw_zr", lambda: trigger("ZR", False)),
        ("sw_ls", lambda: stick_click("LS")), ("sw_rs", lambda: stick_click("RS")),
        ("sw_minus", lambda: plus_minus(False)), ("sw_plus", lambda: plus_minus(True))])
    # pad_left and pad_right are the two sticks; up, down, dleft, dright are the d-pad
    out += family(0xE0C0, [
        ("pad_left", lambda: stick("L")), ("pad_right", lambda: stick("R")),
        ("pad_up", lambda: dpad("up")), ("pad_down", lambda: dpad("down")),
        ("pad_dleft", lambda: dpad("left")), ("pad_dright", lambda: dpad("right")),
        ("pad_dpad", lambda: dpad(None))])
    out += family(0xE100, [(f"mouse_{k}", lambda k=k: mouse(k))
                           for k in ("left", "right", "middle", "wheel", "move", "back", "forward")])
    out += [(f"key_{n}", 0xE200 + value, lambda n=n: key(n))
            for value, n in enumerate(KEYS, 1) if n]
    return out


# ---------------------------------------------------------------- output

def check():
    assert KEYS.index("a") + 1 == 15 and KEYS.index("escape") + 1 == 60
    assert KEYS.index("numpad0") + 1 == 84 and KEYS.index("f1") + 1 == 94
    assert KEYS.index("f13") + 1 == 112


def atlas():
    drawn = [(name, code, draw().done()) for name, code, draw in pictures()]
    places, x, y = [], 0, 0
    for name, code, im in drawn:
        if x + im.width > ATLAS_W:
            x, y = 0, y + H
        places.append({"name": name, "unicode": code, "x": x, "y": y, "w": im.width, "h": H, "base": BASE})
        x += im.width
    sheet = Image.new("RGBA", (ATLAS_W, y + H), (0, 0, 0, 0))
    for p, (_, _, im) in zip(places, drawn):
        a = im.getchannel("A").getbbox()
        assert a[0] >= PAD and a[1] >= PAD and a[2] <= im.width - PAD and a[3] <= H - PAD, (p["name"], a)
        sheet.paste(im, (p["x"], p["y"]))
    assert len({p["unicode"] for p in places}) == len(places)
    sheet.save(SHEET)
    (HERE / "atlas.json").write_text("[\n" + ",\n".join(json.dumps(p) for p in places) + "\n]\n")
    return places, drawn


def contact(places, drawn, folder):
    """sheet.png: every picture with its name at 22 and 64 px, on navy and on light grey."""
    cols, cw, rh = 4, 420, 76
    rows = math.ceil(len(drawn) / cols)
    half = cols * cw
    out = Image.new("RGB", (half * 2, rows * rh), (0, 0, 0))
    d = ImageDraw.Draw(out)
    label = ImageFont.truetype(str(FONT), 15)
    for side, (ground, ink) in enumerate((((12, 23, 35), (230, 235, 242)), ((214, 217, 222), (20, 24, 30)))):
        d.rectangle((side * half, 0, (side + 1) * half, rows * rh), fill=ground)
        for i, (name, code, im) in enumerate(drawn):
            x = side * half + (i % cols) * cw + 8
            y = (i // cols) * rh + 4
            small = im.resize((max(1, round(im.width * 22 / H)), 22), Image.LANCZOS)
            big = im.resize((round(im.width * 64 / H), 64), Image.LANCZOS)
            out.paste(small, (x, y + 21), small)
            out.paste(big, (x + 62, y), big)
            d.text((x + 62 + big.width + 8, y + 24), name, font=label, fill=ink)
    out.save(folder / "sheet.png")


if __name__ == "__main__":
    check()
    places, drawn = atlas()
    if len(sys.argv) > 1:
        contact(places, drawn, Path(sys.argv[1]))
    print(len(places), "pictures")
