// Several boiling jets break through the floor one after the other. The column with its torn edge, flared head and base ring follows
// pixelfx water/geyser (adapts Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez).
import { define, puffs, ring, flash, rng, key, noise2, hex, clamp, C, TAU, SY } from "./_kit.js";
const J = [[-0.02, -0.5, 0.8, 0], [-0.62, -0.12, 0.72, 1], [0.6, -0.2, 0.82, 0], [0.02, 0.12, 1, 0], [-0.4, 0.55, 0.56, 1], [0.48, 0.52, 0.62, 1]];
const e = define({
  name: "Mages: geyser field", desc: "Boiling jets break out of the floor one after another, steam tears off their heads.", tags: ["water", "fire", "earth", "geyser", "one-shot"],
  size: [128, 144], frames: 8, options: { R: 56, seed: 3 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, W = C.water, Hm = 84, steam = [], ramp = C.steam.slice(1);
    flash(k, R * key([0.95, 1, 0.98, 0.92, 0.8, 0.6, 0.3], f), R * SY * key([0.95, 1, 0.98, 0.92, 0.8, 0.6, 0.3], f), f === 0 ? [W[2], W[4], W[5], W[6]] : [W[0], W[1]], { n: 13, seed, spike: 0.3, core: f ? 0.1 : 0 });
    ring(k, R * key([0.9, 1, 1.02], f), W[key([6, 5, 3], f)], { gap: 0.3 + f * 0.14, seed, w: f < 2 ? 2 : 1 });
    J.forEach(([jx, jz, big, late], n) => {
      const g = f - late, x = jx * R, y = jz * R * SY, h = Hm * big * key([0.56, 0.9, 1, 0.96, 0.74, 0.4], g), w = 3.2 + 4.2 * big, gone = key([0, 0, 0, 0, 0.1, 0.3], g);
      if (g < 0) { k.disc(x, y, 5, 3, W[5]); return; }
      for (let j = 0; j < 2; j++) ring({ px: (a, b, c) => k.px(a + x, b + y, c) }, w * (1.3 + j * 0.9 + g * 0.3), W[key([6, 5, 4, 3, 2, 1], g + j)], { gap: 0.25 + g * 0.08, seed: seed + n + j + f });
      if (g > 5) return;
      k.box(x - w * 2, y - h - 2, x + w * 2, y + 3, (px, py) => {
        const v = (y - py) / h, d = px - x;
        if (v > 1 || v < gone - 0.04 - Math.abs(d / w) * 0.1) return v < 0 && gone < 0.1 && Math.hypot(d / w, (py - y) / 3) < 1 ? W[6] : 0;
        const rag = noise2(py / 5 + f * 2.4 + n * 9, d > 0 ? 3 : 8, seed) * 0.28, hw = w * (0.62 + 0.3 * Math.pow(1 - clamp(v * 5), 2) + 0.55 * v ** 3 - (g > 2 ? (g - 2) * 0.13 : 0) + rag);
        const s = d / hw;
        if (Math.abs(s) > 1) return 0;
        const st = noise2(px / 1.7 + n * 5, (py + f * 23) / 13, seed + 4);
        if (g === 0) return s > 0.5 ? W[5] : C.white;
        if (s > 0.62) return W[st > 0.2 ? 3 : 2];
        if (s < -0.66) return W[5];
        return st > 0.38 ? W[6] : st > -0.15 ? W[5] : st > -0.5 ? W[4] : W[3];
      });
      // boiling head: water and steam tear off
      for (let j = 0; j < 5; j++) {
        const r = rng(seed, n, j, 9), a = r.range(0, TAU), q = w * key([0.5, 0.9, 1.15, 1.35, 1.5, 1.6], g);
        steam.push({ x: x + Math.cos(a) * q, y: y - h + Math.sin(a) * q * 0.55 - (g > 2 ? (g - 2) * 2 : 0), r: w * key([0.6, 0.8, 0.85, 0.75, 0.6, 0.46], g) * r.range(0.75, 1.15), d: jz * 10 + Math.sin(a) * 0.5, e: key([0, 0, 0.12, 0.36, 0.56, 0.74], g) });
      }
      for (let j = 0; j < 5; j++) { // drops falling off the head
        const r = rng(seed, n, j, 11), u = clamp((g - 0.6 - j * 0.3) / 3.4), s = r.sign();
        if (u <= 0 || u >= 1) continue;
        const X = x + s * (w + r.range(3, 11) * u), Y = y - h * (1 - u * u * 0.95) * r.range(0.8, 1);
        k.line(X, Y, X, Y + 2, W[5]); k.px(X, Y + 2, W[6]);
      }
    });
    puffs(k, steam, f === 0 ? [W[5], W[6], C.white] : f > 3 ? C.steam.slice(0, 5) : ramp, { seed });
  },
});
export const { meta, draw, still } = e;
