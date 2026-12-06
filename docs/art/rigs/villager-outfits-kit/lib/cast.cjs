'use strict';
/* cast.cjs: every character, before (as the repository dresses them today) and after (outfits.json), as full rig builds, with
   what the near rule compares: the STRUCTURE (garment, its bottom when it takes one, hat) and the COLOUR of every garment axis
   that shows on the front view. Plus the creator's offer in the same terms. Pure: reads the repo and the rig, writes nothing. */
const fs = require('fs'), path = require('path');
const RIG = require('./rig.cjs'), REPO = require('./repo.cjs'), COL = require('./colour.cjs'), IDS = require('./ids.cjs');

const KIT = path.resolve(__dirname, '..');
const DESIGN = JSON.parse(fs.readFileSync(path.join(KIT, 'outfits.json'), 'utf8'));
const GARMENT_AXES = ['outfit', 'shirt', 'hatCol', 'apronCol'];
/* which rig materials paint which colour axis (CharacterIso10's paint roles) */
const MAT_AXIS = { over: 'outfit', overD: 'outfit', overL: 'outfit', shirt: 'shirt', shirtD: 'shirt', hat: 'hatCol', hatL: 'hatCol', hatD: 'hatCol', apron: 'apronCol', apronD: 'apronCol' };

function structureOf(C, b) { return { garment: b.garment, bottom: RIG.isTop(C, b.garment) ? b.bottom : '-', hat: b.hat }; }
const structKey = (s) => s.garment + '/' + s.bottom + '/' + s.hat;

function shown(R) {
  const n = {}; for (let i = 0; i < R.W * R.H; i++) { if (!R.rgba[i * 4 + 3]) continue; const ax = MAT_AXIS[R.mats[R.mat[i]]]; if (ax) n[ax] = (n[ax] || 0) + 1; }
  return n;
}
function describe(C, build) {
  const R = RIG.front(C, build), px = shown(R), axes = GARMENT_AXES.filter((a) => px[a] > 0);
  return { build, render: R, structure: structureOf(C, build), axes, px, colours: Object.fromEntries(axes.map((a) => [a, build[a]])) };
}

/* the near rule, in one place */
function compare(C, A, B) {
  if (structKey(A.structure) !== structKey(B.structure)) return { near: false, sameStructure: false };
  const axes = [...new Set(A.axes.concat(B.axes))], d = {};
  for (const ax of axes) d[ax] = +COL.rampDistance(C, ax, A.build[ax], B.build[ax]).toFixed(1);
  const near = axes.every((ax) => d[ax] <= DESIGN.nearDeltaE), exact = axes.every((ax) => d[ax] === 0);
  return { near, exact, sameStructure: true, distances: d };
}

/* The kit's cast-only ramps (outfits.json "castRamps"): colours the rig does not ship yet and the creator must never offer.
   They are added to THIS kit's in-memory copy of the rig only (its palette table and the field's options), so the rig can
   paint them; the rig file is not touched, and the creator's offer is read from the contract, which does not list them.
   Owed: the same ramp in the rig, CharacterRamps10 and CharacterBuilderContractBaker.CastOnly (see the audit). */
const AXIS_TABLE = { outfit: 'OUTFITS', shirt: 'SHIRTS', hatCol: 'HATCOLS', apronCol: 'APRONS' };
function registerCastRamps(C) {
  for (const r of DESIGN.castRamps || []) {
    const table = C.palettes[AXIS_TABLE[r.axis]];
    if (!table) throw new Error('cast.cjs: cast ramp ' + r.key + ' names axis ' + r.axis + ', which has no ramp table');
    if (table[r.key] && table[r.key].join() !== r.ramp.join()) throw new Error('cast.cjs: the rig already ships a different ' + r.axis + ' ramp "' + r.key + '"');
    if (!r.ramp.every((h) => /^#[0-9a-f]{6}$/.test(h)) || r.ramp.length !== Object.values(table)[0].length) throw new Error('cast.cjs: cast ramp ' + r.key + ' must be ' + Object.values(table)[0].length + ' lowercase hex steps');
    table[r.key] = r.ramp.slice();
    if (C.OPTIONS[r.axis].indexOf(r.key) < 0) C.OPTIONS[r.axis].push(r.key);
  }
}

function load() {
  const { C } = RIG.load();
  registerCastRamps(C);
  const builds = REPO.builds(), visuals = REPO.visuals(), npcs = REPO.npcs(), owners = REPO.owners(), outfits = REPO.castOutfits();
  const creator = REPO.creator(builds), bb = REPO.buildsBuilder();
  const rigFor = (preset, colours) => {
    if (outfits[preset]) return RIG.buildOf(C, outfits[preset].base, Object.assign({}, outfits[preset].changes, colours));
    return RIG.buildOf(C, preset, colours);
  };
  const people = DESIGN.characters.map((d) => {
    let before = null, now = null;
    if (d.source.npc) {
      const n = npcs.find((x) => x.asset === d.source.npc); if (!n) throw new Error('cast.cjs: no NPC asset ' + d.source.npc);
      /* 'was' records the build the NPC wore on main. Once data.cjs points the NPC at its own build (which lives outside
         Data/Characters/Builds), the original look is still read from that recorded build, so the audit's 'before' holds. */
      const own = n.build === IDS.buildGuid(d.key), b = own ? Object.values(builds).find((x) => x.id === d.was) : builds[n.build];
      if (!b) throw new Error('cast.cjs: ' + n.asset + (own ? ' records no original build ("was")' : ' has no build'));
      if (!own && d.was && b.id !== d.was) throw new Error('cast.cjs: ' + n.asset + ' wears ' + b.id + ', outfits.json records ' + d.was);
      now = { kind: 'npc', npc: n, buildId: own ? IDS.buildId(d.key) : b.id, was: b.id, preset: b.preset, colours: b.colours, from: n.path + ' -> ' + b.id };
      before = describe(C, rigFor(b.preset, b.colours));
    } else if (d.source.owner) {
      const o = owners.find((x) => x.asset === d.source.owner); if (!o) throw new Error('cast.cjs: no owner asset ' + d.source.owner);
      const v = visuals[o.skipper]; if (!v) throw new Error('cast.cjs: ' + o.asset + ' has no skipper figure');
      now = { kind: 'owner', owner: o, buildId: null, preset: v.preset, colours: {}, from: o.path + ' -> ' + v.id };
      before = describe(C, rigFor(v.preset, {}));
    }
    let after;
    if (d.outfit === 'current') { if (!before) throw new Error(d.key + ': kept but has no current look'); after = before; }
    else after = describe(C, RIG.buildOf(C, d.base, d.outfit));
    return Object.assign({}, d, { now, before, after });
  });
  const bodies = creator.bodies.map((b) => Object.assign({ body: b }, describe(C, RIG.buildOf(C, b.preset, {}))));
  return { C, DESIGN, people, creator, bodies, bb, builds, visuals, npcs, owners };
}

/* Every pair of characters that matches or nearly matches, in one state ('before' or 'after'). */
function pairs(C, people, state) {
  const out = [], list = people.filter((p) => p[state]);
  for (let i = 0; i < list.length; i++) for (let j = i + 1; j < list.length; j++) {
    const r = compare(C, list[i][state], list[j][state]); if (r.near) out.push({ a: list[i], b: list[j], r });
  }
  return out;
}
/* The creator's offer: a character is within reach of the player when the creator offers a body of the same structure,
   because every colour axis is then the player's free choice (CharacterCreatorModel.ColourOptions walks all of them). */
function creatorHits(C, bodies, creator, look) {
  const hits = [];
  for (const b of bodies) if (structKey(b.structure) === structKey(look.structure)) {
    const recipe = Object.fromEntries(look.axes.map((a) => [a, look.build[a]]));
    hits.push({ body: b.body.id, recipe });
  }
  /* the starter outfits are a subset (fisher body, outfit + shirt), named when one is within the threshold */
  const fisher = bodies.find((b) => b.body.preset === creator.wardrobeBody);
  if (fisher && structKey(fisher.structure) === structKey(look.structure))
    for (const s of creator.starters) {
      const d = { outfit: COL.rampDistance(C, 'outfit', s.outfit, look.build.outfit), shirt: COL.rampDistance(C, 'shirt', s.shirt, look.build.shirt) };
      if (d.outfit <= DESIGN.nearDeltaE && d.shirt <= DESIGN.nearDeltaE) hits.push({ starter: s.id, distances: { outfit: +d.outfit.toFixed(1), shirt: +d.shirt.toFixed(1) } });
    }
  return hits;
}
/* Looks to keep an eye on: the same garment and main colour within the threshold, but a different hat or bottom. Not a
   match by the rule; listed so the owner can judge them by eye. */
function watch(C, people) {
  const out = [], list = people.filter((p) => p.after);
  for (let i = 0; i < list.length; i++) for (let j = i + 1; j < list.length; j++) {
    const A = list[i].after, B = list[j].after;
    if (A.structure.garment !== B.structure.garment || structKey(A.structure) === structKey(B.structure)) continue;
    const main = (L) => ((L.px.outfit || 0) >= (L.px.shirt || 0) ? 'outfit' : 'shirt'), ax = main(A);
    if (ax !== main(B)) continue;
    const d = COL.rampDistance(C, ax, A.build[ax], B.build[ax]);
    if (d <= DESIGN.nearDeltaE) out.push({ a: list[i], b: list[j], axis: ax, d: +d.toFixed(1) });
  }
  return out;
}

/* The owner's colour rulings (outfits.json "rulings"): each named character's shown colours, against a creator outfit's
   colours on the same axis: the starter outfit's outfit and shirt keys, and the named body's hat key. A ruled character
   is near when ANY of its shown colours is within nearDeltaE of the creator's colour on that axis. */
function rulings(S) {
  const out = [];
  for (const r of DESIGN.rulings || []) {
    const starter = S.creator.starters.find((s) => s.id === r.starter), body = S.bodies.find((b) => b.body.preset === r.body);
    if (!starter) throw new Error('cast.cjs: ruling ' + r.id + ' names starter ' + r.starter + ', which the wardrobe does not hold');
    if (!body) throw new Error('cast.cjs: ruling ' + r.id + ' names body ' + r.body + ', which the creator does not offer');
    const ref = { outfit: starter.outfit, shirt: starter.shirt, hatCol: body.build.hatCol };
    for (const key of r.who) {
      const p = S.people.find((x) => x.key === key); if (!p) throw new Error('cast.cjs: ruling ' + r.id + ' names ' + key + ', who is not in outfits.json');
      const d = {}; for (const ax of p.after.axes) if (ref[ax]) d[ax] = +COL.rampDistance(S.C, ax, p.after.build[ax], ref[ax]).toFixed(1);
      out.push({ ruling: r, p, ref, distances: d, near: Object.values(d).some((v) => v <= DESIGN.nearDeltaE) });
    }
  }
  return out;
}

/* Each cast-only ramp, held against the creator's whole offer: whether the creator offers its key on its own field, the
   nearest ramps among EVERY option of EVERY creator colour field (skin and hair included: a garment must not read as a
   face or hair colour either), and the nearest other villager's shown colour on the same axis. */
function castRampReport(S) {
  return (DESIGN.castRamps || []).map((r) => {
    const field = S.creator.colourFields.find((f) => f.name === r.axis), offered = !!(field && field.options.indexOf(r.key) >= 0);
    const near = [];
    for (const f of S.creator.colourFields) { const t = COL.AXIS_PALETTE[f.name] && S.C.palettes[COL.AXIS_PALETTE[f.name]]; if (!t) continue;
      for (const o of f.options) if (Array.isArray(t[o])) near.push({ ramp: f.name + '.' + o, d: +COL.rampDistanceAny(r.ramp, t[o]).toFixed(1) }); }
    near.sort((a, b) => a.d - b.d);
    const villagers = [];
    for (const p of S.people) { if (r.for.indexOf(p.key) >= 0 || p.after.axes.indexOf(r.axis) < 0) continue;
      villagers.push({ who: p.name, key: p.after.build[r.axis], d: +COL.rampDistance(S.C, r.axis, r.key, p.after.build[r.axis]).toFixed(1) }); }
    villagers.sort((a, b) => a.d - b.d);
    return { ramp: r, offered, nearest: near.slice(0, 3), villager: villagers[0] || null, clear: !offered && near[0].d > DESIGN.nearDeltaE && (!villagers[0] || villagers[0].d > DESIGN.nearDeltaE) };
  });
}

module.exports = { KIT, DESIGN, GARMENT_AXES, load, pairs, creatorHits, watch, compare, structKey, structureOf, rulings, castRampReport, AXIS_TABLE };
