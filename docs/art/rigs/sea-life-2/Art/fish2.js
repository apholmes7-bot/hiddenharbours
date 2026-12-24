/* THE SMALL FISH, AND TWO MARKS.  Loads after finfishRig1.js; the shapes, poses, cells and pivots are that rig's own.  Only colours change:
     herring, smelt   under water they take the water's own tones; the one pale flash comes as they turn, two pixels, one frame each way
     tomcod, cunner   paler out of the water, so they stand off a brown deck
     bass             the back a step from the side, not a dark saddle, wet and dry
     haddock          the mark behind the gill a soft smudge, between the back and the side
   Fish2.detail(dir, opts) -> { rgba }, Fish2.held(species) -> the mesh in the hand, Fish2.LIST.   Exposes globalThis.Fish2. */
(function (root) {
  'use strict';
  const X = root.Finfish1, K = root.SeaLifeColours, FLASH = '#c9dcdc', GLINT = '#e4e6d8';
  const CHANGE = {
    herring: { wet: { back: '#3d6877', side: '#86a9ae', belly: '#9dbcbd', fin: '#6d949c', spot: '#3d6877', line: '#86a9ae' } },
    smelt: { wet: { back: '#476a5f', side: '#8fae9f', belly: '#a6c0b1', fin: '#76988a', spot: '#476a5f', line: '#9ab7a8' } },
    tomcod: { col: { back: '#92814f', side: '#c6b783', belly: '#e0d6ae', fin: '#8c7a4a', spot: '#998753', line: '#d2c593', gill: '#a39159' } },
    cunner: { col: { back: '#93693f', side: '#c6925f', belly: '#dfbd93', fin: '#a37347', pec: '#d6a878', spot: '#a57445', line: '#c6925f', gill: '#a57445' } },
    bass: { col: { back: '#7a8b80', side: '#b4c0ba', fin: '#5d6d65', spot: '#56665e', line: '#56665e' }, wet: { back: '#6c816f', side: '#bccabd', belly: '#d3ddd2', fin: '#64745f', spot: '#5a6f5a', line: '#5a6f5a' } },
    haddock: { col: { spot: '#76737f', line: '#6a6775' }, wet: { spot: '#8f8798', line: '#857c8f' } },
  };
  const PART = { herring: ['wet'], smelt: ['wet'], tomcod: ['dry'], cunner: ['dry'], bass: ['wet', 'dry'], haddock: ['wet', 'dry'] };
  // the rig's own ramp: two steps down, the base, two steps up
  const c8 = (v) => Math.max(0, Math.min(255, Math.round(v))), ramp = (h, k) => { const c = K.rgb(h), dn = (f) => K.hex([c[0] * (1 - f * k), c[1] * (1 - f * k * 0.93), c[2] * (1 - f * k * 0.82)].map(c8)), up = (f) => K.hex([c[0] + (255 - c[0]) * f * k, c[1] + (250 - c[1]) * f * k, c[2] + (235 - c[2]) * f * k * 0.9].map(c8)); return [dn(0.34), dn(0.17), h, up(0.12), up(0.24)]; };
  for (const sp in CHANGE) { const f = X.FISH[sp], Q = CHANGE[sp]; Object.assign(f.col, Q.col || {}); Object.assign(f.wet, Q.wet || {}); const C = Object.assign({}, f.col); C.pec = C.pec || C.fin; C.lip = C.lip || C.belly; C.barbel = C.barbel || C.belly;
    for (const m of Object.keys(f.mats)) { f.mats[m].ramp = ramp(C[m], m === 'belly' || m === 'line' ? 0.55 : m === 'spot' || m === 'mouth' ? 0.6 : 0.8);
      const w = f.wet[m] || (m === 'pec' ? f.wet.fin : m === 'gill' ? f.wet.back : m === 'mouth' ? f.wet.spot : m === 'barbel' || m === 'lip' ? f.wet.belly : C[m]); f.wets[m].ramp = ramp(w, m === 'side' || m === 'belly' || m === 'line' ? 0.34 : 0.30); }
    delete f.canon; }
  const swap = [['#f2f8f8', FLASH], ['#f4f4ea', GLINT]].map(([a, b]) => [K.rgb(a), K.rgb(b)]);
  function detail(dir, o) { const f = X.FISH[o.species], was = f.flash, st = o.anim || o.rest; let r; try { f.flash = was && st === 'turn'; r = X.detail(dir, o); } finally { f.flash = was; }
    for (let i = 0; i < r.rgba.length; i += 4) for (const [a, b] of swap) if (r.rgba[i + 3] && r.rgba[i] === a[0] && r.rgba[i + 1] === a[1] && r.rgba[i + 2] === a[2]) { r.rgba[i] = b[0]; r.rgba[i + 1] = b[1]; r.rgba[i + 2] = b[2]; break; }
    return r; }
  root.Fish2 = { LIST: Object.keys(CHANGE), CHANGE, PART, detail, held: (sp) => X.heldFaces(sp), FLASH };
})(typeof globalThis !== 'undefined' ? globalThis : this);