// Builds every effect strip of Four Mages with pixelfx (MIT, https://github.com/patch-gg/pixelfx, commit 5294518).
// Get pixelfx, copy the folder "mages" beside this file to src/fx/mages in it, and set PIXELFX to its folder.
//   node build.mjs            all strips, written beside this file
//   node build.mjs Fire Zone  only the strips whose name contains one of these words
import { writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";
const HERE = dirname(fileURLToPath(import.meta.url)), FX = process.env.PIXELFX ?? join(HERE, "pixelfx");
const { encodePNG } = await import(pathToFileURL(join(FX, "tools", "lib", "png.mjs")).href);
const S3 = (n, fx) => [[48, 48, 21], [80, 72, 36], [128, 112, 58]].map(([w, h, R], i) => [`Impact${n}${i + 1}`, fx, 8, { cell: [w, h], R }]);
const Z3 = (n, kind) => [96, 144, 192].map((w, i) => [`Zone${n}${i + 1}`, `zone-${kind}`, 4, { cell: [w, w] }]);
// strip name, effect file, frames, options
export const STRIPS = [
  ...S3("Fire", "impact-fire"), ...S3("Water", "impact-water"), ...S3("Storm", "impact-storm"), ...S3("Earth", "impact-earth"),
  ["ImpactBlast", "impact-blast", 8, {}], ["ImpactLodestone", "impact-lodestone", 8, {}], ["ImpactSteam", "impact-steam", 8, {}],
  ["ImpactMagma", "impact-splatter", 8, { kind: "magma", seed: 2 }], ["ImpactMud", "impact-splatter", 8, { kind: "mud", seed: 7 }],
  ["MeteorFall", "meteor-fall", 6, {}], ["ImpactMeteor", "impact-meteor", 8, {}], ["MeteorTarget", "meteor-target", 4, {}],
  ["ImpactMaelstrom", "impact-maelstrom", 8, {}], ["ImpactGeyser", "impact-geyser", 8, {}], ["ImpactThunder", "impact-thunder", 8, {}],
  ...["Fire", "Water", "Storm", "Earth"].map((n) => [`Flight${n}`, "flight", 4, { kind: n.toLowerCase() }]),
  ...Z3("Steam", "steam"), ...Z3("Magma", "magma"), ...Z3("Mud", "mud"), ...Z3("Boil", "boil"), ...Z3("Storm", "storm"),
];
const want = process.argv.slice(2), luma = (c) => 0.299 * (c & 255) + 0.587 * ((c >>> 8) & 255) + 0.114 * ((c >>> 16) & 255);
for (const [name, fx, n, opts] of STRIPS) {
  if (want.length && !want.some((q) => name.includes(q))) continue;
  let mod;
  try { mod = await import(pathToFileURL(join(FX, "src", "fx", "mages", fx + ".js")).href); } catch (e) { console.log(`${name}: ${e.message.split("\n")[0]}`); continue; }
  const fr = Array.from({ length: n }, (_, f) => mod.still(f, opts)), { w, h } = fr[0], out = new Uint8ClampedArray(w * n * h * 4), al = new Set();
  let edge = 0; const lum = [], clip = [];
  fr.forEach((k, f) => {
    let s = 0, m = 0;
    for (let i = 0; i < k.a.length; i++) {
      if (!k.a[i]) continue;
      const x = i % w, y = (i / w) | 0, o = (y * w * n + f * w + x) * 4, c = k.c[i];
      out[o] = c & 255; out[o + 1] = (c >>> 8) & 255; out[o + 2] = (c >>> 16) & 255; out[o + 3] = k.a[i];
      al.add(k.a[i]); s += luma(c); m++;
      if (x === 0 || y === 0 || x === w - 1 || y === h - 1) edge++;
    }
    lum.push(m ? Math.round(s / m) : 0); clip.push(k.clipped);
  });
  writeFileSync(join(HERE, name + ".png"), encodePNG(w * n, h, out));
  console.log(`${name.padEnd(17)} ${n} x ${w}x${h}  alpha ${[...al].sort((a, b) => a - b)}  luma ${lum}  edge ${edge} clip ${clip}`);
}
