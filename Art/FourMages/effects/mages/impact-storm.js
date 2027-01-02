// Storm lands: a violet discharge that forks out over the floor. Forked bolts after pixelfx lightning/thunderclap and
// lightning/zap-hit (bolt() from its core; those two adapt Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez).
import { define, flash, zapRing, discharge, arc, zap, sparks, rng, key, C, TAU, SY } from "./_kit.js";
const e = define({
  name: "Mages: storm impact", desc: "A violet-white discharge that forks out over the floor, leaps and dies in scraps.", tags: ["storm", "lightning", "impact", "one-shot"],
  size: [128, 112], frames: 8, options: { R: 58, seed: 6 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, S = C.storm, n = Math.round(5 + R / 20), roll = key([0, 1, 2, 3, 4, 4, 5], f);
    // charged floor under it
    const pool = R * key([0.8, 0.84, 0.8, 0.7, 0.5, 0.25, 0], f);
    if (pool > 4) flash(k, pool, pool * SY, f < 3 ? [S[0], S[1], S[2]] : [S[0], S[1]], { n: 11, seed: seed + roll, spike: 0.5, core: f < 3 ? 0 : -0.3 });
    if (f < 5) zapRing(k, { R: R * key([0.86, 0.97, 1, 1, 1], f), n: R > 30 ? 9 : 6, skip: key([0, 0.15, 0.3, 0.5, 0.6], f), level: key([3, 2, 1, 1, 0], f), seed: seed + roll });
    discharge(k, { n, R: R * key([0.95, 1, 1, 0.98, 0.98, 1, 1], f), r0: R * key([0, 0, 0.06, 0.16, 0.34, 0.5, 0.66], f), level: key([3, 3, 3, 2, 1, 0, 0], f), seed: seed * 13 + roll, forks: f > 3 || R < 24 ? 0 : 1, hop: 0.06 });
    // arcs that leap off the floor and come down again
    const leaps = [];
    for (let i = 0; i < (2); i++) {
      const r = rng(seed, i, roll, 21), a = ((i + r.range(0, 0.6)) / 4) * TAU + roll, b = a + r.sign() * r.range(0.5, 1), d = R * r.range(0.4, 0.55), q = R * r.range(0.6, 0.9);
      leaps.push(arc(r, Math.cos(a) * d, Math.sin(a) * d, Math.cos(b) * q, Math.sin(b) * q, R * r.range(0.14, 0.34), 0.42, R > 30 ? 3 : 2));
    }
    if (f > 0 && f < 6) zap(k, leaps, key([3, 3, 2, 2, 1, 0], f), { thin: R < 50 });
    if (f < 2) flash(k, R * key([0.8, 0.4], f), R * key([0.56, 0.28], f), [S[3], S[4], S[5], C.white, C.white], { n: 9, seed: seed + f, spike: 0.5, y: -R * 0.06 });
    sparks(k, f, { n: Math.round(R / 5), R, up: 0.7, seed, cols: [S[5], S[4], S[3], S[3], S[2]], life: 5 });
  },
});
export const { meta, draw, still } = e;
