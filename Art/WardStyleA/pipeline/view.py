import sys; from PIL import Image
n=sys.argv[1]+'/'; W=Image.new('RGB',(1900,1560),(44,40,58))
def p(f,x,y,k=4,c=None): a=Image.open(n+f+'.png').convert('RGBA'); a=a.crop(c) if c else a; a=a.resize((a.width*k,a.height*k),0); W.paste(a,(x,y),a)
p('SkeletonSwing',0,0); p('Archer',0,580); p('Runner',520,580); p('Brute',640,0,3); p('Boss',940,580,2); p('Boss',1130,0,4,(0,80,160,240)); p('BossFall',930,1230,1); p('ArcherFall',0,1110); p('BomberFall',0,1250); p('SkeletonFall',0,1390); p('BruteFall',500,1310); W.save(sys.argv[2])
