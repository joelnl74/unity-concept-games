import render,re
from PIL import Image,ImageDraw,ImageFont
ROOMS={ # name: floor, x0,y0,x1,y1 (metres)
'1a_abbey_landing':('NorthWalk',-42,-27,-22,-8),'1b_scribes_fork':('NorthWalk',-25,-26,5,2),'1c_scriptorium':('NorthWalk',-38,-9,-20,15),
'1d_glass_gallery':('NorthWalk',-22,-1,23,31),'1e_weight_crossing':('NorthWalk',-1,-17,17,3),'1f_store_room':('NorthWalk',-1,-29,15,-12),
'1g_bell_hall':('NorthWalk',9,-26,42,9),'1h_skull_stair':('NorthWalk',20,-1,42,27),
'2a_ossuary_landing':('Ossuary',-41,2,-16,27),'2b_bone_nave':('Ossuary',-20,-4,9,28),'2c_vigil_of_the_angels':('Ossuary',4,-3,42,29),
'2d_flooded_graves':('Ossuary',-23,-32,16,1),'2e_relic_room':('Ossuary',-41,-18,-22,6),'2f_lower_stair':('Ossuary',12,-23,42,4),
'3a_works_landing':('DrownedWorks',-50,-17,-24,6),'3b_sluice_hall':('DrownedWorks',-29,-19,20,16),'3c_pump_gallery':('DrownedWorks',-30,13,19,37),
'3d_valve_house':('DrownedWorks',10,-25,47,7),'3e_bell_court':('DrownedWorks',17,3,51,33),'3f_tool_store':('DrownedWorks',-50,-33,-30,-12)}
SKIP={'Ground.png'}
def board(objs,name,scale=2,tags=False,old=None):
    k,*b=ROOMS[name]; im=render.draw(objs[k],k,b,old=old and old[k]); im=im.resize((im.width*scale,im.height*scale),Image.NEAREST)
    if tags:
        d=ImageDraw.Draw(im); F=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',18)
        for o in objs[k]:
            if o['ind']==3 and o['sect']=='Things' and b[0]<o['x']<b[2] and b[1]<o['y']<b[3]:
                m=re.match(r'(.*) (\S+)$',o['thing']); x=(o['x']-b[0])*16*scale; y=(b[3]-o['y'])*16*scale
                t=m[2]; w=d.textlength(t,F); d.rectangle((x-w/2-3,y,x+w/2+3,y+20),fill='black'); d.text((x-w/2,y),t,fill=(255,235,120),font=F)
    return im
