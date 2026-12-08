'use strict';
/* Re-bakes the held tools' committed sheets in place, pictures only, as their bakers draw them (Fishing/Iso):
     Rod_<tier>_<anim>.png    RodIso.render(dir, {tier, pitch, yaw, bend}) posed by CharacterIso6.tool(dir, {anim, frame}),
                              one row per facing, the character anim's frames (FishingKitBaker.BakeRod; both rigs clockwise)
     Rod_<tier>_<rest>.png    RodIso.render(dir, {tier, rest, frame}), RodIso.REST_FRAMES frames
     Shovel_dig.png           ShovelIso.render((8 - d) % 8, {pitch, yaw}) posed by CharacterIso6.tool(d, {anim:'dig', frame})
     Shovel_<rest>.png        ShovelIso.render((8 - d) % 8, {rest}), one frame (ShovelKitBaker.Bake; the spade is counter-clockwise)
   The character rig chain (eyeIsoRig.js, headIsoRig3.js, characterIsoRig6.js) is only read for the pose. Sizes and every
   .meta stay as they are; a bake whose size or coverage (alpha) moves is refused.

     node tools/flat-tones/bake-held-tool-pictures.cjs     write the sheets whose pixels changed
     --check                                               write nothing; exit 1 if any sheet differs
     --no-flat                                             render {flat:false} (the pre-ruling picture)
     --preview=<dir>                                       write the changed sheets to <dir>, not in place
     --against=<dir>                                       compare with the sheets in <dir>, write nothing
     --only=<substring,substring>                          only sheets whose name holds one of these */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const CHAIN = ['eyeIsoRig.js', 'headIsoRig3.js', 'characterIsoRig6.js', 'rodIsoRig.js', 'shovelIsoRig.js'].map(f => 'docs/art/rigs/' + f);
const DIR = 'Assets/_Project/Art/Fishing/Iso';
const ROD_ANIMS = ['hold', 'bite', 'strike', 'reel', 'land', 'castBack', 'castRelease'];   // FishingKitBaker.RodToolAnims

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  return ctx;
}
function* jobs(ctx) {
  const ev = (s) => vm.runInContext(s, ctx), J = JSON.stringify, fl = NOFLAT ? ',flat:false' : '';
  const frames = (anim) => ev(`CharacterIso6.ANIMS[${J(anim)}].frames`);
  const posed = (rig, d, anim, f, extra) => `(function(){var t=CharacterIso6.tool(${d},{anim:${J(anim)},frame:${f}});return ${rig}.render(${rig === 'ShovelIso' ? (8 - d) % 8 : d},{${extra}pitch:t.pitch,yaw:t.yaw${rig === 'RodIso' ? ',bend:t.bend' : ''}${fl}});})()`;
  const RW = ev('RodIso.W'), RH = ev('RodIso.H'), restN = ev('RodIso.REST_FRAMES');
  for (const tier of ev('RodIso.order.slice()')) {
    for (const anim of ROD_ANIMS) yield [`Rod_${tier}_${anim}.png`, 8, frames(anim), RW, RH, (d, f) => ev(posed('RodIso', d, anim, f, `tier:${J(tier)},`))];
    for (const rest of ev('RodIso.REST.slice()')) yield [`Rod_${tier}_${rest}.png`, 8, restN, RW, RH, (d, f) => ev(`RodIso.render(${d},{tier:${J(tier)},rest:${J(rest)},frame:${f}${fl}})`)];
  }
  const SW = ev('ShovelIso.W'), SH = ev('ShovelIso.H');
  yield ['Shovel_dig.png', 8, frames('dig'), SW, SH, (d, f) => ev(posed('ShovelIso', d, 'dig', f, ''))];
  for (const rest of ev('ShovelIso.REST.slice()')) yield [`Shovel_${rest}.png`, 8, 1, SW, SH, (d) => ev(`ShovelIso.render(${(8 - d) % 8},{rest:${J(rest)}${fl}})`)];
}
function main() {
  const ctx = host();
  let n = 0, differ = 0, refused = 0, wrote = 0, missing = 0;
  for (const [name, rows, cols, W, H, cell] of jobs(ctx)) {
    if (ONLY && !ONLY.some(s => name.includes(s))) continue;
    const file = path.join(ROOT, DIR, name), src = AGAINST ? path.join(AGAINST, name) : file;
    if (!fs.existsSync(src)) { console.log(`MISSING ${name}`); missing++; continue; }
    n++; const sw = cols * W, sh = rows * H, rgba = new Uint8ClampedArray(sw * sh * 4);
    for (let d = 0; d < rows; d++) for (let f = 0; f < cols; f++) {
      const img = cell(d, f); if (img.length !== W * H * 4) throw new Error(`${name} ${d},${f}: ${img.length} bytes`);
      for (let y = 0; y < H; y++) rgba.set(img.subarray(y * W * 4, (y + 1) * W * 4), ((d * H + y) * sw + f * W) * 4);
    }
    const old = PNG.decode(fs.readFileSync(src));
    if (old.w !== sw || old.h !== sh) { console.log(`REFUSED ${name}: ${sw}x${sh} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < sw * sh; i++) {
      const o = i * 4; if (old.rgba[o + 3] !== rgba[o + 3]) alpha++;
      if (old.rgba[o] !== rgba[o] || old.rgba[o + 1] !== rgba[o + 1] || old.rgba[o + 2] !== rgba[o + 2] || old.rgba[o + 3] !== rgba[o + 3]) px++;
    }
    if (alpha) { console.log(`REFUSED ${name}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${name}: ${px} px`);
    if (!px) continue; differ++;
    if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, name), PNG.encode(sw, sh, rgba)); continue; }
    if (CHECK || AGAINST) continue;
    fs.writeFileSync(file, PNG.encode(sw, sh, rgba)); wrote++;
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused, ${missing} missing${CHECK || AGAINST ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}`);
  if (refused || missing || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
