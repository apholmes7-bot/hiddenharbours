'use strict';
/* check-outfits.cjs: the kit's gate. Prints PASS or FAIL per check and exits 1 on any FAIL.
     node docs/art/rigs/villager-outfits-kit/checks/check-outfits.cjs [--strict]
   Checks
     rig            the rig files hash to the sha256 CharacterContract10 pins (rig 10.3), PX 32, cell 80 x 104, pivot (40, 90)
     unique         no two characters match or nearly match AFTER the change (the near rule, delta E <= nearDeltaE)
     creator        no character is within the creator's reach (all 8 bodies of the committed CharacterBuilder10, the four
                    women's bodies the owner is removing locally included), except a row outfits.json marks as an owner
                    decision; --strict fails on those too
     rulings        the owner's colour rulings (outfits.json "rulings"): no shown colour of a ruled character is within
                    nearDeltaE of the creator outfit's colour on the same axis (Yvette Doiron, Ione Merrow, Hector Bernard: not
                    the Oilskins)
     cast ramps     each cast-only ramp (outfits.json "castRamps") is not offered by the creator, is more than nearDeltaE from
                    EVERY option of EVERY creator colour field (skin and hair included) and from every other villager's colour
                    on its axis, and is worn by the characters it is for
     data           every build/fixture/NpcDef file data.cjs owns is on disk byte for byte; ids are char_build.snake_case,
                    unique across every build in the project; Preset is one CharacterBuildsBuilder bakes; Visual is that
                    preset's visual; every colour key is a ramp CharacterRamps10 carries; a rewired NPC keeps its body; no
                    build in VillagerBuilds and no CharacterBuildDef identity fixture is left without a row
     look           every figure the kit shows (each character before and after, each creator body): alpha 0 or 255 only, no
                    pixel in a keyline colour (#1a1c22, #101d21), no 2 x 2 checkerboard in the cloth (dither); look rule 1
                    (no speckle): at most MAX_LONE lone pixels per figure (a pixel no 4-neighbour shares, all four neighbours
                    alike), eye marks not counted: the rig's buttons, buckles and trim points; look rule 2 (no outline): the
                    dark colours (L* < 25) found only on the silhouette's edge cover at most OUTLINE_SHARE of that edge
     sheets         contact-sheet.png and before-after.png are current, fully opaque, free of keyline colours and stored by LFS
     audit          docs/art/villager-outfit-audit.md, review/audit.json and the owed C# entries are current */
const fs = require('fs'), path = require('path'), { spawnSync } = require('child_process');
const RIG = require('../lib/rig.cjs'), REPO = require('../lib/repo.cjs'), CAST = require('../lib/cast.cjs'), COL = require('../lib/colour.cjs');
const IDS = require('../lib/ids.cjs'), PNG = require('../lib/png.cjs'), DATA = require('../data.cjs'), SHEET = require('../review/contact-sheet.cjs');

const strict = process.argv.includes('--strict');
const KEYLINES = ['#1a1c22', '#101d21'].map((h) => COL.hexRgb(h).join(','));
const CLOTH = new Set(['over', 'overD', 'overL', 'shirt', 'shirtD', 'collar', 'hat', 'hatL', 'hatD', 'apron', 'apronD']);
const EYE = new Set(['ink', 'ink2', 'white', 'iris', 'lid', 'brow']);   /* the face's marks: one pixel by design */
/* an outline is a dark colour found only on the silhouette's edge AND running round a good part of it; the rig's soles
   (the bottom row) and the darkest shading step of a hat brim, hair or cloth sit on the edge too, but on a few pixels */
const MAX_LONE = 4, OUTLINE_L = 25, OUTLINE_SHARE = 0.25;
function lightness(r, g, b) { const f = (c) => { c /= 255; return c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); };
  const Y = f(r) * 0.2126 + f(g) * 0.7152 + f(b) * 0.0722; return Y > 0.008856 ? 116 * Math.cbrt(Y) - 16 : 903.3 * Y; }
let fails = 0;
const report = (ok, name, detail) => { if (!ok) fails++; console.log((ok ? 'PASS ' : 'FAIL ') + name + (detail ? ': ' + detail : '')); };
const info = (name, detail) => console.log('INFO ' + name + ': ' + detail);

const S = CAST.load(), { C } = S;

/* ---- rig ---- */
{
  const sums = RIG.RIG_FILES.map((rel) => RIG.sha256(fs.readFileSync(path.join(RIG.REPO, rel))));
  const contractPin = (/SourceRigSha256: ([0-9a-f]{64})/.exec(REPO.rd('Assets/_Project/Data/Characters/CharacterContract10.asset')) || [])[1];
  report(sums[0] === RIG.LIVE_RIG_SHA256 && (!contractPin || contractPin === RIG.LIVE_RIG_SHA256), 'rig sha256',
    sums[0].slice(0, 16) + '... (contract pins ' + (contractPin ? contractPin.slice(0, 16) + '...' : 'nothing readable') + ')');
  report(C.PX === 32 && C.W === 80 && C.H === 104 && C.pivot.x === 40 && C.pivot.y === 90 && C.ELEV === 40 && !C.DITHER.used, 'rig scale',
    'PX ' + C.PX + ', cell ' + C.W + ' x ' + C.H + ', pivot (' + C.pivot.x + ', ' + C.pivot.y + '), elevation ' + C.ELEV + ', dither ' + C.DITHER.used);
}

/* ---- unique ---- */
{
  const after = CAST.pairs(C, S.people, 'after');
  report(after.length === 0, 'unique after the change', after.length ? after.map((x) => x.a.name + ' ~ ' + x.b.name).join('; ') : S.people.length + ' characters, no pair within delta E ' + S.DESIGN.nearDeltaE);
  const before = CAST.pairs(C, S.people, 'before');
  info('before the change', before.length + ' matching pairs (the audit lists them)');
}

/* ---- creator ---- */
{
  const hits = S.people.map((p) => ({ p, h: CAST.creatorHits(C, S.bodies, S.creator, p.after) })).filter((x) => x.h.length);
  const unexpected = hits.filter((x) => !x.p.ownerDecision), decided = hits.filter((x) => x.p.ownerDecision);
  report(unexpected.length === 0, 'outside the creator\'s reach', unexpected.length ? unexpected.map((x) => x.p.name + ' (' + x.h.map((h) => h.body || h.starter).join(', ') + ')').join('; ') : 'every changed or new outfit has a cut no creator body has');
  if (decided.length) (strict ? (d) => report(false, 'owner decisions (--strict)', d) : (d) => info('owner decisions', d))(decided.map((x) => x.p.name + ' = ' + x.h.map((h) => h.body || h.starter).join(', ')).join('; '));
  else if (strict) report(true, 'owner decisions (--strict)', 'none left: every character, Aunt Ginny and Hector Bernard included, is outside the creator\'s reach');
  info('creator bodies counted', S.bodies.map((b) => b.body.preset).join(', ') + ' (the committed CharacterBuilder10; the owner is removing ginny, nan, packer and cutter locally)');
}

/* ---- bakeable: what the editor's outfit bake (CharacterOutfits.Install) can take as it stands ----
   CharacterOutfitsTests.EveryOutfit_AnswersItsFields_AndKeepsItsBasesBody holds an outfit to its base preset's person:
   these fields must answer exactly as the base's do. An outfit that changes one of them cannot be baked through
   CharacterOutfits until that rule or the outfit changes; a value outside the rig's OPTIONS cannot be baked at all. */
{
  const BP = require('../lib/bakeplan.cjs'), outfits = REPO.castOutfits(), plans = S.people.map((p) => BP.plan(C, S.DESIGN.castRamps, p)).filter(Boolean);
  const ok = plans.filter((b) => b.bake), held = plans.filter((b) => !b.bake), name = (k) => S.people.find((p) => p.key === k).name;
  info('baked through CharacterOutfits (clothes)', ok.length + ': ' + ok.map((b) => name(b.key) + (b.recolour.length ? ' (+ ' + b.recolour.map(([f, v]) => f + ' ' + v).join(', ') + ' from the build at run time)' : '')).join(', '));
  info('not baked', held.length + ': ' + held.map((b) => name(b.key) + ' (' + b.blocked.join(', ') + ')').join('; '));
  /* CharacterOutfits carries exactly the clothes half of every bakeable outfit, and nothing of a held one */
  const wrong = [];
  for (const b of ok) { const o = outfits[b.key]; if (!o) { wrong.push(name(b.key) + ' missing'); continue; }
    const want = Object.fromEntries(b.clothes), got = o.changes;
    if (JSON.stringify(Object.keys(want).sort().map((k) => [k, want[k]])) !== JSON.stringify(Object.keys(got).sort().map((k) => [k, got[k]]))) wrong.push(name(b.key) + ' differs'); }
  for (const b of held) if (outfits[b.key]) wrong.push(name(b.key) + ' is in CharacterOutfits but cannot be baked');
  report(!wrong.length, 'CharacterOutfits carries the bakeable clothes', wrong.length ? wrong.join('; ') : ok.length + ' villager outfits, clothes only');
}

/* ---- rulings ---- */
{
  const ruled = CAST.rulings(S), near = ruled.filter((r) => r.near);
  report(!near.length, 'owner colour rulings', ruled.map((r) => r.p.name + ' ' + Object.entries(r.distances).map(([a, d]) => a + ' ' + r.p.after.build[a] + '/' + r.ref[a] + ' ' + d).join(' ') + (r.near ? ' NEAR' : '')).join('; ') || 'none');
}

/* ---- cast-only ramps ---- */
{
  const rep = CAST.castRampReport(S), bad = rep.filter((x) => !x.clear);
  report(!bad.length, 'cast-only ramps outside every creator palette', rep.map((x) => x.ramp.axis + '.' + x.ramp.key + (x.offered ? ' OFFERED BY THE CREATOR' : '') + ' nearest ' +
    x.nearest.map((n) => n.ramp + ' ' + n.d).join(', ') + (x.villager ? '; nearest villager ' + x.villager.who + ' (' + x.villager.key + ') ' + x.villager.d : '') + (x.clear ? '' : ' NEAR')).join('; ') || 'none');
  const worn = rep.filter((x) => x.ramp.for.some((k) => { const p = S.people.find((q) => q.key === k); return !p || p.after.build[x.ramp.axis] !== x.ramp.key; }));
  report(!worn.length, 'cast-only ramps worn', worn.length ? worn.map((x) => x.ramp.key + ' is not worn by ' + x.ramp.for.join(', ')).join('; ') : rep.map((x) => x.ramp.key + ' by ' + x.ramp.for.join(', ')).join('; ') || 'none');
  const pending = DATA.plan(S).rows.filter((r) => r.pending.length);
  if (pending.length) info('owed ramps', pending.map((r) => r.name + ': ' + r.pending.join(', ') + ' left off ' + path.basename(r.asset) + ' until the rig, CharacterRamps10 and the contract\'s CastOnly carry it').join('; '));
}

/* ---- data ---- */
{
  const plan = DATA.plan(S), stale = plan.files.filter((f) => { const abs = path.join(RIG.REPO, f.rel); return !fs.existsSync(abs) || fs.readFileSync(abs, 'utf8') !== f.text; });
  report(stale.length === 0, 'data files current', stale.length ? stale.length + ' differ (first ' + stale[0].rel + '); run data.cjs' : plan.files.length + ' files, ' + plan.rows.length + ' builds');
  /* ids across every build of the project */
  const all = [];
  for (const dir of ['Assets/_Project/Data/Characters/Builds', IDS.FOLDER]) for (const rel of REPO.list(dir, '.asset')) all.push({ rel, id: REPO.field(REPO.rd(rel), 'Id') });
  const dup = all.filter((b, i) => all.findIndex((c) => c.id === b.id) !== i), badShape = all.filter((b) => b.rel.startsWith(IDS.FOLDER) && !/^char_build\.[a-z][a-z0-9_]*$/.test(b.id || ''));
  report(!dup.length && !badShape.length, 'build ids', dup.length ? 'duplicate ' + dup.map((d) => d.id).join(', ') : badShape.length ? 'bad id ' + badShape.map((d) => d.rel).join(', ') : all.length + ' builds, ids unique, villager ids char_build.snake_case');
  /* the ramps the game reads */
  const ramps = {}; let axis = null;
  for (const line of REPO.rd('Assets/_Project/Data/Characters/CharacterRamps10.asset').split('\n')) {
    const a = /^  - Axis: (\S+)/.exec(line); if (a) { axis = a[1]; ramps[axis] = new Set(); continue; }
    const k = /^      Key: (\S+)/.exec(line); if (k && axis) ramps[axis].add(k[1]);
  }
  const visualOfPreset = {}; for (const [g, v] of Object.entries(S.visuals)) if (v.preset) visualOfPreset[v.preset] = g;
  const problems = [];
  for (const r of plan.rows) {
    const t = REPO.rd(r.asset), preset = REPO.field(t, 'Preset'), visual = REPO.refGuid(t, 'Visual');
    const outfitBaked = preset === r.key && !!REPO.castOutfits()[preset] && !!visualOfPreset[preset];
    if (S.bb.presets.indexOf(preset) < 0 && !outfitBaked) problems.push(r.key + ' preset ' + preset + ' is not baked');
    if (visual !== visualOfPreset[preset]) problems.push(r.key + ' visual is not the ' + preset + ' visual');
    for (const [f, ax] of REPO.COLOUR_FIELDS) { const v = REPO.field(t, f); if (v && !(ramps[ax] && ramps[ax].has(v))) problems.push(r.key + ' ' + ax + ' ' + v + ' not in CharacterRamps10'); }
    const fx = IDS.FIXTURES + '/' + r.guid + '.json';
    if (!REPO.exists(fx) || JSON.parse(REPO.rd(fx)).Id !== r.id) problems.push(r.key + ' identity fixture missing or wrong');
    if (REPO.guidOf(r.asset) !== r.guid) problems.push(r.key + ' asset guid is not the kit\'s stable guid');
  }
  report(!problems.length, 'builds valid', problems.length ? problems.join('; ') : 'preset baked, visual matches, colour keys in CharacterRamps10, identity fixtures present, GUIDs stable');
  const npcProblems = [];
  /* a wired NPC points at its own build, which wears the body it wore (not baked yet) or its own baked outfit; a skipper
     on deck wears its outfit's visual; a builder-owned NPC is wired by the builder's mapping, which must name its outfit */
  const mappedPreset = new Map(S.bb.mapped.map((m) => [m.npcAsset, m.preset]));
  for (const r of plan.rows.filter((x) => x.wired)) {
    const p = S.people.find((x) => x.key === r.key), rel = r.wired.replace(/ \(.*\)$/, '');
    if (p.now.kind === 'owner') {
      const o = REPO.owners().find((x) => x.path === rel);
      if (!o || !S.visuals[o.skipper] || S.visuals[o.skipper].preset !== r.key) npcProblems.push(rel + ' does not wear ' + r.key + "'s visual");
      continue;
    }
    const n = REPO.npcs().find((x) => x.path === rel);
    if (!n || n.build !== r.guid) { npcProblems.push(rel + ' does not point at ' + r.id); continue; }
    if (r.preset !== p.base && r.preset !== r.key) npcProblems.push(rel + ' would change body ' + p.base + ' -> ' + r.preset);
    if (mappedPreset.has(n.asset) && mappedPreset.get(n.asset) !== r.key) npcProblems.push(rel + " is CastMapping's and the mapping does not name " + r.key);
  }
  /* a skipper NPC's boat (source.boat) wears her outfit's visual on deck */
  for (const r of plan.rows.filter((x) => x.boat)) {
    const o = REPO.owners().find((x) => x.path === r.boat);
    if (!o || !S.visuals[o.skipper] || S.visuals[o.skipper].preset !== r.key) npcProblems.push(r.boat + ' does not wear ' + r.key + "'s visual");
  }
  const planned = new Set(plan.rows.map((r) => r.asset)), orphans = REPO.list(IDS.FOLDER, '.asset').filter((rel) => !planned.has(rel));
  const buildGuids = new Set(); for (const dir of ['Assets/_Project/Data/Characters/Builds', IDS.FOLDER]) for (const rel of REPO.list(dir, '.asset')) buildGuids.add(REPO.guidOf(rel));
  const orphanFx = REPO.list(IDS.FIXTURES, '.json').map((rel) => ({ rel, j: JSON.parse(REPO.rd(rel)) }))
    .filter((f) => f.j.Type === 'HiddenHarbours.Core.CharacterBuildDef' && !buildGuids.has(f.j.Guid)).map((f) => f.rel);
  report(!orphans.length && !orphanFx.length, 'no orphans', orphans.length || orphanFx.length ? orphans.concat(orphanFx).join(', ') : 'every villager build has a row, every build identity fixture has its build');
  report(!npcProblems.length, 'NpcDef rewires', npcProblems.length ? npcProblems.join('; ') : plan.rows.filter((x) => x.wired).length + ' NPCs and skippers wear their own build or baked outfit, each on its own base body');
}

/* ---- look ---- */
{
  const figures = [];
  for (const p of S.people) { if (p.before) figures.push([p.name + ' before', p.before.render]); figures.push([p.name + ' after', p.after.render]); }
  for (const b of S.bodies) figures.push(['creator ' + b.body.preset, b.render]);
  const bad = [], lone = {}, outline = {};
  for (const [name, R] of figures) {
    if (R.W !== 80 || R.H !== 104) bad.push(name + ' cell ' + R.W + 'x' + R.H);
    const px = (x, y) => { const o = (y * R.W + x) * 4; return R.rgba[o + 3] ? R.rgba[o] + ',' + R.rgba[o + 1] + ',' + R.rgba[o + 2] : null; };
    const cloth = (x, y) => x >= 0 && y >= 0 && x < R.W && y < R.H && R.rgba[(y * R.W + x) * 4 + 3] && CLOTH.has(R.mats[R.mat[y * R.W + x]]);
    let alpha = 0, key = 0, checker = 0, solo = 0, speck = 0; const edgeCol = {}, innerCol = new Set();
    for (let y = 0; y < R.H; y++) for (let x = 0; x < R.W; x++) {
      const a = R.rgba[(y * R.W + x) * 4 + 3]; if (a !== 0 && a !== 255) alpha++;
      const c = px(x, y); if (c && KEYLINES.indexOf(c) >= 0) key++;
      if (cloth(x, y) && cloth(x + 1, y) && cloth(x, y + 1) && cloth(x + 1, y + 1)) {
        const p00 = px(x, y), p10 = px(x + 1, y), p01 = px(x, y + 1), p11 = px(x + 1, y + 1);
        if (p00 !== p10 && p00 === p11 && p10 === p01) {
          /* a checker cell repeated: the 3 x 3 around it alternates too (two lone diagonals are a seam, not a dither) */
          if (cloth(x + 2, y) && cloth(x + 2, y + 1) && px(x + 2, y) === p00 && px(x + 2, y + 1) === p10 && cloth(x, y + 2) && px(x, y + 2) === p00) checker++;
        }
      }
      if (cloth(x, y)) { const n = [[1, 0], [-1, 0], [0, 1], [0, -1]].filter(([dx, dy]) => cloth(x + dx, y + dy)).map(([dx, dy]) => px(x + dx, y + dy));
        if (n.length === 4 && n.every((v) => v !== c) && n.every((v) => v === n[0])) solo++; }
      if (c) { const nb = [[1, 0], [-1, 0], [0, 1], [0, -1]].map(([dx, dy]) => (x + dx >= 0 && y + dy >= 0 && x + dx < R.W && y + dy < R.H) ? px(x + dx, y + dy) : null);
        if (nb.every((v) => v) && nb.every((v) => v !== c && v === nb[0]) && !EYE.has(R.mats[R.mat[y * R.W + x]])) speck++;
        if (nb.some((v) => !v)) edgeCol[c] = (edgeCol[c] || 0) + 1; else innerCol.add(c); }
    }
    if (alpha) bad.push(name + ' ' + alpha + ' half-alpha px');
    if (key) bad.push(name + ' ' + key + ' keyline px');
    if (checker) bad.push(name + ' ' + checker + ' checkerboard cells');
    if (speck > MAX_LONE) bad.push(name + ' ' + speck + ' lone pixels (speckle)');
    const ring = Object.entries(edgeCol).filter(([c, n]) => !innerCol.has(c) && lightness(...c.split(',').map(Number)) < OUTLINE_L).reduce((a, [, n]) => a + n, 0);
    const edgeTotal = Object.values(edgeCol).reduce((a, b) => a + b, 0);
    if (ring > OUTLINE_SHARE * edgeTotal) bad.push(name + ' ' + ring + ' of ' + edgeTotal + ' edge pixels are an edge-only dark colour (outline)');
    lone[name] = speck; outline[name] = ring / edgeTotal;
  }
  report(!bad.length, 'look rules', bad.length ? bad.slice(0, 8).join('; ') : figures.length + ' figures: alpha 0/255, no keyline colour, no checkerboard, no speckle (at most ' + MAX_LONE + ' lone pixels each), no outline, scale 1 (80 x 104 at 32 px/m)');
  const counts = Object.values(lone), total = counts.reduce((a, b) => a + b, 0), worst = Object.entries(lone).sort((a, b) => b[1] - a[1])[0];
  info('lone pixels', total + ' over ' + counts.length + ' figures, eye marks not counted (most: ' + worst[0] + ' ' + worst[1] + '): buttons, buckles and trim points, not texture');
  const worstRing = Object.entries(outline).sort((a, b) => b[1] - a[1])[0];
  info('edge-only dark pixels', 'at most ' + Math.round(worstRing[1] * 100) + '% of a silhouette\'s edge (' + worstRing[0] + '; limit ' + OUTLINE_SHARE * 100 + '%): soles on the bottom row and the darkest shading step of brims, hair and cloth, not a ring');
}

/* ---- sheets ---- */
{
  const files = SHEET.render(S), stale = [], bad = [];
  for (const [file, bytes] of Object.entries(files)) {
    const rel = path.relative(RIG.REPO, file);
    if (!fs.existsSync(file) || Buffer.compare(fs.readFileSync(file), bytes) !== 0) stale.push(rel);
    const d = PNG.decode(bytes); let alpha = 0, key = 0;
    for (let i = 0; i < d.w * d.h; i++) { if (d.rgba[i * 4 + 3] !== 255) alpha++; if (KEYLINES.indexOf(d.rgba[i * 4] + ',' + d.rgba[i * 4 + 1] + ',' + d.rgba[i * 4 + 2]) >= 0) key++; }
    if (alpha) bad.push(rel + ' ' + alpha + ' non-opaque px'); if (key) bad.push(rel + ' ' + key + ' keyline px');
    const lfs = spawnSync('git', ['check-attr', 'filter', '--', rel], { cwd: RIG.REPO, encoding: 'utf8' }).stdout.trim();
    if (!/filter: lfs$/.test(lfs)) bad.push(rel + ' is not stored by LFS (' + lfs + ')');
  }
  report(!stale.length, 'sheets current', stale.length ? stale.join(', ') + ' out of date; run bake.cjs' : Object.keys(files).map((f) => path.basename(f)).join(', '));
  report(!bad.length, 'sheets clean', bad.length ? bad.join('; ') : 'opaque, no keyline colour, filter=lfs');
}

/* ---- audit ---- */
{
  const r = spawnSync(process.execPath, [path.join(__dirname, '..', 'audit.cjs'), '--check'], { encoding: 'utf8' });
  report(r.status === 0, 'audit current', r.status === 0 ? 'audit md, audit.json and owed entries match a fresh run' : (r.stdout + r.stderr).trim().split('\n').slice(-3).join(' | '));
}

console.log(fails ? fails + ' check(s) FAILED' : 'ALL PASS' + (strict ? ' (strict)' : ''));
process.exitCode = fails ? 1 : 0;
