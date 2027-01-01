"""Scene test: the sprite at true scale in the approved 01_Ward room, 768x432.
scene.py <reference png> <sheet of idle frames> <out prefix>
The room is a shrunken reference, so it is evidence only, never a game asset."""
import sys
from PIL import Image, ImageDraw
from kit import CELL, FOOT
SPOTS = dict(crowd=(96, 262), effect=(262, 168), chevron=(372, 330), warning=(634, 277), skeletons=(560, 208))
CHEV = ["#.....#", "##...##", ".##.##.", "..###..", "...#..."]
def put(bg, spr, at, chevron=False):
    d = ImageDraw.Draw(bg, 'RGBA'); x, y = at
    lay = Image.new('RGBA', bg.size); ImageDraw.Draw(lay).ellipse((x-8, y-2, x+7, y+1), fill=(10, 8, 18, 110)); bg.alpha_composite(lay)
    bg.alpha_composite(spr, (x-FOOT[0], y-FOOT[1]))
    if chevron:
        for j, r in enumerate(CHEV):
            for i, c in enumerate(r):
                if c == '#': bg.putpixel((x-3+i, y-43+j), (255, 255, 255, 255))
def room(ref):
    bg = Image.open(ref).convert('RGB').resize((768, 432), Image.LANCZOS).convert('RGBA')
    lay = Image.new('RGBA', bg.size); d = ImageDraw.Draw(lay)
    for a, b in (((560, 292), (700, 246)), ((170, 200), (350, 150))):   # two red aim lines, the second crosses the storm effect
        d.line((a, b), fill=(229, 38, 60, 90), width=9); d.line((a, b), fill=(229, 38, 60, 255), width=1)
    bg.alpha_composite(lay); return bg
if __name__ == '__main__':
    ref, sh, out = sys.argv[1:4]; s = Image.open(sh).convert('RGBA'); spr = s.crop((0, 0, CELL, CELL)); bg = room(ref)
    for k, at in sorted(SPOTS.items(), key=lambda t: t[1][1]): put(bg, spr, at, k == 'chevron')
    for (a, b, c, e) in ((97, 238, 133, 282), (78, 262, 110, 300)):   # the reference's own skeletons again, in front of the mage in the crowd
        src = room(ref).crop((a, b, c, e)); m = src.convert('L').point(lambda v: 255 if v > 92 else 0); bg.paste(src, (a, b), m)
    bg = bg.convert('RGB'); bg.save(out+'_768.png'); bg.resize((1536, 864), 0).save(out+'_x2.png')
    bg.crop((40, 110, 420, 370)).resize((1520, 1040), 0).save(out+'_closeup.png')
    bg.crop((500, 150, 740, 320)).resize((1440, 1020), 0).save(out+'_closeup2.png')
