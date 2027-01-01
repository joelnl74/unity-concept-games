// Shared kit for the Four Mages effects: hard-pixel drawing for a camera that looks down at an angle.
// A point is (x, z) on the floor plus a height h; the floor is squashed by SY. Every effect paints a small canvas per
// animation frame (few frames, no glow, at most 4 alpha levels), which is then blitted through pixelfx's Painter.
// Written for Four Mages on top of pixelfx (MIT, Copyright (c) 2026 Patch); uses its noise, Rng, bolt and color code.
import { hex, Rng, rng, noise2, fbm, clamp, lerp, ease, smooth, bolt, TAU } from "../../core/index.js";
export { hex, Rng, rng, noise2, fbm, clamp, lerp, ease, smooth, bolt, TAU };

export const SY = 0.58;
const H = (s) => s.split(" ").map((c) => hex("#" + c));
export const C = {
  fire: H("7a1c1c b5301c de4a20 f2701f ff9420 ffb94f ffe08a fff4cf"),
  water: H("16245c 1f3a8a 2763bd 2f8cf0 67b4f8 9fdcff dcf3ff"),
  storm: H("2e1450 4a1f7a 7646b8 b884ff d8b8ff f4e6ff"),
  moss: H("2e3a20 43552a 5c7030 7d9140"),
  rock: H("2a2529 433b3d 625853 827466 a5977e c8ba9a"),
  steam: H("36415a 4b5a77 677a98 8b9db8 b2c2d4 dce8f0"),
  mud: H("24161a 40281f 5e3c28 83583a a97d52 cfa878"),
  cloud: H("160f26 22183a 332552 48366e 64508c"),
  lit: H("453b3a 877763 ab9a7c cdbd99 efe3c0 fff6dc"), hot: hex("#f7ebc8"),
  ink: hex("#1a1226"), void: hex("#0d0b14"), white: hex("#ffffff"),
};
/** value of a per-frame table, clamped to its ends */
export const key = (list, f) => list[Math.max(0, Math.min(list.length - 1, f))];

export class Canvas {
  constructor(w, h, ox, oy) {
    Object.assign(this, { w, h, ox, oy, c: new Uint32Array(w * h), a: new Uint8Array(w * h), clipped: 0 });
  }
  /** local point to index, -1 outside */
  i(x, y) {
    const X = Math.floor(x + this.ox), Y = Math.floor(y + this.oy);
    if (X < 0 || Y < 0 || X >= this.w || Y >= this.h) return -1;
    return Y * this.w + X;
  }
  px(x, y, c, a = 255) {
    if (!c) return;
    const i = this.i(x, y);
    if (i < 0) return void this.clipped++;
    this.c[i] = c; this.a[i] = Math.max(a, a < 255 ? this.a[i] : 0);
  }
  /** visit all pixels with local coordinates of their centres; fn returns a color or 0, or [color, alpha] */
  each(fn) {
    for (let Y = 0; Y < this.h; Y++) for (let X = 0; X < this.w; X++) {
      const r = fn(X + 0.5 - this.ox, Y + 0.5 - this.oy, Y * this.w + X);
      if (!r) continue;
      const i = Y * this.w + X;
      if (Array.isArray(r)) { if (r[0]) { this.c[i] = r[0]; this.a[i] = r[1]; } } else { this.c[i] = r; this.a[i] = 255; }
    }
  }
  box(x0, y0, x1, y1, fn) {
    for (let y = Math.floor(y0); y <= y1; y++) for (let x = Math.floor(x0); x <= x1; x++) { const c = fn(x + 0.5, y + 0.5); if (c) this.px(x, y, c); }
  }
  disc(cx, cy, rx, ry, c) {
    if (rx < 0.8) return this.px(cx, cy, c);
    this.box(cx - rx - 1, cy - ry - 1, cx + rx + 1, cy + ry + 1, (x, y) => (((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1 ? c : 0));
  }
  line(x0, y0, x1, y1, c, w = 1) {
    const n = Math.max(1, Math.ceil(Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0))));
    for (let i = 0; i <= n; i++) {
      const x = lerp(x0, x1, i / n), y = lerp(y0, y1, i / n);
      if (w <= 1) this.px(x, y, c);
      else for (let a = 0; a < w; a++) for (let b = 0; b < w; b++) {
        if (w >= 3 && (a === 0 || a === w - 1) && (b === 0 || b === w - 1)) continue;
        this.px(x + a - (w >> 1), y + b - (w >> 1), c);
      }
    }
  }
  path(pts, c, w = 1, keep = null) {
    for (let i = 1; i < pts.length; i++) if (!keep || keep(i, pts.length)) this.line(pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1], c, w);
  }
  outline(c) {
    const s = this.a.slice(), w = this.w, h = this.h;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = y * w + x;
      if (s[i]) continue;
      if ((x > 0 && s[i - 1] === 255) || (x < w - 1 && s[i + 1] === 255) || (y > 0 && s[i - w] === 255) || (y < h - 1 && s[i + w] === 255)) { this.c[i] = c; this.a[i] = 255; }
    }
  }
  /** copy another canvas of the same size on top */
  over(o) { for (let i = 0; i < o.a.length; i++) if (o.a[i]) { this.c[i] = o.c[i]; this.a[i] = o.a[i]; } }
  /** drop islands smaller than n pixels: no lone pixels */
  clean(n = 2) {
    const seen = new Uint8Array(this.a.length), { w, h } = this;
    for (let s = 0; s < seen.length; s++) {
      if (seen[s] || !this.a[s]) continue;
      const q = [s]; seen[s] = 1;
      for (let k = 0; k < q.length; k++) {
        const x = q[k] % w, y = (q[k] / w) | 0;
        for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
          const X = x + dx, Y = y + dy, j = Y * w + X;
          if (X >= 0 && Y >= 0 && X < w && Y < h && !seen[j] && this.a[j]) { seen[j] = 1; q.push(j); }
        }
      }
      if (q.length < n) for (const j of q) this.a[j] = this.c[j] = 0;
    }
  }
}

/**
 * Make an effect. spec: { name, desc, tags, size, frames, fps, loop, center (share of the height where the floor centre lies,
 * from the top), options, paint(k, f, o) }. paint gets an empty Canvas k and the frame number f.
 */
export function define(spec) {
  const fps = spec.fps ?? 18, options = { seed: 1, ...spec.options };
  const still = (f, o = {}) => {
    const q = { ...options, ...o }, [w, h] = q.cell ?? spec.size;
    const k = new Canvas(w, h, w / 2, Math.round(h * (spec.center ?? 0.7)));
    spec.paint(k, f, q);
    k.clean(q.clean ?? 2);
    return k;
  };
  const [w, h] = spec.size;
  return {
    spec, still,
    meta: { name: spec.name, desc: spec.desc, tags: ["mages", "top-down", ...(spec.tags ?? [])], size: spec.size, origin: [w / 2, Math.round(h * (spec.center ?? 0.7))],
      duration: spec.frames / fps, loop: !!spec.loop, fps, bg: "dark", options },
    draw(p, t, o) {
      const f = Math.floor(t * fps + 1e-4);
      if (!spec.loop && f >= spec.frames) return;
      const k = still(f % spec.frames, { seed: o.seed, ...o });
      for (let i = 0; i < k.a.length; i++) if (k.a[i]) {
        const x = (i % k.w) - k.ox, y = ((i / k.w) | 0) - k.oy;
        if (k.a[i] === 255) p.px(x, y, k.c[i]); else p.blend(x, y, k.c[i], k.a[i] / 255);
      }
    },
  };
}

// ---- fire: a heat field of tear-shaped licks, cut into hard color steps, eaten by rising noise
export class Heat {
  constructor() { this.l = []; }
  /** a lick: body of radius r at screen (x, y), flame running up len px, heat 0..1.2, sway phase s */
  lick(x, y, r, len, heat, s = 0) { if (r > 0.4 && heat > 0.02) this.l.push({ x, y, r, len: Math.max(len, r), heat, s }); }
  at(x, y) {
    let m = 1;
    for (const q of this.l) {
      const dy = y - q.y;
      let w;
      if (dy < 0) {
        const u = -dy / q.len;
        if (u >= 1) continue;
        const hw = q.r * Math.pow(1 - u, 0.75), dx = x - q.x - Math.sin(u * 4 + q.s) * u * q.r * 0.45;
        w = (1 - (dx / hw) ** 2) * (1 - u * 0.75);
      } else w = 1 - ((x - q.x) ** 2 + (dy * 1.5) ** 2) / (q.r * q.r);
      if (w > 0) m *= 1 - Math.min(1, w * q.heat * 0.9);
    }
    return 1 - m;
  }
}
const FT = [0.14, 0.24, 0.33, 0.45, 0.56, 0.7, 0.82, 0.93];
/** paint heat through a dark-to-bright ramp of 8. tear: how much the noise eats; rise: px the noise has risen */
export function burn(k, heat, ramp, { tear = 0.2, rise = 0, grain = 6, seed = 1, max = 7, min = 0 } = {}) {
  k.each((x, y) => {
    let v = heat.at(x, y);
    if (v <= 0) return 0;
    v -= tear * (0.5 + 0.5 * fbm(x / grain, (y + rise) / (grain * 1.5), seed, 2) * 1.5);
    let n = -1;
    while (n < 7 && v >= FT[n + 1]) n++;
    return n < min ? 0 : ramp[Math.min(n, max)];
  });
}
/** a spiky flash lying on the floor: radius R wide, colors from rim to core */
export function flash(k, R, ry, cols, { n = 9, seed = 1, spike = 0.35, y = 0, core = 0 } = {}) {
  const r = rng(seed, 77), off = r.range(0, TAU), L = Array.from({ length: n }, () => r.range(0.55, 1));
  k.each((x, yy) => {
    const dx = x / R, dy = (yy - y) / ry, a = (Math.atan2(dy, dx) + off + TAU * 2) % TAU, q = (a / TAU) * n, i = Math.floor(q) % n, e = 1 - Math.abs(q - Math.floor(q) - 0.5) * 2;
    const rim = 1 - spike + spike * L[i] * Math.pow(e, 1.6), d = Math.hypot(dx, dy) / rim;
    if (d > 1) return 0;
    const t = clamp((1 - d) * (1 + core));
    return cols[Math.min(cols.length - 1, Math.floor(t * cols.length))];
  });
}
/** sparks thrown out over the floor, short streaks along their flight; cols from fresh to dying, by frame */
export function sparks(k, f, { n, R, up = 0.5, seed = 1, cols, from = 1, life = 5, size = 1, r0 = 0.3, sy = SY }) {
  for (let i = 0; i < n; i++) {
    const r = rng(seed, i, 501), a = ((i + r.range(-0.35, 0.35)) / n) * TAU, far = R * r.range(0.75, 1), hi = R * up * r.range(0.4, 1.1), lf = life - r.int(0, 2), g = f - from;
    if (g < 0 || g >= lf) continue;
    const pos = (u) => { u = clamp(u); const d = lerp(R * r0, far, ease.outQuad(u)); return [Math.cos(a) * d, Math.sin(a) * d * sy - hi * 4 * u * (1 - u) * 0.9]; };
    const u = (g + 0.6) / lf, A = pos(u), B = pos(u - 0.07), D = Math.hypot(A[0] - B[0], A[1] - B[1]), m = Math.min(1, 3.2 / (D || 1)); B[0] = lerp(A[0], B[0], m); B[1] = lerp(A[1], B[1], m);
    k.line(B[0], B[1], A[0], A[1], key(cols, g), size);
    if (size > 1 || g < 2) k.px(A[0], A[1], key(cols, Math.max(0, g - 1)));
  }
}
/** a broken ring lying on the floor */
export function ring(k, R, c, { w = 1, gap = 0, n = 7, seed = 1, sy = SY, y = 0, rough = 0 } = {}) {
  if (R < 2) return;
  const m = Math.ceil(R * TAU * 1.3);
  for (let i = 0; i < m; i++) {
    const a = (i / m) * TAU;
    if (gap > 0 && 0.5 + 0.5 * noise2((i / m) * n + 9, seed * 3.1, seed) < gap) continue;
    const q = R - 0.01 + (rough ? noise2(Math.cos(a) * 3, Math.sin(a) * 3, seed) * rough : 0);
    for (let j = 0; j < w; j++) k.px(Math.cos(a) * (q - j), Math.sin(a) * (q - j) * sy + y, typeof c === "function" ? c(a) : c);
  }
}
// ---- lightning
/** a jagged arc over the floor from (x0, z0) to (x1, z1), arching up hi px; returned in screen points */
export function arc(r, x0, z0, x1, z1, hi = 0, jag = 0.28, depth = 4, sy = SY) {
  const p = bolt(r, x0, z0, x1, z1, { jag, depth });
  return p.map(([x, z], i) => { const u = i / (p.length - 1), b = Math.sin(Math.PI * u); return [x, z * sy - hi * (Math.pow(b, 0.7) + (hi > 3 ? r.range(-0.22, 0.22) * b : 0))]; });
}
/** draw a set of arcs: halo first, body, then core. level 3 thick and white .. 0 thin dying scraps */
export function zap(k, paths, level, { cols = C.storm, seed = 1, thin = false } = {}) {
  const gap = (b) => (i) => level > 0 || (i + b) % 4 < 2;
  if (level >= 2) for (const p of paths) k.path(p, cols[1], level >= 3 && !thin ? 5 : 3);
  if (level >= 2 && !thin) paths.forEach((p) => k.path(p.slice(0, Math.ceil(p.length * 0.6)), cols[3], 3));
  paths.forEach((p, b) => k.path(p, level >= 2 ? cols[4] : level === 1 ? cols[3] : cols[2], 1, gap(b)));
  if (level >= 2) paths.forEach((p) => k.path(p.slice(0, Math.ceil(p.length * (level >= 3 ? 0.85 : 0.45))), cols[5], 1));
}
/** ground discharge: n arms running out over the floor to R, with forks */
export function discharge(k, { n, R, r0 = 0, level, seed, hop = 0.12, forks = 1, sy = SY, cols = C.storm }) {
  const main = [], twigs = [];
  for (let i = 0; i < n; i++) {
    const r = rng(seed, i, 9), a = ((i + r.range(-0.3, 0.3)) / n) * TAU, L = R * r.range(0.72, 1), c = Math.cos(a), s = Math.sin(a);
    main.push(arc(r, c * r0, s * r0, c * L, s * L, R * hop * r.next(), 0.26, R > 30 ? 4 : 3, sy));
    for (let j = 0; j < forks; j++) {
      const u = r.range(0.35, 0.7), b = a + r.sign() * r.range(0.35, 0.7), M = L * r.range(0.8, 1);
      twigs.push(arc(r, c * lerp(r0, L, u), s * lerp(r0, L, u), Math.cos(b) * M, Math.sin(b) * M, 0, 0.3, 3, sy));
    }
  }
  zap(k, twigs, Math.min(level, 1), { cols, seed });
  zap(k, main, level, { cols, seed: seed + 1 });
}
/** a ring of lightning lying on the floor: n jagged pieces, some missing */
export function zapRing(k, { R, n = 8, skip = 0.2, level, seed, cols = C.storm, sy = SY }) {
  const l = [];
  R *= 0.95; // leaves room for the dark halo
  for (let i = 0; i < n; i++) {
    const r = rng(seed, i, 88);
    if (r.next() < skip) continue;
    const a = (i / n) * TAU + seed, b = a + (TAU / n) * r.range(0.8, 1.1), q = R * r.range(0.93, 1), w = R * r.range(0.93, 1), m = (a + b) / 2, M = R * 1.0;
    const A = arc(r, Math.cos(a) * q, Math.sin(a) * q, Math.cos(m) * M, Math.sin(m) * M, 0, 0.2, 2, sy), B = arc(r, Math.cos(m) * M, Math.sin(m) * M, Math.cos(b) * w, Math.sin(b) * w, 0, 0.2, 2, sy);
    l.push([...A, ...B.slice(1)]);
  }
  zap(k, l, level, { cols, seed });
}
// ---- soft balls: steam, dust and clouds, lit from the top left
/** puffs: [{ x, y, r, d (draw order), e (eaten 0..1) }] */
export function puffs(k, list, ramp, { seed = 1, hot = null, grain = 0.55, flat = 0.86, alpha = 255 } = {}) {
  list = list.filter((q) => q.r >= 1).sort((a, b) => a.d - b.d);
  list.forEach((q, n) => {
    const ry = q.r * flat;
    k.box(q.x - q.r - 1, q.y - ry - 1, q.x + q.r + 1, q.y + ry + 1, (x, y) => {
      const nx = (x - q.x) / q.r, ny = (y - q.y) / ry, d = nx * nx + ny * ny, b = noise2(x / (q.r * grain) + n * 7, y / (q.r * grain), seed);
      if (d > 1 - 0.12 * (b + 1)) return 0;
      // eaten from the lower right, so that a lit crescent remains last
      if (q.e > 0) { const m = 0.1 + 0.85 * (1 - q.e), er = q.e * 1.5 + 0.3 * b; if (er > 0 && (nx - m * 0.8) ** 2 + (ny - m) ** 2 < er * er) return 0; if (b * 0.5 + 0.5 < (q.e - 0.25) * 1.1) return 0; }
      const l = -nx * 0.5 - ny * 0.66 + 0.38 * Math.sqrt(1 - Math.min(1, d)) + b * 0.1;
      const h = hot ? hot(x, y, l, d) : 0;
      if (h) return h;
      return ramp[clamp(Math.floor((l * 0.62 + 0.42) * ramp.length), 0, ramp.length - 1)];
    });
  });
  if (alpha < 255) for (let i = 0; i < k.a.length; i++) if (k.a[i]) k.a[i] = alpha;
}
// ---- goo: balls melting into each other, rim dark, lit from the top left (mud, magma)
export function goo(k, balls, ramp, { cut = 0.5, hot = false } = {}) {
  const { w, h, ox, oy } = k, v = new Float32Array(w * h);
  for (const b of balls) {
    if (b.r < 0.7) continue;
    const R = b.r * 2, sy = b.sy ?? 1;
    for (let Y = Math.max(0, Math.floor(b.y - R + oy)); Y < Math.min(h, b.y + R + oy); Y++) for (let X = Math.max(0, Math.floor(b.x - R + ox)); X < Math.min(w, b.x + R + ox); X++) {
      const d = (((X + 0.5 - ox - b.x) ** 2) + ((Y + 0.5 - oy - b.y) / sy) ** 2) / (R * R);
      if (d < 1) v[Y * w + X] += (1 - d) ** 3 * 1.19;
    }
  }
  k.each((x, y, i) => {
    const q = v[i];
    if (q < cut) return 0;
    const up = (v[i - w - 1] ?? 0), dn = (v[i + w + 1] ?? 0), g = q - up, rim = q - cut;
    const edge = (v[i - 1] ?? 0) < cut || (v[i + 1] ?? 0) < cut || (v[i - w] ?? 0) < cut || (v[i + w] ?? 0) < cut;
    if (hot) { // hot inside, crust on the rim
      if (edge) return ramp[dn < cut ? 0 : 1];
      const c = noise2(x / 3.4, y / 2.6, 77);
      if (c > 0.5 && rim < 0.9) return ramp[c > 0.66 ? 0 : 1];
      return ramp[clamp(2 + Math.floor(rim * 2.2 + (g > 0.05 ? 0.9 : 0) - (g < -0.05 ? 0.6 : 0)), 2, ramp.length - 1)];
    }
    if (edge) return ramp[dn < cut || (v[i + w] ?? 0) < cut ? 0 : 1];
    return ramp[g > 0.13 ? 4 : g > 0.05 ? 3 : g > -0.06 ? 2 : 1];
  });
}
// ---- stones
/** an angular stone of about r px, spinning by frame */
export function stone(k, x, y, r, turn = 0, ramp = C.rock, { line = true, moss = false, hot = null, seed = 1 } = {}) {
  if (r < 1.3) { k.px(x, y, ramp[3]); k.px(x + 1, y, ramp[2]); if (r > 0.9) { k.px(x, y + 1, ramp[1]); k.px(x + 1, y + 1, ramp[1]); } return; }
  const s = rng(seed, 31), n = 6, rad = Array.from({ length: n }, () => s.range(0.78, 1.05));
  const inside = (px, py) => { const a = (Math.atan2(py - y, px - x) + turn + TAU * 3) % TAU, q = (a / TAU) * n, i = Math.floor(q) % n, u = q - Math.floor(q); return Math.hypot(px - x, py - y) / (r * lerp(rad[i], rad[(i + 1) % n], u)); };
  k.box(x - r - 2, y - r - 2, x + r + 2, y + r + 2, (px, py) => {
    const d = inside(px, py);
    if (d > 1) return line && Math.min(inside(px - 1, py), inside(px + 1, py), inside(px, py - 1), inside(px, py + 1)) <= 1 ? C.ink : 0;
    const l = (-(px - x) * 0.55 - (py - y) * 0.8) / r, a = Math.floor(((Math.atan2(py - y, px - x) + turn + TAU * 3) % TAU) / TAU * n);
    if (moss && l > 0.25 && (a + seed) % 3) return C.moss[l > 0.6 ? 3 : 2];
    if (hot && l < -0.15) return hot[d > 0.7 ? 1 : 0];
    return ramp[clamp(Math.floor(l * 2 + 2.6 + ((a + seed) % 2) * 0.5), 1, ramp.length - 1)];
  });
}
/** stones thrown out over the floor, tumbling and bouncing to a stop */
export function chips(k, f, { n, R, up = 0.6, seed = 1, size = [1, 3], from = 1, life = 6, ramp = C.rock, moss = false, r0 = 0.35, sy = SY, hot = null }) {
  const list = [];
  for (let i = 0; i < n; i++) {
    const r = rng(seed, i, 733), a = ((i + r.range(-0.4, 0.4)) / n) * TAU, g = f - from, lf = life - r.int(0, 2);
    if (g < 0 || g >= lf) continue;
    const u = (g + 0.5) / lf, d = R * lerp(r0 * r.range(0.3, 1.4), r.range(0.62, 1), ease.outQuad(u)), hi = R * up * r.range(0.45, 1), z = Math.sin(a) * d;
    list.push({ z, x: Math.cos(a) * d, y: z * sy - hi * 4 * u * Math.max(0, 1 - u), r: r.range(...size) * (u > 0.7 ? 0.7 : 1), t: g * r.range(0.6, 1.4) * r.sign(), m: moss && i % 3 === 0, s: i });
  }
  list.sort((a, b) => a.z - b.z).forEach((q) => stone(k, q.x, q.y, q.r, q.t, ramp, { moss: q.m, seed: q.s + seed, hot }));
}
