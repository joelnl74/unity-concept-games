"""concept, now and new under one another or beside one another, with plain captions"""
from PIL import Image,ImageDraw,ImageFont
F=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',30); BG=(18,16,28); FG=(235,230,245)
def board(name,title,items,w,cols):
    hs=[]; cells=[]
    for cap,im in items: h=round(im.height*w/im.width); cells.append((cap,im.resize((w,h),0 if w%im.width==0 else Image.LANCZOS))); hs.append(h)
    rows=(len(cells)+cols-1)//cols; h=max(hs); I=Image.new('RGB',(cols*(w+20)+20,70+rows*(h+66)),BG); d=ImageDraw.Draw(I); d.text((20,16),title,font=F,fill=FG)
    for i,(cap,im) in enumerate(cells): x=20+(i%cols)*(w+20); y=70+(i//cols)*(h+66); d.text((x,y),cap,font=F,fill=(255,206,120)); I.paste(im,(x,y+44))
    I.save(name); print(name,I.size)
import os; os.makedirs('../boards',exist_ok=True); sh=lambda n:Image.open(f'../shots/{n}.png').convert('RGB'); K=Image.open('Bell_Tower_med.png').convert('RGB').resize((1920,1080),0); W=Image.open('Flooded_Crypt_med.png').convert('RGB'); B=(93,58,413,238)
board('../boards/boss_room_fight.png','Four Mages, boss room with depth: full fight',[('Concept picture',K),('Now',sh('now_court_fight_middle')),('New',sh('new_court_fight_middle')),('New, by the south gate',sh('new_court_fight_south'))],1280,2)
board('../boards/boss_room_quiet.png','Four Mages, boss room with depth: by the back wall, and in the west',[('Now',sh('now_court_calm_north')),('New',sh('new_court_calm_north')),('Now',sh('now_court_fight_west')),('New',sh('new_court_fight_west'))],1280,2)
board('../boards/water_sample.png','Four Mages, water with depth: a sample picture, not in the game',[('Concept picture',W.crop((430,120,640,238)).resize((840,472),0)),('Now',Image.open('water_base.png').convert('RGB').crop(B).resize((960,540),0)),('Sample',Image.open('water_new.png').crop(B).resize((960,540),0))],960,3)
