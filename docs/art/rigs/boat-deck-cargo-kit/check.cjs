const assert=require('node:assert/strict'),fs=require('fs'),cp=require('child_process')
const {rows,loads,pot,bucket,point,round,box,inside,overlap,fits,rect}=require('./layout.cjs')
const {validate,load,id}=require('../fleet-cargo-kit/schema.cjs')
const {body,freight,art}=require('./art.cjs'),build=require('./build.cjs'),hull=require('./hull.cjs')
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
 const all=[]
 for(const bay of bays){
  register(bay.id)
  for(const a of bay.interact)register(a.id)
  const slots=[...bay.palletSlots,...bay.containerSlots]
  for(const s of slots){
   register(s.id)
   const a=bay.interact.find(a=>a.id===s.access)
   assert(a&&inside(a.reach.x,a.reach.y,bay.poly))
   assert(fits(box(s),bay.poly,e.keep),s.id)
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
 const host=body(hull(r).faces)
 let peak=0
 for(const l of Object.values(e.loads)){
  let kg=0,x=0,y=0,z=0,prev=-1
  for(const {key,n,slot,grossKg} of l.items){
   const j=all.findIndex(s=>s.id===slot),s=all[j],v=loads[key]
   assert(j>prev&&s.accepts.includes(key)&&Number.isInteger(n)&&n>0&&n<=Math.min(s.stack,v.stack))
   assert(!s.excludes.some(k=>l.items.some(i=>i.slot===k)))
   assert.equal(grossKg,round(n*(key===bucket?8:v.kg)))
   prev=j;kg+=grossKg;x+=grossKg*s.anchor.x;y+=grossKg*s.anchor.y;z+=grossKg*v.height*n/2
  }
  assert.equal(l.kg,round(kg));assert(l.kg<=doc.cargo.payloadKg)
  assert.deepEqual(l.centre,kg?point(x/kg,y/kg,z/kg):null)
  const used=new Set(host.concat(freight(doc,l)).map(f=>f.mat))
  for(const mat of used)assert(Object.hasOwn(art.MATS,mat))
  peak=Math.max(peak,used.size)
 }
 assert(peak<=14)
 assert.equal(e.traps,e.loads.setting_day.items.reduce((n,i)=>n+i.n,0))
 assert(e.loads.setting_day.items.every(i=>i.key===pot&&[4,5].includes(i.n)))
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
