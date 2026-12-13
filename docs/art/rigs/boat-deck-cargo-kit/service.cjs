const {loads,box,bounds,overlap,point,round,pot,crate,tote,bait,coil,fuel,bucket,pallet}=require('./layout.cjs')
const drum='load.deck_water_drum',locker='load.deck_fuel_locker',fishBox='load.deck_bait_box',sacks='load.fleet_sacks'
const mixed='load.deck_mixed_pallet'
// Coordinates are in pallet space before the deck heading is applied.
const lot=[['pallet.gma',1,0,0,0,0],[crate,2,-.224,.24,.14,90],[drum,1,.284,.24,.14,0],[sacks,2,0,-.36,.14,0]]
function unitCentre(s,key,n){
 if(key!==mixed)return [s.anchor.x,s.anchor.y,s.anchor.z+n*loads[key].height/2]
 const m=[0,0,0]
 for(const [k,count,x,y,z] of lot){
  const v=loads[k],w=count*v.kg/loads[mixed].kg
  m[0]+=w*(s.heading?y:x);m[1]+=w*(s.heading?-x:y);m[2]+=w*(z+count*v.height/2)
 }
 return [s.anchor.x+m[0],s.anchor.y+m[1],s.anchor.z+m[2]]
}
const goods=[fishBox,sacks,drum]
const reasons={
 jet_ski:'Keep the only boarding step clear for recovery.',
 sailing_dinghy:'Centreboard trunk and thwart occupy the narrow cockpit under the swinging boom.',
 canoe:'The walk strip between seats is only 0.20 m wide. Keep it open for paddling.',
 sea_kayak:'Footwell and seat occupy the cockpit. Preserve the hatch sockets.',
 yacht_tender:'The only walkable strip is the 0.66 m boarding route behind the leaning post.',
 bowrider:'Bucket seats and their access holes divide the cockpit. Keep the bow passage open.',
 go_fast:'All supplied walking surfaces are sloped foredeck or engine hatch panels.'
}
// Horizontal house and upper-deck surfaces. Use the lowest edge as a conservative cap.
function overhead(faces,z){
 return faces.filter(f=>f.ro===2||['house','coachroof','bridge'].includes(f.lv)).flatMap(f=>{
  const heights=f.v.map(p=>p[2]),lo=Math.min(...heights)
  return lo>z+1.4&&Math.max(...heights)-lo<.12?[{box:bounds(f.v),z:lo}]:[]
 })
}
function ceiling(s,roofs){
 return Math.min(...roofs.filter(r=>overlap(box(s),r.box)).map(r=>r.z))-s.anchor.z
}
function service(doc,row,faces,slots,canSlot){
 const {id,length}=row,e=doc.cargo.extra
 const C=slots.filter(s=>s.draw==='deck'&&!s.accepts.includes(pallet)),P=slots.filter(s=>s.accepts.includes(pallet))
 const roofs=overhead(faces,e.deckZ)
 const open=Boolean(canSlot)
 const pots=C.filter(s=>s.accepts.includes(pot))
 const trapKey=pots.length?pot:'load.fleet_wire'
 if(!pots.length)pots.push(...C.filter(s=>s.accepts.includes(trapKey)))
 const stacked=pots.filter(s=>trapKey===pot&&!open&&ceiling(s,roofs)>=2.09)
 const work=stacked.length?stacked:pots
 const tiers=stacked.length?4:work.length?1:0
 const test={
  fourTierDeck:tiers===4,
  handlingStation:Boolean(e.gear||e.storage.potStowage||e.storage.cargo||/dragger|trawler|seiner|packet/.test(id)),
  headroom:work.length>0&&work.every(s=>ceiling(s,roofs)>=2.60),
  sight:work.every(s=>box(s)[3]<=e.eye.y||e.eye.z>=e.deckZ+2.60),
  transverseBalance:Math.abs(work.reduce((n,s)=>n+s.anchor.x,0))<=work.length*e.beam*.20,
  longitudinalBalance:Math.abs(work.reduce((n,s)=>n+s.anchor.y,0))<=work.length*length*.35
 }
 const five=Object.values(test).every(Boolean)
 e.stack={look:trapKey,source:'potstack.lobster_wood',trap:'trap.lobster',workingTiers:tiers,settingDayTiers:five?5:null,step:.51,nesting:false,settingDayCheck:test}
 e.defaultLoad='working'
 e.traps=work.length*tiers
 e.settingDayTraps=five?work.length*5:0
 if(!slots.length)e.noCargoReason=reasons[id]||'No working surface survives fixture, reach and passage exclusions.'
 if(!work.length)e.noTrapReason=e.noCargoReason||'No full pot footprint plus handoff fits outside the fixed equipment and access reserves.'
 // Restrict the can to the strapped sole point. Reserve one locker location
 // for the supply configuration, away from other portable fuel.
 for(const s of C){
  s.accepts=s.accepts.filter(k=>!k.startsWith('fuelstore.')||s===canSlot&&k===fuel)
  if(!s.accepts.length){
   // Retain the original id and reference without making a spare can bookable.
   s.accepts=[fuel]
   e.rejected.push({slot:s.id,anchor:s.anchor,blocked:true,reason:'Fuel restricted to the assigned station'})
  }
  if(s.accepts.includes(pot))s.stack=stacked.includes(s)?(five?5:4):1
 }
 const aft=C.filter(s=>s.width>=.32&&s.depth>=.24&&!s.accepts.includes(pot)).sort((a,b)=>a.anchor.y-b.anchor.y)
 if(pots.length<=7)aft.sort((s,t)=>s.excludes.length-t.excludes.length||s.width-t.width)
 const cabinet=!open&&slots.length&&[...aft,...C].find(s=>s.width>=.32&&s.depth>=.24&&(!P.length||P.some(p=>!p.excludes.includes(s.id))))
 if(cabinet)cabinet.accepts.push(locker)
 const station=canSlot||cabinet
 e.fuel=station?{mode:open?'strapped_sole':'ventilated_locker',slot:station.id,contains:fuel,restraint:open?'Two short straps over the can, secured to sole eyes.':'Secure upright in the dedicated locker. Vent high and low overboard.',position:station.anchor}:{mode:'none',reason:e.noCargoReason||'No isolated fuel station available.'}
 const load=()=>({items:[],kg:0,centre:null,warnings:[]})
 const working=load(),setting=load(),home=load(),supply=load()
 const free=(l,s)=>!l.items.some(i=>i.slot===s.id||s.excludes.includes(i.slot))
 function put(l,s,key,n=1){
  if(!s||!s.accepts.includes(key)||!free(l,s))return false
  n=Math.min(n,s.stack,loads[key].stack)
  l.items.push({slot:s.id,key,n,grossKg:round(n*(key===bucket?8:loads[key].kg))})
  return true
 }
 function find(l,k,list=C,n=1){return list.some(s=>put(l,s,k,n))}
 for(const s of work){
  put(working,s,trapKey,tiers)
  if(five)put(setting,s,pot,5)
 }
 if(canSlot)for(const l of [working,home,supply])put(l,canSlot,fuel)
 if(!work.length){
  find(working,coil, C)||find(working,bucket,C)||find(working,crate,C)
  find(working,tote,C)
 }
 // Keep long spaces for catch and bait. Fill the short residual spaces with line.
 const short=C.slice().sort((a,b)=>a.width*a.depth-b.width*b.depth)
 find(home,crate,C,2)||find(home,tote)||find(home,bucket)
 find(home,fishBox,short)||find(home,bait,short)
 find(home,coil,short)
 let i=0
 for(const s of C){
  if(!free(home,s))continue
  for(const key of [i++%3===0?tote:crate,crate,tote,bucket,coil])if(put(home,s,key,key===crate?2:1))break
 }
 if(cabinet)put(supply,cabinet,locker)
 find(supply,pallet,P.slice().sort((a,b)=>a.excludes.length-b.excludes.length))
 for(const key of [sacks,crate,drum,fishBox])find(supply,key,short,2)
 i=0
 for(const s of C){
  if(!free(supply,s))continue
  for(const key of [[drum,sacks,crate][i++%3],sacks,crate,drum,tote,coil,bucket])if(put(supply,s,key,2))break
 }
 // A short well may only leave room for one pallet. Combine the loose
 // goods on its bearers instead of leaving a pallet-only supply booking.
 const base=supply.items.find(i=>i.key===pallet)
 if(base&&[crate,sacks,drum].some(key=>!supply.items.some(i=>i.key===key))){
  P.find(s=>s.id===base.slot).accepts.push(mixed)
  base.key=mixed;base.grossKg=loads[mixed].kg
 }
 e.loads={working,...five?{setting_day:setting}:{},coming_home:home,supply_run:supply}
 for(const l of Object.values(e.loads)){
  let x=0,y=0,h=0
  l.items.sort((a,b)=>slots.findIndex(s=>s.id===a.slot)-slots.findIndex(s=>s.id===b.slot))
  for(const {slot,key,n,grossKg:m} of l.items){
   const s=slots.find(s=>s.id===slot)
   const [cx,cy,cz]=unitCentre(s,key,n)
   x+=cx*m;y+=cy*m;h+=(cz-e.deckZ)*m;l.kg+=m
  }
  if(l.kg)l.centre=point(x/l.kg,y/l.kg,h/l.kg)
  l.kg=round(l.kg)
  if(l===setting)l.warnings.push('Setting day only. Confirm lashings, windage and stability before departure.')
  if(l.centre&&Math.abs(l.centre.x)>.15*e.beam)l.warnings.push('Off centre, check list.')
  if(l.centre&&Math.abs(l.centre.y)>.25*length)l.warnings.push('End loading, check trim.')
  doc.cargo.payloadKg=Math.max(doc.cargo.payloadKg,l.kg)
 }
 e.sight=!e.traps?'none':work.every(s=>box(s)[3]<e.eye.y)?'aft quarters':work.some(s=>box(s)[3]>e.eye.y&&s.anchor.z+tiers*.51>=e.eye.z)?'forward quarters':'near deck'
}
module.exports={lot,mixed,unitCentre,service,goods,drum,locker,fishBox,overhead,ceiling}
