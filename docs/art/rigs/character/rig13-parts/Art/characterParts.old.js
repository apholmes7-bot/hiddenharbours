/* Hidden Harbours: PEOPLE FROM PARTS: what a look from before becomes.
   A saved recipe holds a preset and the rig's twenty fields; every one of its values has a place here, so no saved person is lost and no old id is retired.
   CharacterParts.fromRig(build) takes a rig 13 build (a preset key, or the fields) and gives the look in parts. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13, P = root.CharacterParts, T = root.CharacterPartsTables;
  /* a cut is its own front, sides and back, but for the few whose sides or front are another cut's */
  const CUT = {}; for (const k of C.OPTIONS.hairStyle) CUT[k] = { hairFront: T.HAIR_FRONT[k] ? k : 'crop', hairSides: T.HAIR_SIDES[k] ? k : 'crop', hairBack: T.HAIR_BACK[k] ? k : 'crop' };
  Object.assign(CUT.bun, { hairSides: 'long' }); Object.assign(CUT.ponytail, { hairSides: 'long' }); Object.assign(CUT.fade, { hairSides: 'buzz', hairBack: 'buzz' }); Object.assign(CUT.receding, { hairSides: 'crop', hairBack: 'crop' }); Object.assign(CUT.thin, { hairSides: 'crop', hairBack: 'crop' });
  Object.assign(CUT.pigtails, { hairFront: 'bun', hairSides: 'long' }); Object.assign(CUT.braids, { hairFront: 'long', hairSides: 'long' }); Object.assign(CUT.mullet, { hairSides: 'crop' }); Object.assign(CUT.bald, { hairSides: 'crop', hairBack: 'crop' });
  /* the rig's garments that the creator does not offer, kept so that nothing old is lost: a gown, and what is worn in the water */
  for (const k of ['gown', 'wetsuit', 'trunks', 'briefs', 'swimsuit', 'bikini']) T.TOPS[k] = { label: C.GARMENTS[k].label, gm: C.GARMENTS[k], size: 'yes', whole: true, noOuter: true, kept: true };
  /* a garment is a top, an outer layer and a bottom. `c` says whose colour each takes: the garment's outfit, shirt or trim colour */
  const legs = 'outfit', G = {
    tee: { top: 'tee' }, longsleeve: { top: 'longsleeve' }, workshirt: { top: 'workshirt' }, sweater: { top: 'sweater' }, breton: { top: 'breton' }, hoodie: { top: 'hoodie' }, singlet: { top: 'singlet' }, vest: { top: 'longsleeve', outer: 'vest' }, cardigan: { top: 'longsleeve', outer: 'cardigan' }, peacoat: { top: 'longsleeve', outer: 'peacoat' },
    apron: { top: 'tee', outer: 'apron', footwear: 'rubber' }, lifevest: { top: 'tee', outer: 'lifevest' }, overalls: { top: 'tee', bottom: 'overalls', footwear: 'rubber' }, oilskins: { top: 'longsleeve', outer: 'oilskin', bottom: 'biboils', footwear: 'rubber' }, skirt: { top: 'longsleeve', outer: 'shawl', bottom: 'skirt', footwear: 'shoes' },
    suit: { top: 'buttoned', outer: 'blazer', neckwear: 'tie', footwear: 'shoes' }, tux: { top: 'buttoned', outer: 'blazer', neckwear: 'bowtie', footwear: 'shoes' }, dress: { top: 'dress' }, gown: { top: 'gown' }, waders: { top: 'longsleeve', bottom: 'waders' }, coveralls: { top: 'coveralls' }, greatcoat: { top: 'longsleeve', outer: 'woolcoat', neckwear: 'scarf' },
    wetsuit: { top: 'wetsuit' }, sundress: { top: 'sundress' }, pinafore: { top: 'longsleeve', bottom: 'pinafore', footwear: 'shoes' }, trunks: { top: 'trunks' }, briefs: { top: 'briefs' }, swimsuit: { top: 'swimsuit' }, bikini: { top: 'bikini' },
    parka: { top: 'longsleeve', outer: 'parka', hat: 'hood' }, floater: { top: 'longsleeve', outer: 'floater' } };
  for (const k of ['slicker', 'mac', 'slicker_belt', 'slicker_yoke', 'slicker_cross', 'slicker_vent']) G[k] = { top: 'longsleeve', outer: 'raincoat', footwear: 'rubber' };
  const has = (field, k, d) => T.optionsOf(field, true).indexOf(k) >= 0 ? k : d;
  function fromRig(build) { const b = typeof build === 'string' ? C.BUILDS[build] : build, g = G[b.garment], Gm = C.GARMENTS[b.garment], L = {}, whole = T.TOPS[g.top] && T.TOPS[g.top].whole;
    for (const f of ['sex', 'frame', 'height', 'weight', 'head', 'skin', 'eyeShape', 'beard', 'hat']) if (b[f] != null) L[f] = b[f]; L.age = b.age === 'child' ? 'youth' : b.age; L.skin = String(b.skin).replace(/_light$/, ''); L.eyeCol = b.eyes; L.hairCol = String(b.hair).replace(/_g[12]$/, '');
    for (const f of ['headSize', 'stance', 'eyeHeight', 'eyeSpacing', 'mouthHeight']) if (b[f] != null) L[f] = b[f]; Object.assign(L, CUT[b.hairStyle], g); if (Gm.top && b.bottom && b.bottom !== 'trousers') L.bottom = b.bottom; if (!L.bottom) L.bottom = 'trousers';
    L.topCol = b.shirt; L.bottomCol = b.outfit; L.outerCol = b.outfit; L.hatCol = b.hatCol; L.trimCol = b.apronCol; L.knitCol = has('knitCol', b.apronCol, 'rust'); if (b.footwear && b.footwear !== 'auto') L.footwear = b.footwear; else if (!L.footwear) L.footwear = Gm.boot >= 0.20 ? 'rubber' : (whole && Gm.skirt) || Gm.boot <= 0.12 ? 'shoes' : 'work';
    for (const [f, d] of [['top', 'tee'], ['outer', 'none'], ['bottom', 'trousers'], ['neckwear', 'none']]) if (L[f] != null) L[f] = has(f, L[f], d); return P.fresh(L); }
  Object.assign(P, { fromRig, OLD: { CUT, GARMENT: G } });
})(typeof globalThis !== 'undefined' ? globalThis : window);
