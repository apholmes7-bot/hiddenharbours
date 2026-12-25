'use strict';
/* houses.cjs: every kind of house in the four villages, and where each stands today (world units). */
const HOUSES = [
  // St Peters
  { key: 'sp_creamSaltbox', village: 'StPeters', fam: 'sp', of: 'creamSaltbox', cell: 4 }, { key: 'sp_redSaltbox', village: 'StPeters', fam: 'sp', of: 'redSaltbox', cell: 4 },
  { key: 'sp_sageCottage', village: 'StPeters', fam: 'sp', of: 'sageCottage', cell: 4 }, { key: 'sp_harbourGable', village: 'StPeters', fam: 'sp', of: 'harbourGable', cell: 2 },
  { key: 'sp_whiteFarmhouse', village: 'StPeters', fam: 'sp', of: 'whiteFarmhouse', cell: 4 }, { key: 'sp_whiteGable', village: 'StPeters', fam: 'sp', of: 'whiteGable', cell: 4 },
  { key: 'sp_basilGambrel', village: 'StPeters', fam: 'sp', spv: 'basilGambrel', cell: 4 }, { key: 'sp_teachersCape', village: 'StPeters', fam: 'sp', spv: 'teachersCape', cell: 2 }, { key: 'sp_nursesEll', village: 'StPeters', fam: 'sp', spv: 'nursesEll', cell: 4 },
  { key: 'sp_ginnyCottage', village: 'StPeters', fam: 'sp', ginny: { size: 0.5, winDensity: 0.4, upperWindows: false, body: 'yellow', shutters: 'green', weather: 0.45, doorPaint: 'red', windowBoxes: true, wallBench: true, stovepipe: true, roofPatches: 5, roofLadder: true }, cell: 6 },
  // two new small houses in the older style, for the two free places this kit proposes at St Peters
  { key: 'sp_laneCape', village: 'StPeters', fam: 'sp', fresh: true, cell: 2, opts: { era: 'plain', shape: 'cape', siding: 'shingle', body: 'greyShingle', roof: 'asphaltBrown', size: 0, windows: 'sixOverSix', winDensity: 0.4, porch: 'none', dormers: 0, chimneys: 1, bay: false, shutters: 'none', doorPaint: 'green', weather: 0.6 } },
  { key: 'sp_laneSaltbox', village: 'StPeters', fam: 'sp', fresh: true, cell: 2, opts: { era: 'plain', shape: 'saltbox', siding: 'clapboard', body: 'white', roof: 'asphaltGrey', size: 0, windows: 'sixOverSix', winDensity: 0.4, porch: 'none', dormers: 0, chimneys: 1, bay: false, shutters: 'none', doorPaint: 'blue', weather: 0.6 } },
];
for (let i = 1; i <= 7; i++) HOUSES.push({ key: 'cmb_house' + i, village: 'Cumberland', fam: 'cmb', sprite: 'CmbHouses_House_' + i });
HOUSES.push({ key: 'cmb_farmNorth', village: 'Cumberland', fam: 'cmb', farm: true, sprite: 'CmbVillage_Farmhouse_North' }, { key: 'cmb_farmSouth', village: 'Cumberland', fam: 'cmb', farm: true, sprite: 'CmbVillage_Farmhouse_South' });
for (const n of ['pointHouse']) HOUSES.push({ key: 'rpt_' + n, village: 'RicePoint', fam: 'rpt', group: 'E', sprite: 'RptPoint_' + n });
for (const n of ['brookHouse', 'coveHouse', 'marshCottage', 'strandHouse', 'wharfHouse']) HOUSES.push({ key: 'rpt_' + n, village: 'RicePoint', fam: 'rpt', group: 'D', sprite: 'RptRoad_' + n });
for (let i = 1; i <= 6; i++) HOUSES.push({ key: 'nmc_estate' + i, village: 'NineMileCreek', fam: 'shore', sprite: 'NmcShore_estateHouse_' + i });
HOUSES.push({ key: 'nmc_summerCottage', village: 'NineMileCreek', fam: 'shore', sprite: 'NmcShore_summerCottage' }, { key: 'nmc_gardenCape', village: 'NineMileCreek', fam: 'shore', sprite: 'NmcShore_gardenCape' });
for (let i = 1; i <= 7; i++) HOUSES.push({ key: 'nmc_creek' + i, village: 'NineMileCreek', fam: 'creek', n: i - 1 });
HOUSES.push({ key: 'nmc_saleSaltbox', village: 'NineMileCreek', fam: 'sale', piece: 'saleHouseSaltbox', sprite: 'NmcHouse_ShoreLaneSaltbox' }, { key: 'nmc_centreGable', village: 'NineMileCreek', fam: 'sale', piece: 'saleHouseGable', sprite: 'NmcHouse_CentreGable' }, { key: 'nmc_hipBungalow', village: 'NineMileCreek', fam: 'sale', piece: 'saleHouseBungalow', sprite: 'NmcHouse_HipBungalow' });
HOUSES.push({ key: 'nmc_redSaltbox', village: 'NineMileCreek', fam: 'sp', of: 'redSaltbox', cell: 3 }, { key: 'nmc_sageCottage', village: 'NineMileCreek', fam: 'sp', of: 'sageCottage', cell: 2 });
module.exports = { HOUSES };
