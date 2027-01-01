from kit import *
H={}
H['you']=dict(
 down=G("""1 14 32;2 12 3322;3 11 33221;4 11 3322;5 10 33222;6 10 332221;7 9 3332221;8 8 33332221
 9 8 gggggggg;10 4 3333333332222221;11 4 2222222222221111;12 7 2oooooooo1;13 7 2ooeooeoo1;14 7 2ooeooeoo1;15 8 2oooooo1"""),
 right=G("""1 5 32;2 6 3322;3 7 33222;4 8 33222;5 8 333222;6 8 333222;7 8 3332221;8 8 33332221
 9 8 gggggggg;10 4 3333333332222221;11 4 2222222222221111;12 7 33221ooooo;13 7 33221ooeoo;14 7 33221ooeoo;15 8 2221ooo1"""),
 up=G("""1 9 32;2 9 3322;3 9 33221;4 10 3322;5 9 33222;6 9 332221;7 9 3332221;8 8 33332221
 9 8 gggggggg;10 4 3333333332222221;11 4 2222222222221111;12 7 3332222211;13 7 3332222211;14 7 3322222111;15 8 22221111"""))
fl="""1 13 3;2 12 33;3 11 333;4 8 3;4 11 3332;5 8 3;5 10 33e32;6 8 333ee322;7 8 33333322
8 7 1111111111;9 6 133332222221"""
H['ember']=dict(
 down=G(fl+""";10 6 333311113221;11 6 333oooooo321;12 6 333oeooeo321;13 6 333oeooeo321;14 6 332oooooo211;15 7 2221111111"""),
 right=G("""1 5 33;2 6 33;3 7 333;4 7 3332;5 5 3_33e322;6 5 3333ee322;7 7 33333322;8 6 11111111111;9 6 332222222221
 10 6 333333221111;11 6 333332oooooo;12 6 333332ooeooo;13 6 333322ooeooo;14 6 333222ooooo1;15 7 2222111111"""),
 up=G(fl+""";10 6 333333222211;11 6 333333222211;12 6 333333222211;13 6 333332222111;14 6 333322221111;15 7 2221111111"""))
hat="""3 11 32;4 11 32;5 9 333222;6 8 33332222;7 7 3333322221;8 7 gggggggggg;9 4 3333333332222221;10 2 33333333332222222211;11 2 22222222222222221111;12 4 1111111111111111"""
H['brook']=dict(
 down=G(hat+""";13 7 2ooeooeoo1;14 7 2ooeooeoo1;15 8 2oooooo1"""),
 right=G(hat+""";13 7 33221ooeoo;14 7 33221ooeoo;15 8 2221ooo1"""),
 up=G(hat+""";13 7 3332222211;14 7 3322222111;15 8 22221111"""))
horn="""1 3 L;1 20 B;2 3 LB;2 19 BB;3 3 LB;3 19 BK;4 3 LBB;4 18 BBK;5 4 LBB;5 17 BBK;6 5 BB3333333221BK;7 6 K3333333221K;8 7 3333333221;9 7 gggggggggg"""
H['flint']=dict(
 down=G(horn+""";10 7 3333333221;11 7 3oooooooo2;12 7 3oeeooeeo2;13 7 3333oo3221;14 7 3333oo3221;15 7 2222oo2111"""),
 right=G(horn+""";10 7 3333333221;11 7 33332ooooo;12 7 33332oeeoo;13 7 333332o322;14 7 333322o322;15 7 2222111111"""),
 up=G(horn+""";10 7 3333333221;11 7 3333333221;12 7 3333333221;13 7 3333332221;14 7 3333322211;15 7 2222211111"""))
def R(a): # list of 'y0-y1:x0-x1'
    out=[]
    for t in a.split():
        y,x=t.split(':'); y=y.split('-'); x0,x1=x.split('-')
        for k in range(int(y[0]),int(y[-1])+1): out.append((k,int(x0),int(x1)))
    return out
def body(who,d,cast,sway):
    side=d in('right','left')
    c=Cv()
    if who=='you':
        tor=R('16:8-15 17-18:7-16 19-21:7-16 22:7-16'); sk=R('22:7-16 23:6-17 24:6-17 25-26:5-18 27-28:4-19') 
        if side: tor=R('16:8-14 17-22:8-15'); sk=R('22:7-15 23:7-16 24-25:6-16 26:5-17 27-28:5-17')
        if cast: sk=R('22:7-16 23:6-18 24:5-20 25:5-21 26:4-22 27:4-22 28:4-13') if not side else R('22:6-15 23:5-16 24:3-16 25:2-16 26:1-16 27:1-16 28:6-16')
        folds=[(10,23,28),(14,24,28)]
    if who=='ember':
        tor=R('16:9-14 17-19:8-15 20-21:9-14'); sk=R('22:8-15 23:7-16 24:7-16 25:6-17 26:5-18 27:5-18 28:4-19')
        if side: tor=R('16:9-14 17-21:9-14'); sk=R('22:8-14 23:7-15 24:7-15 25:6-16 26:5-16 27:4-17 28:3-17')
        if cast: sk=R('22:8-15 23:7-17 24:6-19 25:5-21 26:4-22 27:3-20 28:3-12') if not side else R('22:7-14 23:5-15 24:3-15 25:1-15 26:2-16 27:5-16 28:7-16')
        folds=[(9,24,28),(13,25,28)]
    if who=='brook':
        tor=R('16:8-15 17:7-16 18:6-17 19-20:5-18 21-22:5-18'); sk=R('23-24:4-19 25-26:4-19 27:4-19 28:5-18')
        if side: tor=R('16:8-15 17:7-15 18-19:6-16 20-22:6-16'); sk=R('23-25:5-17 26-27:5-17 28:6-16')
        if cast: sk=R('23:4-20 24:4-21 25:4-22 26:4-22 27:5-21 28:5-14') if not side else R('23:4-17 24:2-17 25:1-17 26:1-17 27:2-16 28:6-16')
        folds=[(11,19,28),(12,19,28)] if d!='right' and d!='left' else [(13,20,28)]
    if who=='flint':
        tor=R('16:7-16 17-21:6-17'); sk=R('22-27:6-17')
        if side: tor=R('16:7-16 17-20:5-17 21:6-17'); sk=R('22-27:6-17')
        if cast: sk=R('22:6-17 23:6-19 24:5-21 25:5-21 26:5-21 27:5-10') if not side else R('22:6-16 23:4-16 24:2-16 25:2-16 26:3-16 27:8-16')
        folds=[(11,23,27),(12,23,27)]
    mx=lambda rs:[(y,23-b,23-a) for y,a,b in rs] if d=='left' else [(y,23-b,23-a) for y,a,b in rs] if (d=='up' and cast) else rs
    if d in('left',) or (d=='up' and cast): folds=[(23-x,a,b) for x,a,b in folds]
    sk2=[(y,a+(sway if y>=26 else 0),b+(sway if y>=26 else 0)) for y,a,b in mx(sk)]
    lf={'you':.38,'ember':.62,'brook':.5,'flint':.74}[who]
    c.stamp(mass(sk2,lf=lf,df=.86,folds=folds))
    c.stamp(mass(mx(tor),lf=lf,df=.86,hem=False))
    # trim
    f=(lambda x:23-x) if d=='left' else (lambda x:x)
    def line(y,a,b,ch):
        for x in range(a,b+1):
            if (f(x),y) in c.p: c.p[(f(x),y)]=ch
    if who=='you':
        line(16,0,23,'g')
        if not side: line(22,0,23,'g')
    if who=='ember':
        line(21,0,23,'1'); line(16,0,23,'1')
        if not side and d=='down': line(21,11,12,'g')
    if who=='brook':
        line(16,0,23,'1')
        if d=='down': line(17,11,12,'g'); line(18,11,12,'g')
    if who=='flint':
        line(22,0,23,'w'); line(16,0,23,'1')
        if d=='down': line(22,11,12,'g')
        if side: line(22,15,16,'g')
    return c
def sleeve(pts,th=3):
    c=Cv()
    n=len(pts)
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        k=max(abs(x1-x0),abs(y1-y0),1)
        for i in range(k+1):
            x=round(x0+(x1-x0)*i/k); y=round(y0+(y1-y0)*i/k)
            for a in range(th):
                for b in range(2): c.put(x+a,y+b,'3' if a==0 or (b==0 and a==1 and th>3) else '1' if a==th-1 else '2')
    x,y=pts[-1]
    return c,(x,y)
def flare(c,x,y,d):
    # the wide end of the sleeve hangs away from the raised wrist, towards the body
    s=1 if x<12 else -1
    for k,n in enumerate((1,2,2,1)):
        for a in range(n):
            X=x+2+1+a if s>0 else x-1-a
            c.put(X,y+k,'1' if s>0 else '3')
def hand(c,x,y,up):
    # cuff then a light fist of 3x2
    for a in range(3):
        c.put(x+a,y+(2 if up else -1),'g')
        for b in range(2): c.put(x+a,y+b,'3' if a<2 else '2')
    return c
def feet(d,col,who):
    c=Cv(); t='w' if who in('flint','you') else '1'
    def boot(x,y,n=3):
        for a in range(n):
            for b in range(y,31): c.put(x+a,b,t)
    if d in('down','up'):
        L,Rr=(7,14) if who!='flint' else (7,13); n=3 if who!='flint' else 4
        if col==0: boot(L,29,n); 
        if col==0: [c.put(Rr+a,29,t) for a in range(n)]
        if col==2: boot(Rr,29,n); [c.put(L+a,29,t) for a in range(n)]
        if col in(1,): boot(L,28,n); boot(Rr,28,n)
        if col==3: boot(L-2,28,n); boot(Rr+1,28,n)
    else:
        if col==0: boot(5,29,4); boot(13,29,4)
        if col==1: boot(9,28,5)
        if col==2: boot(10,29,5); [c.put(6+a,29,t) for a in range(3)]
        if col==3: boot(5,28,4); boot(13,28,5)
        if d=='left': c=c.mirror(False)
    return c
def mage(who,d,col):
    cast=col==3; dy={0:1,1:0,2:1,3:0}[col]; sway={0:-1,1:0,2:1,3:0}[col]
    if who=='flint' : sway=0
    if d=='left': sway=-sway
    c=Cv(); c.stamp(feet(d,col,who))
    b=body(who,d,cast,sway)
    if dy: # keep the hem at its height, drop shoulders by 1
        b2=Cv(); b2.p={(x,y+1):v for (x,y),v in b.p.items() if y<28}
        b=b2
    c.stamp(b)
    hd=H[who]['right'].mirror() if d=='left' else H[who][d]
    if who=='flint' and d=='left':  # the horns are symmetrical: keep the lit one on the left
        for k,v in H[who]['right'].p.items():
            if v in 'LBK' and k in hd.p: hd.p[k]=v
    side=d in('right','left')
    w=4 if who=='flint' else 3
    arms=[]
    if not cast:
        sw={0:(1,-1),1:(0,0),2:(-1,1),3:(0,0)}[col]
        if not side:
            lx,rx={'you':(5,16),'ember':(6,15),'brook':(None,None),'flint':(4,16)}[who]
            if lx is not None:
                for x,o in((lx,sw[0]),(rx,sw[1])):
                    a,(hx,hy)=sleeve([(x+(1 if x<12 else 0)*(who!='flint'),17),(x,18),(x,21+o)],w)
                    for k in range(w): a.put(hx+k,hy+2,'3' if k<w-1 else '2') if who!='flint' else a.put(hx+k,hy+2,'g')
                    if who=='flint':
                        for k in range(w): a.put(hx+k,hy+3,'3' if k<2 else '2')
                    arms.append(a)
        elif who!='brook':
            X=10 if d=='right' else 11
            s=1 if d=='right' else -1
            a,(hx,hy)=sleeve([(X,17),(X,18),(X+s*(sw[0]*2),21)],w)
            for k in range(w): a.put(hx+k,hy+2,'g' if who=='flint' else '3')
            arms.append(a)
        for a in arms: c.stamp(a,0,dy,line=True)
        c.stamp(hd,0,dy,line=True)
    else:
        c.stamp(hd,(0 if who!='flint' else 1 if d in('down','left') else -1),1 if who!='flint' else 2,line=True)
        if d=='down': up=[(5,17),(2,13),(1,6)]; lo=[(16,17),(19,20)]
        if d=='up': up=[(16,17),(19,13),(20,6)]; lo=[(5,17),(2,20)]
        if d=='right': up=[(11,18),(18,16),(20,6)]; lo=None
        if d=='left': up=[(10,18),(3,16),(1,6)]; lo=None
        if who=='flint' and not side: up=[(up[0][0],18),(up[1][0]-(0 if d=='up' else 1),15),(1 if d=="down" else 20,6)]
        if lo:
            a,(hx,hy)=sleeve(lo,3); 
            for k in range(3): a.put(hx+k,hy+2,'3')
            c.stamp(a,0,0,line=True)
        a,(hx,hy)=sleeve(up[:2],4); a2,(hx,hy)=sleeve(up[1:],3); a.stamp(a2); flare(a,hx,hy+2,d); hand(a,hx,hy-2,True)
        c.stamp(a,0,0,line=True)
    return c.outlined()
DIRS=['down','left','right','up']
def frames(who): return [[mage(who,d,k) for k in range(4)] for d in DIRS]
WHO=['you','ember','brook','flint']
