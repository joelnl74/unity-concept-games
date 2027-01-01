// Magma (fire and earth) or mud (water and earth) splashes: a thick crown thrown up from the hit, gobs off their tips, flat splats
// where they land. The melting-together balls are new; the splash is staged like pixelfx water/splash and nature/acid-splash
// (which adapt Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez).
import { define, goo, flash, ring, sparks, rng, key, C, TAU, SY, hex, lerp } from "./_kit.js";
import { crown } from "./impact-water.js";
const HOT = ["3a1418", "7a1c1c", "de4a20", "ff9420", "ffb94f", "ffe08a"].map((c) => hex("#" + c));
const SHEET = ["3a1418", "7a1c1c", "b5301c", "de4a20", "f2701f", "ff9420", "ffb94f"].map((c) => hex("#" + c)), EARTH = [...C.mud, hex("#e2c79a")];
const e = define({
  name: "Mages: splatter", desc: "A thick splash of magma or mud: a heavy crown leaps up, gobs fly off, land and sink away.", tags: ["magma", "mud", "splash", "impact", "one-shot"],
  size: [80, 72], frames: 8, options: { R: 36, seed: 2, kind: "magma" },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, hot = o.kind === "magma", ramp = hot ? HOT : C.mud, n = 13, flat = [], air = [];
    for (let i = 0; i < n; i++) { // gobs thrown off, each with a short tail, landing flat
      const r = rng(seed, i, 1), a = ((i + r.range(-0.3, 0.3)) / n) * TAU, far = r.range(0.7, 0.96), c = Math.cos(a), s = Math.sin(a), up = R * r.range(0.45, 0.95), sz = r.range(0.6, 1.25);
      const at = (u) => [c * R * far * u, s * R * far * u * SY - 4 * u * (1 - u) * up], u = key([0.5, 0.6, 0.7, 0.8, 0.9, 1, 1], f), land = f > 4, [x, y] = at(u), [x1, y1] = at(u - 0.08);
      if (f === 0) continue;
      (land ? flat : air).push({ x, y, r: R * key([0.1, 0.1, 0.1, 0.1, 0.095, 0.11, 0.06], f) * sz, sy: land ? 0.55 : 1 });
      if (!land) air.push({ x: x1, y: y1, r: R * 0.06 * sz });
    }
    // the pool in the middle, drying from the rim
    const pool = R * key([0.34, 0.42, 0.46, 0.44, 0.38, 0.28, 0.16], f);
    for (let i = 0; i < 6; i++) { const r = rng(seed, i, 6), a = (i / 6) * TAU; flat.push({ x: Math.cos(a) * pool * 0.7, y: Math.sin(a) * pool * 0.7 * SY, r: pool * 0.46 * r.range(0.7, 1.2), sy: 0.6 }); }
    goo(k, flat, hot && f > 4 ? ramp.slice(0, 4) : f > 4 ? ramp.slice(0, 5) : ramp, { hot });
    if (f === 0) flash(k, R * 0.8, R * 0.52, hot ? [HOT[2], HOT[3], HOT[4], HOT[5], C.white, C.white] : [C.mud[2], C.mud[3], C.mud[4], C.mud[5], hex("#f0dcb4"), hex("#f0dcb4")], { n: 11, seed, spike: 0.5 });
    const top = new k.constructor(k.w, k.h, k.ox, k.oy);
    if (f < 5) { crown(top, f, { R: R * 0.92, seed, ramp: hot ? SHEET : EARTH, tall: 0.62, n: 8, lip: f < 1 ? (hot ? C.white : EARTH[6]) : hot ? HOT[5] : EARTH[5] }); top.outline(ramp[0]); k.over(top); }
    const gobs = new k.constructor(k.w, k.h, k.ox, k.oy);
    goo(gobs, air, ramp, { hot });
    k.over(gobs);
    if (f < 3) ring(k, R * key([0.86, 0.96, 1], f), ramp[key([4, 3, 2], f)], { gap: key([0.3, 0.5, 0.66], f), seed });
    sparks(k, f, { n: 12, R, up: 0.9, seed: seed + 2, cols: hot ? [C.fire[6], C.fire[4], C.fire[4], C.fire[2], C.fire[1]] : [C.mud[4], C.mud[4], C.mud[3], C.mud[3], C.mud[2]], life: 4, size: 1, r0: 0.4 });
  },
});
export const { meta, draw, still } = e;
