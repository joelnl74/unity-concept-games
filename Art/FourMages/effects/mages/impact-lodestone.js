// Storm and earth together: stones are dragged inward along violet arcs, meet in the middle and pop.
// The gathering streaks follow pixelfx explosions/implosion (adapts Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez).
import { define, flash, ring, zapRing, arc, zap, chips, stone, sparks, rng, key, C, TAU, SY, lerp } from "./_kit.js";
const e = define({
  name: "Mages: lodestone", desc: "Violet arcs haul stones in from all around; they meet in the middle with a small pop.", tags: ["storm", "earth", "pull", "one-shot"],
  size: [128, 112], frames: 8, options: { R: 57, seed: 8 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, S = C.storm, N = 13;
    if (f < 5) {
      const at = (i, g) => {
        const r = rng(seed, i, 12), a = ((i + r.range(-0.3, 0.3)) / N) * TAU + g * 0.16, late = r.range(0, 0.6), q = Math.max(0, g - late) / (4.6 - late);
        const d = R * r.range(0.78, 0.9) * (1 - Math.pow(q, 1.5) * 0.9);
        return { x: Math.cos(a) * d, z: Math.sin(a) * d, h: R * 0.24 * Math.sin(Math.min(1, q * 1.2) * Math.PI) * r.range(0.5, 1.2) + 2, r: r.range(3, 6.8), i, a, d };
      };
      const list = Array.from({ length: N }, (_, i) => at(i, f));
      flash(k, R * key([0.96, 0.86, 0.7, 0.5, 0.34], f), R * SY * key([0.96, 0.86, 0.7, 0.5, 0.34], f), [S[0], S[1]], { n: 15, seed: seed + f, spike: 0.35, core: -0.25 });
      zapRing(k, { R: R * key([0.96, 0.84, 0.64, 0.44, 0.28], f), n: 9, skip: key([0, 0.2, 0.25, 0.25, 0.2], f), level: key([3, 2, 2, 2, 2], f), seed: seed + f });
      if (f > 0) ring(k, R * key([0, 1, 0.84, 0.66, 0.46], f), S[2], { gap: 0.5, n: 12, rough: R * 0.05, seed: seed + f + 4, w: 1 });
      // streaks: where the floor is being dragged inward
      for (let i = 0; i < 18; i++) {
        const r = rng(seed, i, f, 3), a = r.range(0, TAU), d = R * r.range(0.45, 0.98) * key([1, 0.96, 0.84, 0.66, 0.5], f), L = R * r.range(0.08, 0.2);
        k.line(Math.cos(a) * d, Math.sin(a) * d * SY, Math.cos(a - 0.1) * (d + L), Math.sin(a - 0.1) * (d + L) * SY, S[i % 3 ? 2 : 3]);
      }
      const arcs = list.filter((q) => (q.i + f) % 2 === 0).map((q) => arc(rng(seed, q.i, f, 4), 0, 0, q.x, q.z, 0, 0.36, 3).map(([x, y], i, l) => [x, y - (q.h * i) / (l.length - 1)]));
      zap(k, arcs, f === 0 ? 3 : f === 4 ? 3 : 2);
      const c = R * key([0.2, 0.17, 0.2, 0.26, 0.34], f);
      flash(k, c, c * 0.8, [S[3], S[4], S[5], C.white], { n: 7, seed: seed + f, spike: 0.45, y: -2 });
      list.sort((a, b) => a.z - b.z).forEach((q) => stone(k, q.x, q.z * SY - q.h, q.r * key([1, 1, 1, 0.92, 0.8], f), f * 0.7 + q.i, C.rock, { moss: q.i % 3 === 0, seed: q.i + seed, hot: [S[2], S[1]] }));
    }
    if (f === 5) {
      flash(k, R * 0.5, R * 0.4, [S[2], S[3], S[4], S[5], C.white, C.white], { n: 10, seed, spike: 0.5, y: -R * 0.06 });
      zapRing(k, { R: R * 0.62, n: 7, skip: 0.15, level: 2, seed });
    }
    if (f === 6) { ring(k, R * 0.72, S[2], { gap: 0.52, rough: 3, seed: seed + 1 }); zap(k, [0.4, 2.3, 4.1].map((a, i) => arc(rng(seed, i, 6), Math.cos(a) * 9, Math.sin(a) * 9, Math.cos(a) * R * 0.5, Math.sin(a) * R * 0.5, 4, 0.3, 3)), 1); }
    chips(k, f, { n: 11, R: R * 0.72, up: 0.8, seed, size: [1.4, 3.2], from: 5, life: 3.5, r0: 0.4 });
  },
});
export const { meta, draw, still } = e;
