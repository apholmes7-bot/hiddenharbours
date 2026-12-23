'use strict';
/* plan.cjs: where everything goes, in region metres (x east, y north). One plan; the sheets, the bake and the checks all read this. */
const GD = require('./ground.cjs').PIECES;
const G = [], T = [], W = []; const g = (k, x, y) => G.push([k, x, y]);
/* pieces end to end from a to b; the last is drawn back over its neighbour so that it ends exactly at b */
const fill = (ks, a, b, y, w) => { let k = 0; for (let x = a; x < b - 0.01; x += w, k++) g([].concat(ks)[k % [].concat(ks).length], Math.min(x, b - w) + w / 2, y); };
// ---- surfaces
const col = (k) => -256 + 3.6875 + 7.375 * k;
[['A', 'C', 'F', 'E', 'D', 'B', 'G', 'A'], ['E', 'H', 'B', 'G', 'A', 'C', 'F', 'D']].forEach((r, j) => r.forEach((k, i) => g('aisle' + k, col(i), 86.625 + j * 6.25)));
[['G', 'D', 'A', 'C', 'F', 'E', 'H', 'B'], ['B', 'F', 'E', 'D', 'C', 'A', 'G', 'E']].forEach((r, j) => r.forEach((k, i) => g('aisle' + k, col(i), 67.125 + j * 6.25)));
['A', 'D', 'B', 'E', 'C'].forEach((k, i) => g('stalls' + k, -248.5 + 11 * i, 80.75)); ['C', 'E', 'A', 'B', 'D'].forEach((k, i) => g('stalls' + k, -248.5 + 11 * i, 61.25));
['A', 'B', 'D', 'C', 'A', 'D', 'C', 'B'].forEach((k, i) => g('lane' + k, col(i), 101)); g('gapAsphalt', -253, 96.75); g('gapAsphalt', -200, 96.75);
['A', 'B', 'C', 'A', 'C', 'B'].forEach((k, i) => g('drive' + k, -193.5, 62.5 + 8 * i)); g('entryA', -186.75, 92); g('entryB', -180.7, 92);
g('driveB', -221, 60.0); for (const x of [-225.25, -216.75]) g('linkWalk', x, 61.25);
'ABCDEFG'.split('').forEach((k, i) => g('walk' + k, -252.5 + 8 * i, 107.6875)); g('walkH', -199.25, 107.6875);
fill(['plainWalk', 'plainWalkB'], -218.25, -203, 96.75, 4); fill(['plainWalkB', 'plainWalk'], -247, -241, 96.75, 4); fill(['plainWalk', 'plainWalkB'], -187.2, -180.2, 99.6, 4); g('flushPlate', -216.875, 77.25);
g('gapGarden', -230, 116.5);
// ---- set in them
g('stripSW', -237.125, 77.25); g('stripSE', -206.25, 77.25); g('stripNW', -248.5, 96.75); g('stripNE', -229.625, 96.75);
g('rowEndA', -255, 80.75); g('rowEndB', -198, 80.75); g('rowEndC', -255, 61.25); g('rowEndD', -198, 61.25); g('signBed', -185.5, 101.4);
const KY = 104.6875; fill('kerbS', -256.5, -251, KY, 4); fill('kerbNo', -251, -247, KY, 4); fill('kerbNo', -241, -237, KY, 4); g('kerbS', -238.2, KY); fill('kerbNo', -220, -216, KY, 4); fill('kerbS', -226.8, -220, KY, 4); fill('kerbNo', -210, -206, KY, 4); fill('kerbS', -206, -198, KY, 4);
g('layBy', -231.5, 106.1875); g('kerbDrop', -244, 105); g('kerbDrop', -213, 105);
for (const x of [-245.6, -242.4]) g('kerbDropS', x, 96.2); g('kerbDropS', -216.875, 96.2); g('kerbDropS', -204.4, 96.2); g('kerbDropS', -186, 98.7);
// ---- paint
const NORTH = Array.from({ length: 20 }, (_, i) => -254 + 1.375 + 2.75 * i), SOUTH = NORTH.slice(0, 10).concat(Array.from({ length: 6 }, (_, i) => -215.5 + 1.375 + 2.75 * i));
NORTH.forEach((x, i) => g('stall' + 'ABCBAC'[i % 6], x, 80.75)); SOUTH.forEach((x, i) => g('stall' + 'BACABC'[i % 6], x, 61.25));
const ACCESS = [[-244.375, 78], [-241.625, 78], [-214.125, 78], [-211.375, 78], [-230.625, 58.5], [-227.875, 58.5]]; for (const [x, y] of ACCESS) g('accessMark', x, y + 3.7);
g('crossLane', -213, 101); g('crossLane', -244, 101); for (const y of [86.625, 92.875]) { g('crossAisle', -216.875, y); g('crossAisle', -243, y); } for (const y of [67.125, 73.375]) g('crossAisle', -216.875, y);
g('crossDrive', -191, 97.5); g('crossDrive', -199, 97.5); g('crossLink', -221, 62.5);
fill('laneEdge', -250, -247.2, 97.75, 4); fill('laneEdge', -240.8, -216.4, 97.75, 4); fill('laneDash', -239, -217, 101, 6); g('laneDash', -205.5, 101); g('laneDash', -251, 101);
for (const [k, x, y] of [['arrowW', -225, 102.8], ['arrowE', -233, 99.3], ['arrowW', -203.6, 102.8], ['arrowS', -254.4, 94.3], ['arrowE', -208, 99.3], ['arrowN', -252, 94.3], ['arrowE', -229.5, 86.6], ['arrowW', -234.5, 92.9], ['arrowE', -205, 86.6], ['arrowW', -207.5, 92.9], ['arrowE', -234.5, 67.1], ['arrowW', -229.5, 73.4], ['arrowN', -191.8, 82], ['arrowS', -195.2, 77], ['arrowE', -205, 67.1], ['arrowW', -202.5, 73.4]]) g(k, x, y); g('stopBar', -199, 99.2);
// ---- left on them
for (const [k, x, y] of [['drain', -236, 90], ['drain', -207, 70.4], ['manhole', -222, 88.4], ['manhole', -246.4, 71], ['drain', -201, 90.2], ['oilA', -249.9, 80.6], ['oilB', -233.4, 81.4], ['oilB', -222.4, 80.3], ['oilA', -205.8, 81], ['oilB', -241.6, 61.6], ['oilB', -212.8, 61], ['oilA', -252.6, 61.8], ['tyresTurn', -251, 88], ['tyresTurn', -200.8, 68.6], ['puddleB', -238.6, 87.2], ['puddleA', -227.6, 70.2], ['puddleB', -203.2, 101.6], ['drain', -232.5, 98.6], ['drain', -193.5, 84]]) g(k, x, y);
// ---- the planted walk and the cart returns are laid over painted stalls
g('greenWalk', -216.875, 80.75);

// ---- things that stand: [id, piece, x, y, note]. id null: a new row; its proposed id is made from the piece in bake.cjs
const t = (id, k, x, y, was) => T.push({ id, k, x, y, was });
t('prop.nmc_grocery_flowers_1', 'flowerStand', -225.7, 109.5, [-227, 107.3]); t('prop.nmc_grocery_flowers_2', 'flowerCart', -223.1, 109.4, [-224.6, 107.3]); t('prop.nmc_grocery_produce_bins', 'produceStand', -220.4, 109.5, [-221.6, 106.9]); t('new.nmc_grocery_melons', 'melonBin', -217.9, 109.2);
t('prop.nmc_grocery_carts', 'cartNest', -207.3, 109.5, [-205.9, 106.8]); t('prop.nmc_grocery_news', 'newsBoxes', -204.3, 109.5, [-218.95, 107.7]); t('prop.nmc_grocery_ice', 'iceChest', -201.9, 109.5, [-202.3, 107.6]); t('new.nmc_grocery_bottles', 'bottleReturn', -199.5, 109.4); t('prop.nmc_grocery_bikes', 'bikeRack', -200.4, 105.8, [-199.6, 105.6]); t('new.nmc_grocery_bench', 'bench', -205.4, 105.7); t('new.nmc_plaza_notice', 'noticeBoard', -222.8, 105.7);
t('new.nmc_grocery_bollards', 'bollards', -213, 111.28); t('new.nmc_plaza_planter_1', 'planter', -217.2, 105.6); t('new.nmc_plaza_planter_2', 'planter', -208.8, 105.6); t('new.nmc_plaza_planter_3', 'planter', -248.2, 105.6); t('new.nmc_plaza_planter_4', 'planter', -240, 105.6);
t('prop.nmc_lumber_bbqs', 'barbecues', -254.1, 109.3, [-253.4, 108.9]); t('prop.nmc_lumber_mowers', 'mowers', -250.3, 109.4, [-251.5, 105.7]); t('prop.nmc_lumber_barrows', 'barrows', -237.5, 109.4, [-238.4, 108.9]); t('prop.nmc_lumber_soil', 'soil', -233.8, 109.3, [-236, 105.5]); t('prop.nmc_lumber_propane', 'propaneCage', -238, 105.9, [-234.4, 109.3]);
t('new.nmc_lumber_garden', 'gardenTables', -253.7, 105.8); t('new.nmc_lumber_timber', 'timberRack', -250.4, 105.8 + 0.1); t('new.nmc_plaza_pickup_pallets', 'pickupPallets', -229.4, 109.2); t('new.nmc_plaza_pickup_sign', 'pickupSign', -236.7, 108.6); t('new.nmc_plaza_garden_seat', 'gardenSeat', -230, 113.4);
t('prop.nmc_lot_pole_01', 'lotPole', -248.5, 96.6, [-251.5, 96.75]); t('prop.nmc_lot_pole_02', 'lotPole', -228.5, 96.6, [-228.5, 96.75]); t('prop.nmc_lot_pole_03', 'lotPole', -198, 82.4, [-205.5, 96.75]); t('prop.nmc_lot_pole_strip2_w', 'lotPole', -251.5, 77.1, [-251.5, 77.25]); t('prop.nmc_lot_pole_strip2_c', 'lotPole', -228.5, 77.1, [-228.5, 77.25]); t('prop.nmc_lot_pole_strip2_e', 'lotPole', -205.5, 77.1, [-205.5, 77.25]); t('prop.nmc_lot_pole_s2_w', 'lotPoleOne', -255, 61.1, [-255, 61.25]); t('prop.nmc_lot_pole_s2_e', 'lotPoleOne', -198, 61.1, [-198, 61.25]);
t('prop.nmc_lot_corral_4', 'cartReturn', -208.625, 58.62, [-208.625, 61.25]);
[['14', 2, [-214.125, 95.85]], ['15', 3, [-211.375, 95.85]], ['3', 0, [-244.375, 95.85]], ['4', 1, [-241.625, 95.85]], ['s2_8', 4, [-230.625, 58.65]], ['s2_9', 5, [-227.875, 58.65]]].forEach(([n, i, was]) => t('prop.nmc_lot_access_' + n, 'accessSign', ACCESS[i][0], i < 4 ? 77.8 : 58.4, was));
for (const [k, x, y] of [['beddingRed', -246, 77.05], ['beddingBlue', -234.4, 77.05], ['beddingRed', -220.6, 77.05], ['beddingPink', -209.2, 77.05], ['beddingBlue', -203.2, 77.05], ['beddingPink', -249.4, 96.55], ['beddingBlue', -238.6, 96.55], ['beddingRed', -231.6, 96.55], ['beddingPink', -225.6, 96.55], ['beddingBlue', -219.8, 96.55], ['beddingRed', -186.7, 100.9], ['beddingRed', -184.3, 100.9]]) t(null, k, x, y);
for (const X of [-217.9, -215.85]) [78.7, 79.9, 81.1, 82.3].forEach((y, i) => t(null, i % 2 ? 'edgeB' : 'edgeA', X, y));
for (let x = -281.7; x < -226; x += 4) t(null, 'hedgeRun', x, 55.6); for (let x = -214.2; x < -186; x += 4) t(null, 'hedgeRun', x, 55.6);
// ---- trees and shrubs, from their own rigs: [species, how, x, y]
const FLORA = [['RedMaple', { stage: 'pole', variant: 0 }, -249, 77.2, [-252, 77.25]], ['WhiteBirch', { stage: 'pole', variant: 0 }, -237.4, 77.2, [-240, 77.25]], ['RedMaple', { stage: 'pole', variant: 1 }, -224, 77.2, [-228, 77.25]], ['WhiteBirch', { stage: 'young', variant: 1 }, -207.6, 77.2, [-216, 77.25]], ['RedMaple', { stage: 'pole', variant: 0 }, -200.6, 77.2, [-204, 77.25]],
  ['RedMaple', { stage: 'pole', variant: 1 }, -235, 96.7, [-235, 96.75]], ['RedMaple', { stage: 'young', variant: 0 }, -222.4, 96.7, [-221, 96.75]], ['WhiteBirch', { stage: 'pole', variant: 1 }, -183.2, 106, [-201, 96.75]], ['RedMaple', { stage: 'young', variant: 0 }, -246, 57.4, [-246, 57]], ['RedMaple', { stage: 'young', variant: 1 }, -231.5, 57.4, [-231.5, 57]], ['WhiteBirch', { stage: 'young', variant: 0 }, -211.4, 57.4, [-210, 57]], ['RedMaple', { variant: 0 }, -186, 77, [-186, 77]], ['RedMaple', { stage: 'pole', variant: 1 }, -185, 61, [-185, 61]], ['RedMaple', { variant: 1 }, -184.6, 111, [-184.6, 111]], ['WhiteBirch', { stage: 'pole', variant: 0 }, -184.6, 124, [-184.6, 124]], ['RedOak', { stage: 'young', variant: 0 }, -187, 69.4], ['WhiteCedar', { stage: 'pole', variant: 0 }, -230.9, 121.4], ['WhiteCedar', { stage: 'pole', variant: 1 }, -229, 123.6]];
const SHRUBS = [['CommonJuniper', -254, 77.1], ['WildRose', -243, 77.1], ['Meadowsweet', -239.6, 77], ['LowbushBlueberry.mat', -231.6, 77], ['SweetFern', -226.2, 77], ['WildRose', -213, 77.1], ['LowbushBlueberry.mat', -198.4, 77], ['SweetFern', -247.8, 96.4], ['Meadowsweet', -233.2, 96.5], ['WildRose', -227, 96.5], ['LowbushBlueberry.mat', -224, 96.4], ['WildRose', -255, 82.2], ['LowbushBlueberry.mat', -255, 79], ['SweetFern', -198, 79.4], ['CommonJuniper', -255, 63], ['LowbushBlueberry.mat', -255, 59.4], ['Meadowsweet', -198, 63], ['WildRose', -198, 59.4], ['WildRose', -231, 115.4], ['Meadowsweet', -229, 116.2], ['SweetFern', -230, 118.4], ['WildRose.thicket', -187.4, 84.6], ['MeadowGrass.short', -183.6, 74], ['Timothy.tall', -188, 72.6], ['OxeyeDaisy.drift', -183.8, 80.6], ['Lupin.drift', -186.4, 65.4], ['RedOsierDogwood', -183, 86], ['Lupin.drift', -182.6, 101.6], ['OxeyeDaisy.drift', -182.4, 109], ['SweetFern', -250.6, 57.2], ['WildRose', -238, 57.2], ['LowbushBlueberry.mat', -242, 57.2], ['WildRose', -205.6, 57.2], ['Meadowsweet', -201.2, 57.2]];
module.exports = { ground: G, things: T, FLORA, SHRUBS, NORTH, SOUTH, ACCESS, AT: { grocery: [-213, 120.5], hardware: [-244, 121], pylon: [-185.5, 101] } };
