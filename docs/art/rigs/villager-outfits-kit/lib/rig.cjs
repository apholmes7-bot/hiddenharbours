'use strict';
/* rig.cjs: the live character rig (rig 10.3 as the contract pins it, the one the editor bakes every cast skin from), loaded read-only into its own
   vm context. Nothing here edits the rig: an outfit is a plain build object handed to the rig's own render(), the same way
   CharacterOutfits.Install hands one to the editor's script host. Node 18+, built-ins only. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');

const REPO = path.resolve(__dirname, '..', '..', '..', '..', '..');
const RIG_DIR = 'docs/art/rigs/character/rig10/Art';
const RIG_FILES = [RIG_DIR + '/characterIsoRig10.js', RIG_DIR + '/characterIsoRig10.poses.js'];
/* the sha256 the shipped contract (CharacterContract10.asset, SourceRigSha256) and every committed cast skin record.
   Read from the contract itself, so a rig re-pin on main never strands the kit on an old hash. */
const CONTRACT = 'Assets/_Project/Data/Characters/CharacterContract10.asset';
const LIVE_RIG_SHA256 = (() => {
  const m = /^\s*SourceRigSha256:\s*([0-9a-f]{64})\s*$/m.exec(fs.readFileSync(path.join(REPO, CONTRACT), 'utf8'));
  if (!m) throw new Error('rig.cjs: no SourceRigSha256 in ' + CONTRACT);
  return m[1];
})();

const sha256 = (buf) => crypto.createHash('sha256').update(buf).digest('hex');
let cached = null;

function load() {
  if (cached) return cached;
  const ctx = vm.createContext({ console });
  const sums = {};
  for (const rel of RIG_FILES) {
    const src = fs.readFileSync(path.join(REPO, rel));
    sums[rel] = sha256(src);
    vm.runInContext(src.toString('utf8'), ctx, { filename: rel });
  }
  const C = ctx.CharacterIso10;
  if (!C) throw new Error('rig.cjs: CharacterIso10 did not load');
  if (sums[RIG_FILES[0]] !== LIVE_RIG_SHA256)
    throw new Error('rig.cjs: ' + RIG_FILES[0] + ' is not the live rig the contract pins (' + LIVE_RIG_SHA256 + ')');
  cached = { C, sums };
  return cached;
}

/* The garments that take a separate bottom (the rig's GARMENTS[g].top); every other garment brings its own. */
function isTop(C, garment) { const g = C.GARMENTS[garment]; return !!(g && g.top); }

/* A full rig build for a character: the base preset's own build, then the outfit's changes on top (rig field names). */
function buildOf(C, base, changes) {
  const b = C.BUILDS[base];
  if (!b) throw new Error('rig.cjs: no preset "' + base + '"');
  const raw = Object.assign({}, b, changes || {});
  for (const [k, v] of Object.entries(changes || {})) {
    if (C.FIELDS.indexOf(k) < 0) throw new Error('rig.cjs: "' + k + '" is not one of the rig\'s build fields');
    if (!Array.isArray(C.OPTIONS[k]) || C.OPTIONS[k].indexOf(v) < 0)
      throw new Error('rig.cjs: ' + k + ' = "' + v + '" is not one of the rig\'s options (' + (C.OPTIONS[k] || []).join(', ') + ')');
  }
  /* exactly base + changes, as the editor's CharacterOutfits.Install builds it: nothing is normalised here */
  const n = C.normBuild(raw);
  for (const [k, v] of Object.entries(changes || {}))
    if (String(n[k]) !== String(v)) throw new Error('rig.cjs: normBuild does not answer ' + k + ' = "' + v + '" (got "' + n[k] + '")');
  return n;
}

/* One front-view day frame (dir 4 = facing the camera, idle frame 0), exactly as the rig paints it. */
function front(C, build) { return C.render({ build, clip: 'idle', frame: 0, dir: 4 }); }

module.exports = { REPO, RIG_FILES, LIVE_RIG_SHA256, load, buildOf, front, isTop, sha256 };
