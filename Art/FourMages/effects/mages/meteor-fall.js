// The meteor on its way down: a burning rock with its tail of flame straight above it. After pixelfx fire/meteor and
// fire/fireball (which adapt Sprite Fusion's effects, MIT, Copyright (c) 2026 Hugo Duprez).
import { define, Heat, burn, stone, rng, key, hex, C, TAU, Canvas } from "./_kit.js";
const e = define({
  name: "Mages: meteor falling", desc: "A burning rock comes straight down, its tail of flame streaming up.", tags: ["fire", "meteor", "loop"],
  size: [40, 64], frames: 6, fps: 16, loop: true, center: 0.8, options: { seed: 3 },
  paint(k, f, o) {
    const h = new Heat(), ph = f / 6, top = -2;
    h.lick(0, top + 1, 14.5, 34, 0.95, ph * TAU);
    h.lick(-5, top, 9, 24, 0.5, ph * TAU + 2); h.lick(5, top, 9, 27, 0.5, ph * TAU + 4);
    for (let i = 0; i < 14; i++) { // gusts of flame torn off and carried up, each living one loop
      const r = rng(o.seed, i, 2), u = (ph + i / 14) % 1, s = r.sign() * r.range(2, 9);
      h.lick(s * (1 - u * 0.5), top - 4 - u * 32, 6.5 * (1 - u) + 1.5, 9 * (1 - u) + 4, 0.75 * (1 - u * 0.55), r.range(0, TAU) + ph * TAU);
    }
    burn(k, h, C.fire, { tear: 0.24, rise: 0, grain: 5, seed: o.seed, max: 6 });
    // the rock, glowing from below where it cuts the air
    const rk = ["2c2528", "4a3632", "6a4c40", "8a6350", "a97a5c", "cf9a6a"].map((c) => hex("#" + c)), t = new Canvas(k.w, k.h, k.ox, k.oy);
    stone(t, 0, top, 9, 0, rk, { seed: 9 });
    k.over(t);
    k.box(-12, top - 2, 12, 14, (x, y) => { // burning rim underneath
      const d = Math.hypot(x, y - top), a = Math.atan2(y - top, x);
      if (a < 0.25 || a > 2.9) return 0;
      return d > 7.6 && d < 10.2 ? C.fire[6] : d >= 10.2 && d < 11.6 ? C.fire[4] : d >= 11.6 && d < 12.6 ? C.fire[2] : 0;
    });
    for (const [x, y] of [[-3, 1], [-2, 2], [-2, 3], [-1, 3], [3, -2], [3, -1], [4, 0], [0, -4], [1, -4]]) k.px(x, top + y, C.fire[(x + f) % 3 ? 4 : 6]);
  },
});
export const { meta, draw, still } = e;
