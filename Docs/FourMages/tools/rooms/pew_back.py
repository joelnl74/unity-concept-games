"""python pew_back.py <NorthWalk art folder> : writes pew_back.png, the bench seen from behind. Colours, size, post heads, legs and foot are those of pew.png.
A tall closed backrest with three pointed panels, open legs under it. A strip of seat behind the back was tried three times:
reviewers then read a chest, a cot, or a bench that looks the other way."""
import sys
import numpy as np
from PIL import Image
a=np.array(Image.open(sys.argv[1]+'/pew.png').convert('RGBA')); c=sorted({tuple(map(int,p)) for p in a.reshape(-1,4) if p[3]},key=lambda p:p[0]*.3+p[1]*.59+p[2]*.11)
C=dict(zip('kabcdefghijlm',c)); O=np.zeros_like(a); x0,W=11,26
def row(y,x,s):
    for i,q in enumerate(s):
        if q!='.': O[y,x+i]=C[q]
for p in(slice(5,11),slice(37,43)): O[4:10,p]=a[4:10,p]
for y in range(10,24): row(y,5,'kbdfak' if y%5 else 'kbffak'); row(y,37,'kahffk' if y%4 else 'kahdfk')
O[24:30,5:43]=a[24:30,5:43]
row(7,x0,'k'*W); row(8,x0,'hjjjjjljjjjjljjjjjljjjjjjh'); row(9,x0,'fhhfhhhhhfhhhhhhfhhhhhfhhd')
B=['hfkcdckf','hfkddckf','hfkcddkf']
for i,p in enumerate(['hfffkfff','hffkckff','hfkccckf']+[B[i%3] for i in range(6)]+['hfiiiiff']): row(10+i,x0,'d'+p+p+p+'d')
row(20,x0,'hhhfhhhhhhfhhhhhhhfhhhhhhf'); row(21,x0,'dddddcdddddddddcddddddddcc'); row(22,x0,'k'*W); row(23,x0,'a'*W)
O[O[...,3]==0]=0
Image.fromarray(O).save(sys.argv[1]+'/pew_back.png')
