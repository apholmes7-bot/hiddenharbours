#!/usr/bin/env node
// The six moments, each in the player's own window: 25 x 14 m, 800 x 448 px, one pixel for one pixel. Judging pictures only.
//   node scenes/key-scenes.mjs            all, into proofs/
//   node scenes/key-scenes.mjs pool       one
import fs from 'node:fs'; import path from 'node:path'; import { KIT } from '../checks/draw.mjs'; import { Stage, rig } from './stage.mjs'; import { putDory, oars, seat, lie } from './world.mjs';
const W = 800, H = 448, OUT = path.join(KIT, 'proofs');
const Y78 = () => rig('superyacht78IsoRig', 'Superyacht78Iso'), LAUNCH = () => rig('tenderLaunchIsoRig', 'TenderLaunchIso');
const wake = (st, list) => st.foam(list);
export const SCENES = {
  pool: { title: 'the pool at noon', make() { const st = new Stage(W, H, 1040, 396), y = st.craft(Y78(), { dir: 6 }), p = (who, clip, cell, f, at, b) => st.person(who, clip, cell, f, y.to(at), b), s = (id, who, clip, f, o) => seat(st, y, 2, id, who, clip, f, o);
    p('celeste_bernard', 'swim', 6, 2, [0.5, -25.9, 6.72]); p('sam_landry', 'tread', 5, 2, [-1.3, -23.9, 6.2]); lie(st, y, 2, 'lie_115', 'dan_peters', 0); lie(st, y, 2, 'lie_113', 'rose_macisaac', 2); p('lucie_landry', 'walk', 1, 3, [2.95, -30.6, 6.8]);
    s('seat_138', 'mara_fenwick', 'talkSeated', 1); s('seat_140', 'leo_arsenault', 'drinkSeated', 2); p('marie_gallant', 'lookSea', 6, 0, [-3.6, -20.6, 9.7]); st.sea(); return { st }; } },
  tender: { title: 'the launch leaves her door', make() { const st = new Stage(W, H, -110, 160), R = Y78(), y = st.craft(R, { dir: 2, state: { tenderDoor: 1 } }), g = R.walk().anchors.garage, o = y.to(g.out), t = st.craft(LAUNCH(), { dir: 2, x: o[0] + 0.4, y: o[1] - 1.7, state: { roof: 0 } }), T = LAUNCH().walk().anchors;
    st.person('paul_landry', 'pointWay', 4, 1, y.to([-5.72, -18.6, 6.8])); st.person('dougie_macneil', 'idle', 6, 1, t.to([T.pilot.x, T.pilot.y, T.pilot.z])); st.person('marie_gallant', 'talkSeated', 4, 1, t.to([-0.62, -1.3, 0.52]), .6); st.person('leo_arsenault', 'wave', 4, 2, t.to([0, -3.1, 0.52])); st.sea(); return { st }; } },
  dinner: { title: 'dinner on the after deck', make() { const st = new Stage(W, H, 780, 452), y = st.craft(Y78(), { dir: 6, night: true, cut: 'bridge' }), s = (id, who, clip, f, o) => seat(st, y, 2, id, who, clip, f, o), p = (who, clip, cell, f, at, b) => st.person(who, clip, cell, f, y.to(at), b);
    s('seat_153', 'marie_gallant', 'talkSeated', 1); s('seat_155', 'paul_landry', 'laughSeated', 1); s('seat_157', 'mara_fenwick', 'drinkSeated', 2); s('seat_154', 'leo_arsenault', 'drinkSeated', 1); s('seat_156', 'rose_macisaac', 'talkSeated', 2); s('seat_160', 'sam_landry', 'listenNodSeated', 2); p('lucie_landry', 'walk', 3, 3, [2.75, -12.2, 12.6]); p('celeste_bernard', 'lookSea', 6, 0, [-3.0, -17.9, 12.6]); s('seat_137', 'dan_peters', 'talkSeated', 1); s('seat_140', 'yvette_doiron', 'talkSeated', 3);
    st.sea(); st.dusk({ grade: [.58, .60, .78] }); return { st, night: true }; } },
};
if (process.argv[1] && path.basename(process.argv[1]) === 'key-scenes.mjs') { fs.mkdirSync(OUT, { recursive: true }); const pick = process.argv.slice(2); for (const k of Object.keys(SCENES)) if (!pick.length || pick.includes(k)) { const r = SCENES[k].make(); r.st.im.png(path.join(OUT, 'scene-' + k + '.png')); console.log('scene-' + k + '.png', r.night ? JSON.stringify(r.st.pools(0, 0, W, H)) : ''); } }
