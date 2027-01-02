import render,grid,plan,math,collections
W={'column':(1,'0'),'pillar':(1,'0'),'angel':(1,'0'),'waypost':(1,'0'),'winch':(1,'0'),'reliquary':(3,'0'),'sarcophagus':(3,'0'),'cart':(3,'0'),'valve':(3,'0'),'gear':(3,'0'),'hoist':(3,'0'),'bell_frame':(3,'0'),'coffin':(3,'3'),'pew':(3,'3'),'pew_broken':(3,'3'),'pilgrim_closed':(3,'3')}
import re
def foot(g,o):
    w,c=W.get(o['thing'].split(' ')[0],(1,'3')); i,j=g.cell(o['x'],o['y']+.1); return [(a,b) for a in range(i-w,i+w) for b in(j,j+1)],c
def things(ob): return [o for o in ob if o['ind']==3 and o['sect']=='Things']
def reach(g,starts,isMage,R=.4):
    ok=lambda c:c=='1' or(not isMage and c=='2')
    def fit(i,j):
        for a in(-1,0,1):
            for b in(-1,0,1):
                if not(0<=i+a<g.W and 0<=j+b<g.H) or not ok(g.c[j+b][i+a]): return False
        return True
    q=collections.deque(g.cell(*s) for s in starts); seen=set(q)
    while q:
        i,j=q.popleft()
        for a,b in((1,0),(-1,0),(0,1),(0,-1)):
            n=(i+a,j+b)
            if n not in seen and fit(*n): seen.add(n); q.append(n)
    return seen
f=render.parse(); tot=[0,0,0,0]
for k in render.ROOMS.values():
    g0=grid.Grid(k); g=grid.Grid(k); A=f[k]; B=plan.after(A,k); old={o['thing']:o for o in things(A)}
    miss=[o['thing'] for o in things(A) if int(o['thing'].split(' ')[1]) not in plan.verdicts(k)]; print('==',k,'without verdict',miss)
    for o in things(A):
        for i,j in foot(g,o)[0]: g.c[j][i]='1'
    occ={}
    for o in things(B):
        c,ch=foot(g,o)
        same=o['thing'] in old and old[o['thing']]['x']==o['x'] and old[o['thing']]['y']==o['y']
        bad=[x for x in c if g.c[x[1]][x[0]]!='1' and not same]
        if bad: print('  not free:',o['thing'],o['x'],o['y'],len(bad),'cells',{g.c[j][i] for i,j in bad},[occ.get(x) for x in bad][:2])
        for x in c: occ[x]=o['thing']
        for i,j in c: g.c[j][i]=ch
    num=lambda s:[(float(a),float(b)) for a,b in re.findall(r'\{x: ([-\d.]+), y: ([-\d.]+)\}',s)]
    st=num(g.text.split('startPlaces:')[1].split('stair:')[0]); enc=num(g.text.split('encounters:')[1].split('weight:')[0])
    stair=num(g.text.split('  stair:')[1].split('stairReach')[0]); chest=num(g.text.split('\n  chest:')[1])
    for n,gg in(('before',g0),('after',g)):
        mg=reach(gg,st,True); en=reach(gg,enc[:1],False); free=sum(c=='1' for r in gg.c for c in r)
        lost=[p for p in enc if not any((a+gg.cell(*p)[0],b+gg.cell(*p)[1]) in en for a in(-1,0,1) for b in(-1,0,1))]
        far=lambda p:min(math.hypot(i-gg.cell(*p)[0],j-gg.cell(*p)[1]) for i,j in mg)/2
        print(f'  {n}: free cells {free}, players reach {len(mg)}, enemies {len(en)}, enemy places cut off {lost}, stair {far(stair[0]):.1f} m, chest {far(chest[0]):.1f} m')
    for ix,ob in enumerate((A,B)):
        t=things(ob); alone=0
        for o in t:
            d=min(math.hypot(o['x']-q['x'],o['y']-q['y']) for q in t if q is not o); alone+=d>3.2
        tot[ix*2]+=alone; tot[ix*2+1]+=len(t); print('  alone (nothing within 3.2 m):',alone,'of',len(t))
print('total alone before %d of %d, after %d of %d'%tuple(tot))
c=collections.Counter(v[1] for k in render.ROOMS.values() for v in plan.verdicts(k).values()); print(c, 'added',sum(len(r[3]) for r in plan.P.values()))
