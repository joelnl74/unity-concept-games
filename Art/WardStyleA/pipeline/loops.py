"""loops.py <export folder> <out> <scale>: per facing two walk loops, then idle, cast, idle, to judge the joins."""
import sys; from PIL import Image
d, out, k = sys.argv[1], sys.argv[2], int(sys.argv[3]); seq = [('walk', i % 6) for i in range(12)] + [('idle', 0), ('cast', 0), ('cast', 1), ('cast', 2), ('idle', 0)]
W = Image.new('RGBA', (len(seq)*44*k, 4*44*k), (42, 40, 56, 255))
for r, f in enumerate('SENW'):
    for q, (c, i) in enumerate(seq): W.alpha_composite(Image.open(f'{d}/{c}_{f}.png').convert('RGBA').crop((i*64+10, 15, i*64+54, 59)).resize((44*k, 44*k), 0), (q*44*k, r*44*k))
W.convert('RGB').save(out)
