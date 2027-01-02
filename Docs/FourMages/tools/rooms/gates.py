"""Draws the two iron gates of the boss room: one seen from the front, one from above its edge. 16 pixels are a metre.
Run it in the folder of the project: python Docs/FourMages/tools/rooms/gates.py"""
from PIL import Image

OUT = 'Assets/Games/FourMages/Art/Floors/DrownedWorks/Gates/'
LINE, DARK, MID, LIGHT, SHINE = (20, 15, 32), (52, 44, 74), (92, 82, 120), (140, 128, 168), (196, 184, 214)
BRASS, BRASS_LIGHT = (150, 98, 52), (214, 158, 88)


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            if 0 <= x < im.width and 0 <= y < im.height:
                im.putpixel((x, y), c + (255,))


def rivet(im, x, y):
    rect(im, x - 2, y - 2, x + 2, y + 2, LINE)
    rect(im, x - 1, y - 1, x + 1, y + 1, BRASS)
    im.putpixel((x - 1, y - 1), BRASS_LIGHT + (255,))


def front():
    w, h = 96, 80
    im = Image.new('RGBA', (w, h))
    bars = list(range(6, w, 12))
    for x in bars:                                    # upright bars with a point at the foot
        rect(im, x - 3, 14, x + 3, h - 6, LINE)
        rect(im, x - 2, 14, x + 2, h - 6, MID)
        rect(im, x - 2, 14, x - 1, h - 6, LIGHT)
        rect(im, x + 1, 14, x + 2, h - 6, DARK)
        for i in range(6):
            half = 3 - i // 2
            rect(im, x - half, h - 6 + i, x + half, h - 5 + i, LINE)
            if half > 1:
                rect(im, x - half + 1, h - 6 + i, x + half - 1, h - 5 + i, LIGHT)
    for y in (24, 42, 60):                            # bars across
        rect(im, 0, y - 3, w, y + 3, LINE)
        rect(im, 0, y - 2, w, y + 2, MID)
        rect(im, 0, y - 2, w, y - 1, SHINE)
        rect(im, 0, y + 1, w, y + 2, DARK)
        for x in bars:
            rivet(im, x, y)
    rect(im, 0, 0, w, 17, LINE)                       # the beam it hangs in: upper side and front
    rect(im, 0, 1, w, 10, MID)
    rect(im, 0, 1, w, 2, SHINE)
    rect(im, 0, 9, w, 10, LIGHT)
    rect(im, 0, 10, w, 16, DARK)
    for x in range(16, w, 32):
        rect(im, x - 3, 1, x + 3, 16, LINE)
        rect(im, x - 2, 1, x + 2, 16, BRASS)
        rect(im, x - 2, 1, x - 1, 16, BRASS_LIGHT)
    return im


def side():
    w, h = 20, 104
    im = Image.new('RGBA', (w, h))
    for y in range(8, h, 12):                         # the ends of the bars across
        rect(im, 15, y - 3, 20, y + 3, LINE)
        rect(im, 15, y - 2, 19, y + 2, MID)
        rect(im, 15, y - 2, 19, y - 1, SHINE)
    rect(im, 0, 0, 17, h, LINE)                       # the same beam as in front, from above
    rect(im, 1, 0, 11, h, MID)
    rect(im, 1, 0, 2, h, SHINE)
    rect(im, 10, 0, 11, h, LIGHT)
    rect(im, 11, 0, 16, h, DARK)
    for y in range(12, h, 27):
        rect(im, 1, y - 3, 16, y + 3, LINE)
        rect(im, 1, y - 2, 16, y + 2, BRASS)
        rect(im, 1, y - 2, 16, y - 1, BRASS_LIGHT)
    return im


def shadow():
    w, h = 17, 104
    im = Image.new('RGBA', (w, h))
    for y in range(h):                                # of the bars, into the room
        for x in range(w):
            bar = (y - x // 2) % 12 < 5
            im.putpixel((x, y), (10, 8, 22, max(0, (150 if bar else 60) - x * 7)))
    return im


front().save(OUT + 'gate_front.png')
side().save(OUT + 'gate_side.png')
shadow().save(OUT + 'gate_side_shadow.png')
