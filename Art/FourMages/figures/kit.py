from PIL import Image
PAL={'o':'1a1226','H':'f3ead6','L':'d9d0c4','B':'a79fae','K':'6f6678','D':'4f4a63','N':'3d3c55','n':'2b2a40',
 'w':'5a3b3a','g':'d6a848','e':'fff1b8','r':'e0203a','W':'ffffff',
 'f':'7a1c1c','F':'de4a20','O':'ff9420','Y':'ffe08a','a':'1f3a8a','A':'2f8cf0','C':'9fdcff','s':'4a1f7a','S':'b884ff','T':'f4e6ff','m':'3d5a2a','M':'6f9c3a','E':'c8e67a'}
RAMP={'you':('6b5a5e','b89f7c','fff1b8'),'ember':('6b2f63','c25a9a','ff9ac8'),'brook':('1d4a5c','2f9a9c','5ff0d8'),'flint':('5a2a2e','a8583a','e8955a')}
FAM=[set('HLBKDNn'),set('123')]
def rgb(h): return tuple(int(h[i:i+2],16) for i in (0,2,4))
class Cv:
    def __init__(s,w=24,h=32): s.w,s.h=w,h; s.p={}
    def put(s,x,y,c):
        if 0<=x<s.w and 0<=y<s.h: s.p[(x,y)]=c
    def copy(s): c=Cv(s.w,s.h); c.p=dict(s.p); return c
    def stamp(s,o,dx=0,dy=0,line=False):
        q={(x+dx,y+dy):c for (x,y),c in o.p.items()}
        if line:
            for (x,y) in q:
                for a,b in((1,0),(-1,0),(0,1),(0,-1)):
                    k=(x+a,y+b)
                    if k not in q and k in s.p: s.p[k]='o'
        for (x,y),c in q.items(): s.put(x,y,c)
        return s
    def outlined(s):
        c=s.copy()
        for (x,y) in s.p:
            for a,b in((1,0),(-1,0),(0,1),(0,-1)):
                if (x+a,y+b) not in s.p: c.put(x+a,y+b,'o')
        return c
    def mirror(s,relight=True):
        c=Cv(s.w,s.h); c.p={(s.w-1-x,y):v for (x,y),v in s.p.items()}
        if relight:
            for y in range(s.h):
                x=0
                while x<s.w:
                    f=next((i for i,F in enumerate(FAM) if c.p.get((x,y)) in F),None)
                    if f is None: x+=1; continue
                    e=x
                    while e<s.w and c.p.get((e,y)) in FAM[f]: e+=1
                    run=[c.p[(i,y)] for i in range(x,e)][::-1]
                    for i,v in zip(range(x,e),run): c.p[(i,y)]=v
                    x=e
        return c
    def remap(s,m): c=Cv(s.w,s.h); c.p={k:m.get(v,v) for k,v in s.p.items()}; return c
    def img(s,ramp=None,flat=None):
        i=Image.new('RGBA',(s.w,s.h),(0,0,0,0))
        for (x,y),v in s.p.items():
            h=flat or (RAMP[ramp]['123'.index(v)] if v in '123' else PAL[v])
            i.putpixel((x,y),rgb(h)+(255,))
        return i
def G(txt,w=24,h=32):
    """rows: 'y x pixels'; '_' inside pixels = leave empty; several per line with ;"""
    c=Cv(w,h)
    for part in txt.replace('\n',';').split(';'):
        t=part.split()
        if not t: continue
        y,x=int(t[0]),int(t[1])
        for i,ch in enumerate(t[2]):
            if ch!='_': c.put(x+i,y,ch)
    return c
def mass(rows,t='321',lf=.42,df=.8,folds=(),w=24,h=32,hem=True):
    """rows: (y,x0,x1). tones light/mid/dark from the left."""
    c=Cv(w,h); ly=max(r[0] for r in rows)
    for y,a,b in rows:
        n=b-a+1
        for x in range(a,b+1):
            u=(x-a+.5)/n
            c.put(x,y,t[0] if u<lf else t[1] if u<df else t[2])
    for x,y0,y1 in folds:
        for y in range(y0,y1+1):
            if (x,y) in c.p: c.p[(x,y)]=t[2]
    if hem:
        for (x,y) in list(c.p):
            if y==ly: c.p[(x,y)]=t[2]
    return c
def limb(pts,t='BK',w=24,h=32,th=2):
    c=Cv(w,h)
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        n=max(abs(x1-x0),abs(y1-y0),1)
        for i in range(n+1):
            x=round(x0+(x1-x0)*i/n); y=round(y0+(y1-y0)*i/n)
            if abs(y1-y0)>=abs(x1-x0):
                for k in range(th): c.put(x+k,y,t[min(k*len(t)//th,len(t)-1)])
            else:
                for k in range(th): c.put(x,y+k,t[min(k*len(t)//th,len(t)-1)])
    return c
def sheet(frames,ramp=None,flat=None):
    r=len(frames); n=len(frames[0]); w,h=frames[0][0].w,frames[0][0].h
    i=Image.new('RGBA',(w*n,h*r),(0,0,0,0))
    for b,row in enumerate(frames):
        for a,f in enumerate(row): i.paste(f.img(ramp,flat),(a*w,b*h))
    return i
