import re,sys,json,collections
def load(p):
    docs={}
    for b in re.split(r'^--- !u!',open(p,encoding='utf8').read(),flags=re.M)[1:]:
        m=re.match(r'(\d+) &(-?\d+)( stripped)?\n(\w+):\n',b)
        if m: docs[m[2]]=(m[1],m[4],b[m.end():])
    return docs
def g(s,pat,d=None):
    m=re.search(pat,s,re.M); return m[1] if m else d
import os
from pathlib import Path
os.chdir(Path(__file__).resolve().parents[5])
D=load('Assets/Games/FourMages/NorthWalk.unity')
guid={}
import subprocess
for l in subprocess.run(['grep','-rH','^guid:','Assets/Games/FourMages','--include=*.meta'],capture_output=True,text=True).stdout.splitlines():
    f,_,u=l.rpartition('guid: '); guid[u.strip()]=f.split('.meta')[0]
GO={k:v for k,v in D.items() if v[1]=='GameObject'}
T={k:v for k,v in D.items() if v[1] in('Transform','RectTransform')}
comps=collections.defaultdict(list)
for k,v in D.items():
    o=g(v[2],r'^  m_GameObject: \{fileID: (-?\d+)\}')
    if o: comps[o].append(k)
def vec(s,n):
    m=re.search(n+r': \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)',s); return [float(x) for x in m.groups()]
out=[]
def walk(t,dep,px,py,path):
    s=T[t][2]; o=g(s,r'm_GameObject: \{fileID: (-?\d+)'); n=g(GO[o][2],r'm_Name: (.*)') if o in GO else '?'
    act=g(GO[o][2],r'm_IsActive: (\d)') if o in GO else '?'
    p=vec(s,'m_LocalPosition'); sc=vec(s,'m_LocalScale'); x,y=px+p[0],py+p[1]
    info=[]
    for c in comps[o]:
        ty,nm,b=D[c]
        if nm=='SpriteRenderer':
            sp=guid.get(g(b,r'm_Sprite: \{.*guid: (\w+)') or '','-'); info.append(f"SR:{sp.split('/')[-1]} ord{g(b,r'm_SortingOrder: (-?\d+)')} flip{g(b,r'm_FlipX: (\d)')} sz{g(b,r'm_Size: (.*)')}")
        elif nm=='MonoBehaviour':
            info.append(guid.get(g(b,r'm_Script: \{.*guid: (\w+)') or '','?').split('/')[-1])
        elif nm not in('Transform',): info.append(nm)
    print('  '*dep+f"{n} ({x:.2f},{y:.2f}) s{sc[0]:g},{sc[1]:g}{'' if act=='1' else ' OFF'} "+' | '.join(info))
    ch=re.findall(r'- \{fileID: (-?\d+)\}',(re.search(r'm_Children:(.*?)m_Father',s,re.S) or [0,''])[1])
    for c in ch:
        if c in T and o: 
            walk(c,dep+1,x,y,path+[n]) if g(T[c][2],r'm_GameObject: \{fileID: (-?\d+)') in GO else print('  '*(dep+1)+'<prefab '+c+'>')
        else: print('  '*(dep+1)+'<prefab?>')
for t,v in T.items():
    if g(v[2],r'm_Father: \{fileID: (-?\d+)')=='0' and g(v[2],r'm_GameObject: \{fileID: (-?\d+)') in GO: walk(t,0,0,0,[])
