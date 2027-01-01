"""overview.py <folder> <out> <scale>: all clips in one picture, one row per clip and facing."""
import sys; from PIL import Image
d, out, k = sys.argv[1], sys.argv[2], int(sys.argv[3]); c = (8, 12, 60, 60)
W = Image.new('RGBA', (13*52*k, 4*48*k), (42, 40, 56, 255))
for r, f in enumerate('SENW'):
    x = 0
    for clip in ('idle', 'walk', 'cast'):
        s = Image.open(f'{d}/{clip}_{f}.png').convert('RGBA')
        for i in range(s.width//64):
            t = s.crop((i*64+c[0], c[1], i*64+c[2], c[3])); W.alpha_composite(t.resize((t.width*k, t.height*k), 0), (x*52*k, r*48*k)); x += 1
W.convert('RGB').save(out)
