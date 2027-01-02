"""The casting pose of the four mages: draw back, one short arm forward (held), ease back. Cells 32x32, rows down, left, right, up.

Columns of the 24 wide walking sheet sit 4 px further right here, so the body centre is the cell centre in both.
"""
from mages import *
from clean import tidy
W2=32
def g32(t): return G(t,W2,32)
def m32(rows,**k): return mass(rows,w=W2,h=32,**k)
CUFF={'you':'g','ember':'1','brook':'1','flint':'g'}
LF={'you':.38,'ember':.5,'brook':.5,'flint':.66}
BOOT={'you':'w','ember':'1','brook':'1','flint':'w'}
# ---- bodies. Side views are drawn facing right. Frame 0 draw back, 1 arm forward, 2 ease back
SIDE={
'you':('16:12-18 17-21:12-19',{
  0:'22:11-19 23:11-20 24-25:10-20 26:9-20 27-28:9-21',
  1:'22:11-19 23:10-19 24:9-19 25:8-19 26:6-19 27:5-19 28:5-18',
  2:'22:11-19 23:10-19 24:10-19 25:9-20 26:8-20 27:8-20 28:8-20'}),
'ember':('16:13-18 17-21:13-18',{
  0:'22:12-18 23:11-19 24:11-19 25:10-20 26:9-20 27:8-20 28:7-20',
  1:'22:12-18 23:11-18 24:9-19 25:8-19 26:6-19 27:5-19 28:5-18',
  2:'22:12-18 23:11-19 24:10-19 25:9-19 26:8-20 27:7-20 28:6-20'}),
'brook':('16:12-19 17:11-19 18-19:10-20 20-22:10-20',{
  0:'23-25:9-21 26-27:9-21 28:10-20',
  1:'23:9-20 24:8-20 25:7-20 26:6-20 27:5-20 28:7-19',
  2:'23-24:9-20 25:8-20 26-27:8-20 28:9-20'}),
'flint':('16:11-19 17-21:10-20',{
  0:'22-27:10-20',
  1:'22-23:10-20 24:9-20 25-26:8-20 27:8-20',
  2:'22-24:10-20 25-27:9-20'})}
FRONT={
'you':('16:12-19 17-21:11-20',{
  0:'22:11-20 23-24:10-21 25-26:9-22 27-28:8-23',
  1:'22:11-20 23:10-21 24:9-22 25-26:8-23 27-28:7-24',
  2:'22:11-20 23-24:10-21 25:9-22 26:8-23 27-28:8-23'}),
'ember':('16:13-18 17-19:12-19 20-21:13-18',{
  0:'22:12-19 23-24:11-20 25:10-21 26-27:9-22 28:8-23',
  1:'22:12-19 23:11-20 24:10-21 25:9-22 26:8-23 27-28:7-24',
  2:'22:12-19 23-24:11-20 25:10-21 26:9-22 27-28:8-23'}),
'brook':('16:12-19 17:11-20 18:10-21 19-20:9-22 21-22:9-22',{
  0:'23-27:8-23 28:9-22',
  1:'23:8-23 24-27:7-24 28:8-23',
  2:'23:8-23 24-27:8-23 28:9-22'}),
'flint':('16:11-20 17-21:10-21',{0:'22-27:10-21',1:'22-24:10-21 25-27:9-22',2:'22-27:10-21'})}
LEFT={'you':{0:12,1:12,2:12},'ember':{0:13,1:13,2:13},'brook':{0:12,1:12,2:12},'flint':{0:12,1:12,2:12}}   # front view: left edge beside the arm
def open_side(rows,who,k):
    return [(y,max(a,LEFT[who][k] if y<=25 else LEFT[who][k]-(y-25)) if 17<=y else a,b) for y,a,b in rows]
D_=lambda x,y:[(x,y,y+1),(x-1,y+2,y+3),(x-2,y+4,28)]   # a fold that follows the swept robe
FOLDS={('you','s'):{0:[],1:D_(13,23),2:[(13,23,25),(12,26,28)]},
 ('ember','s'):{0:[(14,23,28)],1:D_(14,23),2:[(14,23,24),(13,25,28)]},
 ('brook','s'):{0:[(15,22,28)],1:D_(14,23),2:[(15,22,24),(14,25,28)]},
 ('flint','s'):{0:[(15,24,27)],1:[(14,23,24),(13,25,27)],2:[]},
 ('you','f'):[(14,23,28),(18,24,28)],('ember','f'):[(13,24,28),(17,25,28)],('brook','f'):[(15,24,28),(16,24,28)],('flint','f'):[(15,24,27),(16,24,27)]}
def trim(c,who,d):
    def line(y,a,b,ch):
        for x in range(a,b+1):
            if (x,y) in c.p: c.p[(x,y)]=ch
    front=d in('down','up')
    if who=='you':
        line(16,0,31,'g')
        if front: line(22,0,31,'g')
    if who=='ember':
        line(16,0,31,'1'); line(21,0,31,'1')
        if d=='down': line(21,15,16,'g')
    if who=='brook':
        line(16,0,31,'1')
        if d=='down': line(17,15,16,'g'); line(18,15,16,'g')
    if who=='flint':
        line(16,0,31,'1'); line(22,0,31,'w')
        if d=='down': line(22,15,16,'g')
        if d=='right': line(22,19,20,'g')
def boots(who,d,k):
    c=Cv(W2,32); t=BOOT[who]
    def b(x,y,n):
        for a in range(n):
            for q in range(y,31): c.put(x+a,q,t)
    if d=='right':
        for x,n in {0:((10,4),(16,5)),1:((7,4),(17,5)),2:((9,4),(16,5))}[k]: b(x,28,n)
    else:
        n=3 if who!='flint' else 4; s=(0,1,0)[k]
        b(11-s,28,n); b(21-n+s,28,n)
    return c
# ---- arms. c = cuff
def arm(who,d,k):
    if d=='right':
        t={0:"""17 13 33333;18 12 333333;19 12 222222c;20 12 122222c;21 13 11122c;19 19 33;20 19 332;21 19 22""",
           1:"""17 13 3333333;18 12 3333333333c;19 12 2222222222c;20 13 111222222c;21 17 11122c;22 19 111;18 23 33;19 23 332;20 23 22""",
           2:"""17 13 33333;18 12 33333333;19 12 222222222c;20 13 11222222c;21 15 112222c;22 18 111;19 22 33;20 22 332;21 22 22"""}[k]
    if d=='down':   # down and a little to the side, with air between the hand and the body
        t={0:"""17 9 332;18 8 3322;19 7 33322;20 7 33222;21 7 cccc;22 7 332;23 7 322""",
           1:"""17 8 3322;18 7 33322;19 6 33322;20 5 33322;21 5 33222;22 5 cccc;23 5 333;24 5 332;25 5 322""",
           2:"""17 9 332;18 8 3322;19 7 3322;20 6 33222;21 6 3222;22 6 cccc;23 6 332;24 6 322"""}[k]
    if d=='up':     # from the shoulder up and away past the body
        t={0:"""17 20 322;18 20 3321;19 20 3321;20 20 3221;21 20 ccc;22 20 332;23 20 22""",
           1:"""14 23 33;15 23 332;16 22 c322;17 21 3cc;18 19 33222;19 19 32221;20 20 2211;21 20 11""",
           2:"""16 23 33;17 23 332;18 22 c322;19 19 332cc;20 19 32221;21 20 2211;22 20 11"""}[k]
        if who=='brook' and k==1: t="""15 24 33;16 24 332;17 23 c322;18 19 3322cc;19 19 322221;20 20 22211;21 20 111"""
    c=g32(t.replace('c',CUFF[who]))
    if who=='flint' and d=='up': m=Cv(W2,32); m.stamp(c,1,0); return m
    return c
C0=Cv(W2,32)
def rest_arm(who,d,k):
    """the other arm hangs beside the body"""
    if who=='brook' or d=='right': return None
    w=4 if who=='flint' else 3
    x={'you':20,'ember':19,'flint':20}[who] if d=='down' else {'you':9,'ember':10,'flint':8}[who]
    o=(0,1,0)[k]*(1 if d=='down' else -1)
    a,(hx,hy)=sleeve([(x,17),(x,18),(x+o,21)],w); b=Cv(W2,32); b.p=dict(a.p)
    for q in range(w): b.put(hx+q,hy+2,('3' if q<w-1 else '2') if who!='flint' else 'g')
    if who=='flint':
        for q in range(w): b.put(hx+q,hy+3,'3' if q<2 else '2')
    return b
def cast_(who,d,k,with_arm=True):
    c=Cv(W2,32); side=d=='right'
    c.stamp(boots(who,d,k))
    tor,sk=(SIDE if side else FRONT)[who]
    f=FOLDS[(who,'s' if side else 'f')]; f=f[k] if side else f
    if who=='you' and d=='down': f=[(15,23,28),(19,24,28)]
    dx,dy={0:(-1,0),1:(1,1),2:(0,1)}[k]
    if not side: dx=0
    rows=R(sk[k]); trs=R(tor)
    if d=='down': rows=open_side(rows,who,k); trs=open_side(trs,who,k)
    c.stamp(m32(rows,lf=LF[who],df=.86,folds=f))
    lean=dx if k==1 else 0
    t=m32([(y,a+(lean if y<20 else 0),b+(lean if y<20 else 0)) for y,a,b in trs],lf=LF[who],df=.86,hem=False)
    c.stamp(t); trim(c,who,d)
    o=rest_arm(who,d,k)
    if o: c.stamp(o,line=True)
    a=arm(who,d,k) if with_arm else C0
    if d=='up': c.stamp(a,line=True); c.stamp(H[who][d],4+dx,dy,line=True)
    else: c.stamp(H[who][d],4+dx,dy,line=True); c.stamp(a,line=True)
    return c
def cast(who,d,k):
    if d!='left': return tidy(cast_(who,d,k)).outlined()
    m=cast_(who,'right',k,False).mirror()   # light stays on the left
    if who=='flint':   # the lit horn stays on the left
        dx,dy={0:(-1,0),1:(1,1),2:(0,1)}[k]
        for (x,y),v in H['flint']['right'].p.items():
            if v in 'LBK' and (x+4-dx,y+dy) in m.p: m.p[(x+4-dx,y+dy)]=v
    m.stamp(arm(who,'right',k).mirror(False),line=True)   # the arm is lit from above: only turned round
    return tidy(m).outlined()
def castframes(who): return [[cast(who,d,k) for k in range(3)] for d in DIRS]
