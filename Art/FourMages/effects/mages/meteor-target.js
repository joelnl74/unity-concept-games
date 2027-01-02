// Where the meteor will land: a flat ring of orange runes on the floor, turning. After pixelfx arcane/rune-circle style effects, drawn new.
import { define, ring, key, hex, C, TAU } from "./_kit.js";
const SYT = 0.64;
// runes, drawn already squashed for the floor
const RUNES = [["#.#", "###", ".#."], ["##.", ".##", "##."], [".#.", "#.#", "###"], ["#.#", ".#.", "#.#"], ["###", ".#.", "##."], [".##", "##.", ".##"]];
const e = define({
  name: "Mages: meteor target", desc: "A flat glowing orange ring of runes that marks where the meteor comes down.", tags: ["fire", "marker", "runes", "loop"],
  size: [96, 64], frames: 4, fps: 8, loop: true, center: 0.5, options: { R: 45 },
  paint(k, f, { R }) {
    const A = hex("#8a4410"), B = C.fire[4], Y = C.fire[6], sy = SYT;
    const pulse = f % 4, D = hex("#4a2410");
    ring(k, R + 0.6, D, { w: 1, sy }); ring(k, R, B, { w: 2, sy }); ring(k, R - 2, A, { w: 1, sy });
    ring(k, R * 0.66, B, { w: 1, sy }); ring(k, R * 0.66 - 1, A, { w: 1, sy });
    // a bright arc runs round the outer ring: three of them, so a third of a turn closes the loop
    for (let j = 0; j < 3; j++) for (let i = 0; i < 40; i++) { const a = ((j + pulse / 4) / 3) * TAU + (i / 40) * 0.5; for (const q of [R, R - 1]) k.px(Math.cos(a) * q, Math.sin(a) * q * sy, Y); }
    // runes stand still and light up in turn
    for (let i = 0; i < 12; i++) {
      const a = ((i + 0.5) / 12) * TAU, x = Math.round(Math.cos(a) * R * 0.82), y = Math.round(Math.sin(a) * R * 0.82 * sy), on = (i + pulse) % 4, g = RUNES[i % 6];
      g.forEach((row, v) => [...row].forEach((c, u) => c === "#" && k.px(x - 1 + u, y - 1 + v, on === 0 ? Y : on === 1 || on === 3 ? B : A)));
    }
    // arrow heads run inward
    for (let i = 0; i < 4; i++) for (const s of [0, 0.5]) {
      const a = (i / 4) * TAU + Math.PI / 4, u = ((pulse / 4) * 0.5 + s) % 1, d = R * (0.5 - 0.36 * u), c = Math.cos(a), n = Math.sin(a), col = u < 0.3 ? A : u < 0.7 ? B : Y;
      for (let t = 0; t < 5; t++) for (const q of [-1, 1]) { const X = c * (d + t) - n * q * t, Z = n * (d + t) + c * q * t; k.px(X, Z * sy, col); k.px(X + 1, Z * sy, col); }
    }
    k.disc(0, 0, 3, 2, pulse % 2 ? Y : B);
  },
});
export const { meta, draw, still } = e;
