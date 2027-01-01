"""python foeview.py out.png scale sheet.png [sheet.png ...] : sheets enlarged under each other."""
import sys; from PIL import Image
k = int(sys.argv[2]); ims = [Image.open(p).convert('RGBA') for p in sys.argv[3:]]
W = Image.new('RGB', (sum(i.width for i in ims)*k+20*len(ims), max(i.height for i in ims)*k), (43, 42, 64)); x = 0
for i in ims: b = i.resize((i.width*k, i.height*k), 0); W.paste(b, (x, 0), b); x += b.width+20
W.save(sys.argv[1])
