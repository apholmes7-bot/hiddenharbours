'use strict';
// Run from the project root. Only bake cells used in St Peters. The review bake stays eight-way.
const fs = require('fs');
const path = require('path');
const {list, bakeOne} = require('./bake.cjs');
const plan = require('./plan/st-peters-village-1.plan.json');
const art = 'Assets/_Project/Art/';
const dir = art + 'Sprites/StPeters/HallSquare/';
const output = path.join(__dirname, 'out/game');
const sheets = [];
const aliases = {
  islandHall:'islandHall_tired', fuelShedShut:'fuelShed_worn', fogBell:'fogBell_worn',
  sage_cottage_stormPorch:'stormPorch_sage', harbour_gable_leanTo:'leanTo_harbourGable',
  cream_saltbox_leanTo:'leanTo_cream', red_saltbox_backKitchen:'backKitchen_redSaltbox'
};
const entries = list();
function bake(q, facing) {
  const name = q.name + (q.cells === 1 ? '' : '_d' + facing);
  if (sheets.some(s => s.name === name)) return;
  const info = bakeOne({...q, name, cells:1, facing}, output);
  for (const file of Object.keys(info.files)) {
    const dest = (file.startsWith('HouseSnow/') ? art+'Resources/' : dir) + file;
    fs.mkdirSync(path.dirname(dest), {recursive:true});
    fs.copyFileSync(path.join(output,file), dest);
  }
  const {cellW,cellH,pivotUnity,gpuBytes,building,anchors,footprintMetres,litPixels} = info;
  sheets.push({name,facing,cellW,cellH,pivotUnity,gpuBytes,building,anchors,
    footprintMetres:Array.isArray(footprintMetres) ? undefined : footprintMetres,litPixels});
}
for (const b of [...plan.buildings,...plan.addons]) {
  if (b.art.game) continue;
  const key = aliases[b.id] || aliases[b.art.piece] || b.art.house || b.art.piece;
  const q = key === 'leanTo_cream' ?
    {name:'Village_'+key,kind:'leanTo',o:b.art.o,cells:8,four:true} :
    entries.find(x=>x.name==='Village_'+key);
  if (!q) throw Error(key);
  bake(q,b.cell ?? b.art.cell);
}
for (const q of entries) {
  if (q.dress) bake(q,4);
  if (!q.name.startsWith('Yard_')) continue;
  if (/_(wire_|bankSteps|stile|plankBridge|gate_wire|.*_shut|.*_worn|woodBox|sawbuck|woodRow_low|basket_berries|seesaw_[we]$)/.test(q.name)) continue;
  const faces = {logBench:[2,4],ropeEdge:[2],lowWall_run1:[2,4]};
  for (const k of faces[q.name.slice(5)] || [4]) bake(q,k);
}
for (const {art:a} of plan.things) {
  if (a.yard) bake({name:'Yard_'+a.yard, yard:a.yard, o:a.o, cells:8},a.cell);
  if (a.piece === 'kitchenGarden') bake({name:'Yard_'+a.o.crop+'_'+a.o.stage,
    kind:a.piece, garden:true, o:a.o, cells:8},4);
}
// A winter bed uses the same board edge and snow mask as the summer crop.
bake({name:'Yard_garden_bare',kind:'kitchenGarden',garden:true,o:{crop:'potato',stage:'bare'},cells:8},4);
fs.writeFileSync(path.join(__dirname,'plan/game-sheets.json'),JSON.stringify({sheets},null,2)+'\n');
console.log(sheets.length,'sheets',sheets.reduce((n,s)=>n+s.gpuBytes,0),'bytes');
