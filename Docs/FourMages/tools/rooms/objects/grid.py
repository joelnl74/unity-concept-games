import re,render
def load(k):
    t=open(render.ROOT/f'Assets/Games/FourMages/Config/{k}.asset').read()
    r=re.findall(r'^  - ([0-9]+)$',t,re.M); n=len(r)//2
    return r[:n],r[n:],t
class Grid:
    def __init__(s,k):
        rows,s.kerb,s.text=load(k); s.H=len(rows); s.W=len(rows[0]); s.c=[list(r) for r in rows[::-1]]
    def cell(s,x,y): return int((x+s.W/4)*2//1),int((y+s.H/4)*2//1)
    def at(s,x,y):
        i,j=s.cell(x,y); return s.c[j][i] if 0<=i<s.W and 0<=j<s.H else '0'
