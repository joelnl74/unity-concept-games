"""python flames.py <rooms folder> out.md : where small flames are, in pixels from the top left, so the game can put flickering lights there."""
import sys, colorsys; from PIL import Image
SKIP = {'Graveyard': [(300, 0, 660, 158)], 'Courtyard': [(0, 0, 1216, 112), (440, 690, 480, 740)], 'BossHall': [(60, 0, 160, 150), (768, 0, 868, 150), (420, 50, 508, 142), (190, 50, 380, 140), (548, 50, 738, 140), (40, 560, 170, 680), (758, 560, 890, 680), (0, 160, 104, 704), (815, 160, 928, 704), (0, 540, 113, 704)], 'Chapel': []}
def find(n, im):
    px = im.load(); hot = set()
    for y in range(im.height):
        for x in range(im.width):
            if any(a <= x < c and b <= y < d for a, b, c, d in SKIP[n]): continue
            r, g, b = px[x, y]
            if r > 215 and g > 150 and r-b > 60: hot.add((x, y))
    groups = []
    while hot:
        st = [hot.pop()]; c = list(st)
        while st:
            x, y = st.pop()
            near = [q for q in hot if abs(q[0]-x) < 10 and abs(q[1]-y) < 8]
            for q in near: hot.remove(q); c.append(q); st.append(q)
        xs, ys = [q[0] for q in c], [q[1] for q in c]
        if len(c) >= 3 and max(ys)-min(ys) < 4*(max(xs)-min(xs)+1): groups.append((min(xs), min(ys), max(xs), max(ys), len(c)))
    return sorted(groups, key=lambda g: (g[1]//20, g[0]))
if __name__ == '__main__':
    out = ['# Flames', '', 'Middle of each flame group in pixels from the top left of the picture, and the size of the group.', '']
    for n in ('Courtyard', 'Graveyard', 'Chapel', 'BossHall'):
        im = Image.open(f'{sys.argv[1]}/{n}.png').convert('RGB'); out += [f'## {n} ({im.width} x {im.height})', '', '| x | y | width | height |', '|---|---|---|---|']
        out += [f'| {(a+c)//2} | {(b+d)//2} | {c-a+1} | {d-b+1} |' for a, b, c, d, k in find(n, im)]+['']
    open(sys.argv[2], 'w').write('\n'.join(out))
