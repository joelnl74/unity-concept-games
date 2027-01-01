"""family_silhouettes.py <folder with one sub-folder per mage> <out> <scale>: first idle frame in white, then in greyscale, no colour help."""
import sys; from PIL import Image
T, out, k = sys.argv[1], sys.argv[2], int(sys.argv[3]); W = Image.new('RGB', (8*46*k, 4*46*k), (30, 28, 42))
for r, m in enumerate(['violet', 'blue', 'green', 'orange']):
    for q, f in enumerate('SENW'):
        s = Image.open(f'{T}/{m}/idle_{f}.png').convert('RGBA').crop((9, 13, 55, 59)).resize((46*k, 46*k), 0); a = s.getchannel('A')
        W.paste((240, 240, 245), (q*46*k, r*46*k), a); W.paste(s.convert('L').convert('RGB'), ((q+4)*46*k, r*46*k), a)
W.save(out)
