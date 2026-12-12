// Node only. Exercise the shipped files, independently of re-authoring.
const assert=require('node:assert/strict')
const fs=require('node:fs')
const path=require('node:path')
const {hosts,prepare,manifest,art,doors,mesh,loads,aboard,stage}=require('./compose.cjs')
const {layout}=require('./layout.cjs')
const {source}=require('./source.cjs')
const {bookingKg}=require('./booking.cjs')
const {validate,load,id}=require('./schema.cjs')
const epsilon=1e-7
const carrier=fs.readFileSync(path.resolve(__dirname,
  '../../../../Assets/_Project/Data/Resources/IslandSupply/Carriers/PalletGma.asset'),'utf8')
const tareKg=Number(carrier.match(/TareKg: (\d+)/)[1])
const ratedGross=tareKg+Number(carrier.match(/CapacityKg: (\d+)/)[1])
assert.equal(loads['pallet.gma'].kg,tareKg)
const ids=new Set()
function unique(x){assert(id(x)&&!ids.has(x),'Duplicate or invalid id '+x);ids.add(x)}
const same=(a,b)=>Math.abs(a-b)<epsilon
const edge=(poly,fn)=>poly.map((p,i)=>fn(p,poly[(i+1)%poly.length]))
function area(poly){return edge(poly,([x,y],[u,v])=>x*v-y*u).reduce((a,b)=>a+b,0)/2}
function rect(q) {
  const {x,y}=q.anchor
  assert([0,90,180,270].includes(q.heading),'Use orthogonal headings for this layout')
  const w=(q.heading%180?q.depth:q.width)/2,d=(q.heading%180?q.width:q.depth)/2
  return [x-w,x+w,y-d,y+d]
}
// Inspect the whole boundary. Testing corners alone can miss a wheel tub
// cutting into the middle of an otherwise clear edge.
function fits(poly,q) {
  const [a,b,c,d]=rect(q),margin=.005
  const {x,y}=q.anchor
  let inside=false
  edge(poly,([u,v],[w,z])=>{
    assert(u===w||v===z,'Expected rectilinear fleet floor')
    if((v>y)!==(z>y)&&u>x)inside=!inside
    assert(Math.max(u,w)<=a-margin+epsilon||Math.min(u,w)>=b+margin-epsilon||
      Math.max(v,z)<=c-margin+epsilon||Math.min(v,z)>=d+margin-epsilon,'Edge clearance '+q.id)
  })
  assert(inside,q.id)
}
const overlap=([a,b,c,d],[e,f,g,h],gap=0)=>a<f+gap&&b>e-gap&&c<h+gap&&d>g-gap
function bounds(f){
  return [0,1,2].flatMap(i=>{const a=f.v.map(p=>p[i]);return [Math.min(...a),Math.max(...a)]})
}
function checkBay(h,b,geometry) {
  unique(b.id)
  assert(area(b.poly)>0 && b.loose.litres<=area(b.poly)*b.clearHeight*1000)
  assert(b.tieDowns.length>=2)
  const slots=b.palletSlots.concat(b.containerSlots), accesses=new Map()
  const outside=p=>{
    const {x,y}=h.data.BODY.collider_bbox
    assert(p.z===0&&(p.x<x[0]||p.x>x[1]||p.y<y[0]||p.y>y[1]),'Ground reach '+b.id)
  }
  for(const a of b.interact){
    unique(a.id);accesses.set(a.id,a);outside(a.reach)
    const normals={rear:'N',front:'S',right:'W',left:'E'}
    assert.equal(a.visible_facings.length,new Set(a.visible_facings).size)
    assert(a.visible_facings.every(d=>d.includes(normals[a.side])),a.id+' faces away')
    for(const k of a.state)assert(h.moving[k]||Object.keys(doors.parts(h.api.G||{})).some(s=>s===k||s.startsWith(k+'_')))
    if(a.fork){
      const {slot,from,to}=a.fork
      outside(from)
      assert.equal(slot,b.palletSlots[0].id)
      assert(same(to.x,from.x)&&same(to.x,b.palletSlots[0].anchor.x))
      assert(to.y-1.07<h.data.BODY.collider_bbox.y[0]&&to.y>a.at.y&&to.z-.04>=b.z+.016&&to.z<=b.z+.105&&to.z<=3.08)
      assert(Math.abs(to.x)+.508<=a.width/2 && to.y>from.y)
    }
  }
  assert(!b.palletSlots.length||b.interact.some(a=>a.fork))
  assert.equal(!!b.cutaway,['refrigerated','enclosed'].includes(b.cover))
  if(b.cutaway)for(const k of b.cutaway.ghost.loading)assert(b.cutaway.gate.loading.includes(k))
  for(const q of slots){
    unique(q.id);fits(b.poly,q)
    assert.equal(q.anchor.z,b.z)
    const a=accesses.get(q.access)
    assert(a&&a.side===q.side&&q.draw===(b.cutaway?'inside':'deck'))
    const pallet=b.palletSlots.includes(q)
    if(pallet)assert(q.heading===0&&q.width===1.016&&q.depth===1.219&&q.stack===1)
    const [x1,x2,y1,y2]=rect(q)
    const entry=['left','right'].includes(q.side)?y2-y1:x2-x1
    assert(entry<=a.width+epsilon,'Width at '+q.id)
    let height=0
    for(const key of q.accepts){
      const l=loads[key]
      assert(l&&key.startsWith('pallet')===pallet&&l.width<=q.width&&l.depth<=q.depth,q.id+' '+key)
      height=Math.max(height,l.height*Math.min(q.stack,l.stack))
    }
    assert(height+.005<=Math.min(a.height,b.clearHeight)+epsilon,'Height '+q.id)
    for(const f of geometry) if(f[5]>b.z+epsilon&&f[4]<b.z+height-epsilon)
      assert(!overlap([x1,x2,y1,y2],f,-epsilon),'Body intersects '+q.id+' at '+f)
    const conflicts=slots.filter(p=>p!==q&&overlap(rect(p),rect(q),.005)).map(p=>p.id)
    assert.deepEqual(q.excludes,conflicts,q.id+' exclusions')
  }
  for(const p of b.palletSlots)assert(!b.palletSlots.some(q=>p.excludes.includes(q.id)))
}

// For new parts derive an orthonormal basis from three non-collinear points.
// Check that one proper rotation + translation explains ALL vertices, including
// the hinge and the fourth and later vertices. Match topology and material too.
const sub=(a,b)=>a.map((x,i)=>x-b[i])
const dot=(a,b)=>a.reduce((n,x,i)=>n+x*b[i],0)
const cross=([a,b,c],[x,y,z])=>[b*z-c*y,c*x-a*z,a*y-b*x]
function unit(v){const n=Math.hypot(...v);assert(n>epsilon);return v.map(x=>x/n)}
function frame(v){
  const x=unit(sub(v[1],v[0])),z=unit(cross(x,sub(v[2],v[0])))
  return [x,cross(z,x),z]
}
function residual(A,B){
  assert.equal(A.length,B.length)
  const a=A.flatMap(f=>f.v),b=B.flatMap(f=>f.v),u=frame(a),v=frame(b)
  let worst=0
  for(let i=0;i<a.length;i++){
    const p=sub(a[i],a[0]),q=sub(b[i],b[0])
    worst=Math.max(worst,Math.hypot(...u.map((axis,k)=>dot(p,axis)-dot(q,v[k]))))
  }
  return worst
}
function motion(h){
  const G=h.api.G||{}, rest=doors.parts(G), keys=Object.keys(rest)
  let worst=0,vertices=0
  for(const [key,set] of Object.entries(h.moving)){
    assert(set.size>0)
    for(const t of [.1,1/6,.25,.5,.75,1]){
      const next=h.faces({[key]:t})
      assert.equal(h.rest.length,next.length)
      const xf=h.axes[key](t)
      h.rest.forEach((f,i)=>{
        assert.equal(f.v.length,next[i].v.length)
        assert.equal(f.mat,next[i].mat)
        f.v.forEach((p,k)=>{
          worst=Math.max(worst,Math.hypot(...sub(set.has(i)?xf(p):p,next[i].v[k])))
          if(t===1&&set.has(i))vertices++
        })
      })
    }
  }
  if(keys.length)for(let i=1;i<=40;i++){
    const t=i/40, next=doors.parts(G,{gate:t,lid:t,rollup:t})
    assert.deepEqual(Object.keys(next),keys)
    for(const key of keys){
      const a=rest[key],b=next[key]
      a.forEach((f,k)=>{
        assert.equal(f.mat,b[k].mat);assert.equal(f.v.length,b[k].v.length)
        if(i===40)vertices+=f.v.length
      })
      worst=Math.max(worst,residual(a,b))
      if(i===40)assert(b.some((f,k)=>f.v.some((p,j)=>Math.hypot(...sub(p,a[k].v[j]))>.001)),key+' fixed')
    }
  }
  assert(worst<1e-6,'Rigid motion '+h.name+' '+worst)
  return {vertices,worst}
}

const materials=new Set()
function used(faces){
  const set=new Set()
  for(const f of faces){
    assert(art.MATS[f.mat]&&!f.tex&&f.v.length>=3&&f.v.every(p=>p.length===3&&p.every(Number.isFinite)))
    set.add(f.mat);materials.add(f.mat)
  }
  assert(set.size<=14)
  return set.size
}
// Check each external id against both the historical ledger and the current
// asset with the same GUID. Bay, access, slot and drawing ids belong to this kit.
function checkIdentities(docs){
  const assets=path.resolve(__dirname,'../../../../Assets')
  const fixtures=path.join(assets,'Tests/EditMode/Fixtures')
  const additions=path.join(fixtures,'DefIdentityAdditions')
  const json=file=>JSON.parse(fs.readFileSync(file,'utf8'))
  const entries=json(path.join(fixtures,'DefIdentityLedger.json')).Entries
  for(const file of fs.readdirSync(additions)){
    if(file.endsWith('.json'))entries.push(json(path.join(additions,file)))
  }
  const refs=new Set(docs.map(d=>d.id))
  for(const key of Object.keys(loads))if(!key.startsWith('load.fleet_'))refs.add(key)
  const notes=docs.map(d=>d.cargo.basis).concat(Object.values(loads).map(l=>l.source))
  for(const note of notes)for(const ref of note.match(/\bcarrier\.[a-z0-9_]+/g)||[])refs.add(ref)
  const wanted=new Map()
  for(const key of refs){
    const rows=entries.filter(e=>e.Id===key)
    assert.equal(rows.length,1,'Expected one ledger entry for '+key)
    wanted.set(rows[0].Guid,key)
  }
  assert.equal(wanted.size,refs.size,'Multiple ids reference the same asset')
  for(const e of entries)assert(!ids.has(e.Id),'Kit id conflicts with ledger '+e.Id)
  const data=path.join(assets,'_Project/Data')
  for(const file of fs.readdirSync(data,{recursive:true})){
    if(!file.endsWith('.asset.meta'))continue
    const meta=path.join(data,file)
    const guid=fs.readFileSync(meta,'utf8').match(/^guid: (\w+)/m)?.[1]
    if(!wanted.has(guid))continue
    const asset=fs.readFileSync(meta.slice(0,-5),'utf8')
    assert.equal(asset.match(/^ +Id: (\S+)/m)?.[1],wanted.get(guid),'Identity mismatch in '+file)
    wanted.delete(guid)
  }
  assert.equal(wanted.size,0,'Missing assets for '+[...wanted.values()].join(', '))
  console.log(refs.size,'repository ids resolved against the ledger and assets')
}

function catalog(){
  for(const api of [art,doors])for(const k of ['BAYER','BIAS','F','GAIN','KEY','LN','MATS','PX','geometry','build','resolve'])
    assert(api[k]!=null,k)
  for(const [key,l] of Object.entries(loads)){
    validate(l,load,key)
    if(key.startsWith('load.fleet_'))unique(key)
    for(const half of key.startsWith('pallet')?[true,false]:[false]){
      const faces=mesh(key,half);used(faces)
      const points=faces.flatMap(f=>f.v)
      assert(same(Math.min(...points.map(p=>p[2])),0),key)
      assert(points.every(([x,y,z])=>Math.abs(x)<=l.width/2+epsilon&&Math.abs(y)<=l.depth/2+epsilon&&z<=l.height+epsilon),key)
      if(key.startsWith('pallet'))for(const f of faces){
        const [a,b,,,z,Z]=bounds(f)
        if(Z>.016+epsilon&&z<.105-epsilon)for(const x of [-.3,.3])assert(b<=x-.05||a>=x+.05)
      }
    }
  }
  const data=path.resolve(__dirname,'../../../../Assets/_Project/Data')
  const def=file=>fs.readFileSync(path.join(data,file+'.asset'),'utf8')
  {
    const d=require('./source.cjs').goods()
    for(const [k,ref] of Object.entries({clam_tote:'clamTote',lobster_crate:'lobsterCrate',fish_tray:'fishTray'})){
      const entry=loads['container.'+k],dims=d.CarryContainers.PIECES[ref].DIMS
      assert.deepEqual([entry.width,entry.depth,entry.height],[dims.length,dims.width,dims.height])
      const asset=def('Boats/Containers/'+ref[0].toUpperCase()+ref.slice(1))
      assert(asset.includes('FullWeightKg: '+entry.kg+'\n'))
    }
  }
  const gma=def('Vehicles/Pallets/PalletGma')
  for(const [field,n] of Object.entries({WidthMeters:1.016,DepthMeters:1.219,DeckHeightMeters:.14,
    PocketBottomMeters:.016,PocketTopMeters:.105,FourWay:0}))assert(gma.includes(field+': '+n+'\n'))
  for(const file of ['ForkliftForks','TractorForks']){
    const f=def('Vehicles/Implements/'+file)
    assert(f.includes('ForkThicknessMeters: 0.04')&&f.includes('ForkLengthMeters: 1.07'))
  }
  const research=path.join(data,'GoodsModelResearch')
  for(const file of fs.readdirSync(research).filter(f=>f.endsWith('.asset')&&!f.startsWith('Handling'))){
    const f=fs.readFileSync(path.join(research,file),'utf8')
    const key=f.match(/Id: (\S+)/)[1],l=loads[key]
    assert(l,'Missing research load '+key)
    if(key==='container.research_hand_pail'){
      assert.equal(Number(f.match(/MaxHandGrossMassG: (\d+)/)[1]),8000)
    }
    const size=f.match(/Outside: .*LengthMm: (\d+), WidthMm: (\d+), HeightMm: (\d+)/)
    assert.deepEqual([l.width,l.depth,l.height],size.slice(1).map(x=>Number(x)/1000))
    assert.equal(l.stack,Number(f.match(/MaxStackCount: (\d+)/)[1]))
    assert.equal(l.kg,Number(f.match(/MaxGrossMassG: (\d+)/)[1])/1000)
  }
}

function evaluate(h) {
  const d=h.doc,c=d.cargo
  validate(d)
  if(c.bays.length){
    assert(c.basis.includes('Proposed loose mass')&&c.basis.includes('sign-off before release'))
    if(!c.basis.includes('carrier.'))assert(c.basis.includes('Proposed payload '+c.payloadKg+' kg'))
    for(const a of c.bays.flatMap(b=>b.interact))if(a.fork)assert.equal(a.fork.transfer,'relay')
  }
  assert.equal(h.root.derivedFromRigSha256,d.derivedFromRigSha256)
  assert.deepEqual(d,JSON.parse(JSON.stringify(layout(h))))
  const geo=h.body().map(bounds)
  for(const b of c.bays)checkBay(h,b,geo)
  const plan=manifest(d),cargo=aboard(plan),full=bookingKg(d,plan)
  const all=c.bays.flatMap(b=>b.containerSlots)
  const crates=all.filter(q=>q.accepts.includes('container.lobster_crate'))
  const max=(slots,key)=>slots.reduce((v,q)=>v+(q.accepts.includes(key)?Math.min(q.stack,loads[key].stack)*loads[key].kg:0),0)
  for(const k of Object.keys(loads)) {
    const gross=max(c.bays.flatMap(b=>b.palletSlots.concat(b.containerSlots)),k)
    if(gross>c.payloadKg)console.log('OVERLOAD',d.id,k,gross)
  }
  const rated=c.bays.reduce((total,b)=>total+b.palletSlots.length*ratedGross,0)
  if(rated>c.payloadKg)console.log('OVERLOAD',d.id,'all pallets at rated gross',rated)
  assert(full<=c.payloadKg&&c.bays.reduce((s,b)=>s+b.loose.kg,0)<=c.payloadKg)
  // Include the closed assembly even when hidden, plus the actual proof
  // configurations (also covers a coupled pup and the temporary fork loads).
  const {scene}=stage(h)
  const m=Math.max(used(h.body().concat(cargo)),used(scene(2)),used(scene(2,true)),
    used(scene(2,true,true)),used(scene(2,true,true,true)),used(scene(1,false,true)))
  const {vertices,worst}=motion(h)
  const [f,r]=c.axles.map(g=>g.y.reduce((a,b)=>a+b,0)/g.y.length)
  assert(f>r)
  const front=plan.reduce((v,p)=>v+p.grossKg*(p.slot.anchor.y-r)/(f-r),0)
  console.log(h.name,c.payloadKg,c.bays.reduce((s,b)=>s+b.palletSlots.length,0),max(crates,'container.lobster_crate')/45,
    c.bays.reduce((s,b)=>s+b.loose.litres,0),full.toFixed(2),front.toFixed(1),(full-front).toFixed(1),m,vertices,worst.toExponential(2))
}
function decisions(){
  const {load}=require('./source.cjs')
  const sedan=load('vehicle.sedan_4door'),boot=sedan.cargo.bays[0]
  const totes=boot.containerSlots.map(slot=>({slot,key:'container.clam_tote',n:1,grossKg:29}))
  assert.equal(totes.length,4)
  assert.throws(()=>bookingKg(sedan,totes),/Payload exceeded/)
  totes[3].grossKg=23
  assert.equal(bookingKg(sedan,totes),110)
  totes[3].grossKg+=.01
  assert.throws(()=>bookingKg(sedan,totes),/Payload exceeded/)
  const van=load('vehicle.family_van'),empty=manifest(van)
  assert.equal(bookingKg(van,empty),8.8)
  assert.throws(()=>bookingKg(van,[{...empty[0],grossKg:17.1}]),/Passenger fuel/)
  assert.throws(()=>bookingKg(van,[{...empty[0],empty:false,grossKg:17.1}]),/Passenger fuel/)
  assert.throws(()=>bookingKg(sedan,[],[{bayId:boot.id,litres:2,kg:2,containsFuel:true}]),/Passenger fuel/)

  const box=load('vehicle.cabover_box'),bay=box.cargo.bays[0],p=manifest(box)[0]
  const crate=q=>({slot:q,key:'container.lobster_crate',n:1,grossKg:45})
  const options=bay.containerSlots.filter(q=>q.accepts.includes('container.lobster_crate'))
  const blocked=crate(options.find(q=>p.slot.excludes.includes(q.id)))
  const free=crate(options.find(q=>!p.slot.excludes.includes(q.id)))
  for(const pair of [[p,blocked],[blocked,p]])assert.throws(()=>bookingKg(box,pair),/Reserved floor/)
  for(const pair of [[p,free],[free,p]])assert.equal(bookingKg(box,pair),p.grossKg+45)
  const bulk=[{bayId:bay.id,litres:50,kg:15}]
  assert.throws(()=>bookingKg(box,[p],bulk),/empty bay/)
  assert.equal(bookingKg(box,[],bulk),15)
}
catalog()
decisions()
assert.deepEqual(fs.readdirSync(__dirname).filter(s=>/^vehicle.*\.json$/.test(s)).sort(),
  hosts.map(h=>source(h).meta.id+'.json').sort())
console.log('name payload pallets crates litres exampleKg frontKg rearKg mats movingVertices residualM')
const docs=[]
for(const row of hosts){
  const h=prepare(row)
  evaluate(h)
  docs.push(h.doc)
}
checkIdentities(docs)
assert(materials.size<=14)
console.log(ids.size,'distinct added ids,',materials.size,'material keys across all drawings')
