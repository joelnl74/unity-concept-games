import render,plan,rooms,os
from PIL import Image
f=render.parse(); a={k:plan.after(v,k) for k,v in f.items()}
for d in('before','after','after_num'): os.makedirs(d,exist_ok=True)
for n in rooms.ROOMS:
    rooms.board(f,n).save(f'before/{n}.png')
    rooms.board(a,n,old=f).save(f'after/{n}.png'); rooms.board(a,n,tags=True,old=f).save(f'after_num/{n}.png')
