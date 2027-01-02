import plan
FL={'1':'Floor 1: the North Walk','2':'Floor 2: the Ossuary','3':'Floor 3: the Drowned Works'}
import render
f=render.parse(); names={k:{int(o['thing'].split(' ')[1]):o['thing'].split(' ')[0] for o in v if o['sect']=='Things' and o['ind']==3} for k,v in f.items()}
W={'keep':'keep','group':'group','move':'move','turn':'turn','remove':'remove','replace':'replace'}
out=[]
cur=None
for r,(use,land,ob,ad) in plan.P.items():
    if r[0]!=cur: cur=r[0]; out.append(f'\n### {FL[cur]}\n')
    t=r[3:].replace('_',' ').replace('scribes','scribe\'s').capitalize(); out.append(f'\n**{r[:2]} {t}.** {use}. Landmark: {land[0].lower()+land[1:]}.\n\n| Object | Verdict | Why |\n|---|---|---|')
    for i,(v,p,w) in ob.items():
        n=names[plan.FLOOR[r[0]]][i].replace('_',' '); pl=f' to ({p[0]:g}, {p[1]:g})' if p else ''
        if v=='replace': pl=f' by a {plan.SWAP[plan.FLOOR[r[0]],i]} at ({p[0]:g}, {p[1]:g})'
        out.append(f'| {n} {i} | {W[v]}{pl} | {w} |')
    for k,p,w in ad: out.append(f'| {k} | add at ({p[0]:g}, {p[1]:g}) | {w} |')
open('objects_table.md','w',encoding='utf8').write('\n'.join(out)+'\n')
