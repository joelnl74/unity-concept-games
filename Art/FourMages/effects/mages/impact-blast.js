// Fire and storm together: the showpiece. The fire impact with violet edges, torn by a discharge. See impact-fire.js and impact-storm.js for credits.
import { define, flash, zapRing, discharge, arc, zap, sparks, rng, key, hex, C, TAU, SY } from "./_kit.js";
import { fireball } from "./impact-fire.js";
const MIX = ["4a1f7a", "8a2f86", "d0442e", "f2701f", "ff9420", "ffb94f", "ffe08a", "fff4cf"].map((c) => hex("#" + c));
const e = define({
  name: "Mages: blast", desc: "Fire and storm: a fireball with violet edges, torn open by lightning that runs out over the floor.", tags: ["fire", "storm", "impact", "one-shot"],
  size: [128, 112], frames: 8, options: { R: 57, seed: 9 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, S = C.storm, roll = key([0, 1, 2, 3, 3, 4, 5], f);
    if (f < 5) flash(k, R * key([1, 1, 0.98, 0.9, 0.7], f), R * SY * key([1, 1, 0.98, 0.9, 0.7], f), [S[0], S[1]], { n: 13, seed: seed + roll, spike: 0.45, core: -0.3 });
    if (f < 5) zapRing(k, { R: R * key([0.92, 0.99, 1, 1, 1], f), n: 10, skip: key([0, 0.1, 0.25, 0.45, 0.6], f), level: key([3, 3, 2, 1, 0], f), seed: seed + roll });
    discharge(k, { n: 9, R, r0: R * key([0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8], f), level: key([3, 3, 3, 2, 1, 0, 0], f), seed: seed * 13 + roll, forks: f < 3 ? 1 : 0, hop: 0.1 });
    if (f === 0) flash(k, R * 0.96, R * 0.62, [S[2], S[3], C.fire[4], C.fire[5], C.fire[6], C.white, C.white, C.white], { n: 12, seed, spike: 0.42, y: -R * 0.1, core: 0.1 });
    else fireball(k, f, { R: R * 0.9, seed, ramp: MIX, high: 1.1, wide: 1.1 });
    const leaps = [];
    for (let i = 0; i < 3; i++) {
      const r = rng(seed, i, roll, 22), a = ((i + r.range(0, 0.5)) / 3) * TAU + roll * 1.3, b = a + r.sign() * r.range(0.4, 0.9), d = R * 0.5, q = R * r.range(0.86, 0.98);
      leaps.push(arc(r, Math.cos(a) * d, Math.sin(a) * d, Math.cos(b) * q, Math.sin(b) * q, R * r.range(0.12, 0.3), 0.46, 3));
    }
    if (f > 0 && f < 6) zap(k, f < 3 ? leaps : leaps.slice(0, 2), key([3, 3, 3, 2, 1, 0], f));
    sparks(k, f, { n: 20, R, up: 0.75, seed, cols: [C.fire[6], C.fire[5], C.fire[4], S[3], S[2]], life: 5 });
  },
});
export const { meta, draw, still } = e;
