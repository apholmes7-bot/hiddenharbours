'use strict';
/* check-kit.cjs: proves this folder's look rules and contracts mechanically. Node 18+, built-ins only. Exit 1 on any failure.
     node docs/art/rigs/nmc-missing-buildings-kit/checks/check-kit.cjs            every check, the re-bake included (about 30 s)
     node docs/art/rigs/nmc-missing-buildings-kit/checks/check-kit.cjs --quick    every check but the re-bake
   Checks, on every picture in NmcMissingBuildings.sprites.json (the day picture and its glow):
     alpha only 0 or 255; no pixel in the retired keyline colours #1a1c22 / #101d21; no dark ring round the day silhouette (under 5%
     of the edge pixels more than 40 levels darker than the pixel inside them; the glow's lit panes keep their darker warm edge); no dithering (no 3 x 3 checkerboard of two tones); no
     lone pixel (four neighbours all one other colour), sign letters aside (the 5 x 7 font's own diagonals); every glow pixel sits on
     the day picture's silhouette and is opaque; every .meta at 32 px a metre, point filter, no compression, one sprite with its
     pivot at the manifest's; a replacement exactly the size and pivot of the picture it replaces; the warm-glass rule (each piece
     with lit panes carries the warm centre, the middle step and the darker warm edge, and a curtain or blind shape); every sign's
     words are inked;
   and the owner's settled rules of 12-05:
     no dots: no island of three pixels or fewer (eight-way) in a day picture, sign letters and the thin parts the look pass keeps
       (lamp lenses, goosenecks, lanterns, fence, light poles, stairs, chassis, jacks, awning poles) aside, read off the g-buffer;
     night: a _glow holds window glass only (every pixel a warm-glass tone); a piece with no lit glass in view has no _glow file;
       every lamp is in the sidecar (id, kind, metres, height, pixel on the picture) and an anchor lamp_n on the data row;
     signs: letters one art pixel per pixel, each word's box exactly its face's height (small 7, mid 11, tall 19), no scale;
     names not decided: a blank board (no letters), its corners in the sidecar and a Words anchor on the data row; a named board
       (THE TIDE TABLE) keeps its Words anchor, and its letters lie inside its recorded corners;
     one art pixel per pixel, exactly: every word's letters in the day picture are its face's glyphs laid out at 1:1 in its ink, no
       more and no fewer pixels.
   and rounds 5 and 6 of 12-05 (lit signs, lamp kinds):
     every lamp has a fixture, a kind of light from the round's list (high-pressure sodium, metal halide, LED, fluorescent,
       incandescent, neon, navigation or marker light) and a hex colour that suits its kind;
     every lit sign has the full data (id, its _sign picture, colours, the unlit colour, a cast-light colour, radius, strength, when
       it is lit: always, at night or opening hours), an anchor sign_n and the sign emitter on the data row, and a words entry that
       says it is lit; its tube colour is none of the colours main street's signs use;
     each _sign picture is the day picture's size, its meta the day picture's rect and pivot; it is flat (one colour, the tube's,
       fully opaque: no halo, no falloff) and holds the sign's tube pixels and nothing else (its face's glyphs at 1:1, each the
       unlit tube colour by day); no _sign file is left behind for a sign that is not lit; a piece with no lit sign passes with
       no sign entry and no _sign picture at all;
   and round 7 of 12-05 (era): every piece records its era (rustic, mid or contemporary, as pieces.cjs judges it) and why; a rustic
     building has no lit sign and no LED, metal halide or neon lamp; a mid one at most one modest lit sign (neon or a backlit box)
     and no LED or metal halide lamp;
   and round 8 of 12-05 (campers): every trailer's sidecar has the full set of towable data (body and overall length, width,
     height, hitch height, tongue, axles, wheel diameter, body style, model era, paint for body, stripe and window frames, where it
     stands and its facing, and moves: never or towable_later); its sizes are the rig's own, and a trailer not marked proposed
     stands where its row in the campground record puts it.
     the re-bake writes the same bytes; the pinned kit files are the ones sources.json names; no file of this folder uses the
   word the handoff retires for a bucket. */
const fs = require('fs'), path = require('path'), cp = require('child_process');
const KIT = path.resolve(__dirname, '..'), H = require('../lib/host.cjs'), L = require('../lib/look.cjs'), { P, SPRITES } = require('../pieces.cjs');
const { ctx } = require('../lib/render.cjs'), { faces } = require('../lib/fonts.cjs'), FACE_H = { small: 7, mid: 11, tall: 19 }, DEFS = 'Assets/_Project/Data/SetPieces';
const ROOT = H.ROOT, folder = path.join(ROOT, SPRITES), QUICK = process.argv.includes('--quick');
let fails = 0, passes = 0; const ok = (c, msg) => { if (c) passes++; else { fails++; console.log('FAIL ' + msg); } };
const man = JSON.parse(fs.readFileSync(path.join(folder, 'NmcMissingBuildings.sprites.json'), 'utf8'));
const hex = (r, g, b) => '#' + [r, g, b].map(v => v.toString(16).padStart(2, '0')).join('');
/* round 5 and 6 of 12-05: lamp kinds and lit signs. A lamp's colour must suit its kind: incandescent and sodium warm (red well over
   blue); metal halide and LED a white that is neutral or cool (blue at least red's less 24, every channel over 180); fluorescent
   green-white (green the strongest); navigation and marker lights red, green or white; neon its own colour. */
const HEX = /^#[0-9a-f]{6}$/, WHEN = ['always', 'at night', 'opening hours'], SIGN_KINDS = ['neon', 'backlit box'], ERAS = ['rustic', 'mid', 'contemporary'];
const LIGHT_KINDS = ['high-pressure sodium', 'metal halide', 'LED', 'fluorescent', 'incandescent', 'neon', 'navigation light', 'marker light'];
const rgbOf = (h) => [1, 3, 5].map(k => parseInt(h.slice(k, k + 2), 16)), dist = (a, b) => { const p = rgbOf(a), q = rgbOf(b); return Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]); };
const suits = (kind, h) => { const [r, g, b] = rgbOf(h);
  if (kind === 'incandescent' || kind === 'high-pressure sodium') return r > b + 40;
  if (kind === 'metal halide' || kind === 'LED') return b >= r - 24 && Math.min(r, g, b) > 180;
  if (kind === 'fluorescent') return g >= r && g >= b;
  if (kind === 'navigation light' || kind === 'marker light') return (r > 2 * g && r > 2 * b) || (g > 2 * r) || Math.min(r, g, b) > 200;
  return kind === 'neon'; };
/* the colours main street's lit signs use (NmcStores' neon: the OPEN signs red, the grocery green, the lumber store cream, blue), every step */
const MAIN_STREET_NEON = ['red', 'green', 'cream', 'blue'].flatMap(k => ctx().NmcStores.NEON[k]);
ok(man.ppu === 32 && man.elevationDeg === 40, 'manifest: 32 px a metre at 40 degrees');
ok(man.sprites.length === P.length, 'manifest: one entry a piece');
for (const p of P) {
  const s = man.sprites.find(q => q.key === p.key); if (!s) { ok(false, p.key + ': not in the manifest'); continue; }
  const folder = path.join(ROOT, s.folder || SPRITES); ok(s.folder === p.folder, p.key + ': the manifest names its folder (' + p.folder + ')');
  const side = JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', p.key + '.gameplay.json'), 'utf8'));
  const day = H.unpng(fs.readFileSync(path.join(folder, s.file)));
  ok(day.w === s.w && day.h === s.h, p.key + ': picture size is the manifest’s');
  ok(Math.abs(s.sizeM[0] - s.w / 32) < 1e-3 && Math.abs(s.sizeM[1] - s.h / 32) < 1e-3, p.key + ': size in metres is pixels / 32');
  if (p.target) ok(s.w === p.target.w && s.h === p.target.h && s.pivotPx[0] === p.target.px && s.pivotPx[1] === p.target.py, p.key + ': a replacement keeps ' + p.replaces.file + '’s size and pivot');
  // the meta
  const meta = fs.readFileSync(path.join(folder, s.file + '.meta'), 'utf8');
  const metaOk = (m, w, h) => /spritePixelsToUnits: 32\n/.test(m) && /    filterMode: 0\n/.test(m) && /  spriteMode: 2\n/.test(m) && /  alignment: 9\n/.test(m) && !/textureCompression: [^0]/.test(m)
    && m.includes('        width: ' + w + '\n') && m.includes('        height: ' + h + '\n') && /enableMipMap: 0/.test(m);
  ok(metaOk(meta, s.w, s.h), p.key + ': meta at 32 px a metre, point filter, no compression, one sprite rect');
  const pv = /      pivot: \{x: ([\d.e-]+), y: ([\d.e-]+)\}/.exec(meta); ok(pv && Math.abs(+pv[1] - s.pivotPx[0] / s.w) < 1e-6 && Math.abs(+pv[2] - (s.h - s.pivotPx[1]) / s.h) < 1e-6, p.key + ': meta pivot is the foot point');
  // the look rules on the day picture
  const keep = side.words.filter(w => !w.blank).map(w => w.letterPx), inKeep = (x, y) => keep.some(b => x >= b[0] && y >= b[1] && x < b[0] + b[2] && y < b[1] + b[3]);
  const rules = (im, what, glow) => { const m = L.measure(im); ok(m.alpha === 0, what + ': alpha only 0 or 255 (' + m.alpha + ')'); ok(m.keyline === 0, what + ': no keyline colour on the silhouette (' + m.keyline + ')');
    if (!glow) ok(m.ringDarkShare < 0.05, what + ': no dark ring round the silhouette (' + (100 * m.ringDarkShare).toFixed(1) + '%)'); ok(m.checker === 0, what + ': no dithering (' + m.checker + ')');
    let lone = 0; const W = im.w, c = (i) => im.rgba[i * 4 + 3] ? (im.rgba[i * 4] << 16 | im.rgba[i * 4 + 1] << 8 | im.rgba[i * 4 + 2]) : -1;
    for (let y = 1; y < im.h - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x, v = c(i); if (v < 0 || inKeep(x, y)) continue; const a = c(i - 1); if (a >= 0 && a !== v && c(i + 1) === a && c(i - W) === a && c(i + W) === a) lone++; }
    ok(lone === 0, what + ': no lone pixel (' + lone + ')'); return m; };
  const md = rules(day, p.key + ' day');
  { const fr = ctx().NmcStores.frame('mb_' + p.kind, p.dir, p.opts), dx = fr.C.ox - s.pivotPx[0], dy = fr.C.oy - s.pivotPx[1], W = day.w, N = W * day.h, seen = new Uint8Array(N);
    const c = (i) => day.rgba[i * 4 + 3] ? (day.rgba[i * 4] << 16 | day.rgba[i * 4 + 1] << 8 | day.rgba[i * 4 + 2]) : -1, tag = (x, y) => { const X = x + dx, Y = y + dy; return X < 0 || Y < 0 || X >= fr.W || Y >= fr.H ? '' : fr.mdl.TAGS[fr.gb.tg[Y * fr.W + X]] || ''; };
    let dots = 0; const at = [];
    for (let s0 = 0; s0 < N; s0++) { if (seen[s0] || c(s0) < 0) continue; const v = c(s0), comp = [s0]; seen[s0] = 1;
      for (let q = 0; q < comp.length; q++) { const i = comp[q], x = i % W, y = (i / W) | 0;
        for (let ddy = -1; ddy <= 1; ddy++) for (let ddx = -1; ddx <= 1; ddx++) { const X = x + ddx, Y = y + ddy; if (X < 0 || Y < 0 || X >= W || Y >= day.h) continue; const j = Y * W + X; if (seen[j] || c(j) !== v) continue; seen[j] = 1; comp.push(j); } }
      if (comp.length > 3) continue; if (comp.some(i => inKeep(i % W, (i / W) | 0) || L.TUNING.keepSliver.test(tag(i % W, (i / W) | 0)))) continue; dots++; if (at.length < 6) at.push((s0 % W) + ',' + ((s0 / W) | 0)); }
    ok(dots === 0, p.key + ' day: no dots, no island of three pixels or fewer off a thin part (' + dots + (at.length ? ' at ' + at.join(' ') : '') + ')'); }
  // the glow
  if (s.glow) { const g = H.unpng(fs.readFileSync(path.join(folder, s.glow))), gm = fs.readFileSync(path.join(folder, s.glow + '.meta'), 'utf8');
    ok(g.w === day.w && g.h === day.h, p.key + ': glow the day picture’s size'); ok(metaOk(gm, s.w, s.h) && gm.includes('pivot: {x: ' + pv[1] + ', y: ' + pv[2] + '}'), p.key + ': glow meta at the same pivot');
    let off = 0, semi = 0, n = 0; const cols = new Set();
    for (let i = 0; i < g.w * g.h; i++) { const a = g.rgba[i * 4 + 3]; if (!a) continue; n++; if (a !== 255) semi++; if (!day.rgba[i * 4 + 3]) off++; cols.add(hex(g.rgba[i * 4], g.rgba[i * 4 + 1], g.rgba[i * 4 + 2])); }
    ok(semi === 0 && n === s.glowPixels, p.key + ': glow opaque, its pixel count the manifest’s'); ok(off === 0, p.key + ': glow only on the day picture’s silhouette (' + off + ' off it)');
    rules(g, p.key + ' glow', true);
    const notGlass = [...cols].filter(h => !Object.values(L.WARM).includes(h)); ok(notGlass.length === 0, p.key + ': the glow is window glass only, every pixel a warm-glass tone (' + notGlass.slice(0, 4).join(' ') + ')');
    // the warm-glass rule wherever a lit pane is in view (a trailer's curb-side panes can sit wholly under its awning)
    const warm = Object.values(L.WARM).filter(h => cols.has(h)).length;
    // a pane deep enough for three steps (a glass pixel three or more from the pane's edge) shows all three
    let deep = 0; for (let y = 3; y < g.h - 3 && !deep; y++) for (let x = 3; x < g.w - 3; x++) { let all = true; for (let d = -2; d <= 2 && all; d++) for (let e = -2; e <= 2; e++) if (!g.rgba[((y + d) * g.w + x + e) * 4 + 3]) { all = false; break; } if (all) { deep = 1; break; } }
    if (side.panes.lit && warm) { ok(cols.has(L.WARM.edge) && (!deep || (cols.has(L.WARM.mid) && cols.has(L.WARM.core))), p.key + ': lit panes step in flat warm steps to a darker edge, three steps wherever a pane is big enough (never a flat pale block)');
      ok(cols.has(L.WARM.drape) || cols.has(L.WARM.blind) || cols.has(L.WARM.cafe), p.key + ': some lit panes carry a curtain or blind'); }
    else if (side.panes.lit) console.log('note: ' + p.key + ': no lit pane in view');
  } else { ok(!fs.existsSync(path.join(folder, p.file + '_glow.png')) && !fs.existsSync(path.join(folder, p.file + '_glow.png.meta')), p.key + ': no lit glass in view, so no _glow file left behind');
    console.log('note: ' + p.key + ': no lit window glass in view, no _glow (' + side.panes.lit + ' lit panes, none in view)'); }
  // lamps: recorded, never painted; each one's kind of light from round 6's list, and a colour that suits the kind
  for (const l of side.lights) ok(/^lamp_\d+$/.test(l.id) && typeof l.fixture === 'string' && l.fixture && l.at.length === 2 && typeof l.heightM === 'number' && l.px.length === 2 && l.px[0] >= 0 && l.px[1] >= 0 && l.px[0] < s.w && l.px[1] < s.h,
    p.key + ': lamp ' + l.id + ' recorded with its fixture, metres, height and its pixel on the picture');
  for (const l of side.lights) ok(LIGHT_KINDS.includes(l.kind) && HEX.test(l.hex || '') && l.light && l.light.colour === l.hex && suits(l.kind, l.hex),
    p.key + ': lamp ' + l.id + ' has a kind from the list (' + l.kind + ') and a hex colour that suits it (' + l.hex + ')');
  const asset = p.def ? fs.readFileSync(path.join(ROOT, DEFS, 'SetPiece_nmc_' + p.key + '.asset'), 'utf8') : null;
  // lit signs (round 5 of 12-05): the full data, and a _sign picture the day picture's size and pivot holding the tubes alone, flat
  { const litM = ctx().NmcStores.frame('mb_' + p.kind, p.dir, p.opts).mdl.dims.x.signs.filter(q => q.neon), LS = side.litSigns || [], SM = s.signs || [];
    ok((side.litSigns === undefined || Array.isArray(side.litSigns)) && LS.length === litM.length && SM.length === litM.length, p.key + ': one sidecar entry and one _sign picture for each lit sign, none at all if it has none (' + litM.length + ')');
    // round 7: the building's era, and its signs and lamps fit it
    const kinds = side.lights.map(l => l.kind);
    ok(ERAS.includes(side.era) && side.era === p.era && typeof side.eraWhy === 'string' && side.eraWhy.length > 0, p.key + ': its era is recorded (' + side.era + ': ' + side.eraWhy + ')');
    if (side.era === 'rustic') ok(!LS.length && !SM.length && !kinds.some(k => ['LED', 'metal halide', 'neon'].includes(k)), p.key + ': a rustic building has no lit sign and no LED, metal halide or neon lamp (' + LS.length + ' lit signs; ' + kinds.join(', ') + ')');
    if (p.kind === 'camper') { // round 8: a trailer carries the full set of towable data, and stands where its campground row says
      const t = side.trailer || {}, num = (v) => typeof v === 'number' && v > 0, L = t.lengthM || {}, h = t.hitch || {}, pa = t.paint || {}, st = t.stands || {}, V = ctx().NmcMissingBuildings.camperDims(p.opts);
      ok(num(L.body) && num(L.overall) && L.overall > L.body && num(t.widthM) && num(t.heightM) && num(h.heightM) && num(h.tongueM) && Number.isInteger(t.axles) && t.axles >= 1 && num(t.wheelDiameterM)
        && typeof t.bodyStyle === 'string' && t.bodyStyle.length > 0 && typeof t.modelEra === 'string' && t.modelEra.length > 0 && ['body', 'stripe', 'windowFrames'].every(k => HEX.test(pa[k] || ''))
        && Array.isArray(st.at) && st.at.length === 2 && st.at.every(v => typeof v === 'number') && typeof st.facing === 'string' && st.facing.length > 0 && (st.proposed === false || st.proposed === 'proposed')
        && ['never', 'towable_later'].includes(t.moves),
        p.key + ': the trailer has the full set: lengths (body, overall), width, height, hitch height, tongue, axles, wheel diameter, body style, model era, paint (body, stripe, window frames), where it stands and facing, moves');
      ok(Math.abs(L.body - V.L) < 1e-3 && Math.abs(L.overall - V.L - V.tongue) < 1e-3 && Math.abs(h.tongueM - V.tongue) < 1e-3 && Math.abs(t.widthM - 2 * V.hw) < 1e-3, p.key + ': the trailer’s sizes are the rig’s own');
      if (st.proposed === false) { const ks = fs.readFileSync(path.join(ROOT, 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_campground.asset'), 'utf8'), i = ks.indexOf('  - Id: ' + p.id + '\n'), row = i < 0 ? '' : ks.slice(i, ks.indexOf('\n  - Id: ', i + 5));
        const at = /\n    At: \{x: ([-\d.]+), y: ([-\d.]+)\}/.exec(row), z = /\n    Z: ([-\d.]+)/.exec(row), dir = /\n    Dir: (\d+)/.exec(row);
        ok(at && +at[1] === st.at[0] && +at[2] === st.at[1] && z && +z[1] === st.z && dir && +dir[1] === st.rowDir, p.key + ': the trailer stands where its campground row puts it (' + (at ? at[1] + ', ' + at[2] : 'no row') + ')'); } }
    if (side.era === 'mid') ok(LS.length <= 1 && LS.every(q => SIGN_KINDS.includes(q.kind)) && !kinds.some(k => ['LED', 'metal halide'].includes(k)), p.key + ': a mid building has at most one modest lit sign and no LED or metal halide lamp (' + kinds.join(', ') + ')');
    for (const f of fs.readdirSync(folder).filter(f => f.startsWith(p.file + '_sign') && /\.png(\.meta)?$/.test(f))) ok(LS.some(q => f === q.sprite || f === q.sprite + '.meta'), p.key + ': no _sign file left behind (' + f + ')');
    LS.forEach((q, k) => { const ms = litM[k] || { neon: {} }, sm = SM[k] || {}, w = side.words.find(x => x.lit === q.id);
      ok(q.id === 'sign_' + (k + 1) && typeof q.text === 'string' && q.text.length > 0 && SIGN_KINDS.includes(q.kind) && q.sprite === p.file + '_sign' + (k ? '_' + (k + 1) : '') + '.png'
        && Array.isArray(q.colours) && q.colours.length > 0 && q.colours.every(h => HEX.test(h)) && HEX.test(q.unlitColour || '') && q.castLight && HEX.test(q.castLight.colour || '')
        && q.castLight.radiusM > 0 && q.castLight.strength > 0 && WHEN.includes(q.when) && q.at.length === 2 && typeof q.heightM === 'number' && q.px.length === 2 && q.board.length === 4 && q.boardPx.length === 4 && q.letterPx.length === 4,
        p.key + ': lit sign ' + q.id + ' carries the full data (id, sprite, colours, cast-light colour, radius, strength, when lit, place)');
      ok(q.colours[0] === ms.neon.tube && q.unlitColour === ms.neon.unlit && q.castLight.colour === ms.neon.cast && q.when === ms.neon.when && sm.file === q.sprite && sm.id === q.id && sm.pixels === q.tubePixels,
        p.key + ': lit sign ' + q.id + ' is the model’s, and the manifest names its picture');
      ok(w && w.painted === false && w.text === q.text && JSON.stringify(w.letterPx) === JSON.stringify(q.letterPx), p.key + ': the words entry of ' + q.id + ' says it is lit, not painted');
      const near = MAIN_STREET_NEON.filter(h => dist(h, q.colours[0]) < 60); ok(!near.length, p.key + ': ' + q.id + '’s tube colour ' + q.colours[0] + ' is none of the colours main street’s signs use (' + near.join(' ') + ')');
      if (asset) ok(asset.includes('  - Name: ' + q.id + '\n') && /\n    - sign\n/.test(asset), p.key + ': the data row anchors ' + q.id + ' and lists the sign as an emitter');
      const gF = path.join(folder, q.sprite); if (!fs.existsSync(gF) || !fs.existsSync(gF + '.meta')) { ok(false, p.key + ': ' + q.sprite + ' and its meta exist'); return; }
      const g = H.unpng(fs.readFileSync(gF)), gm = fs.readFileSync(gF + '.meta', 'utf8');
      ok(g.w === day.w && g.h === day.h, p.key + ': ' + q.sprite + ' is the day picture’s size (' + g.w + ' x ' + g.h + ')');
      ok(metaOk(gm, s.w, s.h) && gm.includes('pivot: {x: ' + pv[1] + ', y: ' + pv[2] + '}'), p.key + ': ' + q.sprite + '’s meta has the day picture’s rect and pivot');
      // the tube pixels: the face's glyphs at 1:1 from the letter box, each one the unlit tube by day
      const f = faces(ctx().NmcStores.FONT)[w ? w.face : 'mid'], want = new Set(); let gx = q.letterPx[0];
      for (const ch of q.text) { const gl = ch === ' ' ? [] : f.glyph(ch); gl.forEach((row, r) => [...row].forEach((v, c) => { if (v === '#') want.add((q.letterPx[1] + r) * day.w + gx + c); })); gx += (gl.length ? gl[0].length : 3) + f.gap; }
      const tube = parseInt(q.colours[0].slice(1), 16), unlit = parseInt(q.unlitColour.slice(1), 16), col = (im, i) => (im.rgba[i * 4] << 16) | (im.rgba[i * 4 + 1] << 8) | im.rgba[i * 4 + 2];
      let n = 0, semi = 0, other = 0, offTube = 0, notUnlit = 0; const cols = new Set();
      for (let i = 0; i < g.w * g.h; i++) { const a = g.rgba[i * 4 + 3]; if (!a) continue; n++; if (a !== 255) semi++; cols.add(col(g, i)); if (col(g, i) !== tube) other++; if (!want.has(i)) offTube++;
        if (!day.rgba[i * 4 + 3] || col(day, i) !== unlit) notUnlit++; }
      let missing = 0; for (const i of want) if (!g.rgba[i * 4 + 3]) missing++;
      ok(semi === 0 && other === 0 && cols.size === 1, p.key + ': ' + q.sprite + ' is flat: one colour, the tube’s, fully opaque, no halo and no falloff (' + cols.size + ' colours, ' + semi + ' part-transparent)');
      ok(offTube === 0 && missing === 0 && n === q.tubePixels && n === want.size, p.key + ': ' + q.sprite + ' holds the sign’s tube pixels and nothing else (' + n + ' pixels, ' + offTube + ' off the tubes, ' + missing + ' missing)');
      ok(notUnlit === 0, p.key + ': by day every tube pixel of ' + q.id + ' is the unlit tube colour ' + q.unlitColour + ' (' + notUnlit + ' not)'); }); }
  if (asset) for (const l of side.lights) ok(asset.includes('  - Name: ' + l.id + '\n'), p.key + ': the data row anchors ' + l.id);
  // words
  for (const w of side.words) { ok(!('scale' in w), p.key + ': no word is scaled');
    if (w.blank) { ok(w.text === null && /^words\.[a-z0-9_]+$/.test(w.id) && w.board.length === 4 && w.boardPx.length === 4, p.key + ': the board ' + w.id + ' is blank, its corners recorded');
      if (asset) ok(asset.includes('  - Id: ' + w.id + '\n    BodyId: \n    Corners:\n'), p.key + ': the data row carries ' + w.id + ' as a words anchor'); continue; }
    ok(FACE_H[w.face] === w.letterPx[3] && w.onePixelPerPixel === true, p.key + ': ' + JSON.stringify(w.text) + ' in the ' + w.face + ' face at one art pixel per pixel (' + w.letterPx[3] + ' px high)');
    if (w.id) { ok(asset && asset.includes('  - Id: ' + w.id + '\n    BodyId: \n    Corners:\n'), p.key + ': the named board keeps its words anchor ' + w.id);
      const xs = w.boardPx.map(q => q[0]), ys = w.boardPx.map(q => q[1]), [lx, ly, lw, lh] = w.letterPx;
      ok(lx >= Math.min(...xs) && lx + lw <= Math.max(...xs) && ly >= Math.min(...ys) && ly + lh <= Math.max(...ys), p.key + ': ' + JSON.stringify(w.text) + ' lies inside its board’s recorded corners'); }
    { // the letters, pixel for pixel: the face's glyphs at 1:1 from the box's corner, in the sign's ink
      const sg = ctx().NmcStores.frame('mb_' + p.kind, p.dir, p.opts).mdl.dims.x.signs.find(q => q.text === w.text), f = faces(ctx().NmcStores.FONT)[w.face];
      const ink = sg ? parseInt(sg.ink.slice(1), 16) : -1, want = new Set(); let gx = w.letterPx[0];
      for (const ch of w.text) { const g = ch === ' ' ? [] : f.glyph(ch); g.forEach((row, r) => [...row].forEach((v, k) => { if (v === '#') want.add((w.letterPx[1] + r) * day.w + gx + k); })); gx += (g.length ? g[0].length : 3) + f.gap; }
      let miss = 0, extra = 0; for (let y = w.letterPx[1]; y < w.letterPx[1] + w.letterPx[3]; y++) for (let x = w.letterPx[0]; x < w.letterPx[0] + w.letterPx[2]; x++) { const i = y * day.w + x, a = i * 4;
        const isInk = day.rgba[a + 3] && ((day.rgba[a] << 16) | (day.rgba[a + 1] << 8) | day.rgba[a + 2]) === ink; if (want.has(i) && !isInk) miss++; if (!want.has(i) && isInk) extra++; }
      ok(sg && gx - f.gap === w.letterPx[0] + w.letterPx[2] && miss === 0 && extra === 0, p.key + ': ' + JSON.stringify(w.text) + ' is its face’s glyphs at one art pixel per pixel (' + miss + ' missing, ' + extra + ' extra)'); }
    const [x0, y0, ww, hh] = w.letterPx; let inked = 0; for (let y = y0; y < y0 + hh; y++) for (let x = x0; x < x0 + ww; x++) { if (x < 0 || y < 0 || x >= day.w || y >= day.h) continue; const i = (y * day.w + x) * 4; if (day.rgba[i + 3]) inked++; }
    ok(x0 >= 0 && y0 >= 0 && x0 + ww <= day.w && y0 + hh <= day.h && inked > ww * hh * 0.5, p.key + ': the words ' + JSON.stringify(w.text) + ' lie on the picture'); }
  console.log(p.key.padEnd(15), (s.w + ' x ' + s.h).padEnd(10), (s.w / 32).toFixed(2) + ' x ' + (s.h / 32).toFixed(2) + ' m', 'pivot', s.pivotPx.join(','), 'palette', md.palette, 'glow', s.glowPixels);
}
// the scripts: the pinned kit files are the ones the bake names, and no file here uses the retired word for a bucket
const src = JSON.parse(fs.readFileSync(path.join(KIT, 'sources.json'), 'utf8'));
for (const f of H.FILES) ok(src.scripts['docs/art/rigs/' + f] === H.shaText(path.join(H.RIGS, f)), f + ': loaded as sources.json names it');
const walk = (d) => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(path.join(d, e.name)) : [path.join(d, e.name)]);
for (const f of walk(KIT).filter(f => /\.(c?js|json|md)$/.test(f))) ok(!new RegExp('\\bp' + 'ails?\\b', 'i').test(fs.readFileSync(f, 'utf8')), path.basename(f) + ': the word is bucket');
try { const base = cp.execFileSync('git', ['merge-base', 'HEAD', 'origin/main'], { cwd: ROOT, encoding: 'utf8' }).trim();
  const changed = cp.execFileSync('git', ['diff', '--name-only', base, '--', 'docs/art/rigs'], { cwd: ROOT, encoding: 'utf8' }).split('\n').filter(Boolean);
  // this kit lands together with the north creek and campground re-bake, whose rig folders it reads its replacements into
  // (and main street's pin of the set pieces script that re-bake changes)
  const OWN = ['nmc-missing-buildings-kit', 'campground', 'north-creek-bake', 'camper-iso-kit', 'nmc-set-pieces-kit', 'gameplay/dwellings', 'nmc-main-street-plaza-kit'].map(d => 'docs/art/rigs/' + d + '/'), mine = (f) => OWN.some(d => f.startsWith(d));
  ok(changed.every(mine), 'no rig file outside this landing’s folders differs from where this branch left main: ' + changed.filter(f => !mine(f)).join(' ')); } catch (e) { console.log('note: git not available, the pinned-folder diff is not checked'); }
if (!QUICK) { const r = cp.spawnSync(process.execPath, [path.join(KIT, 'bake.cjs'), '--check'], { encoding: 'utf8' }); const last = (r.stdout || '').trim().split('\n').pop();
  ok(r.status === 0, 'the re-bake writes the same bytes: ' + last); console.log(last); }
console.log((fails ? 'FAIL' : 'PASS') + ': ' + passes + ' checks passed, ' + fails + ' failed');
process.exit(fails ? 1 : 0);
