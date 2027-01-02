// Earth lands: rock spikes break through the floor in a circle, crack and crumble. After pixelfx nature/earth-spike and
// nature/quake (which adapt Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez); the faceted spikes are new.
import { define, flash, puffs, chips, rng, key, C, TAU, SY, clamp, lerp, noise2, bolt } from "./_kit.js";

/** one faceted spike standing at (x, y): w wide, h tall, leaning l px at the tip. Straight edges with chipped shoulders, two flat faces */
export function spike(k, x, y, w, h, l, seed, { ramp = C.rock, moss = true, cut = 0 } = {}) {
  if (h < 2) return;
  const r = rng(seed, 17), a = r.range(0.3, 0.45), b = r.range(0.6, 0.75), side = r.sign(), ridge0 = r.range(-0.1, 0.25) * w, shaggy = moss && w > 5 && r.chance(0.7);
  // half widths down the spike, left and right, as straight pieces with a step at each shoulder
  const edge = (q, s) => { const c1 = s === side ? a : b, c2 = s === side ? b + 0.1 : a - 0.08, base = 0.07 + 0.43 * q; return w * (base + (q > c1 ? 0.07 : 0) + (q > c2 ? 0.05 : -0.02)); };
  const inn = (px, py) => {
    const q = (py - (y - h)) / h;
    if (q < cut + (px - x) * 0.03 * (cut > 0) || q > 1 + (w * 0.24) / h) return null;
    const qq = Math.min(1, q), cx = x + l * (1 - qq), d = px - cx, L = edge(qq, -1), R = edge(qq, 1);
    if (d < -L || d > R) return null;
    // the foot is two straight edges meeting under the ridge, like a wedge set in the floor
    const rd = ridge0 * qq, foot = y + w * 0.22 * (d < rd ? (d + L) / (rd + L + 0.01) : (R - d) / (R - rd + 0.01));
    return py > foot ? null : [d - rd, qq, d < 0 ? d / L : d / R];
  };
  k.box(x - w - Math.abs(l) - 1, y - h - 1, x + w + Math.abs(l) + 1, y + w * 0.3 + 1, (px, py) => {
    const v = inn(px, py);
    if (!v) return inn(px - 1, py) || inn(px + 1, py) || inn(px, py + 1) || inn(px, py - 1) ? C.ink : 0;
    const [d, q, s] = v, lit = d < (q > b ? -w * 0.08 : q > a ? w * 0.05 : 0);
    if (shaggy) { // moss lies on the shoulder and hangs down from it in tufts
      const tuft = 0.1 + 0.16 * (1 + noise2(Math.floor(px) / 1.7, 3, seed)), g = q - a - d * 0.006;
      if (g > -0.04 && g < tuft) return C.moss[lit ? (g < 0.05 ? 3 : g < tuft - 2 / h ? 2 : 1) : g < 0.05 ? 1 : 0];
    }
    if (cut && q < cut + 0.12) return ramp[5];
    if (lit) return s < -0.72 || Math.abs(d) < 1 ? ramp[5] : ramp[q > a && q < a + 0.06 ? 5 : q > b ? 3 : 4];
    return ramp[q > b && q < b + 0.05 ? 3 : s > 0.55 ? 1 : 2];
  });
}
/** jagged cracks running out over the floor */
export function cracks(k, { n, R, seed, col, w = 1 }) {
  for (let i = 0; i < n; i++) {
    const r = rng(seed, i, 41), a = ((i + r.range(-0.3, 0.3)) / n) * TAU, L = R * r.range(0.7, 1);
    const p = bolt(r, 0, 0, Math.cos(a) * L, Math.sin(a) * L, { jag: 0.2, depth: 3 }).map(([x, z]) => [x, z * SY]);
    k.path(p.slice(0, 5), col, w + (R > 30 ? 1 : 0)); k.path(p.slice(4), col, 1);
  }
}
const e = define({
  name: "Mages: earth impact", desc: "Rock spikes with moss break through the floor in a circle, then crumble to chips.", tags: ["earth", "rock", "impact", "one-shot"],
  size: [128, 112], frames: 8, options: { R: 58, seed: 5 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, small = R < 24;
    if (f < 6) cracks(k, { n: small ? 6 : 9, R: R * key([0.85, 1, 1, 0.98, 0.9, 0.7], f), seed, col: f === 0 ? C.rock[5] : C.void });
    // dust rolls out low, behind and in front
    const dust = [];
    for (let i = 0; i < (small ? 7 : 13); i++) {
      const r = rng(seed, i, 71), a = (i / (small ? 7 : 13)) * TAU + r.range(-0.2, 0.2), d = R * key([0.6, 0.76, 0.84, 0.88, 0.9, 0.92], f) * r.range(0.9, 1.03);
      dust.push({ x: Math.cos(a) * d * 0.96, y: Math.sin(a) * d * SY * 0.95 - f * 0.5, r: R * 0.17 * key([0.8, 1, 1, 0.9, 0.75, 0.5], f) * r.range(0.7, 1.15), d: Math.sin(a), e: key([0, 0, 0.3, 0.52, 0.72, 0.84, 1], f) });
    }
    if (f > 0 && f < 6) puffs(k, dust, C.rock.slice(1, 5), { seed });
    const S = [], grow = [0.5, 1, 1.02, 0.98, 0.66, 0.3, 0];
    const rows = small ? [[1, 0, 1], [5, 0.56, 0.66]] : R < 50 ? [[1, 0, 1], [4, 0.46, 0.7], [6, 0.8, 0.46]] : [[1, 0, 1], [5, 0.42, 0.72], [8, 0.8, 0.46]];
    rows.forEach(([n, d, h], j) => {
      for (let i = 0; i < n; i++) {
        const r = rng(seed, j, i, 5), a = ((i + 0.3 + r.range(-0.22, 0.22)) / n) * TAU + j, q = d * R * r.range(0.92, 1.08), g = key(grow, f - (j === 2 && f < 2 ? 0 : 0) + (r.chance(0.35) && f > 2 ? 1 : 0));
        S.push({ x: Math.cos(a) * q, z: Math.sin(a) * q, w: R * lerp(0.24, 0.44, h) * r.range(0.85, 1.15), h: R * 0.9 * h * r.range(0.75, 1.2) * g, l: Math.cos(a) * d * R * 0.3 + r.range(-1, 1), s: seed * 31 + j * 17 + i, broken: f > 3 });
      }
    });
    if (f === 0) flash(k, R * 0.96, R * 0.62, [C.rock[3], C.rock[4], C.rock[5], C.hot, C.hot, C.white, C.white], { n: small ? 9 : 13, seed, spike: 0.5 });
    S.sort((a, b) => a.z - b.z).forEach((q) => spike(k, q.x, q.z * SY, q.w, q.h, q.l, q.s, { cut: q.broken ? 0.18 : 0, moss: f > 0 && (!small || q.w > 6), ramp: f === 0 ? C.lit : C.rock }));
    chips(k, f, { n: Math.round(6 + R / 5), R, up: 0.85, seed, size: small ? [1, 1.6] : [1.2, R > 50 ? 3.6 : 2.6], from: 1, life: 6, moss: !small });
    if (f === 4 || f === 5) chips(k, f, { n: Math.round(R / 6), R: R * 0.8, up: 0.5, seed: seed + 5, size: small ? [1, 1.5] : [1.6, 3.4], from: 3, life: 4, moss: !small, r0: 0.6 });
  },
});
export const { meta, draw, still } = e;
