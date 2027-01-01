"""python courtyard.py <folder with the ct_*.png pieces and court_flat.png> out.png : 1216 x 832, floor x 224..992, y 192..640."""
import sys, os; from room import *
def base(S):
    o = lambda n: Image.open(f'{S}/{n}.png').convert('RGB'); im = o('court_flat'); a, b = o('ct_a'), o('ct_b'); SEAM = 560
    im.paste(a.crop((0, 0, 478, SEAM-50)), (130, 0)); im.paste(b.crop((0, SEAM-50-320, 478, 512)), (130, SEAM-50))
    half = im.crop((130, 0, 608, 832)); im.paste(half.transpose(Image.FLIP_LEFT_RIGHT), (608, 0))
    im.paste(o('ct_w1').crop((0, 0, 134, 512)), (0, 0)); im.paste(o('ct_e1').crop((122, 0, 256, 512)), (1082, 0)); return im
def full(S):
    im = base(S); o = lambda n: Image.open(f'{S}/{n}.png').convert('RGB')
    if os.path.exists(f'{S}/ct_c.png'): im.paste(o('ct_c').crop((34, 318, 512, 512)), (608, 638))
    if os.path.exists(f'{S}/ct_w2.png'): im.paste(o('ct_w2').crop((0, 150, 136, 512)), (0, 470)); im.paste(o('ct_e2').crop((120, 140, 256, 512)), (1080, 460))
                                                                # round 3: cuts in the landscape repaired piece by piece
    if os.path.exists(f'{S}/outW1.png'):
        stitch(im, o('outW1'), 0, 0, (0, 222, 0, 480)); stitch(im, o('outE1'), 960, 0, (34, 256, 0, 480))
        stitch(im, o('outW2'), 0, 320, (0, 222, 160, 512)); stitch(im, o('outE2'), 960, 320, (34, 256, 160, 512))
        im.paste(im.crop((1216-222, 334, 1216-137, 460)).transpose(Image.FLIP_LEFT_RIGHT), (137, 334))                       # west gateway = east gateway, without fence
    each(im, (0, 0, 1216, 832), no_red); dim(im, (224, 640, 992, 662), .8)
    lay(im, (224, 192, 992, 640), 'courtyard', 17); inlay(im, 608, 414, 'sun'); return im
if __name__ == '__main__': full(sys.argv[1]).save(sys.argv[2])
