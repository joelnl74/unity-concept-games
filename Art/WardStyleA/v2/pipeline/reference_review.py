"""Folders for the question "how close is the game to our own reference art?".

python reference_review.py <folder with the game pictures of one version> <out>
Makes <out>/A and <out>/B, one for each reviewer, with the sides swapped. Always the same 19 pictures, so that two versions can be compared.
"""
import glob, os, shutil, sys
from pathlib import Path
REF = Path(__file__).resolve().parents[2]/'references'
SET = dict(rooms=['warrior/A_l_start', 'spells_rooms/L_clock_calm', 'spells_rooms/L_sluice_calm', 'spells_rooms/L_bonewall_calm', 'spells_rooms/L_anchor_calm'],
           fight=['warrior/A_l_7Fighting', 'warrior/A_l_9Fighting', 'spells_rooms/L_wheel_fight', 'spells_rooms/L_sun_fight', 'mage/A_l_12Fighting'],
           boss=['boss/B_2', 'boss/B_5', 'boss/B_6'],
           spell=['warrior/T_cast1_Meteor', 'spells_rooms/F_fire2', 'spells_rooms/F_thunder', 'spells_rooms/F_earth2', 'spells_rooms/F_steam', 'spells_rooms/F_mud'])
QUESTION = '''# How close are the two sets?

Two folders with pictures of the same pixel art game, set_%(r)s and set_%(g)s. How close is the look of one to the other, 0 to 100?

| Points | Meaning |
|---|---|
| 50 | same idea, obviously a different look |
| 70 | same style, several differences seen at once |
| 80 | differences seen only side by side |
| 90 | a close match, small differences found by careful comparing |
| 100 | cannot be told apart |

Judge shape, proportions, colour, light, surface (size and cleanness of the pixels, number of tones, outlines) and how clean it looks.
Not a difference to count: another camera, another layout of the room, other positions, how many figures there are, the interface, and figures or things that only one set has. Compare what both sets show.

| Part | set_%(r)s | set_%(g)s |
|---|---|---|
| Heroes (mages and the knight) | Heroes, Mage_Blue, Mage_Green, Mage_Orange, Mage_Violet | all pictures, best in rooms_1, rooms_2, fight_2, boss_2 |
| Enemies (skeleton, armoured brute, archer) | Enemies, 01_Ward, 02_Chain | fight_1 to fight_5, rooms_4 |
| Boss (the one with the bell on the head) | 04_Warden, Bell_Tower, Enemies (lowest row) | boss_1 to boss_3 |
| Spells | Elemental_Combos, 01_Ward, 02_Chain, 03_Magma | spell_1 to spell_6, fight_1, fight_3, fight_4 |
| Rooms and light | 01_Ward, Abbey_Kit, Bell_Tower, Flooded_Crypt | rooms_1 to rooms_5, fight_2, boss_1 to boss_3 |

Look at every picture whole, then cut out and enlarge what you compare (whole steps, nearest neighbour), so that figures of both sets stand side by side at about the same height.

Report, at most 700 words:
1. One number for each of the five parts, with one sentence why, and how sure you are.
2. One number for every picture of set_%(g)s: how close it is to set_%(r)s as a whole.
3. For each part the three largest differences, largest first. Say what set_%(r)s does and what set_%(g)s does, the picture and place (x, y), and whether it lies in the drawing itself or in how the game shows it (light, brightness, size, covering, camera).
4. The part where one change would bring the two sets closest together, and which change.
'''
if __name__ == '__main__':
    src, out = sys.argv[1:3]
    for who, r, g in (('A', 1, 2), ('B', 2, 1)):
        d = f'{out}/{who}'
        for n in (f'set_{r}', f'set_{g}', 'crops'): os.makedirs(f'{d}/{n}')
        for f in glob.glob(f'{REF}/*.png'): shutil.copy(f, f'{d}/set_{r}')
        for k, v in SET.items():
            for i, n in enumerate(v, 1): shutil.copy(f'{src}/{n}.png', f'{d}/set_{g}/{k}_{i}.png')
        open(f'{d}/QUESTION.md', 'w', encoding='utf-8').write(QUESTION % dict(r=r, g=g))
