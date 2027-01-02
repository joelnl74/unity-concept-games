"""Bones that fall from the vault (four kinds, each with the streak of its fall) and the dust and steam rows of the particle sheet.
python debris.py <old Particles.png> <out folder>"""
import sys, math, random
from PIL import Image
K = {'#': (26, 12, 34, 255), 'L': (226, 210, 184, 255), 'M': (178, 156, 140, 255), 'D': (116, 96, 104, 255), 'o': (40, 22, 44, 255)}
BONES = ['''
...######...
..#LLLLLM#..
.#LLLLLLMM#.
#LLLLLLLMMD#
#LooLLooMMD#
#LoooLoooMD#
#LLooLooLMD#
.#LLLoLLMD#.
..#LMLMLD#..
..#MoMoMD#..
...######...''', '''
........###.
.......#LM##
.......#LLM#
......#LMD#.
.....#LMD#..
....#LMD#...
...#LMD#....
.##LMD#.....
#LLMD#......
#MLM#.......
.###........''', '''
....####....
..##LLMM##..
.#LL#MM#MD#.
#L###MD###D#
#LLM#MD#MMD#
.###.MD.###.
#LLM#MD#MMD#
.###.MD.###.
.#LM#MD#MD#.
..##.##.##..
............''', '''
..######....
.#LLLLMM#...
#LLLLLMMM#..
#LLooLLMMD#.
#LoooLLoMD#.
.#LooLooMD##
.#LLoLLLMMD#
..#MLLMLMoD#
...##MoMD##.
.....####...
............''']
FIRE = ((255, 240, 176, 255), (255, 184, 69, 255), (226, 104, 31, 255), (150, 46, 28, 255))
SPARKS = [[(8, 6, 0), (8, 7, 0), (7, 8, 1), (7, 9, 2)], [(8, 6, 0), (7, 7, 1), (7, 8, 2), (6, 9, 3)], [(8, 6, 0), (8, 7, 1), (7, 8, 2)], [(7, 6, 1), (8, 7, 1), (8, 8, 2), (9, 9, 3)], [(8, 7, 1), (8, 8, 2)], [(7, 7, 1), (8, 8, 3)], [(8, 7, 2)], [(8, 7, 3)]]
def bones():
    o = Image.new('RGBA', (64, 32)); p = o.load()
    for k, t in enumerate(BONES):
        for y, row in enumerate(t.strip('\n').split('\n')):
            for x, c in enumerate(row):
                if c != '.': p[k*16+2+x, 20+y] = K[c]
        for x, top in ((4, 8), (7, 1), (8, 4), (11, 10)):  # the air it tears through
            for y in range(top, 19): a = (y-top)/(19-top); p[k*16+x, y] = ((196, 180, 176) if a > .6 else (120, 104, 128))+(int(30+150*a),)
    return o
def wisp(seed, age, pal):
    """a torn curl that opens, thins and sinks: two joined arcs, no grid of dots"""
    q = random.Random(seed); o = Image.new('RGBA', (16, 16)); p = o.load(); g = min(1, .35+age*1.1); turn = q.uniform(0, 6); thick = (2.6*min(1, .5+age*2))*(1-age*.75)
    for y in range(16):
        for x in range(16):
            u, v = (x-7.5)/(7.2*g), (y-8)/(4.6*g); r = math.hypot(u, v); a = (math.atan2(v, u)+turn) % math.tau
            if r > 1: continue
            e = abs(r-(.35+.5*a/math.tau))*6*g; cut = a/math.tau > 1-.5*age or a/math.tau < .35*age
            if e < thick and not cut: p[x, y] = pal[0 if e < thick*.35 and v < .3 else 1]
    return o
if __name__ == '__main__':
    im = Image.open(sys.argv[1]).convert('RGBA')
    for row, pal in ((5, ((112, 100, 124, 150), (76, 68, 96, 120))), (6, ((150, 164, 200, 165), (96, 108, 150, 120)))):
        for i in range(8): im.paste(wisp(row*10, (i+.4)/8, pal), (i*16, row*16))
    for i, t in enumerate(SPARKS):  # fire: a bright head with a cooling tail, no squares
        im.paste((0, 0, 0, 0), (i*16, 0, i*16+16, 16))
        for x, y, c in t: im.putpixel((i*16+x, y), FIRE[c])
    im.save(sys.argv[2]+'/Particles.png'); bones().save(sys.argv[2]+'/BoneDrop.png')
