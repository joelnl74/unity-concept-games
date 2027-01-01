// Mud on the floor: dark, wet, slow. A few bubbles swell and sink. Written new.
import { zone, rim, spots, noise2, fbm, hex, hoop, TAU } from "./_zone.js";
const M = ["241a1c", "33241f", "432e24", "553a2b", "6e4d37", "917050"].map((c) => hex("#" + c));
const e = zone({
  name: "Mages: mud floor", desc: "A wet patch of dark mud with slow folds and a few lazy bubbles.", tags: ["mud", "floor", "loop"], options: { seed: 4 },
  paint(k, f, o) {
    const R = k.w / 2 - 2, ph = (f / 4) * TAU, s = o.seed;
    const high = (x, y) => fbm((x + Math.cos(ph) * 0.9) / 15 + noise2(x / 19, y / 14, s + 3) * 0.9, (y + Math.sin(ph) * 0.6) / 9 + noise2(x / 17, y / 12, s + 4) * 0.7, s, 2);
    k.each((x, y) => {
      const e = rim(x, y, R, s);
      if (e > 1) return 0;
      const h = high(x, y), g = h - high(x - 1.3, y - 1.6);
      if (e > 0.95) return y < 0 && x < R * 0.4 ? M[1] : rim(x + 1, y + 2, R, s) > 1 ? M[4] : M[1];
      if (g > 0.13 && h > 0.12) return M[4];
      if (g > 0.16) return M[3];
      return M[h > 0.28 ? 3 : h > -0.12 ? 2 : h > -0.42 ? 1 : 0];
    });
    for (const q of spots(Math.round((R * R) / 210), R, s + 1, 15, 0.8)) { // bubbles: rise, swell, burst to a ring, gone
      const g = (f + q.p) % 4, r = (1.8 + q.k * 2) * [0.7, 1, 1.25, 1.5][g];
      if (g < 2) { k.disc(q.x, q.y, r + 0.8, (r + 0.8) * 0.8, M[0]); k.disc(q.x, q.y - 0.4, r, r * 0.8, M[3]); k.px(q.x - r * 0.4, q.y - r * 0.5, M[5]); k.px(q.x - r * 0.4 + 1, q.y - r * 0.5, M[5]); }
      else if (g === 2) { hoop(k, q.x, q.y, r, M[4]); k.disc(q.x, q.y, r - 1.3, (r - 1.3) * 0.6, M[0]); }
      else hoop(k, q.x, q.y, r, M[3], 0.3, 2.9);
    }
  },
});
export const { meta, draw, still } = e;
