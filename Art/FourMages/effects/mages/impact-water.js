// Water lands: a crown thrown up around the hit, drops off its tips, ripples. The crown sheet, its torn lip and the beads follow
// pixelfx water/splash, whose droplet recipe is adapted from Sprite Fusion's open-source blood
// (https://www.spritefusion.com/pixel-art-vfx/blood), MIT License, Copyright (c) 2026 Hugo Duprez.
import { define, flash, ring, rng, key, C, TAU, SY, lerp, ease, clamp, noise2 } from "./_kit.js";

export function crown(k, f, { R, seed, ramp = C.water, tall = 1, n = Math.round(7 + R / 9), sy = SY, lip = null }) {
  const foot = R * key([0.42, 0.54, 0.64, 0.71, 0.76, 0.8], f), H = R * tall * key([0.5, 0.74, 0.76, 0.56, 0.26, 0.08], f), fl = R * key([0.16, 0.24, 0.26, 0.24, 0.2, 0.16], f), eat = key([0, 0, 0.12, 0.42, 0.66, 0.85], f);
  const off = rng(seed, 2).range(0, TAU), m = Math.ceil(R * TAU * 1.7), hot = f < 2;
  const tip = (a) => { const q = ((a + off) / TAU) * n, i = ((Math.floor(q) % n) + n) % n, e = 1 - Math.abs(q - Math.floor(q) - 0.5) * 2; return 0.42 + 0.58 * Math.pow(e, 1.7) * (0.6 + 0.4 * rng(seed, i, 8).next()); };
  for (const back of [true, false]) for (let j = 0; j < m; j++) {
    const a = (j / m) * TAU, s = Math.sin(a), c = Math.cos(a);
    if (s < 0 !== back) continue;
    const h = H * tip(a) * (back ? 1 : 0.8), steps = Math.ceil(h * 1.5) + 1, lane = Math.floor((a * foot) / 2.4), st = rng(seed, lane, 5).next();
    for (let i = 0; i <= steps; i++) {
      const v = i / steps, r = foot + fl * tip(a) * Math.pow(v, 1.7), x = c * r, y = s * r * sy - h * v;
      if (eat > 0 && 0.5 + 0.5 * noise2(a * n * 0.9 + 3, v * 1.5 + f * 0.5, seed) < eat * (0.5 + 0.7 * v)) continue;
      let col;
      if (v > 0.84) col = lip ?? (hot ? C.white : ramp[6]);
      else if (back) col = ramp[v > 0.6 ? 4 : v > 0.28 ? 3 : 2];
      else if (v < 0.12) col = ramp[6];
      else col = ramp[st > 0.72 ? 5 : c < -0.25 ? 4 : c > 0.55 ? 2 : 3];
      if (f === 0 && !lip && col !== C.white) col = ramp[back ? 5 : 6];
      k.px(x, y, col);
    }
  }
}
export function drops(k, f, { n, R, seed, ramp = C.water, tall = 0.9, from = 1, life = 6, sy = SY, big = R > 30 ? 2 : 1 }) {
  for (let i = 0; i < n; i++) {
    const r = rng(seed, i, 61), a = ((i + r.range(-0.3, 0.3)) / n) * TAU, g = f - from - (i % 2) * 0.5, lf = life - r.range(0, 1.6);
    if (g < 0 || g >= lf) continue;
    const u = (g + 0.4) / lf, d = R * lerp(0.6, r.range(0.84, 1), ease.outQuad(u)), x = Math.cos(a) * d, y = Math.sin(a) * d * sy - R * tall * (0.45 * (1 - u) + r.range(0.5, 1) * 2.1 * u * (1 - u)), s = 1 + (i % 3 ? big - 1 : big);
    k.box(x - s / 2, y - s / 2, x + s / 2 - 1, y + s / 2, () => ramp[f > 4 ? 3 : 4]);
    k.px(x - s / 2, y - s / 2, ramp[f > 4 ? 4 : 6]); k.px(x + s / 2 - 1, y + s / 2, ramp[2]);
  }
}
const e = define({
  name: "Mages: water impact", desc: "A crown of water leaps up around the hit, sheds drops and falls back into ripples.", tags: ["water", "splash", "impact", "one-shot"],
  size: [128, 112], frames: 8, options: { R: 58, seed: 3 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, W = C.water;
    // wet floor inside the crown, opening from the middle
    const wet = R * key([0.5, 0.58, 0.68, 0.74, 0.78, 0.8, 0], f), dry = R * key([0, 0, 0.22, 0.42, 0.6, 0.72, 1], f);
    k.each((x, y) => {
      const d = Math.hypot(x, y / SY), q = noise2(x / (R * 0.16), y / (R * 0.09), seed) * R * 0.08;
      if (d + q > wet || d + q * 1.6 < dry) return 0;
      const w = Math.sin((d / R) * 26 - f * 1.7 + q * 0.3);
      return w > 0.82 ? W[4] : w > 0.35 ? W[2] : W[1];
    });
    if (f === 0) flash(k, R * 0.55, R * 0.4, [W[4], W[5], W[6], C.white, C.white], { n: 9, seed, spike: 0.35 });
    ring(k, R * key([0.66, 0.8, 0.9, 0.95, 0.97, 0.98], f), W[key([6, 6, 5, 4, 3, 2], f)], { gap: key([0.1, 0.2, 0.3, 0.38, 0.5, 0.62], f), seed: seed + f, w: R > 50 && f < 3 ? 2 : 1 });
    if (f > 1 && R > 24) ring(k, R * key([0, 0, 0.5, 0.66, 0.76, 0.84, 0.88], f), W[key([5, 5, 5, 4, 3, 2, 2], f)], { gap: 0.4 + f * 0.04, seed: seed + f + 9 });
    if (f > 2 && f < 6) { // the jet that bounces back up the middle
      const h = R * key([0, 0, 0, 0.42, 0.5, 0.26], f), w = Math.max(1, R * 0.06);
      k.box(-w * 2.6, -h, w * 2.6, 2, (x, y) => { const v = clamp((y + h) / h), q = x / (w * (0.8 + 1.6 * v ** 3)); return Math.abs(q) > 1 ? 0 : W[q < -0.3 ? 6 : q < 0.4 ? 4 : 2]; });
      k.disc(0, -h - 1, w + 0.6, w + 0.6, W[5]); k.px(-1, -h - 2, W[6]);
    }
    if (f < 6) crown(k, f, { R, seed, tall: R < 24 ? 1.1 : 0.95 });
    drops(k, f, { n: Math.round(7 + R / 4), R, seed });
  },
});
export const { meta, draw, still } = e;
