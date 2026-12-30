const assert=require('node:assert/strict'),fs=require('fs'),cp=require('child_process')
const {rows,loads,pot,bucket,fuel,pallet,point,round,box,inside,overlap,fits,rect}=require('./layout.cjs')
const {validate,load,id}=require('../fleet-cargo-kit/schema.cjs')
const {body,freight,art}=require('./art.cjs'),build=require('./build.cjs'),hull=require('./hull.cjs')
const {unitCentre,overhead,ceiling,locker,mixed,lot}=require('./service.cjs')
assert.equal(lot.reduce((m,[k,n])=>m+loads[k].kg*n,0),loads[mixed].kg)
const fresh=new Set()
function register(key){
 assert(id(key)&&!fresh.has(key),key)
 fresh.add(key)
}
for(const [k,v] of Object.entries(require('./loads.json'))){register(k);validate(v,load)}
for(const r of rows){
 const doc=require('./'+(r.def?'boat.':'hull.')+r.id+'.json')
 validate(doc)
 if(!r.def)register(doc.id)
 const {bays,extra:e}=doc.cargo
 const all=[],{faces}=hull(r),roofs=overhead(faces,e.deckZ)
 const {working,setting_day:setting,coming_home:home,supply_run:supply}=e.loads
 assert.equal(e.defaultLoad,'working')
 assert.equal(e.stack.nesting,false)
 assert.equal(e.stack.step,.51)
 assert.equal(Boolean(setting),Object.values(e.stack.settingDayCheck).every(Boolean))
 assert.equal(e.stack.settingDayTiers,setting?5:null)
 assert([0,1,4].includes(e.stack.workingTiers))
 if(e.noCargoReason)assert(!bays.length&&!e.traps)
 else for(const l of [working,home,supply])assert(l.items.length,r.id)
 if(e.fuel.mode==='strapped_sole'){
  assert(e.fuel.position.y<0&&e.stack.workingTiers===1)
  for(const l of [working,home,supply])assert(l.items.some(i=>i.slot===e.fuel.slot&&i.key===fuel),r.id)
 }else if(bays.length){
  assert.equal(e.fuel.mode,'ventilated_locker')
  assert(supply.items.some(i=>i.slot===e.fuel.slot&&i.key===locker))
 }
 if(bays.some(b=>b.palletSlots.length))assert(supply.items.some(i=>[pallet,mixed].includes(i.key)))
 if(r.id==='cape_islander')assert(e.keep.some(k=>k.reason==='house'&&k.box[1]===.5))

 for(const bay of bays){
  register(bay.id)
  for(const a of bay.interact)register(a.id)
  const slots=[...bay.palletSlots,...bay.containerSlots]
  for(const s of slots){
   register(s.id)
   const a=bay.interact.find(a=>a.id===s.access)
   assert(a&&inside(a.reach.x,a.reach.y,bay.poly))
   assert(fits(box(s),bay.poly,e.keep,e.edgeMargin),s.id)
   for(const k of s.accepts){
    const v=loads[k]
    assert(v.width<=s.width&&v.depth<=s.depth&&Math.min(s.stack,v.stack)*v.height<=bay.clearHeight+1e-8)
   }
   for(const t of all){
    assert.equal(s.excludes.includes(t.id),t.excludes.includes(s.id))
    if(overlap(box(s),box(t))||overlap(box(t),rect(a.reach.x,a.reach.y,.46,.46)))assert(s.excludes.includes(t.id))
   }
   all.push(s)
  }
 }
 const host=body(faces)
 let peak=0
 for(const l of Object.values(e.loads)){
  let kg=0,x=0,y=0,z=0,prev=-1
  for(const {key,n,slot,grossKg} of l.items){
   const j=all.findIndex(s=>s.id===slot),s=all[j],v=loads[key]
   assert(j>prev&&s.accepts.includes(key)&&Number.isInteger(n)&&n>0&&n<=Math.min(s.stack,v.stack))
   assert(!s.excludes.some(k=>l.items.some(i=>i.slot===k)))
   assert.equal(grossKg,round(n*(key===bucket?8:v.kg)))
   assert(!e.rejected.some(q=>q.slot===slot))
   if(key===pot||key==='load.fleet_wire')assert.equal(n,l===setting?5:e.stack.workingTiers)
   if(key===fuel||key===locker)assert.equal(slot,e.fuel.slot)
   assert(ceiling(s,roofs)>=n*v.height+.049,slot+' reaches overhead structure')
   if(r.id==='cape_islander')assert(box(s)[3]<.39)
   const [cx,cy,cz]=unitCentre(s,key,n)
   prev=j;kg+=grossKg;x+=grossKg*cx;y+=grossKg*cy;z+=grossKg*(cz-e.deckZ)
  }
  assert.equal(l.kg,round(kg));assert(l.kg<=doc.cargo.payloadKg)
  assert.deepEqual(l.centre,kg?point(x/kg,y/kg,z/kg):null)
  const freightFaces=freight(doc,l)
  assert.equal(Boolean(freightFaces.length),Boolean(l.items.length))
  // Check actual highest rendered z as well as the booking envelopes.
  const top=freightFaces.reduce((z,f)=>Math.max(z,...f.v.map(p=>p[2])),-Infinity)
  if(l.items.length){
   const h=Math.max(...l.items.map(i=>all.find(s=>s.id===i.slot).anchor.z+i.n*loads[i.key].height))
   assert(Math.abs(top-h)<.01,r.id+' rendered '+top+' expected '+h)
  }
  const used=new Set(host.concat(freightFaces).map(f=>f.mat))
  for(const mat of used)assert(Object.hasOwn(art.MATS,mat))
  peak=Math.max(peak,used.size)
 }
 assert(peak<=14)
 assert.equal(e.traps,working.items.filter(i=>i.key===e.stack.look).reduce((n,i)=>n+i.n,0))
 assert.equal(e.settingDayTraps,setting?.items.reduce((n,i)=>n+i.n,0)||0)
 if(setting)assert(setting.items.every(i=>i.key===pot&&i.n===5)&&setting.items.length*4===e.traps)
 // Re-read hull, deck, reserve definitions and rig pins, including refused positions.
 assert.equal(JSON.stringify(doc),JSON.stringify(build(r)),doc.id+' source drift')
 console.log(doc.id,e.traps,peak)
}
// Scan the base tree, even when run after the kit has landed (give its parent).
const args=['grep','-h','-F',...['slot.deck_','access.deck_','bay.deck_','load.deck_','hull.'].flatMap(s=>['-e',s]),process.argv[2]||'origin/main','--',':/']
const scan=cp.spawnSync('git',args,{encoding:'utf8',maxBuffer:128*1024*1024})
assert([0,1].includes(scan.status),scan.stderr)
for(const k of scan.stdout.match(/\b[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*\b/g)||[])assert(!fresh.has(k),k)
console.log(rows.length,'hulls,',fresh.size,'new identifiers')
