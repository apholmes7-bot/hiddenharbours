'use strict';
/* The ships and boats of New Scotland as cells, through the city's harbour.cjs and each ship's own rig, unedited. harbour.cjs draws them; this adds the hulls and the paints. */
const H = require('./harbour.cjs'), path = require('path'), CF = 'cargo-fleet-1/hull-rigs/';
const hull = (file, g, draft, m, o) => ({ file: CF + file, g, draft, m, glass: true, o });
Object.assign(H.HULLS, { nferry: { file: path.join(__dirname, 'ferry/islandFerryIsoRig.js'), g: 'IslandFerryIso', draft: 2.5, m: [64.34, 15, 20], glass: true, o: { rampBow: 1, rampStern: 1, vehicles: 1 } },
  ncargo: hull('cargoShipIsoRig.js', 'CargoShipIso', 2.4, [108, 16.4, 27]), ncontainer: hull('containerCoasterIsoRig.js', 'ContainerCoasterIso', 2.13, [90, 14.2, 24]), npacket: hull('coastalPacketIsoRig.js', 'CoastalPacketIso', 1.9, [60, 10.4, 17]), nisland: hull('islandCoasterIsoRig.js', 'IslandCoasterIso', 1.1, [36, 7.6, 12]), nreefer: hull('reeferShipIsoRig.js', 'ReeferShipIso', 1.86, [74, 11.8, 20]) });
const B = { ferry_e: ['nferry', 6, 'coal-black', 'moored'], ferry_w: ['nferry', 2, 'coal-black', 'moored'], ferry_up_e: ['nferry', 6, 'coal-black', 'underway', { rampBow: 0, rampStern: 0 }], cargo_ship_w: ['ncargo', 2, undefined, 'moored'], container_w: ['ncontainer', 2, undefined, 'moored'], packet_dock_e: ['npacket', 6, undefined, 'dark'], islander_e: ['nisland', 6, undefined, 'moored'], reefer_w: ['nreefer', 2, undefined, 'moored'] };
Object.assign(H.BOATS, B); module.exports = { list: H.list, make: H.make, own: Object.keys(B) };
