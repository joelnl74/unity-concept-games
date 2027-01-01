"""A skull with two crossed bones, for the attack of the boss that comes down from above."""
import sys
from PIL import Image
ROWS="""
....oooooooo....
...obbbbbbbbo...
..obwwbbbbbbso..
..obwbbbbbbsso..
..obbbbbbbbsso..
..oboobbboosso..
..oboooboooSso..
..obboobbooSso..
...obbboobbso...
.oo.obbbbsso.oo.
obbo.obobso.obbo
obbbo.oooo.obbso
.oobbo.oo.obboo.
...oobbooobbo...
.....oobbboo....
.....oobbboo....
...oobboossoo...
.oobboo..oossoo.
obbbo......osbso
obso........obso
.oo..........oo.
""".split()
COLOURS={".":(0,0,0,0),"o":(26,20,34,255),"b":(205,196,186,255),"w":(244,236,216,255),"s":(150,140,148,255),"S":(104,96,112,255)}
image=Image.new("RGBA",(16,len(ROWS)))
for y,row in enumerate(ROWS):
    for x,c in enumerate(row): image.putpixel((x,y),COLOURS[c])
image.save(sys.argv[1])
