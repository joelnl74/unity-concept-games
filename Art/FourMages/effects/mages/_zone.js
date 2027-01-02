// Lingering floor areas: round patches with an irregular edge, painted per pixel in floor coordinates (squashed by 0.72),
// four frames that close into a loop. Everything that moves does so along a circle in noise space or in whole cycles.
import { Canvas, define, noise2, fbm, rng, clamp, hex, key, C, TAU, arc, zap } from "./_kit.js";
export { define, noise2, fbm, rng, clamp, hex, key, C, TAU, arc, zap };
export const SQ = 0.72, ASP = 0.86;
/** 0 in the middle, 1 on the irregular rim of the area */
export const rim = (x, y, R, seed) => Math.hypot(x / R, y / (R * ASP)) / (0.9 + 0.1 * clamp(fbm(x / (R * 0.3) + 9, y / (R * 0.26) + 4, seed + 50, 2) * 1.5, -1, 1));
/** spots spread over the area without a grid: dart throwing. [{x, y, i}] */
export function spots(n, R, seed, gap, out = 0.84) {
  const r = rng(seed, 400), l = [];
  for (let t = 0; t < 4000 && l.length < n; t++) {
    const a = r.range(0, TAU), d = Math.sqrt(r.next()) * out * R, x = Math.cos(a) * d, y = Math.sin(a) * d * ASP;
    if (l.every((q) => Math.hypot(q.x - x, (q.y - y) / SQ) > gap)) l.push({ x, y, i: l.length, k: r.next(), p: r.int(0, 3) });
  }
  return l;
}
export const zone = (spec) => define({ size: [144, 144], frames: 4, fps: 6, loop: true, center: 0.5, ...spec });
/** an ellipse outline with a gap, for bubbles and rain rings */
export function hoop(k, x, y, r, c, from = 0, to = TAU) {
  const n = Math.max(6, Math.ceil(r * 7));
  for (let i = 0; i <= n; i++) { const a = from + ((to - from) * i) / n; k.px(x + Math.cos(a) * r, y + Math.sin(a) * r * 0.66, c); }
}
