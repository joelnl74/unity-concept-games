# verdict per object: id: (verdict, new place or None, reason). add: (picture, place, reason)
K='keep';M='move';G='group';T='turn';X='remove';R='replace'
P={
'1a_abbey_landing':('Porch chapel: pilgrims waited here for the gate bell','Bell gate at the end of the carpet',{
 26:(K,0,'frames the gate'),27:(K,0,'frames the gate'),29:(K,0,'lights the gate'),30:(K,0,'lights the gate'),
 37:(G,(-37.5,-20.38),'bench stands at the carpet, not at the wall'),40:(G,(-37.5,-23.38),'second row, same side'),41:(G,(-29.5,-23.38),'second row, other side'),
 },[]),
'1b_scribes_fork':("Cloister crossing: the ways split here",'Moon sign in the floor',{
 19:(K,0,'pair beside the passage'),20:(K,0,'pair beside the passage'),31:(K,0,'sign post where ways split'),42:(K,0,'broken pillar with its rubble, in a corner'),
 22:(G,(-11.5,-4.38),'lit alone in a corner; now an offering at the angel'),43:(G,(.5,-19.38),'lit nothing; now beside the grave slabs'),
 23:(G,(9.5,-20.38),'barrel in a cloister; goes to the store room'),33:(G,(8.5,-21.38),'crate in a cloister; goes to the store room')},[]),
'1c_scriptorium':('Writing room: monks copied books in daylight','Book wall',{
 18:(M,(-31.5,3.62),'on the middle line of the book wall'),17:(G,(-26.5,1.62),'a writer needs the window light'),21:(G,(-28.5,2.62),'light beside the desk for the evening'),
 16:(M,(-35.5,2.62),'looks like a treasure in the middle; now against the wall'),15:(G,(-32.5,1.62),'scrolls stand with the travel chest')},[]),
'1d_glass_gallery':('Church gallery: the rose window shines on the water','Rose window and its pool',{
 1:(K,0,'carries the wall'),2:(K,0,'carries the wall'),3:(G,(1.5,20.62),'altar hid in a corner; now beside the rose window'),5:(K,0,'treasure, seen from far'),
 4:(X,0,'broken pillar in the window light, no ruin around it'),9:(G,(7.5,14.62),'jugs belong at the water'),
 10:(G,(3.5,20.62),'light at the altar'),11:(G,(2.5,19.62),'candles in front of the altar'),
 12:(G,(-29.5,-20.38),'one broken bench alone; now the fourth bench of the porch')},[]),
'1e_weight_crossing':('Gear house: the weight is lifted here','Gear wall and the hanging weight',{},
 [('winch',(2.5,-8.38),'somebody has to lift the weight')]),
'1f_store_room':('Store room: wine, food and paper','Great cask',{
 39:(G,(10.5,-20.38),'barrels together under the cask'),38:(G,(10.5,-22.38),'stood in the doorway; now in the stack'),44:(X,0,'scrolls in a wine cellar'),45:(X,0,'open candles on the floor of a wooden store')},[]),
'1g_bell_hall':('Hall of the bell ringer','Bell sign in the floor',{
 24:(K,0,'one of the two fires of the hall'),28:(M,(33.5,-13.38),'stood in the mouth of the side stairs'),32:(K,0,'grave of the ringer'),34:(K,0,'his bell'),36:(K,0,'candles for him'),35:(M,(32.5,-17.38),'ruin with its rubble; one step away from the fire')},[]),
'1h_skull_stair':('Tomb entrance: the dead were laid out before going down','Skull gate',{
 6:(K,0,'pair at the gate'),7:(K,0,'pair at the gate'),8:(G,(25.5,14.62),'between coffin and niche'),13:(G,(26.5,11.62),'lay loose; now under the niche with the coffins'),14:(G,(37.5,14.62),'ashes under the niche with bones')},[]),
'2a_ossuary_landing':('Organ chapel: songs for the dead','Organ with the stairs',{
 8:(K,0,'pair at the organ'),9:(K,0,'pair at the organ'),16:(X,0,'the fire beside the song book gives light enough'),14:(X,0,'urns as filler in a chapel; the corner stays empty')},
 [('lectern',(-28.5,14.62),'song book in front of the organ'),('pew',(-36.5,6.62),'bench for the mourners'),('pew',(-26.5,6.62),'the same on the other side')]),
'2b_bone_nave':('Nave where the bones were stacked into the wall','Skull wall',{
 18:(K,0,'broken pillar in a corner'),19:(K,0,'pair at the passage'),20:(K,0,'pair at the passage'),
 15:(G,(-15.5,17.62),'the cart brings bones to the wall'),17:(G,(-9.5,17.62),'the coffin is being emptied into the wall'),7:(X,0,'the torch in the wall already lights this work')},[]),
'2c_vigil_of_the_angels':('Night watch beside a dead abbot','Great angel',{
 1:(K,0,'pair at the gate'),2:(K,0,'pair at the gate'),4:(K,0,'shrine under the bone niche'),
 10:(G,(16.5,18.62),'the tomb lies at the feet of the angel'),3:(G,(14,18.62),'watch candles at the head'),13:(G,(19,18.62),'watch light at the foot'),
 11:(G,(16.5,6.62),'second tomb against the wall, off the fighting floor'),12:(G,(19.5,6.62),'urns of the same family')},[]),
'2d_flooded_graves':('Burial hall: the water came, the graves are being emptied','Lion fountain',{
 29:(K,0,'fire at the way in'),37:(K,0,'broken pillar in a corner'),39:(M,(-12,-24.38),'coffin taken out of the water; clear of the broken pillar'),38:(G,(-8,-24.38),'the cart fetches the coffin'),
 31:(G,(-14.5,-13.38),'beside the grave slabs'),30:(M,(-1,-17.38),'pump stands at the pool it has to empty')},[('brazier',(9.5,-10.38),'second fire, so the lion has a pair')]),
'2e_relic_room':('Treasury of the abbey','Sun sign with the chest',{
 21:(K,0,'shrine beside the door'),25:(K,0,'treasure above the sun'),33:(K,0,'light at the sun'),34:(X,0,'paper crate in a treasury')},
 [('candelabra',(-25.5,-13.38),'second light, so the sun has a pair')]),
'2f_lower_stair':('Hall of the last hour','Great clock and the stairs',{
 23:(K,0,'frames the stairs'),24:(K,0,'frames the stairs'),27:(K,0,'pair at the stairs'),28:(K,0,'pair at the stairs'),
 35:(G,(37.5,-9.38),'tomb under the clock'),26:(G,(35,-9.38),'candle at that tomb'),36:(K,0,'the only thing in the south half; without it the floor looks bare'),32:(G,(-12.5,-12.38),'gravestone goes to the slabs of the flooded graves')},[]),
'3a_works_landing':('Boat landing of the water works','Anchor sign in the floor',{
 20:(K,0,'frames the stairs'),21:(K,0,'frames the stairs'),27:(K,0,'fire at the sign'),28:(M,(-46.5,-3.38),'stood one metre lower than the other fire'),30:(K,0,'sign post where ways split'),31:(K,0,'cargo'),32:(G,(-45.5,-13.38),'cargo, pushed into the corner with the barrel'),
 33:(X,0,'the lantern of the sign post already lights this')},[]),
'3b_sluice_hall':('Sluice hall: the lower gate is being repaired','Sluice gate with the fall',{
 16:(K,0,'fire at the way north'),18:(M,(-24,-15.38),'hid a window; now it stands in the corner, where the barrel stood alone'),34:(K,0,'winch of the lower gate'),39:(G,(3,-15.38),'light for the repair, clear of the wall'),
 35:(K,0,'lifting frame at the channel'),37:(G,(-2,-16.38),'lay alone in a corner; now the part to be lifted in, leaning at the frame'),36:(G,(-15.5,-16.38),'stands with the winch'),
 17:(X,0,'candles in the spray of a waterfall'),19:(X,0,'grave urns in a machine hall')},[]),
'3c_pump_gallery':('Pump gallery: the wheel drives the works','Water wheel',{
 1:(K,0,'carries the wall'),10:(K,0,'stands with the pump'),11:(K,0,'pump at the wall'),7:(G,(-1,25.62),'lay in the middle of nothing; spare gear beside the wheel'),9:(G,(-4,25.62),'winch to lift that gear'),
 8:(X,0,'church light in a machine hall')},[]),
'3d_valve_house':('Valve house: here the water is shut off','Great valve',{
 24:(K,0,'pair at the door'),25:(K,0,'pair at the door'),23:(K,0,'pipe of the great valve'),26:(K,0,'supplies at the wall'),
 22:(M,(-45.5,-29.38),'hid the great valve; goes to the tool store'),38:(G,(23.5,-2.38),'spare gear in front of the great valve, clear of its wheel'),40:(G,(39.5,-3.38),'stands with the crate')},[]),
'3e_bell_court':('Court of the bell keeper','Seal in the floor and the lit stairs',{
 2:(K,0,'frames the stairs'),3:(K,0,'frames the stairs'),4:(K,0,'looks over the court'),5:(K,0,'pair at the stairs'),6:(K,0,'pair at the stairs'),12:(K,0,'ruin in the corner'),13:(K,0,'ruin in the corner'),
 14:(G,(39.5,5.62),'tomb in the ruin, frees the floor for the boss'),15:(G,(37.5,5.62),'candle at that tomb')},[]),
'3f_tool_store':('Workshop of the water works','Tool wall',{
 43:(K,0,'treasure'),42:(G,(-35.5,-21.38),'stock at the bare wall, so the tools stay in view'),41:(G,(-34.5,-21.38),'stands with the barrel'),44:(X,0,'paper in a wet workshop'),45:(R,(-34.5,-29.38),'a smith needs a fire, not a church light')},
 [('gear',(-45.5,-23.38),'the gear that is being mended, under the tools')]),
}
# Floors and rooms whose plan is in the scene already, by the start of their name. Take one out to work on an older scene.
DONE=('1','2','3a','3b','3c','3d','3f')
FLOOR={'1':'NorthWalk','2':'Ossuary','3':'DrownedWorks'}
SWAP={('DrownedWorks',45):'brazier'}
FIRE={'brazier':'fire_brazier','candles':'fire_candles','candelabra':'fire_candelabra','waypost':'fire_waypost'}
SHADOW={'brazier':('Middle',1.2,.19,.29),'candelabra':('Small',1.3,.16,.29),'pew':None,'winch':None,'lectern':('Middle',1,.16,.29)}
def new(kind,x,y,i):
    o=[dict(ind=3,sect='Things',thing=f'{kind} {i}',name=f'{kind} {i}',x=x,y=y,sx=1,sy=1,off=False,rest='SortingGroup')]
    def s(n,pic,od,x,y,sx=1): o.append(dict(ind=4,sect='Things',thing=f'{kind} {i}',name=n,x=x,y=y,sx=sx,sy=1,off=False,rest=f'SR:{pic}.png ord{od}'))
    s('Picture',kind,0,x,y)
    if kind in FIRE: s(FIRE[kind],FIRE[kind],1,x,y)
    h=SHADOW.get(kind)
    if h: s('Contact shadow','Shadow'+h[0],-90,x+h[2],y+h[3],h[1])
    return o
def verdicts(floor):
    d={}
    for r,(u,l,ob,ad) in P.items():
        if FLOOR[r[0]]==floor:
            for i,v in ob.items(): assert i not in d,(r,i); d[i]=(r,)+v
    return d
def after(objs,floor,rooms=None):
    if rooms is None: rooms=[r for r in P if not r.startswith(DONE)]
    d=verdicts(floor); out=[]
    for o in objs:
        if o['sect']=='Things' and o['ind']>=3:
            i=int(o['thing'].split(' ')[1]); k=o['thing'].split(' ')[0]; r,v,p,_=d.get(i,(None,K,0,''))
            if r in rooms:
                if v==X: continue
                if (floor,i) in SWAP:
                    if o['ind']==3: out+=new(SWAP[floor,i],*p,i)
                    continue
                if p:
                    if o['ind']==3: ox,oy=o['x'],o['y']
                    o=dict(o,x=o['x']+p[0]-ox,y=o['y']+p[1]-oy)
        out.append(o)
    n=90
    for r,(u,l,ob,ad) in P.items():
        if FLOOR[r[0]]==floor and r in rooms:
            for k,p,_ in ad: n+=1; out+=new(k,*p,n)
    return out
