/* Nine Mile Creek, main street: five shop fronts for the shop kit, as PRESETS of the shop kit's own rigs.

   Load after shopfrontRig.js (and shopBuildingRig.js / shopInteriorRig.js when the rooms are wanted). Nothing in the shop kit's
   files is changed: this file only adds named presets to Shopfront.PRESETS, so a front here is drawn by the same model, camera,
   tones and footprint rules as the general store or the tavern, and its room registers under it by the kit's own contract.

   The street, west to east (the order they were asked for):
     nmcChandlery   ship chandler and tackle shop (the rod counter moves here)
     nmcTideTable   restaurant and bar, The Tide Table
     nmcGrocer      grocer
     nmcHardware    hardware shop
     nmcPostOffice  post office
   Every name board is blank: the game letters it. No stall, patio, sandwich board or side loading door: the fronts stand
   shoulder to shoulder on a street, and the pavement belongs to the scene.

   Exposes globalThis.NmcMainStreetShops = { VERSION, ORDER, PRESETS, LABELS }. */
(function (root) {
  const SF = root.Shopfront; if (!SF || !SF.PRESETS) throw new Error('nmcMainStreetShops.js: load shopfrontRig.js first');
  // what every front on the street shares: a street frontage, a blank board, living quarters above
  const STREET = { fascia: true, bracket: false, sign: 'board', flat: true, stall: false, patio: false, sandwich: false, load: false, scale: false, planters: false };
  const PRESETS = {
    nmcChandlery:  Object.assign({}, STREET, { type: 'chandlery',    size: 0.45, shape: 'gable',      pitch: 0.95, siding: 'clapboard',   body: 'blue',   roof: 'asphaltGrey',  storefront: 'plate', windows: 'sixOverSix', awning: 'none',     signTone: 'white', stacks: 0, weather: 0.30 }),
    nmcTideTable:  Object.assign({}, STREET, { type: 'restaurant',   size: 0.45, shape: 'gambrel',    pitch: 0.85, siding: 'clapboard',   body: 'white',  roof: 'asphaltBrown', storefront: 'bay',   windows: 'twoOverTwo', awning: 'none',     signTone: 'red',   stacks: 1, weather: 0.22 }),
    nmcGrocer:     Object.assign({}, STREET, { type: 'generalStore', size: 0.35, shape: 'falseFront', pitch: 0.62, siding: 'clapboard',   body: 'cream',  roof: 'asphaltGrey',  storefront: 'plate', windows: 'twoOverTwo', awning: 'straight', awnCols: 'greenCream', signTone: 'sage', stacks: 0, weather: 0.24 }),
    nmcHardware:   Object.assign({}, STREET, { type: 'generalStore', size: 0.60, shape: 'gable',      pitch: 0.55, siding: 'boardBatten', body: 'red',    roof: 'metalSeam',    storefront: 'smallPane', windows: 'oneOverOne', awning: 'none', signTone: 'cream', stacks: 0, weather: 0.34 }),
    nmcPostOffice: Object.assign({}, STREET, { type: 'postOffice',   size: 0.30, shape: 'falseFront', pitch: 0.60, siding: 'shingle',     body: 'greyShingle', roof: 'asphaltGrey', storefront: 'narrow', windows: 'sixOverSix', awning: 'none', signTone: 'blue', stacks: 0, weather: 0.20 }),
  };
  const LABELS = { nmcChandlery: 'Ship chandler and tackle shop', nmcTideTable: 'Restaurant and bar (The Tide Table)', nmcGrocer: 'Grocer', nmcHardware: 'Hardware shop', nmcPostOffice: 'Post office' };
  for (const k of Object.keys(PRESETS)) { if (SF.PRESETS[k]) throw new Error('nmcMainStreetShops.js: the shop kit already has a preset called ' + k); SF.PRESETS[k] = PRESETS[k]; }
  for (const R of [root.ShopBuilding, root.ShopInterior]) if (R && R.PRESETS) for (const k of Object.keys(PRESETS)) if (!R.PRESETS[k]) R.PRESETS[k] = { type: PRESETS[k].type, size: PRESETS[k].size };
  root.NmcMainStreetShops = { VERSION: '1.0', ORDER: Object.keys(PRESETS), PRESETS, LABELS };
})(typeof globalThis !== 'undefined' ? globalThis : window);
