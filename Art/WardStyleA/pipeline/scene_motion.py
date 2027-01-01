"""Scene test for moving poses: scene_motion.py <reference png> <export folder> <out prefix>
Walk and cast frames of every facing at true scale over the storm, the wave, the red lanes and the crowd."""
import sys
from PIL import Image
from kit import CELL
from scene import room, put
POSES = [('cast_E', 0, (262, 168)), ('cast_N', 0, (372, 330)), ('cast_S', 0, (634, 277)), ('walk_W', 0, (560, 208)), ('walk_E', 1, (96, 262)),
         ('cast_W', 1, (540, 296)), ('walk_S', 2, (243, 248)), ('cast_S', 1, (560, 312)), ('walk_N', 4, (210, 330)), ('cast_N', 2, (230, 215)), ('cast_S', 2, (420, 215)), ('cast_E', 2, (600, 330))]
ref, d, out = sys.argv[1:4]; bg = room(ref)
for n, i, at in sorted(POSES, key=lambda p: p[2][1]): put(bg, Image.open(f'{d}/{n}.png').convert('RGBA').crop((i*CELL, 0, i*CELL+CELL, CELL)), at)
bg = bg.convert('RGB'); bg.save(out+'_768.png'); bg.crop((60, 110, 700, 360)).resize((1920, 750), 0).save(out+'_x3.png')
