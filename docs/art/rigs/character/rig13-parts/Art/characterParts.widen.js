/* Hidden Harbours: PEOPLE FROM PARTS: the hooks.
   Rig 13's files are not edited. widen(text) takes the text of characterIsoRig13.js and returns the same text with named hooks let in, the way
   the bake already widens an export literal in memory. With no person from parts in play every hook is asleep and the rig draws exactly what it
   drew (check `rig asleep`). Every anchor must stand in the text exactly once; if the rig moves one, this throws and says which. */
(function (root) {
  'use strict';
  const HOOKS = [
    ['one hook object', "(function (root) {\n  'use strict';", "(function (root) {\n  'use strict'; let PH=null;"],
    ['a garment put together from pieces', 'function garmentOf(b){ const G=', 'function garmentOf(b){ if(b && b.gm) return b.gm; const G='],
    ['a hairline by zones: where', 'function hairBound(HL, side, y){ if(!HL || HL.horseshoe) return null;', 'function hairBound(HL, side, y){ if(HL && HL.zones) return PH.hairBound(HL, side, y); if(!HL || HL.horseshoe) return null;'],
    ['a hairline by zones: inside', 'function inHair(HL, side, y, zc){ if(!HL) return false;', 'function inHair(HL, side, y, zc){ if(HL && HL.zones) return PH.inHair(HL, side, y, zc); if(!HL) return false;'],
    ['a hairline by zones: made', 'HL = underHat(hairlineOf(HSt, fringeZ, EA), b.hat);', 'HL = b.parts ? PH.hairline(b, { fringeZ, EA, fEdge, fz }) : underHat(hairlineOf(HSt, fringeZ, EA), b.hat);'],
    ['the nose', 'const nz0=fz(1.226), nz1=fz(1.284), nwd=0.024*D.headK, nb=[[-nwd,nz1],[nwd,nz1],[nwd,nz0],[-nwd,nz0]].map(([x,z])=>[x,yFb(z),z]), tip=[0,yFb(fz(1.24))+0.040,fz(1.236)];',
      'const NZ=b.parts ? PH.nose(b) : null, nz0=fz(NZ?NZ.low:1.226), nz1=fz(NZ?NZ.high:1.284), nwd=0.024*D.headK*(NZ?NZ.wide:1), nwt=nwd*(NZ?NZ.bridge:1), nb=[[-nwt,nz1],[nwt,nz1],[nwd,nz0],[-nwd,nz0]].map(([x,z])=>[x,yFb(z),z]), tip=[0,yFb(fz(NZ?NZ.tip+0.004:1.24))+(NZ?NZ.out:0.040),fz(NZ?NZ.tip:1.236)];'],
    ['the hair', 'if(ST) ST({ b, D, HAT,', '(b.parts ? PH.hair : ST || (()=>{}))({ cutPoly, hatOver, solidFace, b, D, HAT,'],
    ['clothes, on the body', '    /* ---------------- arms: canonical z along each bone, radii by rL ---------------- */',
      "    if(b.parts) PH.body({ b, D, GM, F, put, same, loft, oct, hex, tr, zm, wF, fyC, kyB, kA, chestQ, onChest, backQ, rowB, band1, ringT, zInv, skAt, cen, TD, TW, PL, SP, CH, BL, HD, NK, nw, ix, RS });\n    /* ---------------- arms: canonical z along each bone, radii by rL ---------------- */"],
    ['clothes, on the arms', "      loft('hand_'+s,[ { pts:rect(x,-0.020*rH,", "      if(b.parts) PH.arm({ b, D, GM, F, put, same, loft, hex, s, g, x, U, E, Hh, H, aZ, rA, rH, RS, dR, aB, aE, aF, aW });\n      loft('hand_'+s,[ { pts:rect(x,-0.020*rH,"],
    ['clothes, on the legs', '    /* ---------------- the head: canonical head z (1.135 chin .. 1.522 cap) mapped about the eye line ---------------- */',
      '    if(b.parts) PH.leg({ b, D, GM, F, put, same, loft, hex, hexE, extrudeX, lZ, rC, rG, fk, SI, R1, FT, bt, RS });\n    /* ---------------- the head: canonical head z (1.135 chin .. 1.522 cap) mapped about the eye line ---------------- */'],
    ['the height a hat sits at', 'HAT0=HATS[b.hat]||null', 'HAT0=(b.parts && PH.hatRows[b.hat])||HATS[b.hat]||null'],
    ['hats', "        if(b.hat==='tophat'){ const A1=O8(z0+0.034,0)", "        if(b.parts && PH.hats[b.hat]) PH.hats[b.hat]({ b, D, HAT, F, hm, e, zb, z0, zTop, P, O8, wall, wallB, lid, brim, dome, crown, quad, ringV, lowZ, put, same, HD, cen, oct, hz, hwAt, fAt, kAt, cAt, frus, lock, curl, HB });\n        else if(b.hat==='tophat'){ const A1=O8(z0+0.034,0)"],
    ["the sou'wester", "else if(b.hat==='souwester'){ const A=shellB", "else if(b.hat==='souwester' && !(b.parts && PH.hats.souwester)){ const A=shellB"],
    ['the hood', "      else if(b.hat==='hood'){ const Z=", "      else if(b.hat==='hood' && b.parts && PH.hats.hood) PH.hats.hood({ b, D, F, put, same, HD, NK, CH, cen, oct, hz, hwAt, fAt, zm, ringT, nw });\n      else if(b.hat==='hood'){ const Z="],
    ['brows', "const BR={ flat:[], up:[[1,2,1,1,'brow']], knit:[[1,1,1,1,'brow']] };", "const BR=b.parts ? PH.brows(b) : { flat:[], up:[[1,2,1,1,'brow']], knit:[[1,1,1,1,'brow']] };"],
    ['the mouth at rest', "mouth('mouth.flat', [0], 'lip'); mouth('mouth.open', [0], 'mouth');", "if(b.parts) PH.mouth(b, { mouth, markAt, seenB, rowPx, ROLES, diagS, MH }); else mouth('mouth.flat', [0], 'lip'); mouth('mouth.open', [0], 'mouth');"],
    ['on the face', '    /* 10.0: the head was built at pass 9\'s size; scale it about the head bone to kH (the face marks were laid at 1/kH, so they land on 1 px) */',
      '    if(b.parts) PH.face({ b, D, F, FG, put, same, HD, markAt, seenAt, seenB, rowPx, sideDy, sideS, diagS, diagUp, ROLES, EH, ESP, MH, ROWP });\n    /* 10.0: the head was built at pass 9\'s size; scale it about the head bone to kH (the face marks were laid at 1/kH, so they land on 1 px) */'],
    ['the workings, handed out', '  const API = {\n', '  const API = {\n    workings:{ meshOf, skeletonOf, makeMats, HAIR13, HAIRLINES, HAIR_T, hairlineOf, footOf, FOOTWEAR, FOOT_RAMPS, hex2, mixHex, INK, BOOT, T5, T6, cache:_cache, hook:(h)=>{ PH=h; } },\n']
  ];
  function widen(text) {
    text = text.replace(/\r\n/g, '\n');
    for (const [name, a, b] of HOOKS) {
      const n = text.split(a).length - 1;
      if (n !== 1) throw new Error('rig 13 moved under the parts: the hook "' + name + '" finds its place ' + n + ' times, not once');
      text = text.replace(a, () => b);
    }
    return text;
  }
  root.CharacterPartsWiden = { widen, hooks: HOOKS.map(h => h[0]) };
})(typeof globalThis !== 'undefined' ? globalThis : window);
