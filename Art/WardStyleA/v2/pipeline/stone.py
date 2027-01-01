"""One stone for everything that is built: colours, wall faces, wall tops, copings, portals."""
import random, colorsys
from PIL import Image, ImageDraw
RAMP = ['#100b1a', '#1b1628', '#262135', '#322c42', '#3c3750', '#4a405a', '#584f6b', '#665c7a', '#7c748f', '#938da4', '#b3aebf']
RGB = [tuple(int(c[i:i+2], 16) for i in (1, 3, 5)) for c in RAMP]; LUM = [.3*r+.59*g+.11*b for r, g, b in RGB]
def mix(i, k=.12): return tuple(int(v*(1-k)) for v in RGB[i])
def regrade(im, dim=.92):
    """tan, pink and speckled stone becomes the common grey violet; wood, metal, flame, glass, bone and leaves stay"""
    im = im.convert('RGBA').copy(); p = im.load(); W, H = im.size; st = {}
    for y in range(H):
        for x in range(W):
            r, g, b, a = p[x, y]
            if not a: continue
            h, s, v = colorsys.rgb_to_hsv(r/255, g/255, b/255); l = .3*r+.59*g+.11*b
            leaf = g > b*1.25 and g >= r*.95; bone = l > 172 and r > b
            warm = (h < .17 or h > .93) and s > .36; cold = .45 < h < .7 and s > .42 and v > .35
            if leaf or bone or warm or cold: continue
            st[x, y] = min(range(len(LUM)), key=lambda i: abs(LUM[i]-l*dim))
    for _ in (0, 1):  # single stray pixels join their neighbours
        new = {}
        for (x, y), i in st.items():
            n = [st.get(q) for q in ((x+1, y), (x-1, y), (x, y+1), (x, y-1))]; n = [k for k in n if k is not None]
            m = max(set(n), key=n.count) if n else i
            new[x, y] = m if n.count(i) == 0 and n.count(m) >= 2 and abs(m-i) <= 3 and i > 1 else i
        st = new
    for q, i in st.items(): p[q] = RGB[i]+(p[q][3],)
    return im
BRONZE = [(26, 20, 27), (42, 32, 36), (60, 46, 44), (80, 62, 54), (103, 82, 66), (133, 110, 84), (166, 143, 106)]
def age(im):
    """bright brass and orange iron become old, dark bronze, so that only fire glows orange"""
    im = im.copy(); p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = p[x, y]
            if a and r > 50 and r > b*1.35 and r >= g: l = .3*r+.59*g+.11*b; p[x, y] = BRONZE[min(6, int(l/29))]+(a,)
    return im
def block(d, x0, y0, x1, y1, t, R, lit=1):
    """one cut block inside its joints"""
    d.rectangle((x0, y0, x1, y1), fill=RAMP[t]); d.line((x0, y0, x1, y0), fill=RAMP[t+2 if lit else t+1]); d.line((x0, y0+1, x0, y1-1), fill=RAMP[t+1]); d.line((x0+1, y1, x1, y1), fill=RAMP[t-1]); d.line((x1, y0+1, x1, y1), fill=RAMP[t-1])
    if x1-x0 > 8 and R.random() < .3:  # worn patch: one flat cluster
        a = R.randrange(x0+2, x1-5); b = R.randrange(y0+2, max(y0+3, y1-3)); d.rectangle((a, b, a+R.randrange(2, 5), b+1), fill=RAMP[t-1 if R.random() < .6 else t+1])
    if R.random() < .12: d.point(((x1, y0), (x1-1, y0), (x1, y0+1)), fill=RAMP[1])
def face(im, x0, y0, x1, y1, R, mould=True, base=True, shade=(3, 3, 4, 4)):
    """wall front between pixel bounds (inclusive); courses count from the floor up so neighbouring walls line up"""
    d = ImageDraw.Draw(im); d.rectangle((x0, y0, x1, y1), fill=RAMP[1]); b = y1-(5 if base else 0); k = 0
    while b > y0:
        t = max(b-10, y0); x = (x0//24-1)*24+(12 if k % 2 else 0); q = random.Random(y1*97+k)
        while x <= x1:
            w = q.choice((16, 24, 24, 32)); a, c = max(x, x0), min(x+w-2, x1)
            if c-a >= 1 and b-t >= 2: block(d, a, t, c, b-1, shade[max(0, 3-k)]+(q.random() < .22), q)
            x += w
        b -= 11; k += 1
    if mould: d.rectangle((x0, y0, x1, y0+5), fill=RAMP[4]); d.line((x0, y0, x1, y0), fill=RAMP[1]); d.line((x0, y0+1, x1, y0+1), fill=RAMP[7]); d.line((x0, y0+4, x1, y0+4), fill=RAMP[2]); d.line((x0, y0+5, x1, y0+5), fill=RAMP[0])
    if base: d.rectangle((x0, y1-4, x1, y1), fill=RAMP[5]); d.line((x0, y1-4, x1, y1-4), fill=RAMP[8]); d.line((x0, y1, x1, y1), fill=RAMP[1]); d.line((x0, y1-5, x1, y1-5), fill=RAMP[1])
def quoin(im, x0, y0, y1, side):
    """corner stones where a wall front ends at a passage; side is -1 for the left end, 1 for the right end"""
    d = ImageDraw.Draw(im); y = y1; k = 0
    while y > y0+6:
        w = 9 if k % 2 else 6; t = max(y-7, y0+6); a, b = (x0, x0+w) if side < 0 else (x0-w, x0); d.rectangle((a, t, b, y), fill=RAMP[1]); d.rectangle((a+(side > 0), t+1, b-(side < 0), y), fill=RAMP[5]); d.line((a+1, t+1, b-1, t+1), fill=RAMP[8]); d.line((a+1, y, b-1, y), fill=RAMP[3]); y -= 8; k += 1
    d.line((x0, y0, x0, y1), fill=RAMP[1])
