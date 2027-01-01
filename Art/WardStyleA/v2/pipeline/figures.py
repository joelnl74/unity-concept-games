import json,os,sys
from PIL import Image
# python figures.py <package folder>, from Art/WardStyleA/v2
V=sys.argv[1]+'/animations/'; R='figures/frames/'; O='figures/'; os.makedirs(O,exist_ok=True)
T=lambda n:Image.open(V+n+'.png').convert('RGBA'); P=lambda n,i:Image.open(f'{R}{n}_{i}.png').convert('RGBA')
cell=lambda im,i,s:im.crop((i%6*s,i//6*s,i%6*s+s,i//6*s+s))
lum=lambda p:p[0]*.3+p[1]*.59+p[2]*.11
def wineA(im):   # archer: crimson to wine
    im=im.copy();p=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=p[x,y]
            if a and r>1.7*g and r>1.25*b: p[x,y]=(int(r*.80),int(g*.95),int(b*.96+2),a)
    return im
def wineB(im):   # boss: every red cloth pixel to one wine family, the bell keeps its bronze
    im=im.copy();p=im.load()
    for y in range(im.height):
        for x in range(im.width):
            a,b,c,d=p[x,y]
            if d and a>1.35*b and a>1.12*c and b<135 and b<=c*1.15 and b<.48*a: 
                l=lum((a,b,c)); p[x,y]=(int(min(120,l*1.35+10)),int(l*.5+6),int(l*.75+12),d)
    return im
def warm(im,k):  # front and back came out purple: same wine as the side view
    im=im.copy();p=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=p[x,y]
            if a and r>1.35*g and b>g*1.1 and r>b: p[x,y]=(int(r*.98),int(g*1.0),int(g+(b-g)*k),a)
    return im
def smear(im):   # grey streak in the cape
    p=im.load(); w=lambda q:q[3] and q[0]>1.5*q[1] and q[0]>1.15*q[2]
    for _ in range(4):
        ch=[]
        for y in range(50,112):
            for x in range(20,im.width-30):
                if p[x,y][3] and not w(p[x,y]) and lum(p[x,y])>45:
                    n=[p[x+a,y+b] for a in(-1,0,1) for b in(-1,0,1) if (a or b) and w(p[x+a,y+b])]
                    if len(n)>=5: ch.append((x,y,sorted(n,key=lum)[len(n)//2]))
        for x,y,c in ch: p[x,y]=c
    return im
def calm(im):    # single light or dark specks inside a plate
    q=im.load(); o=im.copy(); p=o.load()
    for y in range(1,im.height-1):
        for x in range(1,im.width-1):
            if not q[x,y][3]: continue
            n=[q[x+1,y],q[x-1,y],q[x,y+1],q[x,y-1]]
            if all(k[3] for k in n):
                l=[lum(k) for k in n]; m=lum(q[x,y])
                if max(l)-min(l)<26 and (m>max(l)+14 or m<min(l)-14) and m<190: p[x,y]=sorted(n,key=lum)[1]
    return o
def hard(im):
    return Image.composite(im,Image.new('RGBA',im.size),im.getchannel('A').point(lambda v:255 if v>127 else 0)) if True else im
def shift(im,dx,dy):
    o=Image.new('RGBA',im.size); o.paste(im,(dx,dy)); return o
def px(im,pts,c):
    for x,y in pts: im.putpixel((x,y),c+(255,))
INK=(28,19,38)
def line(im):   # dark line around what was drawn
    o=im.copy();q=im.load()
    for y in range(1,im.height-1):
        for x in range(1,im.width-1):
            if not q[x,y][3] and any(q[x+a,y+b][3] for a,b in((1,0),(-1,0),(0,1),(0,-1))): o.putpixel((x,y),INK+(255,))
    return o
WD,WL=(150,88,40),(206,138,62); ST=(214,206,190); TIP=(244,240,224)
def bow(im,cx,cy,up,drawn):
    """bow held level: arc towards the target (down when up=False), string towards the face"""
    s=-1 if up else 1; l=Image.new('RGBA',im.size)
    for x in range(-11,12):
        y=round(5-5*(abs(x)/11)**2.2*1.3); px(l,[(cx+x,cy+s*y)],WL if abs(x)<8 else WD); px(l,[(cx+x,cy+s*(y-1))],WD)
    l=line(l); tip=cy+s*-2
    for x in range(-10,11):
        y=round(-2-(4*(1-abs(x)/10) if drawn else 0)); px(l,[(cx+x,cy+s*y)],ST)
    if drawn:
        a=Image.new('RGBA',im.size)
        for y in range(-5,10): px(a,[(cx,cy+s*y)],(196,160,110))
        px(a,[(cx,cy+s*10),(cx-1,cy+s*9),(cx+1,cy+s*9),(cx,cy+s*11)],TIP); l.alpha_composite(line(a) if not up else line(a))
    px(l,[(cx-1,cy+s*4),(cx+1,cy+s*4)],(214,188,160)); o=im.copy(); o.alpha_composite(l); return o
def nobow(im,side):
    im=im.copy();p=im.load()
    bb=im.getbbox(); 
    for y in range(im.height):
        for x in range(im.width):
            if p[x,y][3] and ((x>=38 or x>=35 and y>37) if side=='r' else x<bb[0]+4): p[x,y]=(0,0,0,0)
    return im
def sheet(name,rows,s,anim):
    n=len(rows[0]); W=Image.new('RGBA',(n*s,4*s))
    for j,r in enumerate(rows):
        for i,f in enumerate(r):
            if f.width!=s: g=Image.new('RGBA',(s,s)); g.paste(f,(16,24)); f=g
            W.paste(hard(f),(i*s,j*s))
    W.save(O+name+'.png'); json.dump(dict(sheet=name+'.png',cell=[s,s],rows=['down','left','right','up'],columns=anim,pivot=[.5,round((15 if s==160 else 8)/s,5)],point_filter=True),open(O+name+'.json','w'),indent=1); return W
mir=lambda fr:[f.transpose(0) for f in fr]
A=dict(walk=dict(cells=[0,1,2,3,4,5],ms=[100]*6),warning=dict(cells=[6,7],ms=[160,0]),strike=dict(cells=[8,9],ms=[70,180]),hit=dict(cells=[10],ms=[120]))
# --- brute
def cloth(im,k=.86):   # every red cloth pixel of the brute in one wine, gold stays
    im=im.copy();p=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=p[x,y]
            if a and r>1.6*g and r>1.15*b and g<.45*r and r<190: p[x,y]=(int(r*k),int(g*.95),int(r*k*.66),a)
            elif a and b>90 and b>1.45*r: l=int(lum((r,g,b))); p[x,y]=(l,l,int(l*1.25),a)
    return im
knW=cloth
def trail(im):  # the swing trail is violet grey and broken, not the brightest thing on screen
    im=im.copy();p=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=p[x,y]
            if a and min(r,g,b)>185 and x>im.width//2-4: p[x,y]=(0,0,0,0) if (x+y)%7==0 else (142,136,168,a)
    return im
k=T('knight'); c=lambda i:cell(k,i,64)
E=[c(i) for i in (6,7,8,9,10,11,13,14,15)]+[cloth(P('ekEs',0),1.3),c(26)]
S=[P('kSw4',i) for i in (1,2,3,5,7,8)]+[shift(P('kSu',0),0,1),P('kSu',0),P('ekS',1),P('ekS',1),shift(P('ekS',0),0,-2)]
N=[P('knNw',i) for i in (1,2,0,7,8,0)]+[P('knNa',2),P('knNa',4),trail(P('kNh3',0)),trail(P('kNh3',0)),shift(P('knNw',0),0,2)]
rows=[[knW(f) for f in r] for r in (S,mir(E),E,N)]
sheet('Brute',rows,64,A)
# --- archer
def lift(im):   # robe one step lighter so it does not sink into the floor
    im=im.copy();p=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=p[x,y]
            if a and r>1.5*g and 34<r<100: p[x,y]=(int(r*1.22+4),int(g*1.12+2),int(b*1.15+3),a)
    return im
def front(im):  # the face keeps looking where the arrow goes
    o=im.copy(); h=P('eaS',0).crop((18,28,38,43)); o.paste(Image.new('RGBA',h.size),(18,28)); o.alpha_composite(h,(18,28)); return o
k=T('cultist'); E=[wineA(c(i)) for i in (6,7,8,9,10,11,13)]+[P('eaEd',0)]+[P('aE3',0),P('aE3',1),wineA(c(26))]
S=[P('aSw4',i) for i in (1,2,3,5,7,8)]+[front(P('aSf',0))]*2+[front(P('aSf',1))]*2+[shift(P('eaS',0),0,-2)]; S=[lift(f) for f in S]
N=[P('aNw4',i) for i in (1,2,0,7,8,0)]+[P('aN3',0),P('aN3',0),P('aN3',1),P('aN3',1),shift(P('eaN',0),0,2)]
sheet('Archer',[S,mir(E),E,N],64,A)
# --- boss
k=T('warden'); b=lambda i:cell(k,i,160)
E=[calm(calm(wineB(b(i)))) for i in (6,7,8,9,10,11,13,14,15,16,26)]+[P('ebE',0)]*2
def ball(f):   # the ball is missing in the second half of the walk: hang the one of the first frame behind the hand
    src=P('waSw',0); g=Image.new('RGBA',f.size); g.paste(src.crop((0,92,36,118)),(0,92)); g.paste(src.crop((18,76,31,92)),(18,76)); g.alpha_composite(f); return g
def ember(im):  # the crack glows orange: bright red belongs to attack warnings
    im=im.copy();p=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=p[x,y]
            if a and r>165 and g<.55*r and b<.4*r: p[x,y]=(224,int(max(118,g*1.15)),48,a)
    return im
S=[P('bSw6',1),P('bSw6',2),P('bSw6',3),P('bSw5',4),P('bSw5',6),P('bSw5',8)]+[P('bSu',0)]*2+[P('bSh',0)]*2+[shift(P('bS3',0),0,-2)]+[P('bSc',0)]*2
S=[ember(f) for f in S]
N=[P('bNw4',i) for i in (1,2,3,4,5,6)]+[P('bNu',0)]*2+[P('bNh3',0)]*2+[shift(P('bNw4',0),0,2)]+[P('bNc',0)]*2
B=dict(A,walk=dict(cells=[0,1,2,3,4,5],ms=[130]*6),warning=dict(cells=[6,7],ms=[240,0]),strike=dict(cells=[8,9],ms=[80,260]),calling=dict(cells=[11,12],ms=[200,0]))
def plant(r,g):  # the standing boot is on the same row in every walking frame
    return [shift(hard(f),0,g-hard(f).getbbox()[3]) if i<6 else f for i,f in enumerate(r)]
S,N=plant(S,121),plant(N,121); E=plant(E,145)
sheet('Boss',[S,mir(E),E,N],160,B)
# --- falls
for n,src,s,f in (('BruteFall','knight',64,knW),('ArcherFall','cultist',64,wineA),('BossFall','warden',160,lambda i:calm(wineB(i)))):
    W=Image.new('RGBA',(6*s,s)); k=T(src)
    for i in range(6): W.paste(f(cell(k,30+i,s)),(i*s,0))
    W.save(O+n+'.png')
