'use strict'
const assert=require('node:assert/strict'),fs=require('node:fs'),z=require('node:zlib')
const {sources}=require('./sources.cjs')
const {at,collision,classify}=require('./clearance.cjs')
const {sub,norm,center,controls}=require('./motion.cjs')
const {assign,fit,profiles}=require('./fit.cjs')
const {entry,state}=require('./state.cjs')
const policy=require('./policy.json')
const round=obj=>JSON.parse(JSON.stringify(obj,(k,v)=>typeof v==='number'?+v.toFixed(8):v))
let held=0,limited=0,joint=0,closed=0,proposals=0,controlsFixed=0,hands=0,noFit=0
assert.equal(profiles.length,40)
assert.deepEqual(policy.occupants,['player','active_round'])
assert.deepEqual(policy.parked,{occupied:false,lights:false})
assert(policy.paneStrength.dome>0&&policy.paneStrength.dome<1)
assert(policy.beacon.strength.every(x=>x>=0&&x<=1)&&new Set(policy.beacon.strength).size>=3)
const {colours}=require('./lights.cjs')
const {visible,project,raster,meshBounds,placed}=require('./projection.cjs')
const ids=new Set(),files=fs.readdirSync('use')
const defs=new Set(fs.globSync('../../../../Assets/_Project/Data/{Vehicles,Dwellings}/**/*.asset').map(f=>fs.readFileSync(f,'utf8').match(/^  Id: (.*)$/m)?.[1]))
const near=(a,b,tol=1e-6)=>assert(norm(sub(a,b))<tol,JSON.stringify([a,b]))
let lamps=0,seats=0,blocked=0,doors=0,contacts=0,fallbacks=0,over14=0
function png(file){
 const data=fs.readFileSync(file),w=data.readUInt32BE(16),h=data.readUInt32BE(20)
 const raw=z.inflateSync(data.subarray(41,41+data.readUInt32BE(33)))
 assert.equal(raw.length,h*(w*4+1))
 return {w,h,raw}
}
function proof(name){
 const a=png('proof/'+name+'.1x.png'),b=png('proof/'+name+'.4x.png')
 if(name.startsWith("fleet_"))assert(b.w<=4000)
 assert.equal(a.w*4,b.w);assert.equal(a.h*4,b.h)
 const row=Buffer.alloc(1+b.w*4)
 for(let y=0;y<a.h;y++){
  for(let x=0;x<a.w;x++){
   const c=a.raw.readUInt32BE(y*(a.w*4+1)+1+4*x)
   for(let j=0;j<4;j++)row.writeUInt32BE(c,1+16*x+4*j)
  }
  for(let j=0;j<4;j++)assert(row.equals(b.raw.subarray((4*y+j)*row.length,(4*y+j+1)*row.length)),name)
 }
}
for(const s of sources){
 const file=s.id+'.json',o=JSON.parse(fs.readFileSync('use/'+file))
 assert.equal(o.id,s.id);assert.equal(o.source,s.file);assert.equal(o.rig,s.path);assert.equal(o.body,s.body)
 assert(!ids.has(o.id)&&/^[a-z]+\.[a-z][a-z0-9_]+$/.test(o.id));ids.add(o.id)
 if(!s.b.id&&!defs.has(s.id)){
  assert.equal(s.body,'default')
  assert.equal(s.id,'camper.nmc_camp_a6')
  const camp=fs.readFileSync("../../../../Assets/_Project/Data/KeyScenes/KeyScene_nmc_campground.asset","utf8")
  assert(camp.includes('"id":"'+s.id+'","kind":"CamperIso","opts":{"variant":"bantam"'))
 }
 const A=s.mesh(),mats=new Set(A.map(f=>f.mat))
 if(mats.size>14)over14++
 assert(!o.materials&&!o.parts)
 const lights=o.light.lights,map=new Map(lights.map(l=>[l.id,l]))
 assert.equal(map.size,lights.length)
 for(const l of lights){
  lamps++;assert(/^lamp\.[a-z_0-9]+$/.test(l.id))
  assert(l.reachM>0&&l.intensity>0&&l.when&&norm(l.facing)===1)
  assert.equal(colours[l.lampType],l.colour)
  // Every mount is the centroid of a specific convex source face, including substitutes.
  near(l.at,center(A[l.face].v),.01)
  if(l.fallback)fallbacks++
  if(/_[lr]$/.test(l.id)){
   const other=map.get(l.id.slice(0,-1)+(l.id.endsWith('_l')?'r':'l'))
   near([-l.at[0],...l.at.slice(1)],other.at)
  }
 }
 const panes=new Set(Object.values(o.windows).flat())
 for(const i of panes)assert(/glass/i.test(A[i].mat))
 assert.equal(o.policy,'../policy.json')
 const active={player:true,signal:'left',working:true}
 for(const [worldMs,blink,flash] of [[0,true,1],[125,true,.5],[250,true,0],[400,false,1],[800,true,0]]){
  const now=state(o,{...active,worldMs})
  assert.equal(now.indicator,blink?'left':null)
  assert.equal(now.beacon,flash)
  assert.equal(now.occupied,!!o.STATIONS.length)
  assert.equal(state(o,{worldMs,activeRound:true}).occupied,!!o.STATIONS.length)
  assert.deepEqual(state(o,{...active,worldMs,parked:true}),{occupied:false,power:false,indicator:null,beacon:0})
 }
 for(const m of o.revisions){closed++;assert.equal(m.limit,0);assert.equal(entry(o),null)}
 const params=[...o.doors,...o.revisions].map(m=>m.param)
 for(const k of controls(s))assert(params.includes(k))
 for(const m of o.doors){
  doors++
  const moving=new Set(m.faces)
  assert(moving.size>0&&(!m.lamp||map.has(m.lamp)))
  for(const t of [.125,.25,.5,.75,1]){
   const B=s.mesh({[m.param]:t})
   assert.equal(A.length,B.length)
   for(let i=0;i<A.length;i++){
    assert.equal(A[i].v.length,B[i].v.length)
    for(let j=0;j<A[i].v.length;j++){
     const p=A[i].v[j],q=moving.has(i)?at(p,m,t):p
     near(q,B[i].v[j])
     if(moving.has(i))for(let k=0;k<2;k++)assert(q[k]>=m.sweep[k][0]-.001&&q[k]<=m.sweep[k][1]+.001)
    }
   }
  }
  const contact=collision(A,m)
  if(contact){
   contacts++
   near(contact,m.contact)
  }else assert(!m.contact)
  assert.deepEqual(round(classify(A,m)),m.review)
  if(m.review.kind==='joint')joint++
  if(!m.review.limit){held++;assert(m.blocked)}
  else{
   assert(!m.blocked)
   if(m.review.limit<1)limited++
   assert(!collision(A,m,true,m.review.limit))
  }
 }
 for(const seat of o.STATIONS){
  seats++
  assert(!seat.door||params.includes(seat.door))
  const roof=o.volume[2][1]
  seat.hip.forEach((x,i)=>assert(x>=o.volume[i][0]&&(o.volume[i][1]==null||x<=o.volume[i][1])))
  assert.deepEqual(seat.seat_ref,seat.pos)
  assert.deepEqual(seat.fit,round(fit(seat,roof)))
  if(seat.fit.allowed.includes(false))blocked++
  if(!seat.fit.maxHeight)noFit++
  if(seat.preview)assert(seat.fit.allowed[profiles.findIndex(p=>p.key===seat.preview&&p.head==='regular')])
 }
 if(o.STATIONS.length){
  assert.equal(o.pools.length,2)
  const copy=structuredClone(o)
  for(const seat of copy.STATIONS)delete seat.spread
  assign(s,A,copy,placed)
  assert.deepEqual(round(copy.regularDriver),o.regularDriver)
  const plan=o.regularDriver
  assert.equal(o.STATIONS[0].spread||0,plan.spread)
  assert(Object.keys(plan.remaining).every(k=>k.startsWith('hand_')))
  if(plan.drop){
   proposals++
   const height=profiles.find(p=>p.key===plan.key&&p.head===plan.head).driver
   const spare=o.volume[2][1]-o.STATIONS[0].pos[2]+plan.drop-height-policy.fit.marginM
   assert(spare>=0&&spare<.001&&plan.blocked)
  }
  if(plan.spread)controlsFixed++
  else if(Object.keys(plan.original).length)hands++
  if((plan.drop||plan.spread)&&!process.argv.includes('--geometry'))proof(s.id+'.fit')
  const heads=o.STATIONS.map(seat=>seat.preview?placed(s,seat).faces.filter(f=>f.part==='head'):null)
  for(let d=0;d<8;d++){
   const M=project(A,d),V=raster(M,meshBounds(M))
   heads.forEach((head,i)=>assert.equal(!!head&&visible(V,project(head,d),panes),o.STATIONS[i].visible[d]))
  }
  const wheel=o.steering_wheel
  if(!wheel.grips)for(const hand of wheel.hands)assert(Math.abs(norm(sub(hand,wheel.centre))-wheel.radius)<1e-6)
 }
 if(!process.argv.includes('--geometry')){
  proof(s.id)
  if(o.pools.length)proof(s.id+'.road')
 }
 console.log(s.id)
}
assert.equal(files.length,ids.size)
assert.equal(closed,9)
if(!process.argv.includes('--geometry')){
 const pages=require('./pages.json')
 assert.deepEqual(pages.flat(),sources.map(s=>s.id))
 pages.forEach((_,i)=>proof('fleet_'+String(i+1).padStart(2,'0')))
 proof('family_van_glass')
}
console.log({records:ids.size,lamps,fallbacks,seats,restricted:blocked,noFit,proposals,doors,contacts,joint,limited,held,closed,hands,controlsFixed,over14})
if(process.argv.includes('--strict'))assert(!held&&!proposals&&!closed,'Unresolved source geometry')
