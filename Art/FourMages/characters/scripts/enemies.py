from kit import *
SK={}
SK['down']=G("""6 9 BLLBBK;7 8 BLLLBBKK;8 7 BLHLBBBKKK;9 7 BLLBBBBKKK;10 7 BBBBBBBKKK;11 7 BooBBKKooK;12 7 BooBooKooK;13 8 KBBBKKKD;14 9 BoBKoK""")
SK['up']=G("""6 9 BBBBBK;7 8 BLLBBBKK;8 7 BBLLBBBKKK;9 7 BBLBBBBKKK;10 7 BBBBBBBKKK;11 7 BBBBBBKKKK;12 7 KBBBBKKKKD;13 8 KBBKKKDD;14 9 KKKKDD""")
SK['right']=G("""6 10 BLLBBK;7 9 BLLLBBBK;8 8 BLHLBBBBBK;9 8 BLLBBBBBBK;10 8 BBBBBBBBBK;11 8 BBBBKKooBo;12 8 KBBBKKooKo;13 9 KBBKKBBBK;14 11 KBBoBoK;15 12 KKKKD""")
TO={}
TO['down']=G("""15 11 KK;16 8 BBBBKKKK;17 9 ooBKoo;18 8 BBBBKKKD;19 9 ooBKoo;20 9 BBBKKD;21 11 KD;22 8 BBBBKKKD;23 8 BooKDooD""")
TO['up']=G("""15 11 KK;16 8 BBBBKKKK;17 8 BBoBKoKK;18 9 BoBKoD;19 9 BBBKKD;20 11 BK;21 11 KD;22 8 BBBBKKKD;23 9 BKooKD""")
TO['right']=G("""15 10 KK;16 9 BBBKKK;17 9 BKoooK;18 9 BBBKKK;19 9 BKoooD;20 10 BBKKD;21 10 BK;22 9 BBKKD;23 9 BKKD""")
def foot(c,x,d,dark=False):
    t='KD' if dark else 'BK'
    w={'down':(-1,2),'up':(-1,2),'right':(0,3)}[d]
    for a in range(w[0],w[1]+1): c.put(x+a,30,t[0] if a<w[0]+2 else t[1])
def cutlass(x,y,up,lean=0,n=10):
    c=Cv()
    for k in range(n):
        yy=y-k if up else y+k; xx=x+round(lean*k/n)
        c.put(xx,yy,'L' if k<n-1 else '_'); c.put(xx+1,yy,'K')
        if k==n-1: c.p.pop((xx,yy))
    for a in(-1,0,1,2): c.put(x+a,y,'w')
    return c
def skel(d,col):
    if d=='left': return skel_(  'right',col).mirror().outlined()
    return skel_(d,col).outlined()
def skel_(d,col):
    c=Cv(); dy={0:1,1:0,2:1,3:2}[col]
    def L(p,t='BK'): return limb(p,t)
    if d in('down','up'):
        legs={0:([(9,24),(8,27),(8,30)],[(14,24),(14,28)]),1:([(9,24),(8,27),(8,30)],[(13,24),(14,27),(14,30)]),2:([(8,24),(8,28)],[(13,24),(14,27),(14,30)]),3:([(8,25),(6,27),(6,30)],[(14,25),(16,27),(16,30)])}[col]
        for l,t in zip(legs,('BK','KD')):
            c.stamp(L(l,t))
            if l[-1][1]==30: foot(c,l[-1][0],d,t=='KD')
            else:
                for a in(-1,0,1,2): c.put(l[-1][0]+a,29,t[0] if a<1 else t[1])
        c.stamp(TO[d],0,dy)
        if col<3:
            sw={0:1,1:0,2:-1}[col]
            a1=L([(6,16),(5,19),(4,22+sw)]); a2=L([(16,16),(17,19),(18,22-sw)],'KD')
            if d=='down': sx,sy=3,23+sw
            else: sx,sy=18,23-sw
            c.stamp(a1,0,dy,line=True); c.stamp(a2,0,dy,line=True)
            bl=cutlass(sx,sy,False,-1 if d=='down' else 1,7)
            c.stamp(bl,0,0 if dy and sy>23 else dy*0,line=True)
            c.stamp(SK[d],0,dy,line=True)
        else:
            c.stamp(SK[d],0,dy+1,line=True)
            a1=L([(6,18),(3,15),(3,10)]); a2=L([(16,18),(19,15),(19,10)],'KD')
            c.stamp(a1,0,0,line=True); c.stamp(a2,0,0,line=True)
            bl=cutlass(3 if d=='down' else 19,9,True,0,9)
            c.stamp(bl,0,0,line=True)
            o=(19,8) if d=='down' else (3,8)
            fi=Cv()
            for a in(-1,0,1,2):
                for b in(-1,0): fi.put(o[0]+a,o[1]+b,('B' if d=='up' else 'K') if a<1 else ('K' if d=='up' else 'D'))
            c.stamp(fi,line=True)
    else:
        legs={0:([(10,24),(7,27),(5,29)],[(12,24),(14,27),(14,30)]),1:([(10,24),(9,27),(9,30)],[(11,24),(12,27),(11,30)]),2:([(11,24),(13,27),(14,29)],[(10,24),(9,27),(8,30)]),3:([(9,25),(6,27),(5,30)],[(12,25),(15,27),(15,30)])}[col]
        for l,t in zip(legs,('KD','BK')):
            c.stamp(L(l,t),line=True)
            if l[-1][1]==30: foot(c,l[-1][0],d,t=='KD')
            else:
                for a in range(4): c.put(l[-1][0]+a,30,t[0] if a<2 else t[1])
        c.stamp(TO[d],0,dy)
        if col<3:
            sw={0:-3,1:0,2:3}[col]
            bl=cutlass(13+sw,22,False,2,7)
            c.stamp(SK[d],0,dy,line=True)
            c.stamp(bl,0,0,line=True)
            c.stamp(L([(10,17),(10,19),(13+sw,21)]),0,dy,line=True)
        else:
            c.stamp(SK[d],2,dy+1,line=True)
            bl=cutlass(3,9,True,0,9); c.stamp(bl,0,0,line=True)
            c.stamp(L([(9,18),(5,15),(3,10)]),0,0,line=True)
            c.stamp(L([(12,20),(18,21)]),0,0,line=True)
    if col==3 and d!='up':   # an attack that is about to land: red eyes
        ys=[y for (x,y),v in c.p.items() if v=='o']
        X,Y=(0,dy+1) if d=='down' else (2,dy+1)
        pts=[(9,11),(9,12),(14,11),(14,12)] if d=='down' else [(15,11),(15,12)]
        for x,y in pts: c.put(x+X,y+Y,'r')
    return c
# ---------------- runner: a low skull in front of a hunched back with a rag
RS={'down':G("""13 9 BLLBKK;14 8 BLLBBKKK;15 8 BBBBKKKK;16 8 BooBKooK;17 8 KooBKooD;18 9 KBBKKD;19 10 oBKo"""),
 'up':G("""12 9 BLLBKK;13 8 BLLBBKKK;14 8 BBBBBKKK;15 8 BBBBKKKK"""),
 'right':G("""13 15 BLLBK;14 14 BLLBBBK;15 14 BBBBBBKK;16 14 BBBKooBo;17 14 KBBKooKo;18 15 KKBBBBK;19 18 BoBK""")}
def rag(rows,**k): return mass(rows,t='KDN',lf=.22,df=.72,**k)
def RR(a):
    out=[]
    for t in a.split():
        y,x=t.split(':'); y=y.split('-'); x0,x1=x.split('-')
        for k in range(int(y[0]),int(y[-1])+1): out.append((k,int(x0),int(x1)))
    return out
def run(d,col):
    if d=='left': return run_('right',col).mirror().outlined()
    return run_(d,col).outlined()
def run_(d,col):
    c=Cv(); dy={0:1,1:0,2:1,3:1}[col]
    L=lambda p,t='BK',th=1: limb(p,t,th=th)
    if d in('down','up'):
        legs={0:([(9,24),(7,27),(7,30)],[(14,24),(15,27)]),1:([(9,24),(8,27),(8,30)],[(14,24),(15,27),(15,30)]),2:([(9,24),(8,27)],[(14,24),(16,27),(16,30)]),3:([(8,24),(5,27),(5,30)],[(15,24),(18,27),(18,30)])}[col]
        for l,t in zip(legs,('B','K')):
            c.stamp(L(l,t)); x,y=l[-1]; y=30 if y==30 else 28
            for a in(-1,0,1): c.put(x+a,y,t)
        if d=='down':
            back=rag(RR('11:9-14 12:7-16 13:6-17 14-16:6-17 17-20:7-16 21-22:8-15 23:8-14 24:9-10 24:13-13'),hem=False)
            c.stamp(back,0,dy)
        else:
            back=rag(RR('15:8-15 16:6-17 17-19:6-17 20-21:7-16 22-23:7-15 24:8-10 24:13-15 25:9-9 25:14-14'),hem=False)
            for x,y0,y1 in((12,17,22),):
                for y in range(y0,y1+1): back.put(x,y,'n' if y%2 else 'K')
            c.stamp(back,0,dy)
        if col<3:
            sw={0:2,1:0,2:-2}[col]
            for p,t,x in(([(6,16),(4,19),(4,23+sw)],'B',4),([(17,16),(19,19),(19,23-sw)],'K',19)):
                l=L(p,t); y=p[-1][1]
                l.put(x-1,y+1,t); l.put(x+1,y+1,t); l.put(x,y+1,t)
                c.stamp(l,0,dy,line=True)
            c.stamp(RS[d],0,dy,line=True)
        else:
            c.stamp(RS[d],0,dy+2 if d=='down' else dy+1,line=True)
            for p,t,x in(([(6,16),(2,14),(2,9)],'B',2),([(17,16),(21,14),(21,9)],'K',21)):
                l=L(p,t,1)
                for a,b in((-1,8),(-1,7),(1,8),(1,7),(1,6),(-1,6),(0,8)): l.put(x+a,b,t)
                c.stamp(l,0,0,line=True)
    else:
        legs={0:([(8,24),(4,26),(2,29)],[(10,24),(14,26),(13,30)]),1:([(7,24),(5,27),(4,30)],[(10,24),(12,27),(11,30)]),2:([(9,24),(13,26),(16,29)],[(8,24),(7,27),(4,30)]),3:([(7,25),(3,27),(3,30)],[(9,25),(13,27),(12,30)])}[col]
        for l,t in zip(legs,('K','B')):
            c.stamp(L(l,t,2 if t=='B' else 1),line=True); x,y=l[-1]
            for a in(0,1,2): c.put(x+a,30 if y>=29 else y,t)
        body=rag(RR('14:10-14 15:8-15 16:7-16 17:6-16 18:5-16 19:5-15 20:4-14 21:4-13 22:3-12 23:3-11 24:2-6 24:8-10 25:2-4'),hem=False)
        if col==0: body.put(1,23,'D'); body.put(1,24,'D')
        c.stamp(body,0,dy)
        if col<3:
            sw={0:-4,1:0,2:3}[col]
            c.stamp(RS[d],0,dy,line=True)
            l=L([(11,18),(13,21),(15+sw,23)],'B',2)
            for a,b in((1,24),(2,23),(2,25)): l.put(15+sw+a,b,'B')
            c.stamp(l,0,dy,line=True)
        else:
            c.stamp(RS[d],0,dy+1,line=True)
            for p,t,x in(([(12,17),(17,11),(16,7)],'K',16),([(9,17),(5,12),(7,7)],'B',7)):
                l=L(p,t,2)
                for a,b in((-1,6),(-1,5),(1,6),(1,5),(3,6),(3,5),(2,6),(0,6)): l.put(x+a-0,b,t)
                c.stamp(l,0,0,line=True)
    if col==3 and d!='up':
        pts=[(10,18+1),(10,19+1),(13,19),(13,20)] if d=='down' else [(19,18),(19,19)]
        for x,y in pts: c.put(x,y,'r')
    return c
# ---------------- brute 40x48
BW,BH=40,48
def M(rows,t='KDN',lf=.56,df=.86,**k): return mass(rows,t=t,lf=lf,df=df,w=BW,h=BH,**k)
g=lambda s: G(s,BW,BH)
BS={'down':g("""8 16 KKKKKDDN;9 15 KBBKKKKDDN;10 14 KBBKKKKKKDDN;11 14 KBKKKKKKKDDN;12 14 KKKKKKKKKDDN;13 14 BBBBBBKKKKKK;14 14 BoooBBKKoooK;15 14 BoooBBKKoooK;16 15 BBBBooKKKK;17 15 KBBBooKKKD;18 16 BoBBKoKK;19 16 BoBBKoKK"""),
 'up':g("""8 16 KKKKKDDN;9 15 KBBKKKKDDN;10 14 KBBKKKKKKDDN;11 14 KBKKKKKKKDDN;12 14 KKKKKKKKKDDN;13 14 KKKKKKDDDDNN;14 14 KKKKKKDDDDNN;15 14 DDDDDDDNNNNN;16 15 BBBBKKKKKK;17 16 KKKKKKDD"""),
 'right':g("""8 17 KKKKDDDN;9 16 KBBKKKDDDN;10 15 KBBKKKKDDDNN;11 15 KBKKKKKDDDNN;12 15 KKKKKKKDDDDNN;13 15 BBBBBKKKKKKKK;14 15 BBBBKKooooBo;15 15 BBBBKKooooKo;16 16 KBBKKKBBBBK;17 17 KKKKBBBBBK;18 20 BoBKoK;19 20 BoBKoK""")}
FLIP=[False]
def club(x,y,up=True,n=17):
    """iron maul: wooden shaft from x,y, a square iron head at the far end"""
    c=Cv(BW,BH); s=-1 if up else 1
    for k in range(n-8): c.put(x,y+s*k,'w'); c.put(x+1,y+s*k,'N')
    top=min(y+s*(n-8),y+s*(n-1))
    for r in range(8):
        for a in range(11):
            X=x-5+a; Y=top+r
            if (r in(0,7)) and a in(0,10): continue
            c.put(X,Y,'K' if a<6 else 'D' if a<9 else 'N')
        if r==0:
            for a in range(1,7): c.put(x-5+a,top,'B')
        if r in(1,2,3,4,5,6): c.put(x-5,top+r,'B')
    if FLIP[0]:  # drawn for the mirrored view: swap the two halves so the light stays left
        for r in range(8):
            h1=[c.p.get((x-5+a,top+r)) for a in range(4)]; h2=[c.p.get((x+2+a,top+r)) for a in range(4)]
            for a in range(4):
                for X,v,was in((x-5+a,h2[a],h1[a]),(x+2+a,h1[a],h2[a])):
                    if was: c.put(X,top+r,v or ('D' if X<x else 'K'))
    for r in range(8):
        c.put(x-1,top+r,'w'); c.put(x,top+r,'w'); c.put(x+1,top+r,'w')
    return c
def brute(d,col):
    if d=='left':
        FLIP[0]=True; b=brute_('right',col); FLIP[0]=False
        return b.mirror().outlined()
    return brute_(d,col).outlined()
def thick(p,t,th=5): return limb(p,t,BW,BH,th)
def brute_(d,col):
    c=Cv(BW,BH); dy={0:1,1:0,2:1,3:1}[col]
    def leg(x,y,t,far=False):
        rows=[(k,x,x+6) for k in range(33,y-3)]+[(k,x-1,x+7) for k in range(y-3,y+1)]
        m=M(rows,t); 
        for a in range(7): m.put(x+a,36,'B' if a<3 and not far else 'K' if a<5 else 'D')
        c.stamp(m,line=True)
    def iron_arm(p,far=False):
        a=thick(p,'KDN' if not far else 'DDN',6); x,y=p[-1]
        for b in range(4):
            for k in range(6): a.put(x+k,y+1+b,('B' if k<3 else 'K') if not far else ('K' if k<3 else 'D'))
        return a
    if d in('down','up'):
        y1,y2={0:(46,44),1:(46,46),2:(44,46),3:(46,46)}[col]; sp=1 if col==3 else 0
        leg(11-sp,y1,'KDN'); leg(22+sp,y2,'DDN')
        tor=M(RR('18:13-26 19:11-28 20-25:10-29 26-28:11-28 29-30:12-27 31:11-28 32:11-28 33:11-28 34:12-27 35:13-16 35:23-26'))
        for x in range(11,29): 
            tor.put(x,30,'w'); tor.put(x,31,'w')
        for x in(18,19,20,21):
            tor.put(x,30,'K'); tor.put(x,31,'D')
        if d=='down':
            for y in range(20,29): tor.put(20,y,'N')
            for x in(13,16,23,26): tor.put(x,27,'B' if x<20 else 'K')
        else:
            for y in range(20,29): tor.put(19,y,'B' if y%2==0 else 'D'); tor.put(20,y,'K' if y%2==0 else 'N')
        c.stamp(tor,0,dy,line=True)
        lp=M(RR('14:6-10 15:4-12 16:3-13 17-19:2-13 20:2-13 21:3-12 22:4-11')); rp=M(RR('14:29-33 15:27-35 16:26-36 17-19:26-37 20:26-37 21:27-36 22:28-35'),'DDN')
        for x in range(3,13): lp.put(x,20,'B' if x<7 else 'K')
        for x in range(27,37): rp.put(x,20,'K' if x<32 else 'D')
        if col<3:
            sw={0:1,1:0,2:-1}[col]
            near,far=([(4,22),(3,28+sw)],[(30,22),(31,28-sw)])
            cx=6 if d=='down' else 32
            cl=club(cx,29+(sw if d=='down' else -sw),False,17)
            cl.p={k:v for k,v in cl.p.items() if k[1]<=46}
            c.stamp(cl,0,0,line=True)
            c.stamp(iron_arm(near),0,dy,line=True); c.stamp(iron_arm(far,True),0,dy,line=True)
            c.stamp(lp,0,dy,line=True); c.stamp(rp,0,dy,line=True)
            c.stamp(BS[d],0,dy,line=True)
        else:
            # both fists up, club high over one shoulder
            cx=7 if d=='down' else 31
            c.stamp(club(cx,17,True,17),0,0,line=True)
            c.stamp(lp,0,3,line=True); c.stamp(rp,0,3,line=True)
            c.stamp(BS[d],0,3,line=True)
            if d=='down':
                a=thick([(3,20),(4,17)],'KDN',6); b=iron_arm([(31,20),(31,13)],True)
            else:
                a=iron_arm([(3,20),(3,13)]); b=thick([(31,20),(30,17)],'DDN',6)
            def fist(x,y,far):
                f=Cv(BW,BH)
                for q in range(4):
                    for k in range(6): f.put(x+k,y+q,('B' if k<3 else 'K') if not far else ('K' if k<3 else 'D'))
                return f
            if d=='down': c.stamp(a,line=True); c.stamp(fist(4,13,False),line=True); b=thick([(31,20),(31,13)],'DDN',6); c.stamp(b,line=True); c.stamp(fist(31,9,True),line=True)
            else: c.stamp(b,line=True); c.stamp(fist(29,13,True),line=True); a=thick([(3,20),(3,13)],'KDN',6); c.stamp(a,line=True); c.stamp(fist(3,9,False),line=True)
            if d=='down':
                for x,y in((16,17),(16,18),(23,17),(23,18)): 
                    c.put(x,y,'r')
    else:
        a,b={0:((9,45),(21,46)),1:((13,46),(18,46)),2:((21,45),(10,46)),3:((9,46),(22,46))}[col]
        leg(a[0],a[1],'DDN',True); leg(b[0],b[1],'KDN')
        tor=M(RR('17:13-22 18:11-25 19:10-27 20-25:9-28 26-28:10-28 29-30:11-27 31:11-27 32-33:11-27 34:12-26 35:13-17'))
        for x in range(11,28): tor.put(x,30,'w'); tor.put(x,31,'w')
        for x in(23,24,25): tor.put(x,30,'K'); tor.put(x,31,'D')
        c.stamp(tor,0,dy,line=True)
        pa=M(RR('14:11-16 15:9-18 16:8-19 17-20:7-20 21:8-19 22:9-18'))
        for x in range(8,20): pa.put(x,20,'B' if x<12 else 'K')
        if col<3:
            sw={0:-3,1:0,2:3}[col]
            c.stamp(BS[d],2,dy,line=True)
            cl=club(16+sw,30,False,17); cl.p={k:v for k,v in cl.p.items() if k[1]<=46}
            c.stamp(cl,0,0,line=True)
            c.stamp(iron_arm([(11,21),(14+sw,27)]),0,dy,line=True)
            c.stamp(pa,0,dy,line=True)
        else:
            c.stamp(BS[d],4,4,line=True)
            c.stamp(club(6,17,True,17),0,0,line=True)
            c.stamp(thick([(10,22),(5,17)],'KDN',6),line=True)
            f=Cv(BW,BH)
            for q in range(4):
                for k in range(6): f.put(4+k,13+q,'B' if k<3 else 'K')
            c.stamp(f,line=True)
            c.stamp(pa,0,4,line=True)
            for y in(18,19): c.put(27,y,'r'); c.put(28,y,'r')
    return c
DIRS=['down','left','right','up']
ENEMY={'Skeleton':skel,'Runner':run,'Brute':brute}
def eframes(n): return [[ENEMY[n](d,k) for k in range(4)] for d in DIRS]
