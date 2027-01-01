"""The falls of runner, archer and bomber: five pictures, cells 24 x 32, ground on row 25."""
import os, sys
from crowd import *
def strip(figs): 
    out = Image.new('RGBA', (120, 32))
    for i, f in enumerate(figs): out.paste(f.image(P), (i*24, 0))
    return out
def up(f, dx, dy):
    g = Fig(24, 32); g.p = {(x+dx, y+dy): c for (x, y), c in f.p.items() if 0 <= x+dx < 24 and 0 <= y+dy < 32}; return g
def parts():
    def F(): return Fig(24, 32)
    return F, (lambda p, t=NEAR: limb(F(), p, t)), (lambda q, x, y: F().grid(q, x, y))
FLAT = ["..BHHBB..", ".BHHHHBB.", "BHHBBBBBB", "KBBBBkkBk", "KKBBBkkBk", ".KKKBBBB."]
DOWN = ["..llmmm....", ".lmmmmmmm..", "lmmmmmkkkm.", "lmmmmkBBBk.", "lmmmkBkkBk.", "mmmmkKkkBB.", ".nmmmkBBB..", "..nnnnkk..."]
def runner_fall():
    F, b, g = parts(); rag = ["...a...a....", "..xx.xxx....", ".xxxxxyyyyz.", "xxyyyyyyyzzz", ".yyzyyyzyzz."]
    a = [up(runner('S', 1), 0, -5)]
    f = F(); f.over(b([(7,21),(3,22),(2,24)])).over(b([(16,21),(20,22),(21,24)], 'BKD')).over(g(["....a..a....", ".a.xxxxxx.a.", ".xxxxyyyyyz.", "xxxyyyyyyyzz", "xxyyyyyyyyzz", "xyyyyyyyyzzz"], 6, 11)).over(g(SKULL['S'], 7, 15)); a.append(f)
    f = F(); f.over(b([(2,24),(7,23)])).over(b([(16,23),(21,24)], 'BKD')).over(g(rag, 2, 17)).over(g(SKULL['E'], 12, 15)); a.append(f)
    f = F(); f.over(b([(1,24),(6,24)])).over(g(rag[1:], 2, 21)).over(g(FLAT, 13, 19)); a.append(f)
    f = F(); f.over(b([(1,24),(4,24)])).over(g([".xxx.xyy....", "xxyyyyyyyzzz"], 2, 23)).over(g(FLAT, 13, 19)).over(b([(21,24),(22,24)], 'BKD')); a.append(f)
    return strip(a)
def archer_fall():
    F, b, g = parts(); a = [up(archer('S', 0), -4, -5)]; bow = lambda y: g(["wWw.....wWw", ".wwWWwWWww."], 12, y)
    f = F(); f.over(g(["...lmmmmmn...", "..llmmmmmmn..", ".llmmmgmmmmn.", ".lmmmgggmmmn.", "llmmmmgmmmmnn", "lmmmmmgmmmmmn", "lmnmmmmmmnmmn"], 5, 18)).over(g(HOOD['S'], 5, 7)).over(bow(23)); a.append(f)
    f = F(); f.over(g(["....lmmmmmn...", "..llmmmmmmmn..", ".lmmmmgmmmmmnn", "lmmnmmmmmmnmmn"], 4, 21)).over(g(HOOD['E'][1:], 6, 11)).over(bow(23)); a.append(f)
    f = F(); f.over(g(["..llmmmmmmmmn..", "llmmmmmmmmmmmnn", "lmmnmmmmnmmmnmn"], 1, 22)).over(g(DOWN, 11, 16)).over(bow(24)); a.append(f)
    f = F(); f.over(g([".llmmmmmmmn..", "lmmmnmmmmmmnn"], 1, 23)).over(g(DOWN, 11, 17)); f.over(g(["wWw", ".ww"], 20, 23)); a.append(f)
    return strip(a)
def bomber_fall():
    F, b, g = parts(); B = lambda x, y, r: up(ball(40, 40, x, y, r, r, '5123', (-.95, -.1, .7)).grid(['.wW', 'wW.'], x+2, y-r-1), 0, 0)
    a = [up(bomber('S', 0), -4, -5)]
    f = F(); f.over(b([(8,21),(4,21),(3,24)])).over(b([(14,21),(18,21),(19,24)], 'BKD')).over(g(SKULL['S'], 7, 8)).over(B(12, 19, 5)).over(b([(7,15),(3,14),(2,10)])); a.append(f)
    f = F(); f.over(b([(2,24),(7,23)])).over(g(RIBS['S'], 4, 18)).over(g(SKULL['E'], 4, 11)).over(B(17, 20, 5)); a.append(f)
    f = F(); f.over(b([(1,24),(6,24)])).over(g(FLAT, 5, 19)).over(B(18, 20, 4)); a.append(f)
    f = F(); f.over(b([(1,24),(4,24)])).over(g(FLAT, 4, 19)).over(B(18, 20, 4)); a.append(f)
    return strip(a)
if __name__ == '__main__':
    o = sys.argv[1]
    for n, fn in (('RunnerFall', runner_fall), ('ArcherFall', archer_fall), ('BomberFall', bomber_fall)): fn().save(f'{o}/{n}.png')
