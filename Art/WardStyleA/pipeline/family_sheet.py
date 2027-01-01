"""family_sheet.py <folder with one sub-folder per mage> <out> <scale>"""
import sys; from PIL import Image
T, out, k = sys.argv[1], sys.argv[2], int(sys.argv[3]); W = Image.new('RGBA', (8*46*k, 4*46*k), (42, 40, 56, 255))
for r, m in enumerate(['violet', 'blue', 'green', 'orange']):
    x = 0
    for c in ('idle', 'cast'):
        for f in 'SENW':
            s = Image.open(f'{T}/{m}/{c}_{f}.png').convert('RGBA').crop((9, 13, 55, 59)).resize((46*k, 46*k), 0); W.alpha_composite(s, (x*46*k, r*46*k)); x += 1
W.convert('RGB').save(out)
