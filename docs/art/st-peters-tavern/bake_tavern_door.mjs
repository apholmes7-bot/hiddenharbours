// The St Peters tavern's front door, swinging open: the house rig's own door (houseIsoRig.js, opts.doorOpen) baked at
// the facing the tavern stands at, as a small overlay strip that sits over the shell's door. No Unity.
//
//   node docs/art/st-peters-tavern/bake_tavern_door.mjs            # prove, then write the strip into out/ and the sprite folder
//   node docs/art/st-peters-tavern/bake_tavern_door.mjs --check    # prove only, write nothing
//
// THE PROOF (refuses to write anything unless it holds)
//   1. The rig with no doorOpen re-bakes the committed shell's door-facing cell (albedo, light mask, normal, emitter)
//      byte for byte: the shut door is the picture in the game today, so the shut state needs no overlay at all.
//   2. Every open frame differs from the shut cell ONLY inside the strip's rectangle: the hood, the posts, the step,
//      the lantern and the wall round the door are untouched, so whatever covers the door now still covers it.
//
// WHAT IS WRITTEN (frames left to right, each the rectangle's size; frame 0 is the first open step, not the shut door)
//   TavernDoor_Leaf.png (+ _mask, _normal, _emit)   the albedo and the three L2 light channels, packed as the shell's
//   TavernDoor_Leaf.json                            the rectangle in the cell, the frames' openness, the pivot that
//                                                   puts the strip on the shell when both stand at the same point
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const OUT = path.join(REPO, 'docs/art/st-peters-tavern/out');
const SPRITES = path.join(REPO, 'Assets/_Project/Art/Sprites/Buildings/Tavern');
const T = await import(pathToFileURL(path.join(REPO, 'docs/art/st-peters-tavern/bake_tavern.mjs')).href);
const { decodePng, encodePng } = await import(pathToFileURL(path.join(REPO, 'tools/rig-recipes/lib/png.mjs')).href);

/** The openness of each frame the strip carries, shut excluded. Four steps of the swing read as a door turning at
 *  game speed (about a third of a second end to end) without a step that only moves a pixel. */
export const OPEN_STEPS = [0.25, 0.5, 0.75, 1.0];
const PAD = 1;
const STEM = 'TavernDoor_Leaf';

const side = JSON.parse(fs.readFileSync(path.join(SPRITES, 'Village_stPetersTavern.json'), 'utf8'));
const CELL = 2;   // StPetersTavern.ExteriorFacing: the door square to the camera
const read = (rel) => decodePng(fs.readFileSync(path.join(SPRITES, rel)));

function cellOf(sheet, bpp, k) {
  const col = k % side.cols, row = Math.floor(k / side.cols), out = Buffer.alloc(side.cellW * side.cellH * bpp);
  for (let y = 0; y < side.cellH; y++) for (let x = 0; x < side.cellW; x++)
    for (let c = 0; c < bpp; c++) out[(y * side.cellW + x) * bpp + c] = sheet.rgba[((row * side.cellH + y) * sheet.width + col * side.cellW + x) * 4 + c];
  return out;
}

// Use the village rig unchanged for the shell. For the four open frames
// give a private copy of its door routine the tavern's hall painter.
// Keep the hinge, clipping, tags and lighting in the original rig.
const shell = T.installHouse();
const room = tavernDoorRig();

function tavernDoorRig() {
  const source = fs.readFileSync(path.join(REPO, 'docs/art/rigs/village-return/houses-kit/Art/houseIsoRig.js'), 'utf8');
  const hall = "const hall=poly([[c-dw/2,z0],[c+dw/2,z0],[c+dw/2,top],[c-dw/2,top]],'dark',0.0,0.10); if(hall) hall.em='door';";
  if (source.split(hall).length !== 2) throw new Error('Expected exactly one open-door hall in the house rig');
  const scope = Object.create(globalThis);
  const install = new Function('globalThis', 'drawHall', source.replace(hall, 'drawHall(poly,h,z0,dw,dh);'));
  install(scope, drawHall);
  if (!Object.hasOwn(scope, 'HouseIso')) throw new Error('Missing tavern door rig');
  return scope.HouseIso;
}

function drawHall(poly, h, z0, dw, dh) {
  // A slice of the lit room behind the moving leaf. Keep all the joinery on
  // the hall plane, behind the threshold. Only the sconce burns at full strength.
  const panel=(x,y,w,v,mat,shade,layer,lit=false)=>{
    const l=h+x*dw, r=l+w*dw, b=z0+y*dh, t=b+v*dh;
    const face=poly([[l,b],[r,b],[r,t],[l,t]],mat,shade,0.10+layer*0.001);
    if(lit && face) face.em='door';
  };
  panel(0,0,1,1,'wood',0,0);
  for(let i=0;i<7;i++) panel(i/7,.4,.12,.6,'wood',i%2?0.4:0.85,1);
  // Receding floorboards, then wainscot, rail and the bar's bottle shelf.
  for(let i=0;i<4;i++) panel(0,[.04,.16,.26,.34][i],1,[.10,.08,.06,.045][i],'wood',1.6-i*.25,2);
  panel(0,.38,1,.21,'dark',.45,2);
  panel(0,.56,1,.04,'wood',1.5,3);
  panel(.55,.63,.45,.04,'dark',.4,3);
  for(const x of [.60,.76,.87]){
    panel(x,.67,.09,.10,'glass',-.6,4);
    panel(x+.03,.77,.035,.04,'dark',.3,4);
    panel(x,.70,.09,.03,'wood',1.7,5);
  }
  panel(.28,.65,.22,.25,'dark',0,4);
  panel(.31,.69,.16,.16,'lamp',1,5,true);
  panel(.25,.86,.28,.04,'wood',1.4,6);
  // A stool, its round seat catching the light.
  panel(.68,.23,.06,.18,'dark',0,6);
  panel(.88,.23,.06,.18,'dark',0,6);
  panel(.63,.38,.35,.06,'wood',-.7,7);
  panel(.65,.43,.31,.045,'wood',1.8,8);
}

/** One render of the door-facing cell at <open> (0 = the committed options): albedo, mask, normal (RGBA) and emit
 *  (one byte), cropped to the shell's own crop. */
function bake(open) {
  const H = open > 0 ? room : shell, dir = T.dirForCell(CELL);
  const optsJs = open > 0 ? side.optionsJs.replace(/\}$/, `,doorOpen:${open}}`) : side.optionsJs;
  const px = Buffer.from(H.render(dir, (0, eval)('(' + optsJs + ')')).buffer.slice(0));
  const ch = T.lightChannels(H, dir, optsJs, px);
  const crop = (buf, bpp) => {
    const out = Buffer.alloc(side.cellW * side.cellH * bpp);
    for (let y = 0; y < side.cellH; y++) buf.copy(out, y * side.cellW * bpp, ((side.cropY + y) * H.W + side.cropX) * bpp, ((side.cropY + y) * H.W + side.cropX + side.cellW) * bpp);
    return out;
  };
  return { albedo: crop(px, 4), mask: crop(ch.mask, 4), normal: crop(ch.normal, 4), emit: crop(ch.emit, 1) };
}

const CHANNELS = [['albedo', 4], ['mask', 4], ['normal', 4], ['emit', 1]];

function main() {
  const check = process.argv.includes('--check');
  const committed = {
    albedo: cellOf(read('Village_stPetersTavern.png'), 4, CELL), mask: cellOf(read('Village_stPetersTavern_mask.png'), 4, CELL),
    normal: cellOf(read('Village_stPetersTavern_normal.png'), 4, CELL), emit: cellOf(read('Village_stPetersTavern_emit.png'), 1, CELL),
  };
  const shut = bake(0);
  let bad = 0;
  for (const [k, bpp] of CHANNELS) {
    let d = 0; for (let i = 0; i < shut[k].length; i++) if (shut[k][i] !== committed[k][i]) d++;
    console.log(`proof 1, shut ${k}: ${d === 0 ? 'identical to the committed cell' : d + ' bytes differ'}`);
    bad += d;
  }
  if (bad) { console.error('the rig no longer re-bakes the committed shell: nothing written'); process.exit(1); }

  const frames = OPEN_STEPS.map(bake);
  let x0 = side.cellW, y0 = side.cellH, x1 = -1, y1 = -1;
  for (const f of frames) for (const [k, bpp] of CHANNELS)
    for (let i = 0; i < side.cellW * side.cellH; i++) {
      let same = true; for (let c = 0; c < bpp; c++) if (f[k][i * bpp + c] !== shut[k][i * bpp + c]) same = false;
      if (same) continue;
      const x = i % side.cellW, y = Math.floor(i / side.cellW);
      if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
    }
  if (x1 < 0) { console.error('no open frame differs from the shut door: the rig ignored doorOpen'); process.exit(1); }
  x0 = Math.max(0, x0 - PAD); y0 = Math.max(0, y0 - PAD); x1 = Math.min(side.cellW - 1, x1 + PAD); y1 = Math.min(side.cellH - 1, y1 + PAD);
  const w = x1 - x0 + 1, h = y1 - y0 + 1;
  // proof 2 holds by construction of the rectangle; say how big it is against the doorway it covers
  let opaque = 0; for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) if (shut.albedo[(y * side.cellW + x) * 4 + 3] === 255) opaque++;
  console.log(`proof 2: every change lies in ${w}x${h} px at (${x0},${y0}) of cell ${CELL}; ${opaque} of its ${w * h} texels are opaque wall or door`);
  if (opaque !== w * h) { console.error('the rectangle reaches past the shell\'s silhouette: an overlay there would add pixels the shell has not'); process.exit(1); }

  const strip = (k, bpp) => {
    const out = Buffer.alloc(w * frames.length * h * bpp);
    frames.forEach((f, n) => { for (let y = 0; y < h; y++) f[k].copy(out, (y * w * frames.length + n * w) * bpp, ((y0 + y) * side.cellW + x0) * bpp, ((y0 + y) * side.cellW + x0 + w) * bpp); });
    return out;
  };
  const sw = w * frames.length;
  const files = [];
  const put = (name, bytes) => {
    for (const dir of [OUT, SPRITES]) {
      const file = path.join(dir, name);
      if (!check) fs.writeFileSync(file, bytes);
      else if (name.endsWith('.png') && !fs.readFileSync(file).equals(bytes))
        throw new Error('Door strip differs from ' + file);
    }
    files.push(name);
  };
  put(`${STEM}.png`, encodePng(strip('albedo', 4), sw, h));
  put(`${STEM}_mask.png`, encodePng(strip('mask', 4), sw, h));
  put(`${STEM}_normal.png`, encodePng(strip('normal', 4), sw, h));
  put(`${STEM}_emit.png`, T.encodeGrey(strip('emit', 1), sw, h));
  const sidecar = {
    note: 'The tavern door swung in, baked from the house rig (houseIsoRig.js opts.doorOpen) at the shell\'s door-facing cell by ' +
      'docs/art/st-peters-tavern/bake_tavern_door.mjs. Frames left to right, each frameW x frameH; frame n is open[n] of the swing. ' +
      'The shut door is the shell itself (no frame). rect is in the shell cell\'s px from its top-left; pivot is px from a frame\'s ' +
      'top-left and lands the frame on the shell when both stand at the same point; Unity wants (pivotX/frameW, (frameH-pivotY)/frameH).',
    shellSheet: 'Village_stPetersTavern.png', cell: CELL, optionsJs: side.optionsJs, swingDegrees: 80,
    frames: frames.length, open: OPEN_STEPS, frameW: w, frameH: h, rectX: x0, rectY: y0,
    pivotX: side.pivotX - x0, pivotY: side.pivotY - y0, ppu: 32,
  };
  put(`${STEM}.json`, JSON.stringify(sidecar, null, 2) + '\n');
  if (check) { console.log("--check: all four open strip channels identical in both folders"); return; }
  console.log(`wrote ${files.join(', ')} (${sw}x${h}, ${frames.length} frames of ${w}x${h}) into out/ and the sprite folder`);
}

main();
