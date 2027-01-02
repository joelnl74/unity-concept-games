// Fire lands: a flash, a ball of flame that opens into a ring of licks, then tatters. Techniques after pixelfx
// explosions/small-explosion and fire/fire-ring (which adapt Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez).
import { define, Heat, burn, flash, sparks, ring, chips, rng, key, C, TAU, SY, clamp } from "./_kit.js";

export function fireball(k, f, { R, seed, ramp = C.fire, high = 1, flashCols = null, n = Math.round(6 + R / 7), sy = SY, wide = 1, torn = 0 }) {
  const white = flashCols ?? [ramp[2], ramp[3], ramp[4], ramp[5], ramp[6], C.white, C.white, C.white];
  if (f === 0) {
    flash(k, R * 0.98, R * sy * 1.12, white, { n: Math.round(7 + R / 9), seed, spike: 0.36, y: -R * 0.1, core: 0.1 });
    return;
  }
  const h = new Heat(), g = f - 1;
  for (let i = 0; i < n; i++) { // the ring that rolls out over the floor
    const r = rng(seed, i, 3), a = ((i + r.range(-0.25, 0.25)) / n) * TAU, out = key([0.5, 0.66, 0.76, 0.82, 0.85, 0.86], g) * r.range(0.9, 1.06) * (g < 3 ? wide : 1);
    const late = r.range(-0.12, 0.1), heat = key([0.82, 0.8, 0.78, 0.7, 0.54, 0.34], g) + late;
    h.lick(Math.cos(a) * R * out, Math.sin(a) * R * out * sy, R * key([0.27, 0.25, 0.22, 0.18, 0.13, 0.08], g) * r.range(0.85, 1.2), R * high * key([0.6, 0.66, 0.62, 0.5, 0.36, 0.22], g) * r.range(0.5, 1.3), heat, r.range(0, TAU) + f);
  }
  for (let i = 0; i < n * 0.6; i++) { // the body above the middle
    const r = rng(seed, i, 4), a = r.range(0, TAU), d = R * r.range(0.05, 0.38) * (1 + g * 0.18);
    h.lick(Math.cos(a) * d, Math.sin(a) * d * sy - R * high * key([0.1, 0.24, 0.4, 0.52, 0.6], g), R * key([0.4, 0.34, 0.24, 0.14, 0.06, 0], g) * r.range(0.8, 1.15), R * high * key([0.6, 0.62, 0.46, 0.3, 0.16], g) * r.range(0.7, 1.15), key([1.0, 0.8, 0.66, 0.52, 0.35, 0], g), r.range(0, TAU) + f);
  }
  burn(k, h, ramp, { tear: key([0.42, 0.44, 0.42, 0.42, 0.4, 0.34], g) + (g === 1 || g === 2 ? torn : 0), rise: f * R * 0.16, grain: clamp(R / 7, 3.2, 8), seed, max: key([7, 6, 5, 5, 4, 3], g) });
}
const e = define({
  name: "Mages: fire impact", desc: "A flash on the floor, a ball of flame that opens into a ring of licks and tears apart.", tags: ["fire", "impact", "one-shot"],
  size: [128, 112], frames: 8, options: { R: 58, seed: 4 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o;
    if (f === 1 || f === 2) ring(k, R * key([0, 0.86, 0.97], f), C.fire[f === 1 ? 6 : 4], { gap: f === 1 ? 0.42 : 0.55, seed, w: R > 50 && f === 1 ? 2 : 1 });
    fireball(k, f, { R, seed });
    sparks(k, f, { n: Math.round(R / 3.4), R, up: 0.62, seed, cols: [C.fire[6], C.fire[5], C.fire[4], C.fire[2], C.fire[1]], life: 5 });
  },
});
export const { meta, draw, still } = e;
