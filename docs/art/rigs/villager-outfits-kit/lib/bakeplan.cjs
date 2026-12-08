'use strict';
/* bakeplan.cjs: how each designed outfit reaches the game through the editor's outfit bake (CharacterOutfits).
   The bake holds an outfit to its base preset's PERSON (CharacterOutfitsTests.EveryOutfit_AnswersItsFields_AndKeepsItsBasesBody:
   the fields in PERSON must answer as the base's do). So a designed outfit splits three ways:
     clothes   garment, bottom, hat and the clothes' colours (outfit, shirt, hatCol): baked into the outfit's own skin. A
               cast-only ramp (outfits.json "castRamps") is clothes too: the editor installs the same ramp into its own copy
               of the rig (CharacterOutfits.CastRamps), never into the rig file, and the contract marks it CastOnly
     recolour  a PERSON field that is a colour axis (hair, skin, eyes, and the trim colour apronCol): left as the base's in
               the bake, carried on the villager's build, and painted over the figure at run time (CastFigureColours)
     blocked   a PERSON field that is structure (shape, frame, ...) or a ramp neither the rig nor the cast ramps offer: not
               baked; the villager keeps the body they wear today and the check names why
   'bottom' left PERSON on 2026-12-08: the rig draws it as the lower garment of a top, the creator offers it with the garment
   and hat, and the clothing schema has a slot for it, so it is clothes. */
const PERSON = ['shape', 'age', 'height', 'weight', 'head', 'skin', 'hair', 'hairStyle', 'beard', 'eyes',
  'eyeShape', 'apronCol', 'sex', 'frame'];
const COLOUR_AXES = ['skin', 'hair', 'eyes', 'outfit', 'shirt', 'hatCol', 'apronCol'];

function plan(C, castRamps, p) {
  if (!p.outfit || p.outfit === 'current' || p.status === 'kept' || p.status === 'proposal') return null;
  const base = C.normBuild(p.base), clothes = [], recolour = [], blocked = [];
  const castRamp = (f, v) => (castRamps || []).some((r) => r.axis === f && r.key === v);
  for (const [f, v] of Object.entries(p.outfit)) {
    if (String(base[f]) === String(v)) continue;
    if (!castRamp(f, v) && !(Array.isArray(C.OPTIONS[f]) && C.OPTIONS[f].indexOf(v) >= 0)) { blocked.push('no ramp ' + f + ' ' + v); continue; }
    if (castRamp(f, v) && PERSON.indexOf(f) >= 0) { blocked.push('cast ramp on a person field ' + f + ' ' + v); continue; }
    if (PERSON.indexOf(f) < 0) clothes.push([f, v]);
    else if (COLOUR_AXES.indexOf(f) >= 0) recolour.push([f, v]);
    else blocked.push('changes ' + f);
  }
  return { key: p.key, bake: blocked.length === 0, clothes, recolour, blocked };
}

module.exports = { PERSON, COLOUR_AXES, plan };
