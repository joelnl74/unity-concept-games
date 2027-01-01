"""Hooded skeleton archer. Cells 32x32: step, stand, other step, bow drawn; rows down, left, right, up. Fall: 5 cells of 24x32.

The design (pointed hood, swept cape, tall bow) was chosen from PixelLab candidates; every frame is drawn here with our own kit.
"""
from enemies import *
from clean import tidy
import kit
PAL.update(h='7a1c1c',i='5a2a2e',j='2b2a40',l=PAL['L'],k=PAL['B'],u='d6a848',v='5a3b3a',q='6f6678')   # hood light, mid, shadow; bow
kit.FAM.append(set('hij'))
AW,AH=32,32; O4=4
def C(): return Cv(AW,AH)
def P4(pts): return [(x+O4,y) for x,y in pts]
def LL(pts,t='BK',th=2): return limb(P4(pts),t,AW,AH,th)
def GG(t): 
    c=C(); c.stamp(G(t),O4,0); return c
HOOD={
'right':"""2 9 hh;3 8 hhhi;4 8 hhhhii;5 7 hhhiiiii;6 7 hhhiiiiiii;7 6 hhiiiiiiiii;8 6 hhiiijBLBBBK;9 6 hhiiijBLLBBK;10 6 hhiiijBBBBBK
11 6 hhiiijBKooBo;12 6 hhiiijBKooKo;13 7 hiiijKBBBK;14 7 hiiijjBoBo;15 8 iiijj""",
'down':"""2 12 hh;3 11 hhi;4 10 hhhii;5 9 hhhiii;6 8 hhhiiiii;7 7 hhhiiiiiii;8 7 hhjjjjjjii;9 6 hhijLLBBKjii;10 6 hhijBBBBKjii
11 6 hhijooBoojii;12 6 hhijooKoojii;13 6 hhijBBKKjiij;14 7 hhijoBojii;15 8 hiijjiii""",
'up':"""2 10 hh;3 10 hhi;4 9 hhhii;5 8 hhhiiii;6 7 hhhhiiiiii;7 7 hhhiiiiiii;8 6 hhhhiiiiiiii;9 6 hhhhiiiiiiii;10 6 hhhiiiiiiiii
11 6 hhhiiiiiiiii;12 6 hhhiiiiiiiii;13 6 hhiiiiiiiiii;14 7 hiiiiiiiii;15 8 iiiiiiii"""}
def cape(rows,lf=.34,df=1.1,hem=()):
    c=C(); c.stamp(mass(rows,t='hij',lf=lf,df=df,hem=False,w=AW,h=AH),0,0)
    o=C(); o.p={(x+O4,y):v for (x,y),v in c.p.items() if (x,y) not in hem}
    return o
def bow_v(x,y0,y1,pull=None,bulge=4,s=1,string=True):
    """upright bow, belly at x; string straight, or pulled back to the point pull"""
    c=C(); m=(y0+y1)/2; H=(y1-y0)/2; x+=O4
    f=lambda y:x-round(bulge*abs((y-m)/H)**1.7)
    tips=[(f(y0)-1,y0),(f(y1)-1,y1)]
    if not string: pass
    elif pull:
        for a,b in tips: c.stamp(limb([(a,b),(pull[0]+O4,pull[1])],'q',AW,AH,1))
    else:
        for y in range(y0,y1+1): c.put(tips[0][0],y,'q')
    for y in range(y0,y1+1):
        c.put(f(y),y,'u')
        if abs(y-m)<H*.55: c.put(f(y)-1,y,'v')
        if y in(y0,y1): c.put(f(y)-1,y,'u')
    return c
def arrow_h(x0,x1,y):
    c=C()
    for x in range(x0,x1): c.put(x+O4,y,'l')
    c.put(x1-1+O4,y-1,'k'); c.put(x1-1+O4,y+1,'k'); c.put(x1+O4,y,'l')
    return c
def hnd(x,y,t='BK'):
    c=C()
    for a in(0,1):
        for b in(0,1): c.put(x+O4+a,y+b,t[a])
    return c
def quiver(x,y):
    c=C()
    for a in range(3):
        for b in range(7): c.put(x+O4+a,y+b,'w' if a<2 else 'n')
        c.put(x+O4+a,y-1,'l' if a%2==0 else 'k'); c.put(x+O4+a,y-2,'l' if a%2==0 else 'k')
    c.put(x+O4,y+2,'g'); c.put(x+O4+1,y+2,'g')
    return c
LEGF={0:([(9,24),(8,27),(8,30)],[(14,24),(14,28)]),1:([(9,24),(8,27),(8,30)],[(13,24),(14,27),(14,30)]),2:([(8,24),(8,28)],[(13,24),(14,27),(14,30)]),3:([(8,25),(6,27),(6,30)],[(14,25),(16,27),(16,30)])}
LEGS={0:([(10,24),(7,27),(5,29)],[(12,24),(14,27),(14,30)]),1:([(10,24),(9,27),(9,30)],[(11,24),(12,27),(11,30)]),2:([(11,24),(13,27),(14,29)],[(10,24),(9,27),(8,30)]),3:([(9,25),(6,27),(5,30)],[(12,25),(15,27),(15,30)])}
def ft(c,p,d,t):
    x,y=p[-1]; y=30 if y>=29 else 29
    for a in(range(-1,3) if d!='right' else range(0,4)): c.put(x+O4+a,y,t[0] if a<1 else t[1])
def arch_(d,k):
    c=C(); st=lambda o,dx=0,dy=0: c.stamp(o,dx,dy,line=True); act=k==3; dy={0:1,1:0,2:1,3:1}[k]; sw={0:-1,1:0,2:1,3:0}[k]
    if d=='right':
        rows=RR('15:8-14 16:7-14 17:6-14 18:6-13 19:5-13 20:5-12 21:4-12 22:4-11 23:3-11 24:3-10 25:2-10 26:2-9') if act else RR('15:8-14 16:7-14 17-19:6-13 20-22:5-12 23-25:5-11 26:5-10')
        cp=cape([(y,a-(sw if y>22 and k!=3 else 0),b) for y,a,b in rows],hem=[(4,26),(7,26)] if act else [(7,26)])
        a,b=LEGS[k]
        for p,t in((a,'KD'),(b,'BK')): st(LL(p,t)); ft(c,p,d,t)
        c.stamp(TO['right'],O4,dy)
        if not act:
            st(cp,0,dy); st(bow_v(18+sw,13,28,bulge=3)); st(GG(HOOD['right']),0,dy)
            st(LL([(11,17),(12,20),(16+sw,21)]),0,dy)
        else:
            st(cp,0,dy); st(GG(HOOD['right']),0,dy)
            c.stamp(bow_v(22,7,29,pull=(14,18),bulge=5)); st(bow_v(22,7,29,bulge=5,string=False)); st(arrow_h(14,26,18))
            st(LL([(12,19),(20,19)])); st(hnd(20,18))
            st(LL([(10,18),(7,19)],'BK')); st(LL([(8,18),(13,17)],'BK')); 
            for y in(12,13): c.put(15+O4,y,'r')
    if d=='down':
        cp=cape(RR('15:7-16 16:6-17 17-19:5-18 20-22:3-20 23-26:2-21'),hem=[(2,26),(5,26),(18,26),(21,26)])
        st(cp,0,dy)
        for p,t in zip(LEGF[k],('BK','KD')): st(LL(p,t)); ft(c,p,d,t)
        st(GG(TO['down'] and ''),0,0); q=C(); q.stamp(TO['down'],O4,0); st(q,0,dy); st(cape(RR('15:8-15 16:6-17 17:6-17 18:6-9 18:14-17')),0,dy)
        if not act:
            s2={0:1,1:0,2:-1}[k]
            st(bow_v(21,12-s2,27-s2,bulge=3)); st(LL([(6,16),(5,19),(4,22+s2)]),0,dy); st(LL([(16,16),(18,18),(19,20-s2)],'KD'),0,dy); st(GG(HOOD[d]),0,dy)
        else:
            st(GG(HOOD[d]),0,dy+1)
            b=C(); m=11.5
            for x in range(1,23):
                y=25-round(4*abs((x-m)/10.5)**1.7); b.put(x+O4,y,'u')
                if abs(x-m)<6: b.put(x+O4,y-1,'v')
            for e in(): b.stamp(limb(P4([(e,20),(11 if e==1 else 12,18)]),'q',AW,AH,1))
            for e in(1,22): c.stamp(limb(P4([(e,20),(11 if e==1 else 12,18)]),'q',AW,AH,1))
            st(b)
            ar=C()
            for y in range(18,26): ar.put(11+O4,y,'g'); ar.put(12+O4,y,'w')
            for x,y in((10,25),(10,26),(11,26),(11,27),(11,28)): ar.put(x+O4,y,'l'); ar.put(23-x+O4,y,'k'); st(ar)
            st(LL([(6,18),(5,21),(9,23)])); st(hnd(9,23)); st(LL([(16,18),(18,20)],'KD')); st(LL([(17,20),(12,18)],'KD')); 
            for x in(10,14):
                for y in(13,14): c.put(x+O4,y,'r')
    if d=='up':
        if act:
            b=C(); m=11.5
            for x in range(0,24):
                y=8+round(6*abs((x-m)/11.5)**1.7); b.put(x+O4,y,'u')
                if abs(x-m)<8: b.put(x+O4,y+1,'v')
            for e in(0,23): b.stamp(limb(P4([(e,15),(11 if e==0 else 12,18)]),'q',AW,AH,1))
            for y in range(4,18): b.put(11+O4,y,'g'); b.put(12+O4,y,'w')
            for x,y in((10,4),(10,3),(11,3),(11,2),(11,1)): b.put(x+O4,y,'l'); b.put(23-x+O4,y,'k')
            st(b); st(LL([(6,18),(4,15),(5,13)])); st(LL([(16,18),(19,18)],'KD'))
        else:
            s2={0:1,1:0,2:-1}[k]; st(bow_v(2,12-s2,27-s2,bulge=-3)); st(LL([(6,16),(4,19),(3,20-s2)]),0,dy); st(LL([(16,16),(17,19),(18,22+s2)],'KD'),0,dy)
        for p,t in zip(LEGF[k],('BK','KD')): st(LL(p,t)); ft(c,p,d,t)
        st(cape(RR('15:7-16 16:6-17 17-19:6-17 20-23:5-18 24-26:4-19'),hem=[(5,26),(9,26),(10,26),(14,26),(17,26),(18,26)]),0,dy)
        st(quiver(13,17),0,dy)
        st(GG(HOOD[d]),0,dy+(4 if act else 0))
    return tidy(c,keep='oerlkuq')
def arch(d,k): return arch_('right',k).mirror().outlined() if d=='left' else arch_(d,k).outlined()
def archframes(): return [[arch(d,k) for k in range(4)] for d in DIRS]
