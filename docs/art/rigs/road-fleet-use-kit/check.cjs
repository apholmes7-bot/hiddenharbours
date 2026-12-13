'use strict'
const assert=require('node:assert/strict'),fs=require('node:fs'),z=require('node:zlib')
const {sources}=require('./sources.cjs')
const {at,collision}=require('./clearance.cjs')
const {sub,norm,center,controls}=require('./motion.cjs')
const {tallest}=require('./people.cjs')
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
   assert(m.blocked&&m.contact)
   near(contact,m.contact)
  }else assert(!m.blocked&&!m.contact)
 }
 for(const seat of o.STATIONS){
  seats++
  assert(!seat.door||params.includes(seat.door))
  const roof=o.volume[2][1]
  seat.hip.forEach((x,i)=>assert(x>=o.volume[i][0]&&(o.volume[i][1]==null||x<=o.volume[i][1])))
  if(roof!=null){
   assert(seat.seat_ref[2]+tallest<roof)
   if(seat.pos[2]+tallest+.015>roof){assert(seat.blocked);blocked++}
  }
 }
 if(o.STATIONS.length){
  assert.equal(o.pools.length,2)
  const heads=o.STATIONS.map(seat=>placed(s,seat).faces.filter(f=>f.part==='head'))
  for(let d=0;d<8;d++){
   const M=project(A,d),V=raster(M,meshBounds(M))
   heads.forEach((head,i)=>assert.equal(visible(V,project(head,d),panes),o.STATIONS[i].visible[d]))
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
if(!process.argv.includes('--geometry'))proof('fleet')
console.log({records:ids.size,lamps,fallbacks,seats,blocked,doors,contacts,over14,tallest})
if(process.argv.includes('--strict'))assert(!blocked&&!contacts,'Unresolved source geometry')
