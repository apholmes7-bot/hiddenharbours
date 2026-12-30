'use strict';
/* loads species and places for the pure code. A species = its data file + the states of its sidecar (frames, ms, surface). */
const fs=require('fs'), path=require('path'), C=require('./core.js'), D=path.join(__dirname,'data'), G=path.join(__dirname,'..','gameplay');
const read=(p)=>JSON.parse(fs.readFileSync(p,'utf8'));
function species(key){ const d=read(path.join(D,key+'.json')); if (!d.habit) return null; const f=d.sidecar.FLOCK, states=read(path.join(G,(d.rig||key)+'IsoRig.gameplay.json')).STATES;
  return Object.assign({},d,{ key, id:d.species, states, react:Object.assign({ careful_m:f.flee_radius_m, hasty_m:f.flee_hasty_m, alert_margin_m:f.alert_margin_m, settle_s:f.settle_after_s, return_s:f.return_after_s, relocate_m:f.relocate_m },d.react) }); }
const REG=read(path.join(D,'places.json')).regions; for (const r of REG) for (const p of r.places) if (p.shore) p.shore.rising=p.shore.knots.slice().sort((a,b)=>a[1]-b[1]||a[0]-b[0]);
const KEYS=fs.readdirSync(D).filter(f=>f.endsWith('.json')&&f!=='places.json').map(f=>f.slice(0,-5)).filter(k=>read(path.join(D,k+'.json')).habit).sort();
module.exports=Object.assign({},C,{ regions:REG, region:(id)=>REG.find(r=>r.id===id), species, keys:KEYS, place:(id)=>{ for (const r of REG) for (const p of r.places) if (p.id===id) return { region:r, place:p }; } });
