"""zoom.py <folder> <out> <scale> clip_F ...: whole strips enlarged, one per row."""
import sys; from PIL import Image
d, out, k = sys.argv[1], sys.argv[2], int(sys.argv[3]); S = [Image.open(f'{d}/{n}.png').convert('RGBA') for n in sys.argv[4:]]
W = Image.new('RGBA', (max(s.width//64 for s in S)*46*k, 46*k*len(S)), (42, 40, 56, 255))
for r, s in enumerate(S):
    for i in range(s.width//64): t = s.crop((i*64+10, 14, i*64+56, 60)).resize((46*k, 46*k), 0); W.alpha_composite(t, (i*46*k, r*46*k))
W.convert('RGB').save(out)
