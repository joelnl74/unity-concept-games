"""Which cells of the floor map an object takes, and what they become."""
W={'column':(1,'0'),'pillar':(1,'0'),'angel':(1,'0'),'waypost':(1,'0'),'winch':(1,'0'),'reliquary':(3,'0'),'sarcophagus':(3,'0'),'cart':(3,'0'),'valve':(3,'0'),'gear':(3,'0'),'hoist':(3,'0'),'bell_frame':(3,'0'),'coffin':(3,'3'),'pew':(3,'3'),'pew_broken':(3,'3'),'pilgrim_closed':(3,'3')}
def foot(g,o):
    w,c=W.get(o['thing'].split(' ')[0],(1,'3')); i,j=g.cell(o['x'],o['y']+.1); return [(a,b) for a in range(i-w,i+w) for b in(j,j+1)],c
