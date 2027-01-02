/* THE YARD'S TOOLS IN THE HAND, for character rig 13 (globalThis.YardTools).

   The axe, the long bar and the scythe of rig13/Art/yardProps.js, face for face and colour for colour, behind the held-prop
   contract tavernProps.js has (held: variants, faces, mats, grip, keyline, pose, lines, edge, anchors), so that the game's held
   mesh bake can take them. Nothing is drawn again here: yardProps.js stays the one place where a tool's shape is written.
   The clips that hold them (characterIsoRig13.yard.js, characterIsoRig13.mill.js) give place and attitude for every frame.
   LOAD ORDER: after yardProps.js. */
(function (root) {
  'use strict';
  const P = root.YardProps;
  if (!P) throw new Error('yardTools.js: load rig13/Art/yardProps.js first');
  const VERSION = '1.0.0', ORDER = ['axe', 'bar', 'scythe'], EDGE = 0.12;
  const need = (v) => { if (!ORDER.includes(v)) throw new Error('YardTools: unknown piece ' + v); return P.build(v, {}); };
  const matsOf = (v) => { const built = need(v), used = {}; for (const f of built.faces) used[f.mat] = built.mats[f.mat]; return used; };
  const MATS = Object.assign({}, ...ORDER.map(matsOf));
  const held = {
    edge: EDGE, variants: ORDER.slice(),
    faces: (v) => need(v).faces, mats: (v) => matsOf(v), grip: (v) => { need(v); return [0, 0, 0]; },
    keyline: (v) => { need(v); return false; },
    pose: (v) => { need(v); return 'held: the piece\'s own frame; the clip gives its place and attitude per frame'; },
    lines: (v) => { need(v); return { ramps: [], lines: [] }; },
    anchors: (v) => { need(v); return {}; },
  };
  root.YardTools = { VERSION, MATS, ORDER, held };
})(typeof globalThis !== 'undefined' ? globalThis : window);
