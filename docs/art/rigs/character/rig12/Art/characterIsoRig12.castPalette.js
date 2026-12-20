// Cast palette extension for outfits carried forward from 10.3.
// Keep 12.4's deep, jet and stock builds intact. Only the copied outfits
// inherit these defaults, before any explicit clothing choices are applied.
(function (rig) {
  const skins = rig.palettes.SKINS, options = rig.OPTIONS.skin;
  const deep10 = ['#301c12','#45291a','#5e3a24','#7a4f31','#966843','#b08055'];
  if (skins.deep10 && skins.deep10.join() !== deep10.join())
    throw new Error('Conflicting deep10 skin ramp');
  skins.deep10 = deep10;
  if (options.indexOf('deep10') < 0) options.push('deep10');
  // 12.4 still ships the original black hair ramp alongside jet.
  rig.castPalette10 = { deckboss: { skin:'deep10', hair:'black' } };
})
