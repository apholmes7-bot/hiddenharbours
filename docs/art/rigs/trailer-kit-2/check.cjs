const assert=require('node:assert/strict')
const {tow,boat,bounds,project,read}=require('./sources.cjs')
const {minimum}=require('./cradle.cjs')
const {cargoTypes,intersects}=require('./cargo.cjs')
const {payload}=require('./proofs.cjs')
const near=(a,b,eps=1e-8)=>assert(Math.abs(a-b)<=eps,a+' vs '+b)
const used=faces=>new Set(faces.map(f=>f.mat)).size
// Rodrigues' formula, independently of the coordinate-plane implementation.
function predict(p,m,t){
  if(!m)return p
  if(m.translation)return p.map((v,i)=>v+t*m.translation[i])
  const [x,y,z]=p.map((v,i)=>v-m.pivot[i])
  const theta=t*m.degrees*Math.PI/180,c=Math.cos(theta),s=Math.sin(theta)
  const cross=m.axis==='x'?[0,-z,y]:m.axis==='y'?[z,0,-x]:[-y,x,0],along=m.axis==='x'?[x,0,0]:m.axis==='y'?[0,y,0]:[0,0,z]
  return p.map((v,i)=>m.pivot[i]+(v-m.pivot[i])*c+cross[i]*s+along[i]*(1-c))
}
function checkMotion(V,o,axes){
  const rest=V.mesh(o)
  let worst=0
  for(const [name,m] of Object.entries(axes)){
    assert(m.count>0)
    for(const t of [.237,.63,1]){
      const pose=V.mesh({...o,[name]:t})
      assert.equal(rest.length,pose.length)
      let moved=0
      rest.forEach((f,i)=>{
        const inside=i>=m.first&&i<m.first+m.count
        assert.equal(f.axis===name,inside)
        assert.equal(pose[i].mat,f.mat)
        assert.equal(f.v.length,pose[i].v.length)
        f.v.forEach((p,j)=>{
          const q=pose[i].v[j],want=predict(p,inside?m:null,t)
          if(q.some((v,k)=>Math.abs(v-p[k])>1e-7))moved++
          worst=Math.max(worst,Math.hypot(...q.map((v,k)=>v-want[k])))
        })
      })
      if(t!==1)assert(moved>0,name)
      assert(worst<1e-8,name+' residual '+worst)
    }
  }
  return worst
}
function fit(s,faces){
  const hull=boat(s.boat), keel=s.cradle.origin[2], errors=[]
  s.cradle.rests.forEach((rest,i)=>{
    const pads=faces.filter(f=>f.part==='support'+i)
    assert(pads.length)
    // Read the upper envelope of the built pad or each roller facet.
    let gap=Infinity
    for(const f of pads){
      const {lo,hi}=bounds([f])
      if(hi[0]-lo[0]<.0001||hi[1]-lo[1]<.0001)continue
      const p=f.v[0],q=f.v.find(a=>Math.abs(a[1]-p[1])>1e-6)
      const m=(q[2]-p[2])/(q[1]-p[1])
      gap=Math.min(gap,keel+minimum(hull.faces,lo[0],hi[0],lo[1],hi[1],m,p[2]-m*p[1]))
    }
    near(gap,0,1e-7)
    errors.push(gap)
  })
  return errors
}
function booking(s,d){
  const {payloadKg,bays:[bay],axles}=d.cargo
  const [[x0,y0],[x1],[,y1]]=bay.poly
  const positions=[...bay.palletSlots,...bay.containerSlots]
  assert(positions.length&&bay.palletSlots.length)
  assert.equal(positions.length,new Set(positions.map(v=>v.id)).size)
  for(const p of positions){
    const {x,y,z}=p.anchor
    assert(x-p.width/2>x0&&x+p.width/2<x1&&y-p.depth/2>y0&&y+p.depth/2<y1,p.id)
    near(z,bay.z)
    assert(bay.interact.some(k=>k.id===p.access))
    const ex=positions.filter(q=>q!==p&&intersects(p,q)).map(q=>q.id)
    assert.deepEqual(p.excludes,ex)
    for(const id of p.accepts){
      const [w,l,h,kg,stack]=cargoTypes[id]
      assert(w<=p.width&&l<=p.depth&&h*p.stack<=bay.clearHeight&&p.stack<=stack&&(id.startsWith('pallet')||kg<=payloadKg),id)
    }
  }
  const tip=bay.interact[0].fork
  assert.equal(tip.slot,bay.palletSlots[0].id)
  assert(tip.to.y-1.07<d.BODY.collider_bbox.y[0])
  assert(bay.tieDowns.length>=2)
  near(tip.to.z-bay.z,.08)
  assert(tip.to.z<=3.08&&tip.from.y<y0&&tip.to.y>y0)
  const front=axles[0].y[0],rear=axles[1].y.reduce((a,b)=>a+b)/s.axles.length
  const reaction=(kg,y)=>kg*(y-rear)/(front-rear)
  const loads=[]
  function record(name,kg,pin){
    assert(kg<=payloadKg+.0001,name+' '+kg+' > '+payloadKg)
    const gross=s.tare+kg,hitch=reaction(s.tare,0)+pin
    loads.push({name,kg,gross,hitchKg:hitch,perAxleKg:(gross-hitch)/s.axles.length,flag:'no published tow or vertical rating'})
  }
  record('empty',0,0)
  const group=(name,slots,kg)=>{
    const count=slots.reduce((n,p)=>n+p.stack,0)
    if(count)record(name,count*kg,slots.reduce((v,p)=>v+reaction(p.stack*kg,p.anchor.y),0))
  }
  const pallets=bay.palletSlots
  group('full pallet grid',pallets,Math.min(s.family==='live_fish'?320:448,Math.floor(payloadKg/pallets.length)))
  group('lobster crates',bay.containerSlots.filter(k=>k.accepts.includes('container.lobster_crate')).slice(0,Math.floor(payloadKg/45)),45)
  group('pots',bay.containerSlots.filter(k=>k.accepts.includes('trap.lobster')).map(k=>({...k,stack:d.cargo.extra.potRack.high})),32)
  if(s.boat)record(s.boat,s.cradle.kg,reaction(s.cradle.kg,0))
  if(s.tank)record('water',s.tank,reaction(s.tank,0))
  record('rated loose',payloadKg,reaction(payloadKg,(y0+y1)/2))
  return loads
}
function verify(V,key,d){
  const s=V.BODIES[key],o={body:key,gear:0}
  const required='F BAYER BIAS GAIN LN MATS KEY PX W H pivot defaultElev build resolve mesh anchors render cellOf'.split(' ')
  for(const k of required)assert(V[k]!=null,k)
  assert(V.F.length&&V.BAYER.length===4&&V.BAYER.every(row=>row.length===4))
  assert(read(project+'/Code/Core/Vehicles/VehicleKind.cs').includes('["'+d.kind+'"]'))
  assert.equal(V.PX,32)
  const {faces,axes}=V.assembly(V.resolve(o))
  const counts={},bay=d.cargo.bays[0]
  let worst_m=0
  for(const rack of (s.removable?[false,true]:[false])){
    const base={...o,rack},asm=V.assembly(V.resolve(base))
    worst_m=Math.max(worst_m,checkMotion(V,base,asm.axes))
    for(const paint of Object.keys(V.BODY))for(const night of [false,true])for(const weather of [false,true]){
      const p={...base,paint,night,weather},mats=V.makeMats(p),mesh=V.mesh(p)
      assert(Object.keys(mats).length<=14)
      const all=new Set()
      for(const f of mesh){
        assert(mats[f.mat]?.ramp?.length&&!f.tex&&f.v.every(p=>p.every(Number.isFinite)),f.mat)
        all.add(f.mat)
      }
      const empty=all.size
      if(!rack)for(const g of payload(s,bay,mats))for(const f of g.faces){assert(mats[f.mat]);all.add(f.mat)}
      assert(all.size<=14)
      counts[[rack?'rack':'body',paint,+night,+weather].join('/')]=[empty,all.size]
    }
  }
  assert(d.BODY.width_m<=2.56,key+' width')
  if(s.inboard){
    assert(2*s.radius<s.deck-.12,key+' floor')
    if(s.boat)for(const y of s.axles){
      const z=minimum(boat(s.boat).faces,s.track-s.tyre/2,s.track+s.tyre/2,y-s.radius,y+s.radius)
      assert(s.cradle.origin[2]+z>2*s.radius,key+' wheel')
    }
  }
  const wheels=d.WHEELS.parts
  const rest=V.mesh({...o,rack:s.removable})
  const geometry=rest.map(f=>({...bounds([f]),tag:f.part})).filter(f=>f.hi[2]>bay.z+1e-7)
  for(const slot of [...bay.palletSlots,...bay.containerSlots]){
    const {x,y,z}=slot.anchor,w=slot.width/2,l=slot.depth/2
    const h=Math.max(...slot.accepts.map(k=>cargoTypes[k][2]*slot.stack))
    for(const {lo,hi,tag} of geometry)
      if(lo[2]<z+h-1e-7&&lo[0]<x+w-1e-7&&hi[0]>x-w+1e-7&&lo[1]<y+l-1e-7&&hi[1]>y-l+1e-7)
        throw Error(slot.id+' runs into '+tag+' '+lo+' '+hi)
  }
  for(const [k,m] of Object.entries(wheels)){
    const pts=faces.slice(m.first,m.first+m.count)
    near(bounds(pts).lo[2],0)
    near(m.pivot[2],s.radius)
  }
  near(bounds(V.mesh({body:key}).filter(f=>f.axis==='gear')).lo[2],0)
  assert(bounds(faces.filter(f=>f.axis==='gear')).lo[2]>.15)
  for(const link of d.COUPLING){
    const t=tow(link.vehicle), opts={...o,tow:link.vehicle}, A=V.anchors(0,opts)
    assert.equal(t.type,link.type)
    const p=A.kingpin||A.coupler
    const world=p.m.map((v,i)=>v+[0,t.pos[1]-s.pin,0][i])
    world.forEach((v,i)=>near(v,t.pos[i],.01))
    const target=t.key==='m3500'?t.pos:t.anchor
    if(t.key==='m3500')assert(t.faces.some(f=>f.v.some(([x,y,z])=>Math.hypot(x,y+3.59)<.04&&Math.abs(z-.62)<1e-6)))
    world.forEach((v,i)=>near(v,target[i],.01))
    const mesh=V.mesh(opts)
    for(const [name,m] of Object.entries(wheels))near(bounds(mesh.filter(f=>f.axis===name)).lo[2],0)
    if(s.semi)for(const f of mesh)for(const [x,y] of f.v)
      if(y>s.pin)assert(Math.hypot(x,y-s.pin)<1.52,key+' '+f.part+' nose')
    for(const [name,law] of Object.entries(axes)){
      assert(mesh.slice(law.first,law.first+law.count).every(f=>f.axis===name),name)
    }
    assert.equal(mesh[d.LETTERING[0].face].part,'lettering')
  }
  for(let dir=0;dir<8;dir++){
    const A=V.anchors(dir,o),p=A.kingpin||A.coupler
    for(const [a,b,angle] of [[A.rear,p,0],[A.wheelL,A.wheelR,Math.PI/2]]){
      const x=b.x-a.x,y=(a.y-b.y-(b.m[2]-a.m[2])*32*Math.cos(40*Math.PI/180))/Math.sin(40*Math.PI/180)
      near(x/Math.hypot(x,y),Math.sin(angle+dir*Math.PI/4))
      near(y/Math.hypot(x,y),Math.cos(angle+dir*Math.PI/4))
    }
    const {W,H}=V.cellOf(key),pixels=V.render(dir,o)
    assert.equal(pixels.length,W*H*4)
    assert(pixels.some(n=>n))
    for(let i=0;i<W*H;i++)if(pixels[i*4+3])assert(i%W>0&&i%W<W-1&&i>=W&&i<W*(H-1),'crop')
  }
  return {required,faces:faces.length,axes,worst_m,used:used(faces),
    full:Math.max(...Object.values(counts).map(p=>p[1])),counts,
    contactResiduals_m:s.boat?fit(s,faces):[],loads:booking(s,d)}
}
module.exports={verify}
