// Fire meets water: a soft grey-blue puff that rolls out over the floor and comes apart. Ball smoke after pixelfx spawn/poof style effects, drawn hard.
import { define, puffs, ring, rng, key, C, TAU, SY, hex } from "./_kit.js";
const e = define({
  name: "Mages: steam", desc: "A soft grey-blue puff of steam that rolls out over the floor and comes apart.", tags: ["steam", "smoke", "impact", "one-shot"],
  size: [80, 72], frames: 8, options: { R: 37, seed: 2 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, list = [], ramp = f === 0 ? [...C.steam.slice(3), hex("#f2f9ff"), C.white] : f === 1 ? C.steam.slice(1) : f > 3 ? C.steam.slice(0, 4) : C.steam.slice(0, 5);
    for (let i = 0; i < 9; i++) {
      const r = rng(seed, i, 1), a = ((i + r.range(-0.2, 0.2)) / 9) * TAU, d = R * key([0.42, 0.58, 0.68, 0.74, 0.78, 0.81, 0.84], f);
      list.push({ x: Math.cos(a) * d, y: Math.sin(a) * d * SY - f * 1.1 * r.range(0.6, 1.4), r: R * key([0.3, 0.3, 0.29, 0.26, 0.23, 0.19, 0.13], f) * r.range(0.8, 1.15), d: Math.sin(a), e: key([0, 0, 0.1, 0.34, 0.54, 0.7, 0.84], f) + r.range(-0.08, 0.08) * (f > 1) });
    }
    for (let i = 0; i < 5; i++) {
      const r = rng(seed, i, 2), a = (i / 5) * TAU + 0.5, d = R * key([0.12, 0.2, 0.28, 0.34, 0.38, 0.4], f);
      list.push({ x: Math.cos(a) * d, y: Math.sin(a) * d * SY - R * key([0.2, 0.34, 0.5, 0.62, 0.72, 0.8], f) * r.range(0.8, 1.1), r: R * key([0.36, 0.36, 0.31, 0.25, 0.2, 0.14, 0], f) * r.range(0.85, 1.1), d: Math.sin(a) * 0.3 + 0.1, e: key([0, 0, 0.16, 0.42, 0.62, 0.78, 1], f) });
    }
    puffs(k, list, ramp, { seed });
    // soft: the lower, shaded edges are see-through
    for (let i = 0; i < k.a.length; i++) if (k.a[i] && f > 0 && (k.c[i] === ramp[0] || f > 4)) k.a[i] = f > 4 ? 170 : 200;
    if (f < 3) { const q = R * key([0.8, 0.94, 0.99], f); ring(k, q, C.steam[key([5, 4, 3], f)], { gap: key([0.35, 0.5, 0.62], f), seed }); }
  },
});
export const { meta, draw, still } = e;
