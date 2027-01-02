"""The sword stroke of the skeleton: raised (held), swing, low follow-through, recover. Cells 40x36, rows down, left, right, up.

Positions are those of the 24x32 walking sheet; T moves them 8 px right and 4 px down, so centre and feet stay the same.
"""
from enemies import *
from clean import tidy
PAL.update(l=PAL['L'],k=PAL['B'])   # blade: letters of its own, so that mirroring keeps the edge bright
SW,SH=40,36; OX,OY=8,4
def T(pts): return [(x+OX,y+OY) for x,y in pts]
def L(pts,t='BK',th=2): return limb(T(pts),t,SW,SH,th)
def blade(x,y,dx,dy,n=10):
    """grip at x,y, blade of n pixels in direction dx,dy. Light upper left edge, dark lower right edge, brown guard"""
    c=Cv(SW,SH); x+=OX; y+=OY; m=max(abs(dx),abs(dy)); ux,uy=dx/m,dy/m; flat=abs(dx)>=abs(dy)
    for k in range(1,n+1):
        px,py=round(x+ux*k),round(y+uy*k)
        if k<n: c.put(px,py,'l'); c.put(px+(0 if flat else 1),py+(1 if flat else 0),'k')
        else: c.put(px,py,'l')
    for a in(-1,0,1,2):
        if flat: c.put(x,y+a,'w')
        else: c.put(x+a,y,'w')
    return c
def fist(x,y,t='BK'):
    c=Cv(SW,SH)
    for a in(0,1):
        for b in(0,1): c.put(x+OX+a,y+OY+b,t[a])
    return c
def sfoot(c,x,y,d,t='BK'):
    for a in range(-1,3) if d!='right' else range(0,4): c.put(x+OX+a,y+OY,t[0] if a<1 else t[1])
def swing_(d,k):
    c=Cv(SW,SH); st=lambda o,dx=0,dy=0: c.stamp(o,dx,dy,line=True)
    def S(o,dx=0,dy=0): c.stamp(o,OX+dx,OY+dy,line=True)
    def legs(a,b,ta='BK',tb='KD'):
        for p,t in((a,ta),(b,tb)): st(L(p,t)); sfoot(c,p[-1][0],p[-1][1],d,t)
    if d=='down':
        if k==0:
            legs([(9,25),(8,27),(7,30)],[(13,25),(15,27),(15,30)]); S(TO[d],0,1)
            st(L([(16,17),(18,20),(17,23)],'KD')); st(blade(2,11,-1,-9,10)); S(SK[d],1,1); st(L([(6,17),(3,17),(2,12)]))
        if k==1:
            legs([(8,26),(6,28),(6,30)],[(14,26),(16,28),(17,30)]); S(TO[d],0,2)
            st(L([(16,18),(19,19),(20,21)],'KD')); S(SK[d],0,3); st(blade(1,22,-6,4,9)); st(L([(6,18),(4,20),(2,21)]))
        if k==2:
            legs([(8,26),(5,28),(4,30)],[(14,26),(16,28),(17,30)]); S(TO[d],0,3)
            st(L([(16,19),(19,20),(20,22)],'KD')); S(SK[d],0,4); st(blade(15,25,8,3,9)); st(L([(6,19),(9,23),(13,24)]))
        if k==3:
            legs([(9,25),(8,27),(7,30)],[(13,25),(14,27),(15,30)]); S(TO[d],0,1)
            st(L([(16,17),(18,20),(18,23)],'KD')); st(blade(5,24,1,6,6)); S(SK[d],0,1); st(L([(6,17),(4,20),(4,23)]))
    if d=='up':
        if k==0:
            legs([(9,25),(8,27),(7,30)],[(13,25),(15,27),(15,30)]); S(TO[d],0,1)
            st(L([(6,17),(4,20),(5,23)])); st(blade(20,11,1,-9,10)); S(SK[d],-1,1); st(L([(16,17),(19,17),(20,12)],'KD'))
        if k==1:      # one arc: up on the right, out to the right, round in front of him, out on the left
            legs([(8,26),(6,28),(6,30)],[(14,26),(17,28),(17,30)]); S(TO[d],0,2)
            st(L([(6,18),(3,19),(2,21)])); st(blade(21,22,6,4,9)); st(L([(16,18),(18,20),(20,21)],'KD')); S(SK[d],0,2)
        if k==2:
            st(blade(4,23,-8,2,10)); st(L([(8,22),(5,23)],'BK'))
            legs([(8,26),(5,28),(5,30)],[(14,26),(16,28),(17,30)]); S(TO[d],0,3)
            st(L([(6,19),(4,20),(4,21)])); S(SK[d],-1,3)
        if k==3:
            legs([(9,25),(8,27),(7,30)],[(13,25),(14,27),(15,30)]); S(TO[d],0,1)
            st(L([(6,17),(5,20),(4,23)])); st(blade(17,24,1,6,6)); st(L([(16,17),(18,20),(18,23)],'KD')); S(SK[d],0,1)
    if d=='right':
        if k==0:
            legs([(9,25),(7,27),(6,30)],[(12,25),(14,27),(14,30)],'KD','BK'); S(TO[d],-1,1); S(SK[d],0,1)
            st(L([(12,18),(15,20),(17,20)],'KD')); st(blade(3,12,-1,-9,10)); st(L([(9,18),(5,18),(3,13)]))
        if k==1:
            legs([(9,26),(6,28),(4,30)],[(13,26),(16,27),(16,30)],'KD','BK'); S(TO[d],1,2); st(L([(10,19),(7,21),(5,21)],'KD')); S(SK[d],3,2)
            st(blade(21,19,9,2,9)); st(L([(12,19),(16,21),(19,19)]))
        if k==2:
            legs([(9,26),(5,28),(3,30)],[(13,26),(17,27),(17,30)],'KD','BK'); S(TO[d],1,3); st(L([(10,20),(7,21),(5,20)],'KD')); S(SK[d],4,4)
            st(blade(18,25,8,4,8)); st(L([(12,20),(14,24),(16,24)]))
        if k==3:
            legs([(9,25),(7,27),(6,30)],[(12,25),(14,27),(14,30)],'KD','BK'); S(TO[d],0,1); S(SK[d],1,1)
            st(blade(16,23,4,5,6)); st(L([(10,18),(11,21),(15,22)]))
    if k==0 and d!='up':
        for x,y in([(10,12),(10,13),(15,12),(15,13)] if d=='down' else [(15,12),(15,13)]): c.put(x+OX,y+OY,'r')
    return tidy(c)
def swing(d,k): return swing_('right',k).mirror().outlined() if d=='left' else swing_(d,k).outlined()
def swingframes(): return [[swing(d,k) for k in range(4)] for d in DIRS]
