"""Small skeleton with a huge skull bomb. Cells 32x32: step, stand, other step, bomb held up (about to blow); rows down, left, right, up. Fall: 5 cells of 24x32."""
from archer import *
SB={'right':"0 2 BLBB;1 1 BLLBBK;2 0 BLLBBBBK;3 0 BLBBBBBK;4 0 BBBBooBo;5 0 KBBKooKo;6 1 KBKBBBK;7 3 KBoBo",
'down':"0 2 BLBK;1 1 BLLBBK;2 0 BLLBBBKK;3 0 BLBBBBKK;4 0 BooBKooK;5 0 BooBKooK;6 1 KBooKK;7 2 BoKo",
'up':"0 2 BLBK;1 1 BLLBBK;2 0 BLLBBBKK;3 0 BLBBBBKK;4 0 BBBBBKKK;5 0 BBBBBKKK;6 1 KBKKKD;7 2 KKKD"}
# the bomb: an iron skull, cold light in the eyes (x = eye light, y = its core)
PAL.update(x='c8e67a',y='f3ead6',z='6f9c3a')
BO={'down':"0 3 DDDDNN;1 1 DDKKDDDNNN;2 0 DDKBKDDDDNNN;3 0 DKBKDDDDDNNN;4 0 DKKDDDDDDNNN;5 0 DxxxDDDxxxNN;6 0 DxyxDDDxyxNN;7 0 DDxDDooDxNNN;8 1 DDDDooNNNN;9 2 DoDoDoNN;10 2 DoDoNoNN",
'right':"0 3 DDDDNN;1 1 DDKKDDDNNN;2 0 DDKBKDDDDNNN;3 0 DKBKDDDDDNNN;4 0 DKKDDDDDDNNN;5 0 DDDDDDxxxNxx;6 0 DDDDDDxyxNxy;7 0 DDDDDDDxNooN;8 1 DDDDDNNNooN;9 4 DNDoDoNo;10 5 DNoDoNo",
'up':"0 3 DDDDNN;1 1 DDKKDDDNNN;2 0 DDKBKDDDDNNN;3 0 DKBKDDDDDNNN;4 0 DKKDDDDDDNNN;5 0 DDDDDDDDDNNN;6 0 DDDDDDDDDNNN;7 0 DDDDDDDDNNNN;8 1 DDDDDDNNNN;9 2 DDDDDNNN;10 2 DDDDNNNN"}
def at(t,x,y): c=C(); c.stamp(G(t,32,32),x+O4,y); return c
def spark(x,y,n):
    """n 0,1 two small flickers, 2 the big one just before the blast"""
    c=C(); x+=O4; P=lambda l,t:[c.put(x+a,y+b,t) for a,b in l]
    if n==0: P([(0,0),(1,0),(0,1),(1,1)],'y'); P([(0,-1),(2,0),(1,2),(-1,1)],'x')
    if n==1: P([(0,0),(1,0),(0,1),(1,1)],'y'); P([(1,-1),(2,1),(0,2),(-1,0)],'x')
    if n==2: P([(a,b) for a in(0,1) for b in(-1,0,1,2)]+[(-1,0),(-1,1),(2,0),(2,1)],'y'); P([(-1,-1),(2,-1),(-1,2),(2,2),(0,-2),(1,-2),(0,3),(1,3),(-2,0),(-2,1),(3,0),(3,1)],'x')
    return c
def fuse(pts): return limb(P4(pts),'g',AW,AH,1)
BL={'f':{0:([(9,25),(7,27),(7,30)],[(14,25),(15,28)]),1:([(9,25),(8,28),(8,30)],[(13,25),(14,28),(14,30)]),2:([(8,25),(7,28)],[(13,25),(15,27),(15,30)]),3:([(8,26),(5,27),(4,30)],[(14,26),(17,27),(18,30)])},
 's':{0:([(9,24),(5,26),(3,28)],[(10,24),(14,26),(14,30)]),1:([(8,24),(7,27),(6,30)],[(10,24),(11,27),(10,30)]),2:([(10,24),(13,26),(16,28)],[(8,24),(7,27),(5,30)]),3:([(8,26),(5,27),(4,30)],[(12,26),(16,27),(16,30)])}}
def bomb_(d,k):
    c=C(); st=lambda o,dx=0,dy=0: c.stamp(o,dx,dy,line=True); act=k==3; dy={0:1,1:0,2:1,3:0}[k]; n={0:0,1:1,2:0,3:2}[k]
    def legs(key,ts):
        for p,t in zip(BL[key][k],ts): st(LL(p,t)); ft(c,p,'right' if key=='s' else d,t)
    if d=='right':
        legs('s',('KD','BK'))
        if not act:
            st(at("0 1 BBBK;1 0 BBKKKK;2 0 BoKoKo;3 0 BBKKKK;4 0 BoKoKo;5 1 BBKK;6 2 BK;7 1 BBKKD;8 1 BKKD",5,15),0,dy)
            st(LL([(13,22),(18,24)],'KD'),0,dy)
            st(at(BO[d],9,13),0,dy); st(fuse([(17,12),(18,10)]),0,dy); st(spark(19,8,n),0,dy)
            st(at(SB[d],5,7),0,dy); st(LL([(7,17),(9,21),(13,21)]),0,dy); st(hnd(14,21),0,dy)
        else:
            st(at("0 0 BBKKK;1 0 BoKoK;2 1 BKKK;3 1 BKKD",8,23)); st(LL([(13,22),(17,18),(16,15)],'KD'))
            st(at(BO[d],6,3)); st(at(SB[d],8,15)); st(LL([(8,22),(5,19),(7,14)])); st(fuse([(16,4),(18,3)])); st(spark(20,2,n))
    else:
        if d=='down':
            legs('f',('BK','KD'))
            if not act:
                st(at("0 0 BBBBKKKK;1 1 BBBKKK;2 1 BBBKKD;3 1 BBKKKD;4 1 BBKKKD;5 1 BBKKKD;6 1 BBKKKD;7 1 BBKKKD;8 1 BBKKKD;9 0 BBBKKKD",8,15),0,dy)
                st(at(BO[d],6,14),0,dy); st(fuse([(16,13),(18,11)]),0,dy); st(spark(19,9,n),0,dy)
                st(LL([(5,15),(3,18),(4,21)]),0,dy); st(hnd(6,21),0,dy); st(LL([(17,15),(19,18),(18,21)],'KD'),0,dy); st(hnd(16,21,'KD'),0,dy)
                st(at(SB[d],8,6),0,dy)
            else:
                st(at("0 0 BBBBKKKK;1 1 ooBKoo;2 1 BBBKKD;3 0 BBooDoD",8,23))
                st(at(BO[d],6,3)); st(at(SB[d],8,15)); st(fuse([(17,4),(18,3)])); st(spark(20,2,n))
                st(LL([(6,22),(3,19),(5,13)])); st(LL([(16,22),(19,19),(17,13)],'KD'))
        else:
            if not act:
                st(at(BO[d],0,12),0,dy); st(fuse([(3,11),(2,9)]),0,dy); st(spark(1,7,n),0,dy)
                legs('f',('BK','KD')); q=C(); q.stamp(TO['up'],O4,1); st(q,0,dy)
                st(LL([(6,17),(4,20),(2,20)]),0,dy); st(hnd(1,20),0,dy); st(LL([(16,17),(18,19),(18,21)],'KD'),0,dy); st(at(SB[d],8,7),0,dy)
            else:
                legs('f',('BK','KD')); st(at("0 0 BBBBKKKK;1 1 BoBKoD;2 1 BBBKKD;3 0 BBKooKD",8,23))
                st(at(BO[d],6,3)); st(fuse([(17,4),(18,3)])); st(spark(20,2,n)); st(at(SB[d],8,15))
                st(LL([(6,22),(3,19),(5,13)])); st(LL([(16,22),(19,19),(17,13)],'KD'))
    return tidy(c,keep='oerlkuqgxyz')
def bomb(d,k): return bomb_('right',k).mirror().outlined() if d=='left' else bomb_(d,k).outlined()
def bombframes(): return [[bomb(d,k) for k in range(4)] for d in DIRS]

def to24(c,dim=None):
    o=Cv(24,32); o.p={(x-O4,y):v for (x,y),v in c.p.items() if 1<=x-O4<=22 and 1<=y<=30}
    o=tidy(o,keep='oerlkuqgxyz').outlined(); return o.remap(dim) if dim else o
DIMA={'L':'B','B':'K','K':'D','D':'N','N':'n','l':'K','k':'D','h':'i','u':'v','q':'D','x':'D','y':'D','g':'w','w':'n'}
def lying(y,x0,x1):
    c=C(); m=(x0+x1)/2
    for x in range(x0,x1+1): c.put(x+O4,y-round(3*(1-abs((x-m)/((x1-x0)/2))**2)),'u')
    return c
def bn(c,pts,t='BK'):
    l=LL(pts,t)
    for x,y in(pts[0],pts[-1]): l.put(x-1+O4,y,t[0]); l.put(x+2+O4,y,t[1])
    c.stamp(l,line=True)
def heap(rows,hem=()): return cape(RR(rows),lf=.4,hem=hem)
def archfall(k):
    c=C(); st=lambda o,dx=0,dy=0: c.stamp(o,dx,dy,line=True); T_=C(); T_.stamp(TO['down'],O4,0)
    if k==0:
        st(heap('15:8-17 16:6-18 17-20:5-19 21-24:4-18 25:5-17'))
        for p,t in(([(9,24),(8,27),(8,30)],'BK'),([(13,24),(15,27),(15,30)],'KD')): st(LL(p,t)); ft(c,p,'down',t)
        st(T_); st(LL([(6,16),(3,18),(2,14)])); st(LL([(16,16),(19,18),(20,14)],'KD')); st(GG(HOOD['down']),1,-1)
    if k==1:
        st(heap('20:7-16 21:5-18 22-25:4-19 26:3-19 27:3-18')); st(LL([(8,26),(5,28),(6,30)])); st(LL([(14,26),(17,28),(16,30)],'KD'))
        st(T_,-1,5); bn(c,[(2,17),(2,22)]); bn(c,[(20,20),(20,25)],'KD'); st(GG(HOOD['down']),3,5)
    if k==2:
        st(lying(30,1,14)); st(heap('24:4-11 25:3-14 26:2-16 27-28:2-18 29-30:3-20')); bn(c,[(5,22),(8,26)]); st(GG(HOOD['right']),3,14)
    if k>=3:
        st(heap('26:6-12 27:4-15 28:3-18 29-30:2-21') if k==3 else heap('27:6-12 28:4-16 29-30:2-21'))
        if k==3: bn(c,[(5,24),(8,28)])
        else: bn(c,[(5,28),(9,28)])
        q=C(); q.p={(x,y):v for (x,y),v in GG(HOOD['right']).p.items() if y>=(4 if k==3 else 6)}
        if k==4:
            for x in(11,12,13): q.p.pop((x+O4-1,6),None)
        st(q,4,15 if k==3 else 17)
        b=C()
        for x in range(1,13): b.put(x+O4,30-round(2*(1-abs((x-6.5)/5.5)**2)),'u')
        st(b)
    return to24(c,DIMA if k==4 else None)
def bombfall(k):
    c=C(); st=lambda o,dx=0,dy=0: c.stamp(o,dx,dy,line=True); T_=C(); T_.stamp(TO['down'],O4,0)
    dead={'x':'o','y':'o'}; B=lambda d,x,y,off=True: at(BO[d],x,y).remap(dead if off else {})
    if k==0:
        for p,t in(([(9,25),(8,28),(8,30)],'BK'),([(13,25),(15,28),(15,30)],'KD')): st(LL(p,t)); ft(c,p,'down',t)
        st(T_,0,1); st(B('down',5,17,False)); st(fuse([(15,16),(17,14)])); st(spark(18,12,0)); st(LL([(6,16),(3,17),(2,12)])); st(LL([(16,16),(19,17),(20,12)],'KD')); st(at(SB['down'],9,5))
    if k==1:
        st(LL([(6,26),(3,28),(3,30)])); st(T_,-3,5); bn(c,[(2,17),(2,22)]); st(B('down',9,19)); st(fuse([(18,18),(20,16)])); bn(c,[(18,11),(20,15)],'KD'); st(at(SB['down'],5,11))
    if k==2:
        bn(c,[(2,28),(7,28)]); q=C(); q.p={(x,y+8):v for (x,y),v in T_.p.items() if y<23}; st(q,-4,0); st(B('right',11,20)); st(fuse([(19,19),(20,18)])); st(at(SB['right'],3,18))
    if k>=3:
        bn(c,[(2,30),(7,30)]); bn(c,[(6,26),(9,28)]) if k==3 else bn(c,[(5,28),(9,28)]); b=B('right',11,20)
        if k==4: b.p={(x,y+(3 if y<27 else 0)):v for (x,y),v in b.p.items() if y<24 or y>=27}
        st(b); st(at(SB['right'],1,22)) if k==3 else st(at(SB['right'],2,22))
    return to24(c,DIMA if k==4 else None)
