// Boiling mud: brown-green, busy with bubbles, a little steam. Bubble cycle after pixelfx water/bubbles and nature/acid-splash in spirit, drawn new.
import { zone, rim, spots, noise2, fbm, hex, hoop, TAU } from "./_zone.js";
import { mix } from "../../core/index.js";
const M = ["1f1e18", "302b1e", "423b25", "554d2c", "6e6438", "968850"].map((c) => hex("#" + c)), V = hex("#7f8a8c");
const e = zone({
  name: "Mages: boiling mud", desc: "Brown-green mud at a rolling boil: bubbles swell and burst all over, thin steam curls up.", tags: ["mud", "boil", "floor", "loop"], options: { seed: 6 },
  paint(k, f, o) {
    const R = k.w / 2 - 2, ph = (f / 4) * TAU, s = o.seed;
    const high = (x, y) => fbm((x + Math.cos(ph) * 1.6) / 10, (y + Math.sin(ph) * 1.3) / 7, s, 2);
    k.each((x, y) => {
      const e = rim(x, y, R, s);
      if (e > 1) return 0;
      const h = high(x, y), g = h - high(x - 1.2, y - 1.4);
      if (e > 0.95) return rim(x + 1, y + 2, R, s) > 1 ? M[3] : M[0];
      if (g > 0.2 && h > 0) return M[4];
      return M[h > 0.3 ? 3 : h > -0.1 ? 2 : h > -0.4 ? 1 : 0];
    });
    const B = spots(Math.round((R * R) / 88), R, s + 1, 9.5, 0.86).sort((a, b) => a.y - b.y);
    for (const q of B) {
      const g = (f + q.p) % 4, r = (1.5 + q.k * q.k * 4) * [0.6, 1, 1.25, 1.45][g];
      if (g < 3 && !(g === 2 && q.i % 2)) { // a dome: dark foot, lit top left
        k.disc(q.x, q.y + 0.6, r + 1, (r + 1) * 0.8, M[0]);
        k.disc(q.x, q.y - r * 0.15, r, r * 0.85, M[3]);
        k.disc(q.x - r * 0.2, q.y - r * 0.35, r * 0.62, r * 0.5, M[4]);
        k.px(q.x - r * 0.45, q.y - r * 0.55, M[5]); k.px(q.x - r * 0.45 + 1, q.y - r * 0.55, M[5]);
      } else { // burst: a lip round a dark hole
        hoop(k, q.x, q.y, r, M[g === 2 ? 4 : 3]); k.disc(q.x, q.y, Math.max(1, r - 1.4), Math.max(0.8, (r - 1.4) * 0.62), M[0]);
      }
    }
    for (const q of spots(Math.round(R / 9), R, s + 2, 22, 0.72)) { // steam: small see-through puffs rising through one loop
      const g = (f + q.p) % 4, r = [2.4, 3.4, 3.8, 2.6][g], x0 = q.x + Math.sin(g * 1.4 + q.k * 6) * 1.5, y0 = q.y - 2 - g * 4;
      for (let y = -4; y <= 4; y++) for (let x = -4; x <= 4; x++) {
        const d = Math.hypot(x, y * 1.2), i = k.i(x0 + x, y0 + y);
        if (i < 0 || d > r || (g === 3 && x + y > 0)) continue;
        k.c[i] = mix(k.a[i] ? k.c[i] : V, V, x + y < -1 ? 0.6 : 0.38); k.a[i] = Math.max(k.a[i], 90);
      }
    }
  },
});
export const { meta, draw, still } = e;
