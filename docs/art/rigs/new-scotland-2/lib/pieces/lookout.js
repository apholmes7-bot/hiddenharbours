/* The look-out at the top of the tram: a brass telescope on an iron post, turned down to the harbour. Metres: e east, n north, z up; the origin is the post's foot. */
(function (root) {
  'use strict';
  const { box, stick, cyl } = root.NmcStores.lib, { def } = root.CityLandmarks.lib;
  def('n2_telescope', 'Look-out telescope', [-.8, .8, -.9, .7], function (C) {
    cyl(C, 0, 0, .34, 0, .14, 10, 'granS', { tag: 'post.foot' }); cyl(C, 0, 0, .2, .14, .26, 10, 'craneB', { tag: 'post.ring' }); cyl(C, 0, 0, .1, .26, 1.12, 8, 'craneB', { tag: 'post.leg' }); cyl(C, 0, 0, .17, 1.12, 1.2, 8, 'gilt', { tag: 'post.knob' });
    for (const e of [-.17, .17]) box(C, e - .035, e + .035, -.07, .07, 1.18, 1.52, 'craneB', { tag: 'post.fork' });
    /* the tube: thick towards the sea, thin at the eye */
    const at = (t) => [-.16 * t, -.78 * t, 1.44 - .2 * t]; stick(C, at(-.2), at(.72), .25, 'brass', { tag: 'tube' }); stick(C, at(.68), at(1), .33, 'gilt', { tag: 'tube.hood' }); stick(C, at(1), at(1.05), .2, 'iron', { tag: 'tube.glass' }); stick(C, at(-.62), at(-.18), .17, 'gilt', { tag: 'tube.eye' }); stick(C, at(-.72), at(-.6), .22, 'iron', { tag: 'tube.cup' });
    C.dims = { w: .7, d: 1.3, h: 1.75 }; });
})(typeof globalThis !== 'undefined' ? globalThis : window);
