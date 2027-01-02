"""Takes away single pixels that no neighbour shares a colour with. Eyes and sparks stay."""
def tidy(c,keep='oerWcCTvV'):
    for _ in range(2):
        n=dict(c.p)
        for (x,y),v in c.p.items():
            if v in keep: continue
            if any(c.p.get((x+a,y+b))==v for a in(-1,0,1) for b in(-1,0,1) if a or b): continue
            q=[c.p[k] for k in((x-1,y),(x+1,y),(x,y-1),(x,y+1)) if k in c.p and c.p[k] not in 'oer']
            if q: n[(x,y)]=max(q,key=q.count)
        c.p=n
    return c
