import sys; from room import *
S = sys.argv[1]; im = mirrored(halves(Image.open(f'{S}/ct2.png'), Image.open(f'{S}/cl.png'), (896, 736)))
lay(im, (192, 160, 704, 576), 'chapel', 7)
for x0, t in ((560, -.12), (640, .1), (720, .545)): hue(im, (x0-2, 70, x0+74, 145), t)      # three other windows on the right
im.save(sys.argv[2])
