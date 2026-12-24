#!/usr/bin/env node
/* RECORDED ANSWERS for the game's port:  node .../behaviour/record.cjs --write   |   (no flag) compare
   behaviour/recorded/<bird>.json: rows of [seed, place, slot, t] -> what schedule() says, and one walk-up through react().
   Every number is the hexadecimal text of its double (big endian). States, frames, places: exact. Only `fly` positions may use
   sine or cosine: within 4 ULP. The weather is world.js's stand-in (its tide has a sine: port it with the test). */
'use strict';
const fs=require('fs'), path=require('path'), B=require('./index.js'), W=require('./world.js'), DIR=path.join(__dirname,'recorded');
const hex=(v)=>{ const b=Buffer.alloc(8); b.writeDoubleBE(v); return b.toString('hex'); };
function rows(key){ const sp=B.species(key), w=W.make(1), out=[]; for (const r of B.regions) for (const p of r.places){ const e=p.birds[key]; if (!e) continue;
    for (let i=0;i<48;i++){ const seed=1+(i%3)*6, slot=i%e.cap, t=(((i*37)%112)*1800)+B.unit(seed,B.id(p.id),B.id(key),i,0,99)*1200+375, a=B.schedule(seed,r,p,sp,slot,t,w); out.push({ in:[seed,p.id,slot,hex(t)], out:a.here?[a.state,a.frame,hex(a.x),hex(a.y),hex(a.z),a.dir,a.hidden?1:0,a.surface]:null }); } } return out; }
function walk(key){ const sp=B.species(key); let s=B.begin(sp); const out=[]; const plan=[[60,1.2,0,0.25,30],[16,2.4,0.5,0.25,12],[6,0,0,0.5,120]]; for (const [d0,v,wind,dt,n] of plan) for (let i=0;i<n;i++){ const d=Math.max(0,d0-v*dt*i); s=B.react(s,d,v,wind,dt); if (i%3===0) out.push({ in:[hex(d),hex(v),hex(wind),hex(dt),i], out:[s.mode,hex(s.s),hex(s.calm)] }); } return out; }
const text=(key)=>JSON.stringify({ species:B.species(key).id, note:'numbers are big-endian hex doubles', schedule:rows(key), react:walk(key) }).replace(/\},\{"in"/g,'},\n{"in"')+'\n';
module.exports={ text, DIR };
if (require.main===module){ let bad=0; fs.mkdirSync(DIR,{recursive:true}); for (const k of B.keys){ const f=path.join(DIR,k+'.json'), t=text(k); if (process.argv.includes('--write')) fs.writeFileSync(f,t); else if (!fs.existsSync(f)||fs.readFileSync(f,'utf8')!==t){ bad++; console.log('DIFFERS '+k); } } console.log(bad?'DIFFERS':'ok'); process.exit(bad?1:0); }
