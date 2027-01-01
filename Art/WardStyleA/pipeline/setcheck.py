"""python setcheck.py <new folder> <game art> : same size as the game's file, hard alpha, colours, nothing red, feet row, floor brightness."""
import os, sys, colorsys, statistics; from PIL import Image
new, old = sys.argv[1:3]; bad = 0
FLOOR = dict(Courtyard=(224, 192, 992, 640), Graveyard=(192, 160, 768, 544), Chapel=(192, 160, 704, 576), BossHall=(192, 160, 736, 544)); CELL = dict(Skeleton=(24, 32), Runner=(24, 32), Brute=(40, 48), Archer=(32, 32), Bomber=(32, 32), Boss=(80, 80))
for f in sorted(os.listdir(new)):
    if not f.endswith('.png'): continue
    n = f[:-4]; im = Image.open(f'{new}/{f}').convert('RGBA'); o = Image.open(f'{old}/{f}'); d = list(im.getdata()); note = []
    if im.size != o.size: note.append(f'SIZE {im.size} not {o.size}')
    if any(0 < p[3] < 255 for p in d): note.append('SOFT ALPHA')
    red = 0
    for r, g, b, a in d:
        if a and r > 110 and n != 'Torch': 
            h, l, s = colorsys.rgb_to_hls(r/255, g/255, b/255); red += s > .45 and (h < .035 or h > .94)
    if red: note.append(f'RED {red}')
    if n in CELL:
        w, h = CELL[n]; low = {max(y for y in range(h) for x in range(w) if im.getpixel((c*w+x, r*h+y))[3]) for r in range(im.height//h) for c in range(im.width//w)}; note += [f'lowest rows {sorted(low)} of {h}']
    if n in FLOOR: v = [.3*p[0]+.59*p[1]+.11*p[2] for p in im.crop(FLOOR[n]).getdata()]; note.append(f'floor median {statistics.median(v):.0f}, spread {statistics.pstdev(v):.1f}')
    else: note.append(f'{len({p for p in d if p[3]})} colours')
    print(f'{n:14}', '; '.join(note))
