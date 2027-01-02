"""First floor: The North Walk, reworked from the Ward Catacombs v2 package for four players and groups of enemies."""
L = dict(
 id='north_walk', name='The North Walk', size=(90, 60), pad=(7, 8, 7, 5),
 surfaces=[
  ('stone', [[4,40,18,52],[19,43,26,48],[27,30,47,52],[23,29,26,34],[34,20,40,29],[28,6,65,19],[48,35,56,42],[57,28,79,46],[57,20,64,27],[73,24,79,27],[69,11,83,23],[46,47,49,53]]),
  ('tiles', [[8,22,22,34],[50,47,56,55]]),
  # dark passages: only enemies come out of these
  ('dark', [[80,35,84,39],[66,47,70,51],[24,9,27,13]]),
  ('rug', [[10,42,12,50],[36,22,38,28],[75,14,77,26]]),
  ('pool', [[41,12,50,14]]),
 ],
 roses=[],  # medallions and grave slabs in the floor
 graves=[(36,13),(38,13),(54,15),(56,15),(58,15),(31,37),(41,46),(43,46),(62,33),(64,33)],
 start=(11,42), exit=(76,12),
 route_long=[(11,42),(11,46),(37,46),(37,17),(61,17),(61,34),(76,34),(76,12)],
 route_short=[(11,42),(11,46),(37,46),(37,38),(61,38),(61,34),(76,34),(76,12)],
 # one large thing per room, on the wall or in the floor; ghosts are props that only block, because the landmark shows in their place
 landmarks=[
  dict(room='landing', art='abbey_gate', at=(11.5,40)),
  dict(room='fork', art='floor_book', at=(37.5,41.5)),
  dict(room='library', art='books', at=(13.5,22), gable=(8,18,14), flat=True),
  dict(room='gallery', art='rose_window', at=(42.5,6), gable=(37,47,-2), lift=.1),
  dict(room='crossing', art='hoist_wheel', at=(52.5,35), gable=(49,55,27)),
  dict(room='storage', art='cask', at=(53.3,47)),
  dict(room='bell_hall', art='floor_bell', at=(69.5,37.5)),
  dict(room='stair_room', art='skull_stair', at=(76.5,11), gable=(72,80,2), flat=True),
 ],
 ghosts=[('oak_shut',11,40),('bookcase',10,22),('bookcase',16,22),('stair_skull',76,11)],
 props=[
  ('column',6,40),('column',16,40),('brazier',5,43),('brazier',17,43),('pew',5,48),('pew',5,51),('pew',17,51),('leaves',9,52),
  ('window',20,43),('sconce',22,42),('window',25,43),('window',24,29),('waypost',28,43),
  ('iron_open',30,30),('iron_open',44,30),('angel',33,31),('angel',41,31),('pillar',28,51),('barrel',46,36),('crate',46,44),('chips',32,45),('moss',29,38),('candles',46,51),('candles',28,34),('bones',43,49),
  ('window',19,22),('desk',10,26),('lectern',14,27),('candelabra',9,31),('scroll_crate',21,24),('books',12,32),('pilgrim_closed',15,24),
  ('column',29,6),('window',33,6),('banner',36,6),('sconce',48,5),('window',51,6),('banner',53,6),('iron_open',57,6),('column',61,6),('reliquary',64,7),('pillar',32,10),('moss',49,16),('urns',29,18),('candelabra',52,18),('pew_broken',46,19),('candles',64,18),
  ('sconce',48,34),('sconce',56,34),('weight_raised',52,39),
  ('seal_shut',68,28),('bell_frame',61,45),('brazier',58,36),('brazier',78,40),('grave',58,43),('chips',73,43),('pillar',78,45),('bones',62,31),('candles',64,45),
  ('brazier',73,13),('brazier',79,13),('burial_bay',71,11),('ossuary',81,11),('urns',82,21),('coffin',71,20),('candles',70,16),
  ('chest_locked',57,12),('crate',51,48),('barrel',56,48),('scroll_crate',55,54),('candles',51,54),
 ],
 rooms=[
  dict(id='landing', name='Abbey landing', rect=[4,40,18,52], entry=(11,42), safe=True),
  dict(id='fork', name="Scribe's fork", rect=[27,30,47,52], entry=(28,46)),
  dict(id='library', name='Scriptorium', rect=[8,22,22,34], entry=(21,32), safe=True, reward='chest'),
  dict(id='gallery', name='Glass gallery', rect=[28,6,65,19], entry=(37,18), reward='chest'),
  dict(id='crossing', name='Weight crossing', rect=[48,35,56,42], entry=(49,38)),
  dict(id='storage', name='Store room', rect=[50,47,56,55], entry=(51,51), safe=True),
  dict(id='bell_hall', name='Bell hall', rect=[57,28,79,46], entry=(58,38)),
  dict(id='stair_room', name='Skull stair', rect=[69,11,83,23], entry=(76,21), safe=True),
 ],
 openings=[
  dict(a='landing', b='fork', rect=[19,43,26,48], axis='EW'), dict(a='fork', b='library', rect=[23,29,26,34], axis='EW'), dict(a='fork', b='gallery', rect=[34,20,40,29], axis='NS', hint='long way, reward'), dict(a='fork', b='crossing', rect=[48,35,48,42], axis='EW', hint='short way, danger'), dict(a='crossing', b='bell_hall', rect=[56,35,57,42], axis='EW'), dict(a='gallery', b='bell_hall', rect=[58,20,64,27], axis='NS'), dict(a='fork', b='storage', rect=[46,48,49,53], axis='EW'), dict(a='bell_hall', b='stair_room', rect=[73,24,79,27], axis='NS'),
 ],
 stairs=[dict(prop='oak_shut', at=(11,41), way='up', note='where the party comes from, stays shut'), dict(prop='stair_skull', at=(76,12), way='down', note='exit to the next floor')],
 encounters=[
  dict(id='fork', name="Scribe's fork", zone=[27,32,47,48], budget=8, gates=['fork_left','fork_right']),
  dict(id='gallery', name='Glass gallery', zone=[30,6,65,19], budget=6, gates=['gallery_west','gallery_north']),
  dict(id='bell_hall', name='Bell hall', zone=[59,30,79,46], budget=12, gates=['bell_east','bell_south']),
 ],
 gates=dict(
  fork_left=dict(kind='door', door=(30,30), cells=[[29,31],[30,31],[31,31],[30,32]], facing='S'),
  fork_right=dict(kind='door', door=(44,30), cells=[[43,31],[44,31],[45,31],[44,32]], facing='S'),
  gallery_west=dict(kind='dark', cells=[[25,10],[25,11],[25,12],[26,10],[26,11],[26,12]], facing='E'),
  gallery_north=dict(kind='door', door=(57,6), cells=[[56,7],[57,7],[58,7],[57,8]], facing='S'),
  bell_east=dict(kind='dark', cells=[[82,36],[82,37],[82,38],[81,36],[81,37],[81,38]], facing='W'),
  bell_south=dict(kind='dark', cells=[[67,49],[68,49],[69,49],[67,48],[68,48],[69,48]], facing='N'),
 ),
 weight=dict(prop=(52,38), danger=[51,38,53,40]),
)
