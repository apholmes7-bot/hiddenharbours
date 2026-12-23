/* THE COLOUR CARD of the nine: five tones an animal (0 darkest to 4 lightest), and its mark colours.  One place; every
   picture, the held meshes and colour-card.json read it.  The storage pictures that come later follow it too.
   from: the rig ramp each one started from.   Exposes globalThis.SeaLifeColours. */
(function (root) {
  'use strict';
  const CARD = {
    lobster: { name: 'American lobster', file: 'lobster',
      ramps: { shell: ['#1f2410', '#2f3719', '#454e24', '#5a6430', '#717b3d'], claw: ['#22280f', '#3c451e', '#5b6830', '#87934c', '#a3ab6e'], leg: ['#1f2410', '#2f3719', '#454836', '#565a3c', '#6e6f48'], feeler: ['#4a3f22', '#4a3f22', '#5b4f2d', '#5b4f2d', '#6c5f39'] },
      marks: { eye: '#14130c', belly: '#5f6440', joint: '#5b4f2d', clawEdge: '#a3ab6e' },
      cooked: { shell: ['#5c150e', '#8f2519', '#c33a29', '#e5604a', '#eb8372'], claw: ['#651710', '#9a2b1d', '#d04434', '#f06e55', '#f38e7a'], joint: ['#a85c22', '#a85c22', '#e08a3e', '#f4ab62', '#f6bd85'] },
      from: 'crustaceanRig2.js LIVE (shell 0, 2 to 4 as they are; tone 1 a step darker, claw tones 2 to 4 lighter); feelers new, olive brown in place of rust' },
    crab: { name: 'Rock crab', file: 'rock_crab',
      ramps: { shell: ['#452419', '#693725', '#8a4a2f', '#a45d3d', '#c08763'], claw: ['#452419', '#693725', '#955237', '#b36d4b', '#cb9672'], leg: ['#452419', '#693725', '#7a412b', '#8f5136', '#a45d3d'], feeler: ['#46231a', '#46231a', '#6c3527', '#6c3527', '#8f4a33'] },
      marks: { eye: '#1c100c', belly: '#c9a987', tooth: '#cb9672', clawTip: '#3a2019' },
      from: 'crustaceanRig2.js P1.crab, less red and a little darker: brick brown, not salmon' },
    greencrab: { name: 'Green crab', file: 'green_crab',
      ramps: { shell: ['#14210e', '#223618', '#35522a', '#4a6d35', '#66874a'], claw: ['#14210e', '#223618', '#3d5d2f', '#547a3d', '#74935a'], leg: ['#14210e', '#223618', '#35522a', '#4a6d35', '#66874a'], feeler: ['#14210e', '#14210e', '#223618', '#223618', '#35522a'] },
      marks: { eye: '#0e150a', belly: '#7d8a4c', patch: '#9a9c55', tooth: '#66874a' },
      from: 'coastSpeciesRig.js GREEN, tones 2 to 4 a little lighter so that it reads on mud; the yellow mottle is now one pale patch' },
    clam: { name: 'Soft-shell clam', file: 'soft_shell_clam', ramps: { shell: ['#6f6d66', '#928f86', '#bcb9ae', '#dad8cd', '#f0eee6'] }, marks: { edge: '#7c7a72', siphon: '#6d5f50', siphonLight: '#8d7c68', tip: '#40362d' },
      from: 'shellfishRig2.js PAL.clam was tan: now chalk white with a grey edge' },
    mussel: { name: 'Blue mussel', file: 'blue_mussel', ramps: { shell: ['#10151a', '#1c2331', '#2b3449', '#454e6e', '#8d8fb4'] }, marks: { light: '#8d8fb4', beak: '#5a5570', open: '#d8a868' },
      from: 'shellfishRig2.js PAL.mussel, its light turned from sea green to violet' },
    oyster: { name: 'American oyster', file: 'american_oyster', ramps: { shell: ['#54493c', '#77705f', '#9d988a', '#bfbbae', '#e0dccf'] }, marks: { edge: '#6b5640', frill: '#e0dccf' },
      from: 'shellfishRig2.js PAL.oyster, lighter and greyer, its darkest tone brown for the edge' },
    scallop: { name: 'Sea scallop', file: 'sea_scallop', ramps: { shell: ['#5e2f24', '#83463a', '#a8634f', '#c48670', '#dcab95'] }, marks: { under: '#efe9dc', underShade: '#cfc8b8', edge: '#efe9dc' },
      from: 'shellfishRig2.js PAL.scallop, redder brown; the under valve white' },
    quahog: { name: 'Northern quahog', file: 'northern_quahog', ramps: { shell: ['#504940', '#6d655a', '#8e8577', '#aea594', '#cbc3b2'] }, marks: { ring: '#6d655a', lip: '#6c5070' },
      from: 'coastSpeciesRig.js SHELLS.quahog, browner and a step darker; violet only as a lip on the plate' },
    surfclam: { name: 'Atlantic surf clam', file: 'atlantic_surf_clam', ramps: { shell: ['#7a6040', '#a88d5c', '#d2bd86', '#e8d9a8', '#f6ecc8'] }, marks: { edge: '#6e5030' },
      from: 'coastSpeciesRig.js SHELLS.surfclam, a clearer cream yellow, the skin at its edge brown' },
  };
  // ---- in the water: the warmth taken out, light and dark kept apart, then drawn at one alpha over the sea ----------------
  const WATER = { alpha: 210, grey: 0.30, tint: [0.80, 1.00, 1.04], stretch: 1.12, pivot: 62, sea: [['0 to 0.5 m', '#8ea59c'], ['to 1.3 m', '#61817b'], ['to 2.1 m', '#406160'], ['to 2.8 m', '#27454e']] };
  const rgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
  const hex = (c) => '#' + c.map((v) => Math.max(0, Math.min(255, Math.round(v))).toString(16).padStart(2, '0')).join('');
  function inWater(h) { const c = rgb(h), l = 0.30 * c[0] + 0.59 * c[1] + 0.11 * c[2];
    return hex(c.map((v, i) => { const g = (v + (l - v) * WATER.grey) * WATER.tint[i]; return WATER.pivot + (g - WATER.pivot) * WATER.stretch; })); }
  for (const k in CARD) { const C = CARD[k]; C.water = {}; for (const m in C.ramps) C.water[m] = C.ramps[m].map(inWater); C.waterMarks = {}; for (const m in C.marks) C.waterMarks[m] = inWater(C.marks[m]); }
  root.SeaLifeColours = { CARD, WATER, rgb, hex, inWater };
})(typeof globalThis !== 'undefined' ? globalThis : this);
