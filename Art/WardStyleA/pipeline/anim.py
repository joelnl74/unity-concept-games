"""Clips of the mage for S, E, N and W. Every clip is a list of frames, every frame a list of layers.
West is composed facing east and flipped, but with its own robe light and its own arm: the wand stays in the
mage's left hand, so it is the far arm when facing east and the near arm when facing west."""
from mage import *
def hats(h, m=False):
    f = flip if m else (lambda g: g); return {k: f(hook(f(h), k == 'low')) if k != 'mid' else h for k in ('low', 'mid', 'high')}
HATS = dict(S=hats(HAT_S), E=hats(HAT_E), W=hats(HAT_E), N=hats(HAT_N, True))
MASTER = dict(HATS)
BODY_W = rows('''
........okkkkkkkko......
.......odmkkkkllo.......
.......odmmmmlllo.......
........odmmmllmo.......
........obbBBBgGo.......
........obbbbbGGo.......
........oddmmmllo.......
.......oddmdmmlllo......
......oddmmdmmlllmo.....
......oddmmdmmlllmo.....
......oddmmdmmmllmo.....
.....oddmmmdmmmmllmo....
.....ooooooooooooooo....
''')
SLEEVE_W = rows('''
..ooo...
.ommlo..
ommmllo.
ommmlllo
odmmmllo
oddmmmdo
.oooooo.
''')
LEG = rows('''
.osso
.osso
oSSso
ooooo
''')
LEG_E = rows('''
.oso..
.osso.
oSSSo.
ooooo.
''')
FAR_LEG = [r.replace('s', 'k').replace('S', 's') for r in LEG_E]   # the far boot is one value darker
FAR_FOOT = [r.replace('S', 's') for r in LEG]
def lower(body, dx, n=4):
    """Lean the last n robe rows sideways; the lowest rows lean most."""
    out = body[:-n]
    for i, r in enumerate(body[-n:]):
        d = round(dx*(i+1)/n); r = ('.'*9+r+'.'*9); out.append(r[9-d:9-d+24])
    return out
PARTS = dict(S=(BODY_S, SL, SR, WAND), N=(BODY_N, SL, SR, flip(WAND)), E=(BODY_E, SLEEVE_E, None, WAND_E), W=(BODY_W, SLEEVE_W, None, WAND))
def pose(f, hat='mid', trail=None, hy=0, up=0, feet=None, robe=0, hem=4, arm=(0, 0), lean=0, by=0):
    """hy hat height, up chest height, by whole body height, arm = (free sleeve, wand sleeve) height, lean = upper body forward."""
    body, a, b, wand = PARTS[f]; body = breathe(body) if up else body; body = body[:-3] + [body[-2], '.....oooooooooooooooo...'] if feet else body;   # walking: robe one row shorter and closed, so the boots show
    body = lower(body, robe, hem) if robe else body
    ly = []
    if feet is None: ly.append((BOOTS_S if f in 'SN' else BOOTS_E, (X+(7 if f in 'SN' else 6), Y+30)))
    else:
        for i, (x, y) in enumerate(feet): ly.append(((FAR_FOOT if i == trail else LEG) if f in 'SN' else (FAR_LEG, LEG_E)[i], (X+x, Y+28+y)))
    L, U = X+lean, Y-up+by; H = up if f in 'EW' else 0   # from the side the wand hand stays still, so it never closes a gap under the brim
    w = (X+16+lean, U+H+16+arm[1]) if f == 'E' else (X+14+lean+arm[0], U+H+17+arm[1]) if f == 'W' else (L+19, U+16+arm[1]) if f == 'S' else (L-4, U+16+arm[1])
    if f == 'E': ly.append((wand, w))
    ly.append((body, (L, Y+17+by)))
    if f == 'E': ly.append((a, (L+7+arm[0], U+19)))
    elif f == 'W': ly += [(a, (L+7+arm[0], U+19+arm[1])), (wand, w)]
    else:
        l, r = (arm if f == 'S' else arm[::-1]); ly += [(a, (L+3, U+19+l)), (b, (L+16, U+19+r)), (wand, w)]
    ly.append((HATS[f][hat], (L, Y+hy+by)))
    return ly
def idle(f): return [pose(f), pose(f, up=1), pose(f, 'low', -1, 1), pose(f, 'high')]
def walk(f):
    if f in 'SN':
        l, r = 7, 13
        fr = []
        for k in range(6):
            first = k < 3; j = k % 3                       # first half: left boot carries the weight
            lift = (0, -1, -2)[j]; s = 1 if first else -1  # contact, swing, passing: hem and arms come back in two steps
            front, back = (-1, -1, 0)[j], (1, 0, 0)[j]
            fr.append(pose(f, ('mid', 'high', 'low')[j], trail=(1 if first else 0) if j < 2 else None, by=(0, 0, -1)[j], feet=[(l, 0), (r, lift)] if first else [(l, lift), (r, 0)],
                           robe=(s, s, 0)[j], hem=(4, 2, 4)[j], arm=(front, back) if first else (back, front)))
        return fr
    xs = [14, 11, 7, 3, 5, 10]; ys = [0, 0, 0, -1, -1, -1]   # one boot over the cycle: three frames planted, three in the air
    return [pose(f, ('mid', 'high', 'low')[k % 3], by=(0, 0, -1)[k % 3], lean=1, robe=(-3, -2, -2)[k % 3], arm=(((-1, 0, 1, 1, 0, -1) if f == 'E' else (0, 0, 1, 1, 0, 0))[k], 0),
                 feet=[(xs[(k+3) % 6], ys[(k+3) % 6]), (xs[k], ys[k])]) for k in range(6)]
CAST_SIDE = rows('''
.ooooo.........
ommmmmooooooo..
olmmmmmhhwwwwwo
odmmmmmhhooooo.
.odmmmdoo......
..oddddo.......
...oooo........
''')
CAST_UP = rows('''
............o.
...........owo
..........owo.
.oooo....owWo.
ommmmoo.owWo..
ommmmmhhwWo...
oddmmmhhoo....
.oddmmoo......
..oddddo......
...oooo.......
''')
CAST_S = rows('''
..ooo.....
.ollmoo...
.olllmmoo.
.odllmmmmo
..oddmmhho
...oodmhho
......oowo..
.......oowo.
........owo.
.........owo
..........o.
''')
WAND_SHORT = rows('''
.....oo.
....owo.
...owWo.
.oowWo..
ohhoo...
ohho....
.oo.....
''')
CAST_N = rows('''
..o..........
.owo.........
.owo.........
.owo.........
.owo.........
.oWo.........
.ohhooo......
.ohhllmmoo...
..oollmmmmoo.
...olmmmmmmmd
...oddmmmmmdd
....oodddddoo
......ooooo..
''')
def near(g):
    """Facing west the wand arm is the near one and catches the light."""
    t = '\n'.join(g)
    for x, y in (('ommmmmooooooo', 'ommlllooooooo'), ('olmmmmmhh', 'ommmlllhh'), ('odmmmmmhh', 'oddmmmmhh'), ('ommmmoo.', 'ommlloo.'), ('ommmmmhhw', 'ommmllhhw')): t = t.replace(x, y)
    return t.split('\n')
def cast(f):
    out = []
    for hat, lean, a in (('low', 2, 0), ('mid', 1, 1), ('high', 0, 2)):
        ly = [(BOOTS_S if f in 'SN' else BOOTS_E, (X+(7 if f in 'SN' else 6), Y+30))]
        if f in 'EW':
            L = X+lean; ly.append((lower(PARTS[f][0], -lean, 4), (L, Y+17)))
            if f == 'E': ly.append((SLEEVE_E, (L+6, Y+19)))
            arm = near if f == 'W' else (lambda g: g); ly.append((arm(CAST_UP), (L+11, Y+16)) if a == 2 else (arm(CAST_SIDE), (L+11-(a == 1), Y+18)))
        elif f == 'S':
            L = X; ly += [(BODY_S, (L, Y+17)), (SL, (L+3, Y+19-(a == 0)))]
            ly += [(SR, (L+16, Y+19)), (WAND_SHORT, (L+19, Y+18))] if a == 2 else [(CAST_S, (L+16, Y+19-a))]
        else:
            L = X; ly.append((BODY_N, (L, Y+17)))
            ly += [(SL, (L+2, Y+17)), (flip(WAND), (L-6, Y+13))] if a == 2 else [(CAST_N, (L-5, Y+10+a))]
            ly.append((SR, (L+16, Y+19-(a == 0))))
        ly.append((HATS[f][hat], (L, Y+((1 if a == 0 else 0) if f == 'S' else 0))))
        out.append(ly)
    return out
CLIPS = dict(idle=(idle, 140), walk=(walk, 90), cast=(cast, (60, 80, 120)))
def dress(mage):
    """Put this mage's hat on the shared rig."""
    import family; HATS.clear(); HATS.update(MASTER if mage == 'violet' else family.hat_set(mage, MASTER))
def render(f, clip, colours):
    fr = [frame(l, colours) for l in CLIPS[clip][0](f)]
    return [im.transpose(Image.FLIP_LEFT_RIGHT) for im in fr] if f == 'W' else fr
