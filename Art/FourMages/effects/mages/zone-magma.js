// Magma on the floor: cooled plates with glowing cracks between them. Written new; the pulse follows pixelfx nature/quake's cracks.
import { zone, rim, spots, noise2, hex, rng, TAU, SQ, ASP } from "./_zone.js";
const P = ["1e1318", "2b1a1e", "38232a", "4a2d2e"].map((c) => hex("#" + c)), H = ["5a1a1a", "8e2a1a", "c8441c", "f07a1e", "ffae48"].map((c) => hex("#" + c));
const e = zone({
  name: "Mages: magma floor", desc: "Dark cooled crust with orange cracks that glow in slow waves.", tags: ["magma", "lava", "floor", "loop"], options: { seed: 3 },
  paint(k, f, o) {
    const R = k.w / 2 - 2, cells = spots(Math.round((R * R) / 42), R * 1.1, o.seed, 8.5, 1).map((q) => { const r = rng(o.seed, q.i, 8); return { ...q, w: r.range(-1.2, 1.6), t: r.int(0, 2) }; }), ph = (f / 4) * TAU;
    k.each((x, y) => {
      const e = rim(x, y, R, o.seed);
      if (e > 1) return 0;
      const wx = x + noise2(x / 6, y / 6, 5) * 2.4, wy = y + noise2(x / 6, y / 6, 6) * 2;
      let a = 1e9, b = 1e9, c = null, n = null;
      for (const q of cells) { const d = Math.hypot(wx - q.x, (wy - q.y) / SQ) - q.w; if (d < a) { b = a; n = c; a = d; c = q; } else if (d < b) { b = d; n = q; } }
      const gap = b - a, pulse = Math.sin(ph + noise2(x / 22, y / 18, 31) * 5) * 0.5 + 0.5, open = noise2(x / 15 + 3, y / 12, 12) * 0.5 + 0.5;
      const w = (0.5 + open * 2.1) * (e > 0.86 ? 0.75 : 1); // cracks run from hairlines to open seams
      if (gap < w) {
        if (open < 0.3) return P[0];
        const t = (1 - gap / w) * 0.8 + pulse * 0.6 + open * 0.9 - (e > 0.9 ? 0.5 : 0);
        return H[t > 1.72 ? 4 : t > 1.38 ? 3 : t > 1 ? 2 : t > 0.66 ? 1 : 0];
      }
      if (e > 0.965) return P[0];
      // plates: lit edge at the top left, dark at the lower right, warm where a seam is open
      const dx = wx - c.x, dy = (wy - c.y) / SQ, l = (-dx * 0.55 - dy * 0.8) / 7;
      if (gap < w + 1.1 && open > 0.5) return H[0];
      return P[l > 0.45 ? 3 : l > -0.15 ? (c.t ? 2 : 1) : 1];
    });
  },
});
export const { meta, draw, still } = e;
