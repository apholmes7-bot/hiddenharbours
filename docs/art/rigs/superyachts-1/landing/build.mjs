#!/usr/bin/env node
// Makes the landing places: the two rigs, every picture and landing-places.json. Plain Node, no packages, no clock, no chance.
//   node landing/build.mjs            write rigs/, png/ and landing-places.json
//   node landing/build.mjs --check    write nothing; fail if a file differs from what would be written
import fs from 'node:fs'; import path from 'node:path'; import crypto from 'node:crypto'; import vm from 'node:vm'; import { fileURLToPath } from 'node:url';
import { Img, KIT, draw } from '../checks/draw.mjs';
import * as PLAN from './plan.mjs';
export const HERE = path.dirname(fileURLToPath(import.meta.url)), M = 32, SQUASH = Math.sin(40 * Math.PI / 180);
const read = (f) => fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), r3 = (v) => { const r = Math.round(v * 1000) / 1000; return r === 0 ? 0 : r; };
export function rigTexts() { return { landingGroundRig: read(path.join(HERE, 'src', 'landingGroundRig.js')), landingThingsRig: read(path.join(HERE, 'src', 'landingThingsRig.js')).replace('//@@SOLIDS\n', '  // >>>> solids: the kit\'s own, src/solids.js\n' + read(path.join(KIT, 'src', 'solids.js')).trimEnd() + '\n  // <<<< solids\n') }; }
export function rigs(texts) { const c = {}; vm.createContext(c); for (const k in texts) vm.runInContext(texts[k], c, { filename: k + '.js' }); return { G: c.LandingGround, T: c.LandingThings }; }
export const paintDir = (k) => (8 - k) % 8;                // the painter counts its turns the other way round from the compass

// ---- pictures: { file, img, pivot: [x, y] px from the top left, ... } ------------------------------------------------------------------
const toImg = (p) => { const i = new Img(p.w, p.h); i.d.set(p.rgba); return i; };
const ink = (im) => { let a = im.w, b = im.h, c = -1, d = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.d[(y * im.w + x) * 4 + 3]) { if (x < a) a = x; if (x > c) c = x; if (y < b) b = y; if (y > d) d = y; } return [a, b, c, d]; };
const cutTo = (im, [a, b, c, d]) => { const o = new Img(c - a + 1, d - b + 1); o.blit(im, 0, 0, { x: a, y: b, w: o.w, h: o.h }); return o; };
// what the painter drew in one paint only, or on faces that look up: a layer to lie over the day picture
const only = (im, faces, keep) => { const o = new Img(im.w, im.h); for (let j = 0; j < im.T.length; j++) { const k = im.T[j]; if (k < 0) continue; const c = keep(faces[k], j); if (c == null) continue; const at = j * 4; if (c === true) for (let q = 0; q < 4; q++) o.d[at + q] = im.d[at + q]; else { o.d[at] = parseInt(c.slice(1, 3), 16); o.d[at + 1] = parseInt(c.slice(3, 5), 16); o.d[at + 2] = parseInt(c.slice(5, 7), 16); o.d[at + 3] = 255; } } return o; };
const upness = (f) => { let x = 0, y = 0, z = 0; const v = f.v; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); } return Math.abs(z) / (Math.hypot(x, y, z) || 1); };
// several drawings of one piece in one sheet of equal cells, all on one pivot
function sheet(ims, cols) { const B = ims.map(ink).reduce((o, b, i) => b[2] < 0 ? o : [Math.min(o[0], b[0] - ims[i].cx), Math.min(o[1], b[1] - ims[i].cy), Math.max(o[2], b[2] - ims[i].cx), Math.max(o[3], b[3] - ims[i].cy)], [1e9, 1e9, -1e9, -1e9]), w = B[2] - B[0] + 1, h = B[3] - B[1] + 1, o = new Img(w * cols, h * Math.ceil(ims.length / cols)); ims.forEach((im, i) => o.blit(im, (i % cols) * w, Math.floor(i / cols) * h, { x: im.cx + B[0], y: im.cy + B[1], w, h })); return { img: o, cell: [w, h], cols, rows: Math.ceil(ims.length / cols), pivot: [-B[0], -B[1]] }; }

export function pictures(R) {
  const { G, T } = R, out = {}, put = (id, file, p) => { out[id] = { file: 'png/' + file + '.png', ...p }; }, mid = (p) => [p.px, p.py];
  // ground
  for (const kind of G.KINDS) { const v = kind === 'quay' ? G.CORNERS.map((c) => ['corner', c]) : G.SEASONS.map((s) => ['season', s]);
    for (const [k, s] of v) { const p = G.ground(kind, { [k]: s }); put(kind + '_' + s, 'ground/' + kind + '_' + s, { img: toImg(p), pivot: mid(p), lay: 0 }); }
    for (const c of kind === 'quay' ? G.CORNERS : ['']) { const p = G.snow(kind, { corner: c }); put(kind + (c ? '_' + c : '') + '_snow', 'ground/' + kind + (c ? '_' + c : '') + '_snow', { img: toImg(p), pivot: mid(p), lay: 1 }); }
    for (const s of kind === 'field' ? G.SEASONS : kind === 'quay' ? G.CORNERS : ['']) { const fr = Array.from({ length: G.FRAMES }, (_, f) => G.blown(kind, f, { season: s, corner: s })), w = fr[0].w, im = new Img(w * 3, w * 2); fr.forEach((p, f) => im.blit(toImg(p), (f % 3) * w, Math.floor(f / 3) * w)); put(kind + '_blown' + (s ? '_' + s : ''), 'ground/' + kind + '_blown' + (s ? '_' + s : ''), { img: im, cell: [w, w], cols: 3, rows: 2, pivot: mid(fr[0]), lay: 2 }); } }
  // what stands
  const day = T.matsFor().MATS, night = T.matsFor({ night: true }).MATS, shot = (id, k, o, mats) => { const f = T.faces(id, o), im = draw(f, { dir: paintDir(k), mats, ids: true, margin: 6 }); im.faces = f; return im; };
  for (const id of T.IDS) { const p = T.piece(id); let jobs, cols = 1;
    if (id === 'sock') { jobs = []; cols = 8; for (const s of T.STRENGTHS) for (let f = 0; f < T.SOCK_FRAMES; f++) for (let k = 0; k < 8; k++) jobs.push([k, { strength: s, frame: f }]); }
    else if (p.turns === 8) { jobs = Array.from({ length: 8 }, (_, k) => [k, {}]); cols = 8; }
    else if (p.states) { jobs = [[0, { t: 0 }], [0, { t: 0.5 }], [0, { t: 1 }], [0, { t: 0.5, side: -1 }], [0, { t: 1, side: -1 }]]; cols = 5; }
    else jobs = [[0, {}]];
    put(id, 'things/' + id, { ...sheet(jobs.map(([k, o]) => shot(id, k, o, day)), cols), piece: id });
    if (p.lamp) { const lit = (k, o) => { const im = shot(id, k, o, night), l = only(im, im.faces, (f) => f.mat === 'lens' ? true : null); l.cx = im.cx; l.cy = im.cy; return l; }; put(id + '_lit', 'things/' + id + '_lit', { ...sheet([lit(0, jobs[0][1])], 1), piece: id }); }
    if (id !== 'sock' && id !== 'edgeLight' && id !== 'tieRing') put(id + '_snow', 'things/' + id + '_snow', { ...sheet(jobs.map(([k, o]) => { const im = shot(id, k, o, day), s = only(im, im.faces, (f, j) => { if (upness(f) < 0.62) return null; const up = j >= im.w && im.T[j - im.w] === im.T[j], dn = j + im.w < im.T.length && im.T[j + im.w] === im.T[j]; return up && !dn ? '#d3dfe3' : '#f5f9f8'; }); s.cx = im.cx; s.cy = im.cy; return s; }), cols), piece: id }); }
  return out; }

// ---- the data -----------------------------------------------------------------------------------------------------------------------------
// a foot box, turned on the ground and then pressed north to south as the standing picture is (docs/adr/0042). Lengths of fence that go north are at the map's own length
export function feet(T, t) { const p = T.piece(t.piece), [x0, x1, y0, y1] = p.foot, a = (t.dir || 0) * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), q = p.ns || p.flat ? 1 : SQUASH; return [[x0, y0], [x1, y0], [x1, y1], [x0, y1]].map(([x, y]) => [r3(t.at[0] + x * c + y * s), r3(t.at[1] + (-x * s + y * c) * q)]); }
export const nearest = (P) => { let m = Infinity; const n = P.length; let inside = true; for (let i = 0; i < n; i++) { const a = P[i], b = P[(i + 1) % n], ux = b[0] - a[0], uy = b[1] - a[1], t = Math.max(0, Math.min(1, -(a[0] * ux + a[1] * uy) / (ux * ux + uy * uy || 1))); m = Math.min(m, Math.hypot(a[0] + ux * t, a[1] + uy * t)); if (ux * -a[1] - uy * -a[0] < 0) inside = false; } return inside ? 0 : m; };
export function data(R, pics, texts) {
  const { G, T } = R, sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
  const show = (p) => ({ file: p.file, w: p.img.w, h: p.img.h, ...(p.cell ? { cell: p.cell, cols: p.cols, rows: p.rows } : {}), pivotPx: p.pivot, pivot01: [r3(p.pivot[0] / (p.cell ? p.cell[0] : p.img.w)), r3(1 - p.pivot[1] / (p.cell ? p.cell[1] : p.img.h))], bytes: p.img.w * p.img.h * 4, rgbaSha256: sha(Buffer.from(p.img.d.buffer)) });
  const kindOf = (kind) => { const P = PLAN.PLACES[kind], place = (things) => things.map((t) => { const p = T.piece(t.piece), f = feet(T, t); return { id: t.id, piece: t.piece, ...(t.takes ? { onlyFor: t.takes } : {}), at: t.at.map(r3), ...(t.dir == null ? {} : { dir: t.dir, faces: t.faces }), ...(t.opens ? { opens: t.opens, column: { shut: 0, half: /[SW]/.test(t.opens) ? 1 : 3, open: /[SW]/.test(t.opens) ? 2 : 4 } } : {}), heightM: p.height, sortY: r3(t.at[1]), nearestM: r3(nearest(f)), blocks: !p.flat, feet: p.flat ? [] : f }; });
    const lamps = (things) => things.filter((t) => T.piece(t.piece).lamp).map((t) => { const L = T.piece(t.piece).lamp; return { id: P.id.replace('landing.', 'lamp.landing_') + '_' + t.id, on: t.id, fitting: t.piece, atM: t.at.map(r3), heightM: r3(L.at[2]), colour: L.colour, reachM: L.reach, strength: L.strength, burns: 'from dusk to dawn' }; });
    const gate = P.things.find((t) => t.id === 'gate'), ns = /NS$/.test(gate.piece), way = ns ? [gate.at[0], gate.at[1] + T.GATE_WIDE / 2] : [gate.at[0] + T.GATE_WIDE / 2, gate.at[1]], L = lamps(P.things);
    return { id: P.id, name: P.name, what: P.what, liesOn: P.on, sizeM: [PLAN.SIZE, PLAN.SIZE], pivot: 'the middle of the circle',
      ground: P.seasons ? Object.fromEntries(G.SEASONS.map((s) => [s, show(pics[kind + '_' + s])])) : Object.fromEntries(G.CORNERS.map((c) => [c, show(pics[kind + '_' + c])])),
      ...(kind === 'quay' ? { corners: { se: 'water to the south and the east', sw: 'water to the south and the west: use thingsMirrored and lampsMirrored', inland: 'no water: flags all round, places as for se' } } : {}),
      snow: kind === 'quay' ? Object.fromEntries(G.CORNERS.map((c) => [c, show(pics['quay_' + c + '_snow'])])) : show(pics[kind + '_snow']),
      blown: { ...(kind === 'field' ? Object.fromEntries(G.SEASONS.map((s) => [s, show(pics['field_blown_' + s])])) : kind === 'quay' ? Object.fromEntries(G.CORNERS.map((s) => [s, show(pics['quay_blown_' + s])])) : { all: show(pics[kind + '_blown']) }), frames: G.FRAMES, fps: 9, play: { start: [0, 1], hold: [2, 3, 4], end: [5] }, from: 'when her skids are 4 m over the ground, and until the blades have stopped driving air' },
      clearCircle: { atM: [0, 0], radiusM: PLAN.CLEAR, acrossM: PLAN.CLEAR * 2, nothingOverM: 0.5 }, mayStand: PLAN.LIMITS,
      mark: { ringM: [G.MARK.ringIn, G.MARK.ringOut], bars: G.MARK.bars, barM: [G.MARK.barIn, G.MARK.barOut], barWidthM: G.MARK.barWidth, north: 'one bar lies due north' },
      helicopter: { ...PLAN.HELICOPTER, pilotOut: { how: 'inHerFrame: x to starboard, y to the nose. onTheMap: the same point for each heading, N NE E SE S SW W NW, turned with her and pressed north to south as her picture is', ...Object.fromEntries(Object.entries(PLAN.HELICOPTER.pilotOut).map(([k, p]) => [k, { inHerFrame: p, onTheMap: PLAN.DIR_NAMES.map((_, d) => PLAN.pilotSpot(d, p).map(r3)) }])) } }, gate: { atM: way.map(r3), side: P.gateSide, wideM: T.GATE_WIDE, opens: gate.opens, rule: 'outward only: swung in, it would stand in the clear circle' }, seat: P.things.filter((t) => t.id === 'bench').map((t) => ({ atM: t.at, faces: t.faces, heightM: 0.47 }))[0],
      things: place(P.things), lamps: L, lightPools: L.length, ...(kind === 'quay' ? { thingsMirrored: place(PLAN.mirrored(P.things)), lampsMirrored: lamps(PLAN.mirrored(P.things)) } : {}) }; };
  const piecesOut = Object.fromEntries(T.IDS.map((id) => { const p = T.piece(id); return [id, { what: p.what, heightM: p.height, footM: p.foot, ...(p.states ? { states: p.states } : {}), ...(id === 'sock' ? { frames: T.SOCK_FRAMES, fps: { limp: 2, light: 4, fresh: 6, strong: 9 }, rows: 'four rows to a strength, limp light fresh strong, one row a frame; eight columns, the way the wind blows TO, N NE E SE S SW W NW', windFromMs: { limp: 0, light: 1.5, fresh: 4, strong: 8 }, reachesM: p.sweep } : p.turns === 8 ? { columns: 'the way it faces, N NE E SE S SW W NW' } : {}), ...(p.lamp ? { lamp: { atM: p.lamp.at.map(r3), colour: p.lamp.colour, reachM: p.lamp.reach, strength: p.lamp.strength } } : {}), day: show(pics[id]), ...(pics[id + '_snow'] ? { snow: show(pics[id + '_snow']) } : {}), ...(pics[id + '_lit'] ? { lit: show(pics[id + '_lit']) } : {}) }]; }));
  const mb = (k) => r3(Object.entries(pics).filter(([, p]) => k(p)).reduce((s, [, p]) => s + p.img.w * p.img.h * 4, 0) / 1048576);
  return { schema: 'hidden-harbours/landing-places@1', ppu: M, note: 'Places in metres from the middle of the circle, x east, y north, as on the map. pivotPx from the top left of a picture, or of a cell in a sheet; pivot01 from the bottom left, 0 to 1. Frames run left to right, then down. Every overlay lands by its own pivot on the place of its day picture. feet: what one cannot walk through, already pressed to the picture (docs/adr/0042). sortY: the line a thing sorts on.',
    layOrder: ['ground', 'snow', 'blown', 'tieRing, flat', 'everything that stands, by sortY'], overlayOrder: ['day', 'snow', 'lit'],
    wind: { dir: 'the way it blows TO, as the game\'s own wind vector points', msToStrength: 'strength by the wind in metres a second, windFromMs under pieces.sock' },
    places: Object.fromEntries(G.KINDS.map((k) => [k, kindOf(k)])), pieces: piecesOut,
    rigs: Object.fromEntries(Object.entries(texts).map(([k, t]) => [k, { file: 'rigs/' + k + '.js', sha256: sha(t) }])), memoryMB: { ground: mb((p) => p.lay < 2), blown: mb((p) => p.lay === 2), things: mb((p) => p.piece) } }; }
// arrays of numbers on one line, the rest set out to be read
export const say = (v) => JSON.stringify(v, null, 1).replace(/\[\s+([^\[\]{}]*?)\s+\]/g, (_, a) => '[' + a.replace(/\s*\n\s*/g, ' ') + ']').replace(/\[\s+((?:\[[^\[\]]*\],?\s*)+)\]/g, (_, a) => '[' + a.trim().replace(/\],\s+\[/g, '], [') + ']') + '\n';
export function everything() { const texts = rigTexts(), R = rigs(texts), pics = pictures(R); return { texts, R, pics, json: data(R, pics, texts) }; }
const pngBytes = (img) => { const f = path.join(process.env.TMPDIR || '/tmp', 'landing-' + process.pid + '.png'); img.png(f); const b = fs.readFileSync(f); fs.unlinkSync(f); return b; };
export function files(E) { const o = {}; for (const k in E.texts) o['rigs/' + k + '.js'] = Buffer.from(E.texts[k]); for (const id in E.pics) o[E.pics[id].file] = pngBytes(E.pics[id].img); o['landing-places.json'] = Buffer.from(say(E.json)); return o; }
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) { const F = files(everything()), check = process.argv.includes('--check'); let bad = 0, n = 0;
  for (const [f, b] of Object.entries(F)) { const at = path.join(HERE, f); if (check) { if (!fs.existsSync(at) || !fs.readFileSync(at).equals(b)) { bad++; console.log('FAIL  ' + f); } else n++; } else { fs.mkdirSync(path.dirname(at), { recursive: true }); fs.writeFileSync(at, b); n++; } }
  if (!check) for (const d of ['png/ground', 'png/things']) for (const f of fs.readdirSync(path.join(HERE, d))) if (!F[d + '/' + f]) { fs.unlinkSync(path.join(HERE, d, f)); console.log('gone  ' + d + '/' + f); }
  console.log(check ? (bad ? bad + ' differ' : 'PASS  ' + n + ' files are as built') : n + ' files written'); process.exitCode = bad ? 1 : 0; }
