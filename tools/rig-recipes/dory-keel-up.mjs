// The keel-up dory's yard sprite, drawn from the kit's rig and nothing else.
//
//   node tools/rig-recipes/dory-keel-up.mjs            # write the sprite and its bake record
//   node tools/rig-recipes/dory-keel-up.mjs --check    # fail if the committed sprite or record has drifted
//
// The two rigs are run VERBATIM, in the kit's order (doryIsoRig.js, then doryKeelUpRig.js), as the kit's own
// checker loads them. One facing is baked, the one the kit says to place (FACING below): the yard pieces are
// single sprites under a fixed camera, like the island yard's fuel shed and henhouse. The ground dressing (the
// shade under her and the grass tufts) is left out (`ground: false`): a painted shadow is not drawn into a prop,
// and the tufts would sit on whatever ground the site has rather than on the grass they were drawn for.
//
// The sprite is cropped to her painted pixels; the record says where the pivot (amidships, centreline, on the
// grass) lands in the crop, and stamps both rigs' LF-folded sha256 so a rig change shows as a mismatch.
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import crypto from 'node:crypto';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const DORY = 'docs/art/rigs/doryIsoRig.js';
const RIG = 'docs/art/rigs/dory-keel-up-kit/doryKeelUpRig.js';
const SPRITE = 'Assets/_Project/Art/Sprites/StPeters/Yards/IslandYard_doryKeelUp.png';
const RECORD = 'docs/art/rigs/gameplay/doryKeelUp.yard.bake.json';
const OPTS = { ground: false };

const lf256 = (rel) => crypto.createHash('sha256')
  .update(Buffer.from(fs.readFileSync(path.join(REPO, rel)).toString('binary').replace(/\r\n/g, '\n'), 'binary'))
  .digest('hex');

for (const rel of [DORY, RIG]) vm.runInThisContext(fs.readFileSync(path.join(REPO, rel), 'utf8'), { filename: rel });
const P = globalThis.DoryKeelUpIso;
if (!P) throw new Error(`${RIG} ran but did not install globalThis.DoryKeelUpIso`);
// The facing is the kit's broadside (VIEWS.broadside, dir 2, bow W): side-on to the camera, the owner's ruling
// for the yard. The kit's own recommendation (VIEWS.use, dir 3, three-quarter) is not baked: at dir 3 her
// footprint runs on a slant but she sorts on one level line, so the player drew wrongly against her ends.
if (!P.VIEWS || !Number.isInteger(P.VIEWS.broadside)) throw new Error(`${RIG} names no VIEWS.broadside facing`);
const FACING = P.VIEWS.broadside;

// ---- the picture: her cell at FACING, cropped to what is painted -------------------------------------------------
const cell = P.render(FACING, OPTS), W = P.W, H = P.H;
let x0 = W, y0 = H, x1 = -1, y1 = -1;
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (cell[(y * W + x) * 4 + 3]) {
  if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
}
if (x1 < 0) throw new Error('the rig painted nothing');
const w = x1 - x0 + 1, h = y1 - y0 + 1;
const rgba = Buffer.alloc(w * h * 4);
for (let y = 0; y < h; y++) Buffer.from(cell.buffer, cell.byteOffset + ((y + y0) * W + x0) * 4, w * 4).copy(rgba, y * w * 4);
for (let i = 3; i < rgba.length; i += 4) if (rgba[i] !== 0 && rgba[i] !== 255) throw new Error('a part-transparent pixel');

// A plain, deterministic PNG (RGBA8, filter 0, zlib level 9): the same rig always writes the same bytes.
function png(data, pw, ph) {
  const crcTable = new Int32Array(256).map((_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c; });
  const crc = (buf) => { let c = -1; for (const b of buf) c = crcTable[(c ^ b) & 0xff] ^ (c >>> 8); return (c ^ -1) >>> 0; };
  const chunk = (type, body) => { const len = Buffer.alloc(4); len.writeUInt32BE(body.length); const tb = Buffer.concat([Buffer.from(type, 'ascii'), body]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(tb)); return Buffer.concat([len, tb, c]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(pw, 0); ihdr.writeUInt32BE(ph, 4); ihdr[8] = 8; ihdr[9] = 6;
  const raw = Buffer.alloc((pw * 4 + 1) * ph);
  for (let y = 0; y < ph; y++) data.copy(raw, y * (pw * 4 + 1) + 1, y * pw * 4, (y + 1) * pw * 4);
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr),
    chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
const pngBytes = png(rgba, w, h);

const facing = P.facings()[FACING];
const record = {
  schema: 'hidden-harbours/dory-keel-up-yard-bake@1',
  generatedBy: 'tools/rig-recipes/dory-keel-up.mjs',
  id: P.id,
  key: P.key,
  rigVersion: P.VERSION,
  rigSha256Lf: { [DORY]: lf256(DORY), [RIG]: lf256(RIG) },
  dir: FACING,
  bowFaces: facing.bowFaces,
  options: OPTS,
  cell: { w: W, h: H, pivot: [P.pivot.x, P.pivot.y] },
  crop: [x0, y0],
  sprite: { file: path.basename(SPRITE), w, h, pivotPx: [P.pivot.x - x0, P.pivot.y - y0], ppu: P.PX,
    sha256: crypto.createHash('sha256').update(pngBytes).digest('hex') },
};
const recordText = JSON.stringify(record, null, 2) + '\n';

if (process.argv.includes('--check')) {
  const bad = [];
  if (!fs.existsSync(path.join(REPO, SPRITE)) || !fs.readFileSync(path.join(REPO, SPRITE)).equals(pngBytes)) bad.push(SPRITE);
  if (!fs.existsSync(path.join(REPO, RECORD)) || fs.readFileSync(path.join(REPO, RECORD), 'utf8').replace(/\r\n/g, '\n') !== recordText) bad.push(RECORD);
  if (bad.length) { console.error('drifted from the rig: ' + bad.join(', ')); process.exit(1); }
  console.log(`ok: ${SPRITE} ${w}x${h}, pivot ${record.sprite.pivotPx}, dir ${FACING} (bow ${facing.bowFaces})`);
} else {
  fs.writeFileSync(path.join(REPO, SPRITE), pngBytes);
  fs.writeFileSync(path.join(REPO, RECORD), recordText);
  console.log(`wrote ${SPRITE} ${w}x${h}, pivot ${record.sprite.pivotPx}, dir ${FACING} (bow ${facing.bowFaces})`);
}
