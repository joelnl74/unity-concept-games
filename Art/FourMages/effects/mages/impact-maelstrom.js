// A whirlpool seen from above at an angle, spinning inward, with violet sparks. The log-spiral foam is taken over from pixelfx
// water/whirlpool, whose swirl is adapted from Sprite Fusion's open-source black hole
// (https://www.spritefusion.com/pixel-art-vfx/black-hole), MIT License, Copyright (c) 2026 Hugo Duprez.
import { define, arc, zap, rng, key, noise2, clamp, C, TAU, sparks } from "./_kit.js";
const sy = 0.43;
const e = define({
  name: "Mages: maelstrom", desc: "A whirlpool on the floor, foam spiralling in round a dark eye, violet sparks riding on it.", tags: ["water", "storm", "earth", "whirlpool", "one-shot"],
  size: [160, 112], frames: 8, options: { R: 76, seed: 4 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, W = C.water, S = C.storm, turn = f * 0.62, q = R * key([0.9, 1, 1, 0.97, 0.9, 0.74, 0.46], f), eat = key([0, 0, 0, 0.1, 0.3, 0.5, 0.66], f), deep = key([5, 9, 12, 13, 12, 8, 4], f);
    // the surface sinks toward the eye
    const shade = (rho, th) => {
      const s = Math.log(Math.max(rho, 0.05)), wob = noise2(Math.cos(th) * 2.2 + 5, Math.sin(th) * 2.2 + 5, seed);
      if (rho > 0.93 + wob * 0.07) return 0;
      const a = th + 2.3 * s + turn, v = Math.cos(5 * a + 0.8 * Math.sin(3 * a + s * 4)), b = Math.cos(9 * (th + 3 * s + turn * 1.5) + 1.3), dash = noise2(th * 3 + turn * 2, rho * 9 - f * 0.9, seed + 2);
      if (eat > 0 && 0.5 + 0.5 * noise2(a * 2.4, rho * 7, seed + 7) < eat * (0.55 + 0.6 * rho)) return 0;
      if (rho < 0.15) return f < 2 ? (rho < 0.08 ? C.white : S[5]) : rho < 0.1 ? C.void : S[0];
      if (rho < 0.2) return b > 0.2 ? S[4] : S[3];
      const foam = v * 0.75 + b * 0.35 + dash * 0.35;
      if (foam > 0.98) return f < 2 ? C.white : W[6];
      if (foam > 0.72) return W[5];
      if (foam > 0.42) return W[rho < 0.4 ? 3 : 4];
      if (foam > -0.1) return W[rho < 0.35 ? 1 : 2];
      return W[rho < 0.45 ? 0 : 1];
    };
    k.each((x, y) => { // inverse of the sunken surface, by a few fixed-point steps
      let dip = 0, rho = 0, th = 0;
      for (let n = 0; n < 7; n++) { const Y = (y - dip) / sy; rho = Math.hypot(x, Y) / q; th = Math.atan2(Y, x); dip = (dip + deep * Math.pow(Math.max(0, 1 - rho), 2)) / 2; }
      return rho > 1 ? 0 : shade(rho, th);
    });
    // crests whipped up along the rim, leaning with the spin
    if (f < 6) for (let i = 0; i < 15; i++) {
      const r = rng(seed, i, 3), a = (i / 15) * TAU - turn * 0.7, h = r.range(3, 8) * key([1.3, 1.2, 1, 0.9, 0.7, 0.5], f), d = q * 0.93, P = (u) => [Math.cos(a - u * 0.2) * d, Math.sin(a - u * 0.2) * d * sy - h * Math.sin(u * 2.2)];
      for (let j = 0; j < 5; j++) { const [x0, y0] = P(j / 5), [x1, y1] = P((j + 1) / 5); if (j < 3) k.line(x0, y0 + 1, x1, y1 + 1, W[3], 2); k.line(x0, y0, x1, y1, W[j < 2 ? 4 : j < 4 ? 5 : 6]); }
    }
    // violet sparks: short arcs riding round with the water
    const l = [];
    for (let i = 0; i < key([8, 7, 7, 6, 5, 3, 0], f); i++) {
      const r = rng(seed, i, f, 5), a = (i / 7) * TAU - turn * 1.1, d = q * r.range(0.35, 0.85), b = a - r.range(0.5, 0.9), g = d * r.range(0.6, 0.8);
      l.push(arc(r, Math.cos(a) * d, Math.sin(a) * d, Math.cos(b) * g, Math.sin(b) * g, r.range(2, 8), 0.4, 3, sy));
    }
    zap(k, l, key([3, 3, 2, 2, 2, 1], f));
    sparks(k, f, { n: 12, R: q * 0.9, up: 0.6, seed, cols: [S[5], S[4], S[3], S[3], S[2]], life: 5, sy });
  },
});
export const { meta, draw, still } = e;
