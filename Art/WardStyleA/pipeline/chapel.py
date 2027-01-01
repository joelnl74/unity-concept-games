"""python chapel.py <folder with ct2.png, cl.png> out.png : the chapel, 896 x 736, floor x 192..704, y 160..576."""
import sys; from room import *
S = sys.argv[1]; L = halves(Image.open(f'{S}/ct2.png'), Image.open(f'{S}/cl.png'), (896, 736), seam=341)
GLASS = [(x, 70, x+38, 142) for x in (123, 217, 301)]; glass = lambda x, y: any(a <= x < c and b <= y < d for a, b, c, d in GLASS)
skip = lambda fn: lambda x, y, p, c: None if glass(x, y) else fn(x, y, p, c)
each(L, (52, 40, 448, 160), skip(no_cyan)); each(L, (52, 44, 448, 148), skip(lambda x, y, p, c: None if (264 < x < 292 and y < 110) else no_stain(x, y, p, c)))
each(L, (52, 160, 192, 576), no_red); each(L, (52, 576, 448, 690), no_red)
for a, b, c, d in GLASS: each(L, (a, b, c, d), lambda x, y, p, q: hls(q[0], .56, .45) if q[1] > .68 else None)      # no near-white panes
dim(L, (52, 576, 388, 604), .72)                                   # front parapet stays behind the fight
fill(L, (80, 160, 192, 328), 'chapel', 21, .62); fill(L, (80, 408, 192, 576), 'chapel', 22, .62); fill(L, (80, 328, 150, 408), 'chapel', 23, .42)
im = mirrored(L); lay(im, (192, 160, 704, 576), 'chapel', 7)
for x0, t in ((560, -.1), (640, .07), (720, -.04)): hue(im, (x0-2, 70, x0+74, 145), t)
lamp = Image.open(f'{S}/cl.png').convert('RGB').crop((386, 343, 410, 370))     # the two lamps at the south gate: whole, just below the floor edge
def plate(x, y, p, c):
    """The lit stone behind a lamp: plum, warm only within 3 pixels of the glass."""
    if p[0] > 200 or c[1] < .3: return None
    return hls(.05, .3, .22) if 5 <= x <= 17 and 7 <= y <= 19 else hls(.8, .24, .14)
each(lamp, (0, 0, 24, 27), plate); each(im, (386, 576, 410, 612), lambda x, y, p, c: hls(.8, .24, .14) if c[1] > .3 and c[0] < .12 else None)
im.paste(lamp, (386, 576)); im.paste(im.crop((386, 576, 410, 612)).transpose(Image.FLIP_LEFT_RIGHT), (486, 576)); im.save(sys.argv[2])
