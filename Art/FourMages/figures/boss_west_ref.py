"""Side view of the warden: body of one PixelLab view, head of another. Gives the start picture for the side animations."""
import sys; from PIL import Image
P=sys.argv[1]+'/'; nw=Image.open(P+'bossB_north-west.png').convert('RGBA'); w=Image.open(P+'bossB_west.png').convert('RGBA')
o=nw.copy(); px=o.load()
for y in range(0,38):
    for x in range(36,70):
        if y<38 and not (x>=53 and y>=34): px[x,y]=(0,0,0,0)
head=w.crop((36,22,53,47)); h=head.load()
for y in range(head.height):      # only the skull and crown, not the breastplate
    for x in range(head.width):
        yy=y+22
        if (yy>=39 and x+36>=50) or (yy>=38 and x+36<39): h[x,y]=(0,0,0,0)
DX,DY=1,-2
body=nw.load()
for y in range(head.height):
    for x in range(head.width):
        if h[x,y][3]:
            X,Y=x+36+DX,y+22+DY
            if Y>=40 and body[X,Y][3] and X>=46: continue
            px[X,Y]=h[x,y]
o.save(P+'bosswest96.png')
q=Image.new('RGB',(960,960),(43,42,64)); i=o.resize((960,960),0); q.paste(i,(0,0),i); q.crop((200,200,760,900)).save(sys.argv[2])
