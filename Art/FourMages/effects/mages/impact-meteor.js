// The meteor lands: the biggest hit in the game. The fire impact at full size over a burst floor, glowing cracks, chunks of rock
// with hot undersides and two shock rings. Credits as in impact-fire.js, plus pixelfx explosions/big-explosion for the staging.
import { define, flash, ring, chips, sparks, puffs, rng, key, hex, C, TAU, SY } from "./_kit.js";
import { fireball } from "./impact-fire.js";
import { cracks } from "./impact-earth.js";
const sy = 0.53;
const e = define({
  name: "Mages: meteor impact", desc: "The biggest hit: the floor bursts, a ring of fire rolls out, glowing rocks fly.", tags: ["fire", "earth", "meteor", "explosion", "one-shot"],
  size: [160, 136], frames: 8, options: { R: 74, seed: 12 },
  paint(k, f, o) {
    if (f > 6) return;
    const { R, seed } = o, F = C.fire;
    const ember = f < 6 ? key([F[6], F[6], F[5], F[4], F[2], F[1]], f) : 0;
    if (f > 0 && f < 6) { // the crater: burnt floor with glowing cracks, seen once the fire opens
      flash(k, R * key([0, 0.8, 0.84, 0.8, 0.7, 0.48], f), R * sy * key([0, 0.8, 0.84, 0.8, 0.7, 0.48], f), [hex("#2a1420"), C.void], { n: 15, seed, spike: 0.3, core: 0.4 });
      cracks(k, { n: 11, R: R * key([0, 0.9, 0.9, 0.84, 0.7, 0.5], f), seed, col: ember });
    }
    if (f < 5) ring(k, R * key([0.9, 0.98, 1, 1.01, 1.02], f), key([F[7], F[6], F[4], F[2], F[1]], f), { gap: key([0.16, 0.34, 0.48, 0.56, 0.64], f), n: 12, rough: R * 0.03, seed: seed + 1, w: key([3, 3, 2, 2, 1], f), sy });
    fireball(k, f, { R: R * key([1, 0.9, 0.9, 0.92, 0.95, 0.95, 0.95], f), seed, high: 0.86, n: 22, sy, wide: 1.16, torn: 0.16 });
    chips(k, f, { n: 17, R: R * 1.0, up: 0.85, seed, size: [2, 5.2], from: 1, life: 6, r0: 0.3, sy, hot: [F[4], F[2]] });
    sparks(k, f, { n: 26, R: R * 1.02, up: 0.95, seed: seed + 3, cols: [F[7], F[6], F[5], F[4], F[2]], life: 5, sy });
  },
});
export const { meta, draw, still } = e;
