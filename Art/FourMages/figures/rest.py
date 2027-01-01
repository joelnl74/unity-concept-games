from enemies import *; from mages import *
DIM={'H':'B','L':'B','B':'K','K':'D','D':'N','N':'n','w':'N','e':'B'}
SKS=lambda: G("""24 12 BLBBK;25 11 BLLBBKK;26 11 BBBooKo;27 11 KBBooKo;28 12 KBoBoK""")
def bone(c,pts,t='BK',w=24,h=32): 
    l=limb(pts,t,w,h)
    for x,y in(pts[0],pts[-1]): l.put(x-1,y,t[0]); l.put(x+2,y,t[1])
    c.stamp(l,line=True)
def skelfall(k):
    c=Cv(); L=lambda p,t='BK': c.stamp(limb(p,t),line=True)
    if k==0:
        L([(9,24),(8,27),(8,30)]); L([(13,24),(14,27),(14,30)],'KD'); foot(c,8,'down'); foot(c,14,'down',True)
        c.stamp(TO['down'],0,0); L([(6,16),(3,18),(2,15)]); L([(16,16),(19,18),(20,15)],'KD')
        c.stamp(SK['down'],2,-2,line=True)
    if k==1:
        L([(8,26),(5,28),(6,30)]); L([(14,26),(17,28),(16,30)],'KD')
        c.stamp(TO['down'],-1,5); bone(c,[(3,17),(3,22)]); bone(c,[(19,20),(19,25)],'KD')
        c.stamp(SK['down'],4,2,line=True)
    if k==2:
        bone(c,[(3,25),(3,29)]); L([(5,29),(9,29)]); L([(15,29),(19,29)],'KD')
        t=Cv(); t.p={(x,y+9):v for (x,y),v in TO['down'].p.items() if y<22}
        c.stamp(t,-2,0,line=True); c.stamp(SK['right'],4,11,line=True)
    if k>=3:
        h=G("""26 5 BBKK;27 4 BBoBBKKK;28 3 BBKoKBBoKKKKKKD;29 3 KKoBBKKKoDKKKKKKD;30 2 BBBKKoKBBKKKoKKDDDD""")
        if k==3:
            c.stamp(h); bone(c,[(6,23),(8,27)]); c.stamp(SK['right'],5,13,line=True)
        else: c.stamp(h); c.stamp(SKS(),1,0,line=True)
    c=c.outlined()
    return c.remap(DIM) if k==4 else c
def runfall(k):
    c=Cv(); L=lambda p,t='B',th=1: c.stamp(limb(p,t,th=th),line=True)
    if k==0:
        L([(9,24),(7,27),(6,30)]); L([(14,24),(16,27),(17,30)],'K')
        c.stamp(rag(RR('10:9-14 11:7-16 12:6-17 13-16:6-17 17-20:7-16 21-22:8-15 23:8-14'),hem=False))
        L([(6,15),(3,17),(2,12)]); L([(17,15),(20,17),(21,12)],'K'); c.stamp(RS['down'],1,-3,line=True)
    if k==1:
        L([(8,26),(5,28),(4,30)]); L([(15,26),(18,28),(19,30)],'K')
        c.stamp(rag(RR('16:8-14 17:6-16 18-22:5-17 23-25:6-16 26:7-15'),hem=False),line=True)
        bone(c,[(2,18),(2,22)]); bone(c,[(20,19),(20,24)],'KD'); c.stamp(RS['down'],3,1,line=True)
    if k==2:
        L([(3,28),(3,30)]); L([(19,28),(20,30)],'K')
        c.stamp(rag(RR('22:7-13 23:5-15 24-25:4-17 26-28:3-18 29-30:3-19'),hem=False),line=True); c.stamp(RS['right'],0,9,line=True)
    if k==3:
        c.stamp(rag(RR('25:6-11 26:4-14 27:3-17 28-29:2-19 30:2-20'),hem=False)); bone(c,[(5,24),(7,28)]); c.stamp(RS['right'],0,11,line=True)
    if k==4:
        c.stamp(rag(RR('27:5-11 28:3-16 29:2-19 30:2-20'),hem=False)); c.stamp(limb([(4,29),(9,29)],'BK'),line=True)
        c.stamp(G("25 14 BLBK;26 13 BLBBKK;27 13 BBBooK;28 13 KBBooK;29 14 KBoB"),line=True)
    c=c.outlined(); return c.remap(DIM) if k==4 else c
def brutefall(k):
    c=Cv(BW,BH); st=lambda m,dx=0,dy=0: c.stamp(m,dx,dy,line=True)
    lp=M(RR('14:6-10 15:4-12 16:3-13 17-19:2-13 20:2-13 21:3-12 22:4-11')); rp=M(RR('14:29-33 15:27-35 16:26-36 17-19:26-37 20:26-37 21:27-36 22:28-35'),'DDN')
    for x in range(3,13): lp.put(x,20,'B' if x<7 else 'K')
    for x in range(27,37): rp.put(x,20,'K' if x<32 else 'D')
    tor=M(RR('18:13-26 19:11-28 20-25:10-29 26-28:11-28 29-30:12-27 31-33:11-28'))
    for x in range(11,29): tor.put(x,30,'w'); tor.put(x,31,'w')
    for y in range(20,29): tor.put(20,y,'N')
    def leg(x,y0,y1,t): st(M([(y,x,x+6) for y in range(y0,y1+1)],t))
    hc=lambda x,y,t='BK': (lambda f:[f.put(x+a,y+b,t[0] if a<3 else t[1]) for a in range(6) for b in range(4)] and f)(Cv(BW,BH))
    head=BS['down']
    if k==0:
        leg(10,33,46,'KDN'); leg(23,33,46,'DDN'); st(tor); st(thick([(3,20),(1,26)],'KDN',6)); st(hc(1,27)); st(thick([(31,20),(33,26)],'DDN',6)); st(hc(33,27,'KD'))
        st(lp,-1,1); st(rp,1,1); st(head,2,-3)
    if k==1:
        leg(8,38,46,'KDN'); leg(25,38,46,'DDN'); st(tor,0,8); st(hc(2,34)); st(hc(32,36,'KD')); st(lp,-1,10); st(rp,1,7); st(head,4,6)
    if k==2:
        cl=club(3,40,True,15); leg(28,40,46,'DDN')
        t=Cv(BW,BH); t.p={(x,y+17):v for (x,y),v in tor.p.items() if y<30}
        st(t,-2,0); st(lp,0,24); st(rp,0,20); st(BS['right'],1,18); st(hc(14,43))
    if k>=3:
        h=M(RR('38:12-20 39:9-24 40:7-28 41:5-31 42:4-33 43:3-35 44:2-36 45-46:2-37') if k==3 else RR('41:12-20 42:8-27 43:5-32 44:3-35 45-46:2-37'))
        for x in range(12,26): h.put(x,44,'w'); h.put(x,45,'w')
        st(h)
        if k==3: st(lp,1,24); st(rp,0,23); st(BS['right'],0,23); bonepts=[(10,36),(13,42)]
        else:
            l2=M(RR('40:5-10 41:3-12 42-45:2-13 46:3-12')); 
            for x in range(3,13): l2.put(x,44,'B' if x<7 else 'K')
            st(l2)
            hd=Cv(BW,BH); hd.p={(x,y):v for (x,y),v in BS['right'].p.items() if y<=17}; 
            st(hd,2,27); bonepts=[(30,42),(34,44)]
        st(limb(bonepts,'BK',BW,BH)); 
        st(hc(14,43))
        for (x,y) in [q for q in c.p if q[1]>46]: c.p.pop((x,y))
    for (x,y) in [q for q in c.p if q[1]>46]: c.p.pop((x,y))
    c=c.outlined(); return c.remap(DIM) if k==4 else c
PO={'you':"""1 9 32;2 7 3322;3 6 33221;4 5 333221;5 5 3332221;6 4 gggggggg;7 1 33333333222221;8 1 22222222211111;9 3 2oooooooo1;10 3 2ooeooeoo1;11 3 2ooeooeoo1;12 3 2oooooooo1;13 4 2oooooo1;14 4 gggggggg""",
'ember':"""1 9 3;2 8 33;3 5 3;3 7 3332;4 5 333ee32;5 4 11111111;6 3 3333332221;7 2 333333322221;8 2 33oooooooo21;9 2 33ooeooeoo21;10 2 33ooeooeoo21;11 2 32oooooooo11;12 3 2oooooooo1;13 3 2221111111;14 4 33322221""",
'brook':"""1 7 32;2 6 3322;3 5 333222;4 4 33332222;5 3 gggggggggg;6 2 333333222221;7 1 33333332222211;8 1 22222222221111;9 3 1oooooooo1;10 3 2ooeooeoo1;11 3 2ooeooeoo1;12 3 2oooooooo1;13 4 1oooooo1;14 4 33332221""",
'flint':"""1 1 L;1 14 B;2 1 LB;2 13 BK;3 1 LBB;3 12 BBK;4 2 LB33333221BK;5 3 3333333221;6 3 gggggggggg;7 3 3333333221;8 3 3oooooooo2;9 3 3oeeooeeo2;10 3 3333oo3221;11 3 3333oo3221;12 3 3333oo3211;13 3 2222oo1111;14 4 11111111"""}
MK={'Fire':"....F....|...FF....|F..FOF..F|FF.FOOF.F|FFFOOOFFF|FFOOYOOFF|FOOYYYOOF|.FOYYYOF.|..FOOOF..",
'Water':"....C....|....A....|...CAA...|...CAA...|..CCAAA..|..CAAAA..|.CCAAAAa.|.CAAAAaa.|..AAAaa..",
'Storm':"....SSSSS|...SSSS..|..SSSS...|.SSTTTTS.|SSSSTTS..|...STS...|..STS....|..TS.....|.S.......",
'Earth':".........|..EEEEE..|.EEEMMMmm|EEEMMmEMm|EEMMMmEMm|EMMMmEMMm|MMMMmEMmm|MMMmMMmmm|mmmmmmmmm"}
def mark(n):
    c=Cv(11,11)
    for y,r in enumerate(MK[n].split('|')):
        assert len(r)==9,(n,y)
        for x,ch in enumerate(r):
            if ch!='.': c.put(x+1,y+1,ch)
    return c.outlined()
def bar(k):
    c=Cv(11,3)
    for x in range(11):
        for y in range(3): c.put(x,y,'o')
    for x in range(11-k): c.put(x,1,'W')
    return c
FALL={'SkeletonFall':skelfall,'RunnerFall':runfall,'BruteFall':brutefall}
