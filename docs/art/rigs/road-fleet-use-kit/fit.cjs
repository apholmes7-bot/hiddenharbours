'use strict'
const {actor,C}=require('./people.cjs')
const {bounds,sub,norm,center}=require('./motion.cjs')
const {pierces,overlaps}=require('./clearance.cjs')
const {marginM:margin,bodies,heads}=require('./policy.json').fit
if(String(bodies)!==String(C.CAST10)||String(heads)!==String(Object.keys(C.HEAD_SIZES)))throw Error('Character profile list changed')
const profiles=bodies.flatMap(key=>heads.map(head=>{
 const skull=clip=>actor(key,head,clip).crown
 return {key,head,height:skull('idle'),driver:skull('drive')-.4,passenger:skull('sitIdle')-.44}
}))
function fit(seat,roof){
 const space=roof===null?Infinity:roof-seat.pos[2]-margin
 const allowed=profiles.map(p=>p[seat.role]<=space)
 const eligible=profiles.filter((p,i)=>allowed[i])
 return {maxHeight:eligible.length?Math.max(...eligible.map(p=>p.height)):null,allowed}
}
function regular(id){
 if(/sedan|family_van|suv/.test(id))return 'ginny'
 if(/semi|freight|landings|banks_tractor/.test(id))return 'deckboss'
 if(/forklift|wharf_service/.test(id))return 'packer'
 return 'fisher'
}
// Isolate fittings inside the measured wheel or grip envelope, excluding seat fabric.
function fittings(s,A,w){
 const hubs=w.grips||[w.wheel_hub]
 return A.flatMap(({mat,v},i)=>{
  const c=center(v)
  const near=hubs.some(p=>norm(sub(c,p))<(w.grips?.09:.226))
  const lever=s.id==='vehicle.forklift'&&c[0]>.09&&c[0]<.22&&c[1]>=.55&&c[1]<=.67&&c[2]>=.99&&c[2]<=1.21
  if(!(near||lever)||!/^(dash|iron|rubber|plastic|galv|shade|alloy)$/.test(mat))return []
  if(v.some(p=>norm(sub(p,c))>.245))return []
  return [{i,v,box:bounds(v)}]
 })
}
function scan(fig,parts){
 const contacts=new Map()
 for(const {part,v} of fig.faces){
  const box=bounds(v)
  if(contacts.has(part))continue
  for(const f of parts)if(overlaps(f.box,box)&&(pierces(v,f.v)||pierces(f.v,v))){
   contacts.set(part,f.i);break
  }
 }
 return Object.fromEntries(contacts)
}
function assign(s,A,o,placed){
 const driver=o.STATIONS[0]
 if(!driver)return
 const key=regular(s.id),profile=profiles.find(p=>p.key===key&&p.head==='regular')
 const roof=o.volume[2][1],drop=roof===null?0:Math.max(0,Math.ceil(1000*(driver.pos[2]+profile.driver+margin-roof)))/1000
 for(const seat of o.STATIONS){
  seat.fit=fit(seat,roof)
  const j=profiles.findIndex(p=>p.key===(seat===driver?key:'fisher')&&p.head==='regular')
  const ref=seat.fit.allowed[j]?profiles[j]:profiles.find((p,i)=>seat.fit.allowed[i]&&p.head==='regular'&&C.normBuild(p.key).age==='adult')
  seat.preview=ref?.key||null
  if(!ref)seat.visible=Array(8).fill(false)
  if(!s.b.SADDLE&&seat.role==='passenger'&&ref)seat.hip[2]=seat.pos[2]+actor(ref.key,'regular','sitIdle').hip[2]-.44
 }
 const plan=o.regularDriver={key,head:'regular',height:profile.height,drop}
 const parts=fittings(s,A,o.steering_wheel)
 const trial=(spread,lower=drop)=>placed(s,{...driver,preview:key,spread,hip:driver.hip.map((x,i)=>x-(i===2?lower:0))})
 const fault=hits=>Object.keys(hits).some(k=>!k.startsWith('hand_'))
 plan.fittings=parts.map(p=>p.i)
 plan.original=scan(trial(0,0),parts)
 plan.spread=0
 plan.remaining=scan(trial(0),parts)
 if(fault(plan.remaining)&&!s.b.SADDLE){
  // Change only the knee poles and foot spacing. The pelvis and palms stay pinned.
  for(let step=1;step<=10;step++){
   const spread=step/10,after=scan(trial(spread),parts)
   if(!fault(after)){plan.spread=spread;plan.remaining=after;break}
  }
 }
 plan.blocked=!!drop||fault(plan.remaining)
 if(!drop&&plan.spread)driver.spread=plan.spread
}
module.exports={fit,assign,regular,profiles,heads,margin,scan,fittings}
if(require.main===module)console.table(profiles.filter(p=>p.head==='regular'))
