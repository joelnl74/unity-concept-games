"""The water sample: the channel pool of the Sluice hall, now and with depth. A picture only; drawn over a picture of the running game, in the colours the light gives there."""
import sys; from stone import *; from PIL import ImageDraw
base=Image.open('../shots/now_water.png').convert('RGB').resize((640,360),0); base.save('water_base.png'); a=np.dstack([np.array(base).astype(float),np.full((360,640),255.)]); C=Image.open('Flooded_Crypt_med.png').convert('RGB'); c=np.array(C).astype(float)
OX,OY=int(sys.argv[1]),int(sys.argv[2])      # upper left of the water now
W_,H_=58,69; Y,X=np.mgrid[:360,:640]; u=X-OX; v=Y-OY
W=np.array([(13,13,40),(18,20,60),(24,32,84),(34,50,118),(52,82,168),(104,160,236)],float)
S[:]=np.clip(S*np.array([.94,.94,1.10])+np.array([0,0,6]),0,255)
# --- the far wall of the basin, higher than before, with a deeper arch
FH=22; wall=(u>=-1)&(u<W_+1)&(v>=-2)&(v<FH); t=np.zeros((360,640,4)); cc=courses(40,80,5,4,7,11,18); put(t,wall,np.zeros((360,640,3))); 
yy,xx=np.where(wall); t[yy,xx,:3]=cc[v[yy,xx]+2,u[yy,xx]+1]
hole=np.zeros((360,640),bool); sub=t[OY-2:OY+FH,OX-1:OX+W_+1].copy(); hs=np.zeros(sub.shape[:2],bool); arch(sub,W_//2+1,16,19,12,FH+2,ring=5,inner=3,base=6,seed=3,hole=hs); sub[hs]=(8,8,24,255)
sh,sw=hs.shape; ys,xs=np.mgrid[:sh,:sw]; deep=hs&(ys>15); sub[deep&(ys>18)]=(13,15,44,255); sub[:3]=(*S[0],255); t[OY-2:OY+FH,OX-1:OX+W_+1]=sub
m=wall; a[m]=t[m]; wet=m&(v>=FH-5)&~((a[...,0]<12)); a[...,:3][wet]*=np.array([.62,.72,.86]); a[...,:3][m&(v<4)]*=.55
# --- clear water over a sunken floor: you see the slabs on the ground, darker with depth; dark under the far wall and along the left one
wat=(u>=0)&(u<W_)&(v>=FH)&(v<H_); n=noise(360,640,10,9,2.8)*.6+noise(360,640,4,10,2.6)*.4
row=(v-FH)//8; off=(row%2)*7; slab=((u+off)//14+row*3); tone=np.array([0,1,0,0,-1,1,0,0,-1])[slab%9]; lv=1.35+tone*.35+(v-FH)/40.+(n-.5)*.9; jt=((v-FH)%8==7)|((u+off)%14==13); lt=((v-FH)%8==0)&~jt
shade=(v-FH<10+(n-.5)*4)|(u<8+(n-.5)*3); w3=np.array([(20,25,74),(26,34,94),(33,46,116),(42,60,140)],float); col=w3[np.clip(lv,0,3).astype(int)]; col=np.where(jt[...,None],col*.80,col); col=np.where(lt[...,None],col*1.08,col); col=np.where(shade[...,None],col*.52,col); a[...,:3][wat]=col[wat]
# two steps lead down into it at the near side: the upper one lies just under the surface
for d,k_ in((16,.34),(8,.62)): st=wat&(v>=H_-d); a[...,:3][st]=col[st]*(1-k_)+np.array([86,84,140])*k_; a[...,:3][st&(v==H_-d)]=np.array([96,126,206]); a[...,:3][wat&(v==H_-d-1)]*=.6; a[...,:3][st&(u%15==7)]*=.72
# the arch stands on its head in the water, broken by the waves
for k in range(1,15):
    y=OY+FH+k-1; src=OY+FH-k; off=(k%3)-1
    for x in range(W_):
        sx=x+off; 
        if 0<=sx<W_ and (k<4 or (k*3+x//7)%4): q=a[src,OX+sx,:3]; a[y,OX+x,:3]=a[y,OX+x,:3]*.45+q*np.array([.42,.46,.66])
a[...,:3][wat&(v==FH)]=(70,104,178); a[...,:3][wat&(v==FH)&((u//5)%3==0)]=(122,168,232)
# warm and cold light runs down
def streak(x,y0,y1,c_,w=3):
    for k,y in enumerate(range(y0,y1)):
        ww=max(1,w+int(np.random.default_rng(x*7+k//2).integers(-2,3))); q_=np.random.default_rng(x*31+k).random(); f=.25+.55*q_*(1-.55*k/(y1-y0))
        for x_,g in[(x-ww//2+i_,1) for i_ in range(ww)]+([(x-ww//2-3,.5),(x+ww//2+3,.5)] if k%6==4 else []): a[OY+y,OX+x_,:3]=a[OY+y,OX+x_,:3]*(1-f*g)+np.array(c_)*f*g
streak(11,FH+2,H_-9,(236,142,70)); streak(26,FH+12,H_-3,(120,136,250),4)
# short crests, lit
q=np.random.default_rng(12)
for _ in range(5):
    x=int(q.integers(10,W_-12)); y=int(q.integers(FH+12,H_-3)); L=int(q.integers(4,11)); a[OY+y,OX+x:OX+x+L,:3]=W[4]; a[OY+y,OX+x+2:OX+x+L-2,:3]=W[5] if q.random()<.35 else W[4]; a[OY+y+1,OX+x+1:OX+x+L,:3]=W[1]
# --- a broken column in the water with rings, and lily pads, from our own concept picture
def piece(x0,y0,x1,y1,dx,dy,test):
    p=c[y0:y1,x0:x1]; m=test(p); R=(slice(OY+dy,OY+dy+y1-y0),slice(OX+dx,OX+dx+x1-x0)); a[R][...,:3][m]=p[m]
def stump(p):
    yy,xx=np.mgrid[:p.shape[0],:p.shape[1]]; return ((xx>=10)&(xx<27)&(yy>=1)&(yy<30)&(p[...,0]>p[...,2]*.40))|((p[...,2]>128)&(yy>20))|((xx>=12)&(xx<25)&(yy>=30)&(yy<40)&(p[...,0]>24))
import json; J=json.load(open('pieces.json'))
for p in J: piece(*p[:4],p[4],p[5],{'stump':stump,'stone':lambda p:(p[...,0]>p[...,2]*.62)&(p.sum(2)>110),'green':lambda p:p[...,1]>p[...,2]*1.02}[p[6]])
# --- rims: single stones, lit on top, the right inner side catches the light, the left one is dark
for s0,x,w in((1,OX-10,9),(2,OX+W_+1,9)):
    y=OY-2; q=np.random.default_rng(s0)
    while y<OY+H_-2: h=min(int(q.integers(10,16)),OY+H_+1-y); block(a,x+(0 if q.random()<.7 else (1 if s0==2 else -1)),y,w,h-4,4,7 if q.random()<.75 else 6,s0*40+y); y+=h
a[OY-2:OY+H_,OX-1:OX+1,:3]=S[0]; a[OY-2:OY+FH,OX+W_-2:OX+W_,:3]=S[5]; a[OY+FH:OY+H_,OX+W_-2:OX+W_,:3]=a[OY+FH:OY+H_,OX+W_-2:OX+W_,:3]*.4+S[4]*.6
# --- the low walls of the bridges: higher, with their own shadow
def low(y,top,front,seed):
    a[y+top+front:y+top+front+5,OX-12:OX+W_+16,:3]*=.55 if seed==2 else 1; q=np.random.default_rng(seed); x=OX-8
    while x<OX+W_+7: w=min(int(q.integers(13,20)),OX+W_+8-x); block(a,x,y-int(q.integers(0,2)),w,top,front,7,seed*9+x); x+=w
    for px in(OX-19,OX+W_+7): sh_=(X>=px+12)&(X<px+13+7)&(Y>=y+4+(X-px-12))&(Y<y+top+front+3+(X-px-12)*.3); a[...,:3][sh_]*=.6; block(a,px,y-9,13,9,front+10,8,seed+px)
low(OY-17,7,9,1); low(OY+H_-1,7,10,2)
ivy(a,OX+W_+2,OY+H_-4,9,20,5); ivy(a,OX-7,OY-10,8,18,8)
# candles on the post, the source of the warm streak
g=np.hypot((X-(OX+11))*1.,(Y-(OY-13))*1.9)
for k,f in((g<9,.20),(g<17,.12)): k=k&(Y>=OY-18)&(Y<OY+1)&(a[...,:3].sum(-1)>70); a[...,:3][k]+=np.array([170,84,10])*f
p=c[271:290,525:541]; m=(p[...,0]>p[...,2]*1.25)&(p[...,0]>90); R=(slice(OY-30,OY-11),slice(OX+3,OX+19)); foot=(np.abs(X-(OX+11))<8)&(Y>=OY-12)&(Y<OY-10); a[...,:3][foot]*=.55; a[R][...,:3][m]=p[m]
out=Image.fromarray(np.clip(a[...,:3],0,255).round().astype('uint8')); out.save('water_new.png')
B=(OX-130,OY-60,OX+190,OY+120); I=Image.new('RGB',(1290,1440)); 
I=Image.new('RGB',(1280,1450),(0,0,0)); I.paste(base.crop(B).resize((1280,720),0),(0,0)); I.paste(out.crop(B).resize((1280,720),0),(0,730)); I.save('water_pair.png')
