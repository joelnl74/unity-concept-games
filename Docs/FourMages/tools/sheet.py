import sys
from PIL import Image
n=sys.argv[2:]; w=960; o=Image.new('RGB',(w*2,540*((len(n)+1)//2)))
for i,x in enumerate(n): o.paste(Image.open(f'shots/{x}.png').convert('RGB').resize((960,540)),(i%2*960,i//2*540))
o.save('shots/'+sys.argv[1]+'.png')
