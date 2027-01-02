"""python apply.py NorthWalk tree.txt [3a 3b ...]: puts the plan for one floor into the floor map and the painted ground, and writes
moves.txt beside the clone for MoveObjects.cs. Run it once per room. With the starts of room names it does only those rooms; without, all that are not in plan.DONE."""
import sys,re
import render,plan,grid,glow,check_foot as cf
k=sys.argv[1]; A=render.parse(sys.argv[2])[k]; only=tuple(sys.argv[3:]); B=plan.after(A,k,[r for r in plan.P if r.startswith(only)] if only else None)
T=lambda ob:{o['thing']:o for o in ob if o['ind']==3 and o['sect']=='Things'}
a,b=T(A),T(B); out=[]; num=max(int(n.split(' ')[1]) for n in a); g=grid.Grid(k)
for n,o in a.items():
    for i,j in cf.foot(g,o)[0]: g.c[j][i]='1'
bare=[''.join('0' if e=='1' else c for c,e in zip(r,q)) for r,q in zip(g.c[::-1],g.kerb)]
for n,o in b.items():
    cells,c=cf.foot(g,o)
    for i,j in cells:
        assert g.c[j][i]=='1' or n in a and (a[n]['x'],a[n]['y'])==(o['x'],o['y']),('not free',n,i,j)
        g.c[j][i]=c
for n,o in a.items():
    if n not in b: out.append(f'remove|{n}')
    elif (o['x'],o['y'])!=(b[n]['x'],b[n]['y']): out.append(f"move|{n}|{b[n]['x']:.2f}|{b[n]['y']:.2f}")
for n,o in b.items():
    if n not in a: num+=1; out.append(f"add|{n.split(' ')[0]} {num}|{o['x']:.2f}|{o['y']:.2f}")
open(render.ROOT.parent/'moves.txt','w',newline='\n').write('\n'.join([k]+out)+'\n')
G=render.R+k+'/Ground.png'; im=glow.move(render.img_floor(k),bare,render.fires_of(A),render.fires_of(B),glow.RINGS if k=='DrownedWorks' else ()); im.save(G)
p=render.ROOT/f'Assets/Games/FourMages/Config/{k}.asset'; raw=p.read_bytes().decode(); rows=[''.join(r) for r in g.c[::-1]]; n=0
def line(m):
    global n
    n+=1; return m[1]+rows[n-1] if n<=len(rows) else m[0]
new=re.sub(r'(?m)^(  - )([0-9]+)(?=\r?$)',line,raw); assert n==2*len(rows) and len(new)==len(raw); p.write_bytes(new.encode())
print('\n'.join(out)); print('cells changed',sum(x!=y for x,y in zip(raw,new)))
