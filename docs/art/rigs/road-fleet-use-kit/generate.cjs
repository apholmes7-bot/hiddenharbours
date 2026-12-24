'use strict'
const fs=require('node:fs'),{sources}=require('./sources.cjs'),{bounds,controls,measure}=require('./motion.cjs')
const {seats}=require('./people.cjs'),{lighting}=require('./lights.cjs'),{collision,classify}=require('./clearance.cjs')
const {assign}=require('./fit.cjs'),{placed}=require('./projection.cjs')
const round=obj=>JSON.parse(JSON.stringify(obj,(k,v)=>typeof v==='number'?+v.toFixed(8):v))
fs.mkdirSync('use',{recursive:true})
for(const s of sources){
 if(process.argv[2]&&!s.id.includes(process.argv[2]))continue
 const A=s.mesh(),box=bounds(A.flatMap(f=>f.v)),params=controls(s)
 const people=seats(s,params,box)
 const lights=lighting(s,A,box,people)
 const doors=[],revisions=[]
 for(const k of params){
  const m=measure(s,A,k)
  if(m.reason){
   if(k==='swing'){
    m.axis='z';m.pivot=[s.state().V.halfW*.86,s.state().V.door.y1,s.state().V.floorZ]
    m.reason='Retessellated handle on leaf. Step moves separately.'
   }
   if(k==='rollup'){
    const threshold=s.b.THRESHOLD.find(x=>x.id==='rollup')
    m.pivot=[0,box[1][0],threshold.head_z]
    m.reason='Separate slats at horizontal track joints. Retain native roll path.'
    if(!s.b.ARTICULATION)m.faces='buildRollup including hardware'
   }
   if(k==='gate'){
    m.faces='buildGate including both folds and linkage'
    m.reason='Multiple platform hinges and lift linkage'
   }
   m.limit=0
   revisions.push(m)
   continue
  }
  if(k==='slide')m.timing=s.b.ARTICULATION?[.18,.18]:[1/6,.1]
  m.lamp=lights.light.lights.find(l=>l.when==='door_open')?.id||null
  m.contact=collision(A,round(m))
  m.review=classify(A,round(m))
  if(!m.review.limit)m.blocked=true
  doors.push(m)
 }
 if(s.id==='vehicle.sedan_4door')revisions.push({param:'trunk',limit:0,axis:'x',pivot:[0,-1.52,.88],faces:'split rear deck and rear fascia above bumper, carry latch and plate',reason:'Fixed deck'})
 for(const m of revisions)require('./revisions.cjs').revision(s,m)
 const data={id:s.id,policy:"../policy.json",source:s.file,rig:s.path,body:s.body,options:{...(s.b.CARGO?.bench_seats?{windows:true}:{}),...(s.b.COCKPIT?{screen:true}:{})},...lights,...people,doors,revisions}
 assign(s,A,data,placed)
 console.log(s.id,doors.filter(m=>m.contact).map(m=>m.param).join(','),revisions.map(m=>m.param).join(','))
 fs.writeFileSync('use/'+s.id+'.json',JSON.stringify(data,(k,v)=>typeof v==='number'?+v.toFixed(8):v,2)+'\n')
}
