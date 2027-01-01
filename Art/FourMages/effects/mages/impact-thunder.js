// Dark cloud rolls open over the floor with violet light inside it. Cloud shading after pixelfx lightning/storm-cloud and
// lightning/thunderclap (which adapt Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez), drawn as hard balls.
import { define, flash, puffs, arc, zap, zapRing, rng, key, noise2, hex, C, TAU, SY } from "./_kit.js";
const e = define({
  name: "Mages: thunder", desc: "Dark cloud rolls open over the floor, violet light flickering inside.", tags: ["storm", "cloud", "thunder", "one-shot"],
  size: [128, 112], frames: 8, options: { R: 56, seed: 5 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, S = C.storm, list = [], lit = key([1, 0.8, 1, 0.55, 0.8, 0.3, 0], f);
    flash(k, R * key([1, 1, 0.98, 0.9, 0.74, 0.5, 0.2], f), R * SY * key([1, 1, 0.98, 0.9, 0.74, 0.5, 0.2], f), f < 3 ? [S[0], S[1], S[2], S[3]] : [S[0], S[1]], { n: 13, seed: seed + f, spike: 0.4, core: f < 3 ? 0.1 : -0.2 });
    if (f < 5) zapRing(k, { R: R, n: 9, skip: key([0.1, 0.3, 0.45, 0.6, 0.7], f), level: key([3, 2, 1, 1, 0], f), seed: seed + f });
    const rows = [[11, [0.5, 0.64, 0.74, 0.8, 0.84, 0.86, 0.88], 0.21, 0], [7, [0.2, 0.36, 0.5, 0.6, 0.68, 0.74, 0.78], 0.23, 0.22]];
    rows.forEach(([n, out, r0, lift], j) => {
      for (let i = 0; i < n; i++) {
        const r = rng(seed, i, j), a = ((i + r.range(-0.2, 0.2)) / n) * TAU + j * 0.4 + f * 0.05, d = R * key(out, f) * r.range(0.93, 1.05);
        list.push({ x: Math.cos(a) * d * 0.95, y: Math.sin(a) * d * SY * 0.9 - R * (lift + 0.04) * key([0.7, 1, 1.2, 1.35, 1.45, 1.5], f) * r.range(0.8, 1.2), r: R * r0 * key([0.95, 1.05, 1, 0.9, 0.78, 0.62, 0.4], f) * r.range(0.8, 1.2), d: Math.sin(a), e: key([0, 0, 0, 0.16, 0.4, 0.62, 0.8], f) });
      }
    });
    // light from inside: what faces the middle and lies near it glows violet
    const hot = (x, y, l, d) => {
      const c = Math.hypot(x, (y + R * 0.12) / SY) / R, n = noise2(x / 6, y / 5, seed + f);
      const v = lit * (1.05 - c * 1.25) + n * 0.2 + (d > 0.55 && l < 0.1 ? 0.24 * lit : 0);
      return v > 0.82 ? S[5] : v > 0.66 ? S[4] : v > 0.52 ? S[3] : v > 0.4 ? S[2] : 0;
    };
    puffs(k, list, C.cloud, { seed, hot });
    if (f === 0) flash(k, R * 0.62, R * 0.46, [S[3], S[4], S[5], C.white, C.white], { n: 11, seed, spike: 0.5, y: -R * 0.1 });
    const l = [];
    for (let i = 0; i < key([4, 4, 5, 3, 3, 1, 0], f); i++) {
      const r = rng(seed, i, f, 7), a = ((i + r.range(0, 0.7)) / 4) * TAU + f, b = a + r.sign() * r.range(0.3, 0.9);
      l.push(arc(r, Math.cos(a) * R * 0.16, Math.sin(a) * R * 0.16, Math.cos(b) * R * r.range(0.6, 0.9), Math.sin(b) * R * r.range(0.6, 0.9), R * r.range(0.03, 0.14), 0.44, 3));
    }
    zap(k, l, key([3, 2, 3, 2, 2, 1], f));
  },
});
export const { meta, draw, still } = e;
