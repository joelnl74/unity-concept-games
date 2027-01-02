import numpy as np
from PIL import Image
A='g/Assets/Games/FourMages/Art/'
for n,w,h in(('ShadowSmall',22,8),('ShadowMiddle',34,11),('ShadowLarge',54,15)):
    Y,X=np.mgrid[:h,:w]; r=np.hypot((X+.5-w/2)/(w/2),(Y+.5-h/2)/(h/2)); a=np.zeros((h,w,4),'uint8'); a[r<1]=(14,8,24,90); a[r<.78]=(14,8,24,165); Image.fromarray(a).save(f'{A}Floors/Animated/{n}.png')
Image.new('RGBA',(16,16),(255,)*4).save(A+'Floors/Animated/ReflectionShape.png')
