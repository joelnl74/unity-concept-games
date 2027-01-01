"""Side gates of the first four rooms: closed masonry, a clean front and stairs that go down into the dark, like the enemy stairs of the dungeon."""
import random
from PIL import Image, ImageDraw
import stone as S
VOID = (15, 12, 27)
#        left, right, top of the upper block, its front, the opening, lower block, its end, (front below it)
GATES = {'BossHall': (105, 191, 229, 272, 311, 392, 433, 0), 'Graveyard': (106, 191, 229, 272, 311, 392, 433, 0), 'Chapel': (80, 191, 246, 288, 329, 408, 449, 0), 'Courtyard': (137, 223, 292, 336, 380, 456, 496, 13)}
TINT = {'BossHall': (.80, .83, .88), 'Graveyard': (.62, 1.02, .74), 'Chapel': (.92, .80, .92), 'Courtyard': (.98, .94, .98)}
def coping(d, x0, y0, x1, y1, seed, b=11):
    """wall top: a dark middle with a border of long stones, lit from the upper left"""
    R = random.Random(seed); d.rectangle((x0, y0, x1, y1), fill=S.RAMP[1]); d.rectangle((x0+b, y0+b, x1-b, y1-b), fill=S.RAMP[2])
    for k, y in enumerate(range(y0+b+1, y1-b, 11)):  # the filling lies lower and darker
        for x in range(x0+b+1-(k % 2)*12, x1-b, 24):
            a, c, e = max(x, x0+b+1), min(x+22, x1-b-1), min(y+9, y1-b-1)
            if c-a > 2 and e-y > 2: d.rectangle((a, y, c, e), fill=S.RAMP[3]); d.line((a, y, c, y), fill=S.RAMP[4])
    d.line((x0+b, y0+b, x1-b, y0+b), fill=S.RAMP[0]); d.line((x0+b, y0+b, x0+b, y1-b), fill=S.RAMP[0])
    def run(a, b_, draw):
        while a <= b_:
            w = R.choice((14, 17, 20, 24)); e = b_ if b_-(a+w) < 9 else a+w-1; draw(a, e, R.choice((4, 5, 5, 5, 6))); a = e+1
    for v in (y0+1, y1-b+1): run(x0+1, x1-1, lambda a, e, t: S.block(d, a, v, e-1, v+b-2, t, R))
    for u in (x0+1, x1-b+1): run(y0+b+1, y1-b-1, lambda a, e, t: S.block(d, u, a, u+b-2, e-1, t, R))
    d.rectangle((x0, y0, x1, y1), outline=S.RAMP[0]); d.line((x0+1, y0+1, x1-1, y0+1), fill=S.RAMP[8]); d.line((x1-1, y0+1, x1-1, y1-1), fill=S.RAMP[7])
def gate(im, n):
    x0, x1, t, f, o, l, e, under = GATES[n]; W = x1-x0+1; g = Image.new('RGBA', (im.width, im.height)); d = ImageDraw.Draw(g); R = random.Random(len(n))
    coping(d, x0, t, x1, f-1, 3); S.face(g, x0, f, x1, o-1, R); S.quoin(g, x1, f, o-1, 1); S.quoin(g, x0, f, o-1, -1)
    at = k = 0
    while at < W:  # the first stone is the sill, then steps down to the outside
        w = 9 if at == 0 else 8; q = max(0, 1-at/(W*.72)); c = lambda i: tuple(int(v+(s-v)*q) for v, s in zip(VOID, S.RGB[i])); a, b = x1-min(at+w, W)+1, x1-at
        d.rectangle((a, o, b, l-1), fill=c(6 if k == 0 else 4)); d.line((b, o, b, l-1), fill=c(8 if k == 0 else 6)); d.rectangle((a, o, a+1, l-1), fill=c(1))
        for z in range(13+k*5 % 11, l-o, 23): d.line((a+2, o+z, b-1, o+z), fill=c(2))
        at += w; k += 1
    p = g.load()
    for i, s in enumerate((.35, .45, .55, .65, .75, .85, .92)):  # shadow under the front, and a little along the lower block
        for x in range(x0, x1+1): p[x, o+i] = tuple(int(v*s) for v in p[x, o+i][:3])+(255,)
    coping(d, x0, l, x1, e-1, 5)
    if under: S.face(g, x0, e, x1, e+under-1, R, mould=False)
    m = TINT[n]; b = g.split(); g = Image.merge('RGBA', [c.point(lambda v, k=k: min(255, int(v*k))) for c, k in zip(b, m)]+[b[3]])
    box = (x0, t, x1+1, e+under); part = g.crop(box); im.paste(part.convert('RGB'), box[:2]); part = part.transpose(Image.FLIP_LEFT_RIGHT); im.paste(part.convert('RGB'), (im.width-x1-1, t))
