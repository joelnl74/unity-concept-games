"""Contact sheet of strips on the dark floor: look.py out.png zoom name:cellwidth ..."""
import sys, os
from PIL import Image
here = os.path.dirname(os.path.abspath(__file__))
out, zoom, names = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
rows = []
for n in names:
    im = Image.open(os.path.join(here, n + ".png")).convert("RGBA")
    bg = Image.new("RGBA", im.size, (0x22, 0x21, 0x34, 255))
    bg.alpha_composite(im)
    rows.append(bg.convert("RGB").resize((im.width * zoom, im.height * zoom), 0))
w = max(r.width for r in rows); h = sum(r.height + 4 for r in rows)
sheet = Image.new("RGB", (w, h), (90, 90, 90)); y = 0
for r in rows: sheet.paste(r, (0, y)); y += r.height + 4
sheet.save(out)
