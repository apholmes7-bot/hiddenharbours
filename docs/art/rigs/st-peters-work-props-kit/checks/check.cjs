// node checks/check.cjs [read-only dory-supplies root]
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { createHash } = require('node:crypto');
const assert = require('node:assert/strict');
const rig = require('../stPetersWorkProps.js');
const png = require('../lib/png.cjs');
const { bake } = require('../bake.cjs');
const { panels, plates, grade } = require('../review/plates.cjs');

const read = f => fs.readFileSync(path.join(__dirname, '..', f));
const hash = bytes => createHash('sha256').update(bytes).digest('hex');
const source = read('stPetersWorkProps.js');
const script = vm.createContext({});
vm.runInContext(source.toString(), script);
const files = bake(), platesOnDisk = plates(files);
assert.deepEqual(bake(), files, 'two in-memory bakes');
for (const [f, bytes] of files) assert.deepEqual(read(f), bytes, 'stale delivery ' + f);
for (const [f, bytes] of platesOnDisk) assert.deepEqual(read('review/' + f), bytes, 'stale plate ' + f);
console.log('PASS  Repeated bake and byte comparison of both sprites, both sidecars and all plates');

const pic = key => png.read(read('sprites/' + key + '.png'));
const data = key => JSON.parse(read('gameplay/' + key + '.gameplay.json'));
const colour = (p,x,y) => {
  if (x < 0 || y < 0 || x >= p.w || y >= p.h) return null;
  const i = (p.w * y + x) * 4;
  return p.rgba[i + 3] ? '#' + Buffer.from(p.rgba.subarray(i, i + 3)).toString('hex') : null;
};
const adjacent = (x, y) => [[x-1,y],[x+1,y],[x,y-1],[x,y+1]];
const expected = { seawaterBarrel: [26,35,13,28,784], nedsLetter: [10,8,3,4,70] };
assert.deepEqual(rig.KEYS, Object.keys(expected));
for (const [key, [w,h,px,py,count]] of Object.entries(expected)) {
  const p = pic(key), d = data(key), { sprite: s } = d;
  assert.equal(d.derivedFromRigSha256, hash(source));
  assert.equal(s.sha256, hash(read('sprites/' + s.file)));
  assert.equal(d.ppu, 32);
  assert.equal(d.elevationDegrees, 40);
  assert.deepEqual([p.w,p.h,s.w,s.h], [w,h,w,h]);
  assert.deepEqual(s.pivotPx, [px,py]);
  assert.deepEqual(s.pivotUnity, [px/w, (h-py)/h]);
  assert.deepEqual(d.importHints.rect, [0,0,w,h]);
  assert.deepEqual(d.importHints.localScale, [1,1,1]);
  assert.equal(d.importHints.tint, '#ffffffff');
  assert.deepEqual(d.colliders, []);
  assert.deepEqual(d.lights, []);
  const jsFrame = script.StPetersWorkProps.render(key, 4);
  assert.deepEqual(Buffer.from(p.rgba), Buffer.from(jsFrame.rgba), 'plain JS matches PNG');
  const solids = new Set(), inks = new Set();
  for (let y=0; y<h; y++) for (let x=0; x<w; x++) {
    const i = (y*w+x)*4, a = p.rgba[i+3], c = colour(p,x,y);
    assert.ok(a === 0 || a === 255, 'binary alpha');
    if (!c) {
      assert.equal(p.rgba[i] | p.rgba[i+1] | p.rgba[i+2], 0, 'clean transparent edge');
      continue;
    }
    solids.add(y*w+x);
    inks.add(c);
    assert.ok(Object.values(rig.TONES).includes(c) && !['#1a1c22','#101d21'].includes(c), 'palette');
    assert.ok(adjacent(x,y).some(([u,v]) => colour(p,u,v) === c), key + ' stray pixel ' + [x,y]);
    const b = colour(p,x+1,y);
    assert.ok(!(b && b !== c && b === colour(p,x,y+1) && c === colour(p,x+1,y+1)), 'checkerboard');
  }
  assert.equal(solids.size, count);
  const stack = [solids.values().next().value];
  while (stack.length) {
    const at = stack.pop();
    if (!solids.delete(at)) continue;
    for (const [x,y] of adjacent(at % w, Math.floor(at / w)))
      if (x >= 0 && x < w && y >= 0 && y < h) stack.push(y*w+x);
  }
  assert.equal(solids.size, 0, 'one connected silhouette');
  console.log('PASS ', key, w + 'x' + h, 'pivot', [px,py], count, 'solid pixels,', inks.size, 'tones, no specks');
}

const barrel = data('seawaterBarrel'), cask = pic('seawaterBarrel');
const { waterCentrePx, rimCentrePx, groundPx } = barrel.anchors;
assert.deepEqual(barrel.binding, { object: 'WetBucketSpot', fixture: 'fixture.st_peters.wet_bucket' });
assert.deepEqual(groundPx, barrel.sprite.pivotPx);
assert.equal(Math.round(barrel.sizeMetres.up * 32 * Math.cos(40 * Math.PI / 180)), groundPx[1]-rimCentrePx[1]);
assert.equal(Math.round(barrel.sizeMetres.rimDiameter * 32 * Math.sin(40 * Math.PI / 180) / 2), rimCentrePx[1]);
const water = ['inlet','pool','shine','sky'].map(t => rig.TONES[t]);
assert.ok(water.includes(colour(cask,...waterCentrePx)));
let surfacePixels = 0, bright = 0;
for (let y=0; y<cask.h; y++) for (let x=0; x<cask.w; x++) {
  const c = colour(cask,x,y);
  if (!water.includes(c)) continue;
  surfacePixels++;
  if (c === rig.TONES.shine) bright++;
  assert.ok(y < 14 && adjacent(x,y).every(([u,v]) => colour(cask,u,v)), 'pool contained inside rim');
}
assert.ok(surfacePixels > 130 && bright >= 3 && bright <= 10);
for (const y of [19,30]) assert.equal(colour(cask,13,y),rig.TONES.cold);
console.log('PASS  Projected cask, two bands,', surfacePixels, 'water pixels including', bright, 'glint pixels');

const letter = data('nedsLetter'), slip = pic('nedsLetter');
const { host, topLeftInHostPx, localXY, insertPx } = letter.anchors;
const ref = read('review/refs/' + host.file), box = png.read(ref);
assert.equal(hash(ref), host.sha256);
assert.equal(host.sha256, 'fed752fd2665e4d4cd1a4cabe366ebae32270bc195d264d5fe2958cf98913d75');
assert.deepEqual([box.w,box.h,...host.pivotPx], [16,39,8,38]);
assert.deepEqual([host.w,host.h], [box.w,box.h]);
assert.deepEqual(insertPx, letter.sprite.pivotPx);
assert.deepEqual(topLeftInHostPx.map((v,i) => v + insertPx[i]), host.socketPx);
assert.deepEqual(host.socketPx.map((v,i) => v - host.pivotPx[i]), [8,-24]);
assert.deepEqual(letter.anchors.fromHostPivotPxRightDown, [8,-24]);
assert.deepEqual(localXY, [0.25,0.75]);
assert.deepEqual(letter.binding, { object: 'NedsLetter', npc: 'npc.ned_letter', quest: 'quest.the_letter', completionFlag: 'read_logbook' });
let overlap = 0;
for (let y=0; y<slip.h; y++) for (let x=0; x<slip.w; x++)
  if (colour(slip,x,y) && colour(box,x+topLeftInHostPx[0], y+topLeftInHostPx[1])) overlap++;
assert.ok(overlap > 10 && overlap < 30, 'tucked yet visible past the right edge');

for (const [key, exposure] of [['daylight',1],['dusk',1],['dusk',0.18]]) {
  const [, , full, bare] = panels(files, key, exposure);
  const envelope = grade(pic('nedsLetter'),key,exposure);
  const original = grade(png.read(ref),key,exposure);
  // The preview post stands at (32,47). Project from its measured ground
  // pivot and the sidecar independently of the compositor's top-left data.
  const left = 32 + localXY[0]*32 - insertPx[0], top = 47 - localXY[1]*32 - insertPx[1];
  let changed = 0;
  for (let y=0; y<bare.h; y++) for (let x=0; x<bare.w; x++) {
    const b = colour(bare,x,y), withPaper = colour(full,x,y);
    const mail = colour(original,x-24,y-9);
    if (mail) assert.equal(b, mail, 'original mailbox');
    assert.equal(withPaper, colour(envelope,x-left,y-top) || b, 'only overlay may change');
    if (withPaper !== b) changed++;
  }
  assert.equal(changed, expected.nedsLetter[4]);
}
console.log('PASS  Host alignment,', overlap, 'pixels overlap the mailbox. Only the 70 paper pixels change in each light');

for (const key of ['daylight','dusk']) {
  const a = png.read(platesOnDisk.get(key + '-1x.png')), b = png.read(platesOnDisk.get(key + '-5x.png'));
  assert.deepEqual([b.w,b.h], [a.w*5,a.h*5]);
  for (let y=0; y<b.h; y++) for (let x=0; x<b.w; x++) {
    const i = (Math.floor(y/5)*a.w + Math.floor(x/5))*4, j = (y*b.w + x)*4;
    for (let c=0; c<4; c++) assert.equal(a.rgba[i+c], b.rgba[j+c], 'integer nearest scale');
  }
}
console.log('PASS  Both 5x boards are pixel-exact enlargements of the native boards');

if (process.argv[2]) {
  const at = rel => fs.readFileSync(path.join(process.argv[2], rel));
  const kit = 'docs/art/rigs/yard-and-lane-kit/';
  const art = 'Assets/_Project/Art/Sprites/';
  const fixture = JSON.parse(at(kit + 'gameplay/mailboxEastBlack.gameplay.json'));
  assert.equal(fixture.def, host.def);
  assert.equal(fixture.defAsset, host.defAsset);
  assert.equal(host.spritePath, art + 'Yard/YardAndLane/' + fixture.sprite.file);
  assert.deepEqual(fixture.sprite.pivotPx, host.pivotPx);
  assert.equal(fixture.ppu, letter.ppu);
  for (const [f,prefix] of [[host.file,'Yard/YardAndLane/'],['YardLane_picketPostBayEW.png','Yard/YardAndLane/'],['baitBarrel.png','Wharf/Decor/']])
    assert.deepEqual(at(art + prefix + f),read('review/refs/' + f));
  const m = at(art + 'Yard/YardAndLane/' + host.file + '.meta').toString();
  assert.match(m, /spritePixelsToUnits: 32\b/);
  assert.match(m, /pivot: \{x: 0\.5, y: 0\.02564103\}/);
  const ned = at('Assets/_Project/Data/NPCs/NedLetter.asset').toString();
  const quest = at('Assets/_Project/Data/Resources/Quests/TheLetter.asset').toString();
  assert.equal(ned.match(/\bId: (\S+)/)[1], letter.binding.npc);
  assert.equal(ned.match(/CompletionFlag: (\S+)/)[1], letter.binding.completionFlag);
  assert.equal(quest.match(/\bId: (\S+)/)[1], letter.binding.quest);
  assert.equal(quest.match(/\bFlag: (\S+)/)[1], letter.binding.completionFlag);
  console.log('PASS  Read-only reference PNGs, mailbox rig and import pivot, Ned and The Letter');
}
