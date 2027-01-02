// The four bolts in flight, pointing right: fire, water, storm, earth. After pixelfx fire/fireball, water/water-orb,
// lightning/ball-lightning and nature/boulder (which adapt Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez).
import { define, Heat, burn, goo, stone, zap, flash, rng, key, hex, C, TAU, Canvas } from "./_kit.js";
const e = define({
  name: "Mages: flight", desc: "A bolt of fire, water, storm or earth flying to the right.", tags: ["projectile", "fire", "water", "storm", "earth", "loop"],
  size: [24, 16], frames: 4, fps: 12, loop: true, center: 0.5, options: { seed: 1, kind: "fire" },
  paint(k, f, o) {
    const ph = f / 4, hx = 5; // the head sits right of the middle
    if (o.kind === "fire") {
      const t = new Canvas(16, 24, 8, 17), h = new Heat(); // painted upright, then laid on its side
      h.lick(0, 0, 6, 15, 1.1, ph * TAU);
      for (let i = 0; i < 4; i++) { const u = (ph + i / 4) % 1, s = i % 2 ? 1 : -1; h.lick(s * 2.6 * (1 - u * 0.4), -2 - u * 11, 3.4 * (1 - u) + 1, 5 * (1 - u) + 2, 0.75 * (1 - u * 0.5), i * 2 + ph * TAU); }
      burn(t, h, C.fire, { tear: 0.12, grain: 3, seed: o.seed, max: 7 });
      for (let y = 0; y < 24; y++) for (let x = 0; x < 16; x++) if (t.a[y * 16 + x]) { const i = x * 24 + y; k.c[i] = t.c[y * 16 + x]; k.a[i] = 255; }
    } else if (o.kind === "water") {
      const w = (a) => Math.sin(ph * TAU + a), W = C.water, b = [{ x: hx, y: 0, r: 5 }, { x: hx - 6, y: w(0) * 0.8, r: 3.6 }, { x: hx - 10, y: w(-1) * 1.4, r: 2.3 }, { x: hx - 13.5, y: w(-2) * 1.7, r: 1.3 }];
      goo(k, b, [W[1], W[2], W[3], W[4], W[5]]);
      k.px(hx - 2, -3, C.white); k.px(hx - 1, -3, C.white); k.px(hx - 2, -2, W[6]); k.px(hx + 2, 2, W[5]); k.px(hx + 1, 3, W[5]);
      const u = f; k.disc(hx - 9 - u * 1.5, u % 2 ? 4.5 : -4.5, 1, 1, W[4]);
    } else if (o.kind === "storm") {
      const S = C.storm, l = [];
      const y = [2, -3, 3, -2][f];
      l.push([[hx - 3, 0], [hx - 6, -y * 0.9], [hx - 9, y * 0.8], [hx - 12, -y * 0.5], [hx - 15, y * 0.4]]);
      const tw = [[[hx, 0], [hx + 2, -4], [hx + 5, -5]], [[hx, 0], [hx - 2, 4], [hx - 5, 5]], [[hx, 0], [hx + 3, 4], [hx + 4, 5]], [[hx, 0], [hx - 3, -4], [hx - 5, -5]]][f];
      l.push(tw);
      zap(k, l, 2, { thin: true });
      { const t = new Canvas(24, 16, 12 + hx, 8); flash(t, 6.4, 5.4, [S[1], S[3], S[4], S[5], C.white, C.white], { n: 6, seed: o.seed + f, spike: 0.35 }); k.over(t); }
    } else {
      for (let i = 0; i < 3; i++) { const u = (ph + i / 3) % 1, r = rng(o.seed, i, 5); stone(k, hx - 7 - u * 8, (i - 1) * 3.4 + (u - 0.5) * 2, 1.25 * (1 - u * 0.4), 0, C.rock); }
      stone(k, hx, 0, 5.4, ph * TAU, C.rock, { moss: true, seed: 4 });
    }
  },
});
export const { meta, draw, still } = e;
