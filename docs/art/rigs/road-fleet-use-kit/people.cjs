'use strict'
const vm=require('node:vm'),{read}=require('./sources.cjs')
const box={}
for(const suffix of ['','.poses'])vm.runInNewContext(read('character/rig12/Art/characterIsoRig12'+suffix+'.js'),box)
const C=box.CharacterIso12
function actor(key='fisher',headSize='regular',clip='drive',extra={}){
 const build=C.normBuild(key,{headSize})
 const r=C.render({build,clip,frame:0,dir:0,...extra})
 const bone=k=>r.S.W[r.S.B.sk.ix[k]].p
 return {faces:r.faces,mats:r.S.B.mats,hip:bone('pelvis'),hands:['tool_L','tool_R'].map(bone),
 crown:Math.max(...r.faces.filter(f=>f.part==='head').flatMap(f=>f.v.map(p=>p[2])))}
}
const driver=actor(),passenger=actor('fisher','regular','sitIdle')
function saddleActor(a){
 const feet=a.pegs||a.boards
 return actor('fisher','regular','astride',{saddle:{seat:a.seat_ref,gripL:a.grips.L,gripR:a.grips.R,pegL:feet.L,pegR:feet.R}})
}
const tallest=Math.max(...C.CAST10.flatMap(key=>[actor(key,'huge').crown-.4,actor(key,'huge','sitIdle').crown-.44]))
const add=(p,q)=>p.map((x,i)=>x+q[i])
function seats(s,doors,box){
 const {b,id}=s,g=s.state().g
 const cab=b.CAB||b.OPERATOR||b.COCKPIT||{}
 const refs=[]
 for(const r of b.SEATS||cab?.seats||(b.SADDLE?[b.SADDLE]:[])){
  const p=r.seat_ref||r.point
  const split=x=>[[-x,p[1],p[2]],[x,p[1],p[2]]]
  if(r.positions)refs.push(...r.positions)
  else if(r.role?.includes('two passengers')&&p[0]>0)refs.push([.33,p[1],p[2]],[.71,p[1],p[2]])
  else if(b.COCKPIT)refs.push(...split(.23))
  else if(r.id==='rear_bench')refs.push(...split(.52),p)
  else refs.push(p)
 }
 for(const row of b.CARGO?.bench_seats||[])for(const x of [-.51,0,.51])refs.push([x,...row.seat_ref.slice(1)])
 if(!refs.length)return {STATIONS:[]}
 if(b.ARTICULATION){
  const [x,y,z]=refs[0]
  refs.push([-x,y,z])
  if(g.cab&&g.cab!=='regular')for(const x of [-.54,0,.54])refs.push([x,g.cabBack+.298,.94])
  if(g.crew)for(const x of [-.52,0,.52])refs.push([x,g.cabBack-.55,g.deckZ+.43])
 }
 const floor=cab?.floor?.z||cab.platform?.z||0
 const roof=b.CAB?floor+(cab.floor.headroom_m??((b.BODY.roof_z||2.14)-floor-.07)):b.OPERATOR?.overhead_guard?1.99:null
 const xy=cab?.floor?.polygon
 const volume=xy?[0,1].map(i=>[Math.min(...xy.map(p=>p[i])),Math.max(...xy.map(p=>p[i]))]):g?[[-g.cabW,g.cabW],[g.cabBack-(g.crew?.84:0),refs[0][1]+.81]]:box.slice(0,2)
 if(b.CARGO?.bench_seats)volume[1][0]=-1.44
 const STATIONS=refs.map((pos,i)=>{
  const [x,y,z]=pos,side=x>0?'R':'L',back=y<refs[0][1]-.25
  const door=(back&&doors.includes('slide'))?'slide':[(back?'dR':'dF')+side,'d'+side].find(k=>doors.includes(k))||null
  const sign=door==='slide'||side==='R'?1:-1
  const delta=Math.max(0,z+tallest+.015-(roof??Infinity))
  const seat_ref=[x,y,z-delta]
  return {id:'seat.'+(i?'crew_'+i:'helm'),type:'seated',role:i?'passenger':'driver',pos,seat_ref,
   hip:b.SADDLE?saddleActor(b.SADDLE).hip:add(seat_ref,i?[0,0,passenger.hip[2]-.44]:[0,-.02,.1]),faces:'+y',height_above_floor_m:z-floor,
   door,...(i>=2&&b.CARGO?.bench_seats?{present_when:{windows:true}}:{}),stand:[sign*(box[0][1]+.57),door==='slide'&&id.endsWith('family_van')?-.6:y,0],
   ...(delta?{lowerBy:delta,blocked:true}:{}),visible:[]}
 })
 const driverSeat=STATIONS[0].seat_ref
 const grips=b.SADDLE?.grips
 const bars=grips?[grips.L,grips.R]:cab.helm?.grips
 const hub=cab.steering_wheel?.centre||cab.helm?.wheel_hub||(id==='vehicle.modern_3500'?[-.51,1.24,1.43]:null)||(b.ARTICULATION?[refs[0][0],refs[0][1]+.34,floor+(g.light?.81:.90)]:null)
 const steering_wheel=bars?{grips:bars}:{centre:add(driverSeat,[0,.315,.255]),radius:.17,tiltDeg:28,
  hands:driver.hands.map(p=>add(driverSeat,[p[0],p[1],p[2]-.4])),wheel_hub:hub}
 return {volume:[...volume,[floor,roof]],STATIONS,steering_wheel}
}
module.exports={seats,driver,tallest,passenger,saddleActor}
