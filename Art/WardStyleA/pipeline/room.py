"""Puts a room together: redrawn walls (left half, mirrored), code-drawn floor inside the agreed mask."""
import colorsys
from PIL import Image
from floors import floor
def halves(top, low, size, at=224, seam=None):
    """top covers y 0..512, low covers y at..at+512. Join them on row `seam`, or the row where they differ least."""
    w, h = size; c = w//2; L = Image.new('RGB', (c, h)); a, b = top.convert('RGB'), low.convert('RGB')
    if seam is None:
        best = {y: sum(abs(p-q) for p, q in zip(a.crop((0, y-2, c, y+2)).tobytes(), b.crop((0, y-2-at, c, y+2-at)).tobytes())) for y in range(at+8, 504)}
        seam = min(best, key=best.get); print('seam at', seam, best[seam])
    L.paste(a.crop((0, 0, c, seam)), (0, 0)); L.paste(b.crop((0, seam-at, c, h-at)), (0, seam))
    return L
def mirrored(L):
    im = Image.new('RGB', (L.width*2, L.height)); im.paste(L, (0, 0)); im.paste(L.transpose(Image.FLIP_LEFT_RIGHT), (L.width, 0)); return im
def hue(im, box, turn):
    """Turn the hue of the saturated cold pixels (glass, cloth) in box."""
    px = im.load()
    for y in range(box[1], box[3]):
        for x in range(box[0], box[2]):
            h, l, s = colorsys.rgb_to_hls(*(v/255 for v in px[x, y][:3]))
            if s > .3 and .42 < h < .82 and l > .22: px[x, y] = tuple(round(v*255) for v in colorsys.hls_to_rgb((h+turn) % 1, l, s))
def lay(im, box, theme, seed):
    f = floor(box[2]-box[0], box[3]-box[1], theme, seed); im.paste(f.convert('RGB'), box[:2]); return im
