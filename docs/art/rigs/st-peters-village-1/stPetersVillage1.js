/* St Peters village 1: the loader. One global, StPetersVillage1, for a page, an embedded engine or Node.
   Load first, in this order: WeatherSky, CoastalPass, NmcSetPieces, NmcStores, the shore kit's scripts (nmc-shore-kit/lib/host.cjs lists
   them) and island-yard-kit/islandYardPieces.js; then parts/common, houses, addons, buildings, square, yards; then this file. In Node,
   require('./stPetersVillage1.js') does all of it.
     StPetersVillage1.pieces                   every piece's name
     StPetersVillage1.info(name)               label, footprint in metres [e0, e1, n0, n1], doors, smoke, lamps
     StPetersVillage1.render(name, cell, o)    { w, h, px, py, rgba } at the bake sky; cell 4 shows the front
     StPetersVillage1.houses, .overlays        the dials and dressings the house rig draws (Node only: lib/draw.cjs houseX, dress) */
(function (root) {
  'use strict';
  const node = typeof module === 'object' && module.exports && typeof require === 'function';
  const make = (g, draw) => { const V = g.SPV; if (!V) throw new Error('stPetersVillage1.js: load parts/*.js first'); return { version: V.version, pieces: V.pieces.slice(), info: (n) => { if (!V.pieces.includes(n)) throw new Error('no piece ' + n); return Object.assign({}, V.info(n)); }, houses: V.houses, overlays: V.dress,
    render: draw || ((n, cell, o) => { const NS = g.NmcStores, fr = NS.frame(n, (8 - (cell == null ? 4 : cell)) % 8, o || {}); fr.flatLight = true; return { w: fr.W, h: fr.H, px: fr.C.ox, py: fr.C.oy, rgba: NS.relight(fr, g.WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 }), { lit: 0, need: 0 }) }; }) }; };
  if (node) { const H = require('./lib/host.cjs'), D = require('./lib/draw.cjs'); module.exports = root.StPetersVillage1 = make(H.yard(), (n, cell, o) => D.piece(n, o, cell)); } else root.StPetersVillage1 = make(root);
})(typeof globalThis !== 'undefined' ? globalThis : this);
