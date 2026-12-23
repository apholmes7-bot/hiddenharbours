/* St Peters village 1, houses.js: the houses, as dials on the house rig (houseIsoRig.js draws every one of them), and what this kit
   lays on each before it is lit. Nothing here changes the shape, colour, footprint or door wall of a house that stands today. */
(function (root) {
  'use strict';
  const V = root.SPV, { box, F, stick, cyl } = root.NmcStores.lib, H = V.houses;
  /* THE ONE-MAN HOUSE (Basil Samson, boat man). A gambrel: no other roof like it on the island. The size dial is the white gable's, so
     the footprint (6.84 x 8.47 m) and the door (the middle of the south gable) are the ones his rooms are already built to. */
  H.basilGambrel = { label: 'Basil Samson’s gambrel', who: 'Basil Samson, who mends boats and lives alone', cell: 4, isNew: true, replaces: 'the white gable’s picture on the tavern street',
    opts: { era: 'plain', shape: 'gambrel', siding: 'shingle', body: 'greyShingle', roof: 'asphaltBrown', size: 0.35, windows: 'twoOverTwo', winDensity: 0.4, attic: 'gable', porch: 'front', dormers: 0, chimneys: 0, stovepipe: true, roofPatches: 4, bay: false, shutters: 'none', doorPaint: 'blue', weather: 0.75 },
    add(C) { // a boat's nameboard over the porch steps, its letters gone; an oar laid along the porch eave; a net and two floats hung from the rail
      const n = -5.99, z = 3.98; box(C, -1.5, 1.5, n + 0.005, n + 0.1, z, z + 0.36, 'spGreen', { b: -1, topB: 1 }); cyl(C, 1.55, -1.1, 0.15, 5.6, 8.15, 8, 'spIron'); cyl(C, 1.55, -1.1, 0.25, 8.2, 8.32, 8, 'spIron', { topB: 1 }); box(C, 1.25, 1.85, -1.42, -0.78, 6.3, 6.75, 'spTin'); F(C, [[-1.5, n, z], [1.5, n, z], [1.62, n, z + 0.16], [1.5, n, z + 0.36], [-1.5, n, z + 0.36], [-1.62, n, z + 0.16]], 'spGreen'); F(C, [[-1.42, n - 0.02, z + 0.05], [1.42, n - 0.02, z + 0.05], [1.42, n - 0.02, z + 0.1], [-1.42, n - 0.02, z + 0.1]], 'spBrass'); F(C, [[-1.42, n - 0.02, z + 0.26], [1.42, n - 0.02, z + 0.26], [1.42, n - 0.02, z + 0.31], [-1.42, n - 0.02, z + 0.31]], 'spBrass');
      for (let k = 0; k < 6; k++) box(C, -0.95 + k * 0.34, -0.79 + k * 0.34, n - 0.04, n - 0.02, z + 0.13, z + 0.23, 'spTrim');
      for (const [e, m] of [[1.6, 'prodO'], [1.95, 'spTrim'], [2.3, 'spRed']]) cyl(C, e, -5.93, 0.13, 0.62, 0.92, 7, m); } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
