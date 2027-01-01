// Steam lying on the floor: see-through grey-blue billows that breathe. Written new, in three hard alpha steps.
import { zone, rim, spots, noise2, fbm, hex, clamp, rng, TAU, ASP } from "./_zone.js";
const V = ["46536c", "505e78", "5d6c87", "6c7c98"].map((c) => hex("#" + c));
const e = zone({
  name: "Mages: steam floor", desc: "A low bank of grey-blue steam, long folds drifting slowly in place.", tags: ["steam", "fog", "floor", "loop"], options: { seed: 5 },
  paint(k, f, o) {
    const R = k.w / 2 - 2, ph = (f / 4) * TAU, s = o.seed;
    // long soft folds: noise bent by noise, every layer drifting on a circle so that four frames close
    const c = Math.cos(ph), n = Math.sin(ph);
    const thick = (x, y) => {
      const u = noise2((x + c * 3) / 24, (y + n * 2) / 15, s + 2), v = noise2((x - n * 3) / 22, (y + c * 2) / 14, s + 3);
      return fbm(x / 21 + u * 1.1 + c * 0.1, y / 11 + v * 0.9 + n * 0.1, s, 2);
    };
    k.each((x, y) => {
      const e = rim(x, y, R, s);
      if (e > 1) return 0;
      const h = thick(x, y) * 0.85 + 0.14 + (1 - e) * 0.1 - Math.max(0, e - 0.72) * 2.6;
      if (h < -0.6) return 0;
      return [V[h > 0.4 ? 3 : h > 0.14 ? 2 : h > -0.14 ? 1 : 0], e > 0.9 || h < -0.3 ? 80 : e > 0.78 || h < 0 ? 125 : 165];
    });
  },
});
export const { meta, draw, still } = e;
