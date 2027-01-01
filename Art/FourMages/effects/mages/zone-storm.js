// The shadow of a storm cloud on the floor, with rain splashing in it and now and then a violet flicker. Rain rings after pixelfx
// water/rain-splash (adapts Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez).
import { zone, rim, spots, noise2, fbm, hex, hoop, rng, arc, zap, C, TAU, SQ } from "./_zone.js";
const V = ["140e24", "1d1434", "2a1d48", "3a2a5e"].map((c) => hex("#" + c)), D = ["4b3f78", "7468a8", "a79cd6"].map((c) => hex("#" + c));
const e = zone({
  name: "Mages: storm floor", desc: "A dark violet cloud shadow with rain splashes and faint flickers.", tags: ["storm", "rain", "floor", "loop"], options: { seed: 7 },
  paint(k, f, o) {
    const R = k.w / 2 - 2, ph = (f / 4) * TAU, s = o.seed;
    k.each((x, y) => {
      const e = rim(x, y, R, s);
      if (e > 1) return 0;
      const h = fbm((x + Math.cos(ph) * 2) / 20, (y + Math.sin(ph) * 1.5) / 13, s, 2) + (1 - e) * 0.25;
      return [V[h > 0.36 ? 3 : h > 0.06 ? 2 : h > -0.3 ? 1 : 0], e > 0.9 ? 100 : 175];
    });
    const S = spots(Math.round((R * R) / 105), R, s + 1, 11, 0.88);
    for (const q of S) { // a drop falls, hits, its ring spreads, gone
      const g = (f + q.p) % 4;
      if (g === 0) { k.px(q.x, q.y - 6, D[0]); k.px(q.x, q.y - 5, D[1]); k.px(q.x, q.y - 4, D[1]); k.px(q.x, q.y - 3, D[2]); }
      else if (g === 1) { k.px(q.x - 1, q.y, D[1]); k.px(q.x, q.y, D[2]); k.px(q.x + 1, q.y, D[1]); k.px(q.x - 2, q.y - 1, D[1]); k.px(q.x + 2, q.y - 1, D[1]); }
      else if (g === 2) hoop(k, q.x, q.y, 2.6, D[1]);
      else hoop(k, q.x, q.y, 4, D[0]);
    }
    const n = Math.round(R / 22); // one or two short flickers a frame
    for (let i = 0; i < n; i++) {
      const r = rng(s, i, f, 6), a = r.range(0, TAU), d = R * r.range(0.15, 0.65), b = r.range(0, TAU), L = r.range(9, 17);
      zap(k, [arc(r, Math.cos(a) * d, Math.sin(a) * d, Math.cos(a) * d + Math.cos(b) * L, Math.sin(a) * d + Math.sin(b) * L, 0, 0.4, 3, SQ)], 1, { cols: [C.storm[1], C.storm[1], C.storm[1], C.storm[2], C.storm[2], C.storm[3]] });
    }
  },
});
export const { meta, draw, still } = e;
