const {source,hosts,load,goods,catalogId,canTareKg}=require('./source.cjs')
require('./fleetCargoIsoRig.js')
require('./cargoDoors.js')
const art=globalThis.FleetCargoIso, doors=globalThis.CargoDoors
const loads=require('./loads.json'), donors=goods()
const cache=new Map()
function mesh(key,half=false,empty=false) {
  key=catalogId(key)
  const id=key+(half?'/half':'')+(empty?'/empty':'')
  if(!cache.has(id))cache.set(id,art.cargo(key,half,donors,empty))
  return cache.get(id)
}

// A palette binding on the composed copy only. Keep the wheels and original
// host geometry. The artist's unbound material names never leak to this mesh.
const groups={
  rubber:'rubber grille',iron:'iron shade dash p2Liner cloth seat bedliner liner',
  steel:'galv alloy trim plastic clad leaf p2Pressed mast mesh',glass:'glass p2Glass',
  white:'chrome bright led head p2Bright p2Plate p2Reflection badge tank',
  amber:'amber lensA hook',red:'red lensR',wood:'wood',green:'hull',blue:'hoodAccent'}
const map=Object.fromEntries(Object.entries(groups).flatMap(([k,v])=>v.split(' ').map(s=>[s,k])))
const paints={modern350:'blue',modern2500:'red',modern3500:'steel',familyVan:'teal',suv4door:'green',
  sedan4door:'blue',forklift:'amber',compactTractor:'red',otter8x8:'green',trike:'amber',quad:'green',dirtbike:'teal'}

// Signed removal is done on the composite only. Keep every permanent face,
// including the guide rails. A changing topology cannot be indexed by pose.
function staticBody(h,rest) {
  const G=h.api.G||{}
  if(G.slats){
    const open=new Set(h.faces({gate:1,rollup:1}).map(f=>JSON.stringify(f.v)))
    const body=rest.filter(f=>open.has(JSON.stringify(f.v)))
    if(rest.length-body.length!==G.slats+48)throw Error('Recheck shutter and platform partition')
    return body
  }
  if(h.name==='sedan_4door'){
    const body=rest.filter(f=>!(f.v.every(p=>p[1]<=G.deckY&&p[2]>=G.deckZr&&p[2]<=G.deckZf)
      && f.v.some(p=>p[1]===G.tailY)&&f.v.some(p=>p[1]===G.deckY)))
    if(body.length!==rest.length-1)throw Error('Sedan lid changed')
    art.box(body,0,-1.6,.435,1.2,.88,.025,'rubber')
    return body
  }
  return rest
}

function prepare(row){
  const h=source(row),doc=load(h.meta.id),rest=h.faces(), base=staticBody(h,rest)
  const G=h.api.G||{}, axes=doors.axes(h.meta.pick,G,h.pose())
  const bay=doc.cargo.bays[0]
  const moving={}
  for(const key of Object.keys(axes)){
    const open=h.faces({[key]:1})
    if(open.length!==rest.length)throw Error('Unstable topology '+h.name)
    moving[key]=new Set()
    rest.forEach((f,i)=>{
      if(f.v.some((p,j)=>p.some((x,k)=>Math.abs(x-open[i].v[j][k])>1e-9)))moving[key].add(i)
    })
  }
  function body(open=false,cut=false,pose={}){
    const state={...pose}
    if(open)for(const x of bay?.interact||[])for(const k of x.state)state[k]=1
    const posed=Object.keys(state).length&&!G.slats&&!G.deckZr?h.faces(state):base
    const shell=bay?.cutaway&&cut
    const front=bay&&Math.max(...bay.poly.map(p=>p[1]))
    const out=[]
    posed.forEach((f,i)=>{
      const mobile=Object.values(moving).some(set=>set.has(i))
      // Only lift the roof and upper bay walls, retaining the cab, moving
      // leaves, wheels, sill and low wheel wells in the depth buffer.
      if(shell&&!mobile&&f.v.some(p=>p[1]<front-.01&&p[2]>bay.z+.29)
        && f.v.every(p=>p[2]>bay.z-.18||Math.abs(p[0])>.6))return
      const mat=f.mat==='paint'?(paints[h.meta.pick]||'paint'):map[f.mat]
      if(!mat)throw Error(h.name+' unmapped '+f.mat)
      out.push(art.F(f.v,mat,f.b||0,f.db||0))
    })
    const parts=doors.parts(G,state)
    for(const [key,faces] of Object.entries(parts)) {
      if(shell&&key.startsWith('rollup_'))continue
      for(const f of faces)out.push(key==='lid'?{...f,mat:'blue'}:f)
    }
    return out
  }
  return {...h,doc,rest,base,axes,moving,body}
}
function manifest(doc){
  const plan=[]
  for(const bay of doc.cargo.bays) {
    const slots=bay.palletSlots.length?bay.palletSlots:bay.containerSlots
    for(const [i,q] of slots.entries()){
      let key=catalogId(q.accepts[0])
      if(slots===bay.palletSlots){
        const looks=['fish_totes','groceries','propane','wrapped_cartons']
        const offset=['vehicle.dually_3500','vehicle.modern_350','vehicle.modern_2500','vehicle.modern_3500'].indexOf(doc.id)
        key='palletload.'+looks[(i+Math.max(0,offset))%4]
      } else if(doc.id==='vehicle.family_van')key='fuelstore.gas_jerry_s20'
      else if(q.accepts.includes('load.fleet_coil')&&(i===1||q.side==='front'))key='load.fleet_coil'
      const n=Math.min(q.stack,loads[key].stack)
      const empty=bay.floorType==='boot' && Object.hasOwn(canTareKg,key)
      plan.push({slot:q,key,n,empty,grossKg:n*(empty?canTareKg[key]:loads[key].kg)})
    }
  }
  return plan
}
function aboard(plan,half=false) {
  const out=[]
  for(const [i,{slot:q,key:raw,n,empty}] of plan.entries()){
    const key=catalogId(raw)
    if(half&&i>=Math.ceil(plan.length/2))break
    const count=half&&plan.length===1?1:n
    for(let j=0;j<count;j++){
      const a={...q.anchor,z:q.anchor.z+j*loads[key].height}
      out.push(...art.place(mesh(key,half&&plan.length===1,empty),a,q.heading))
    }
  }
  return out
}
// Stage the temporary load on the lifting machines or the attached trailer.
function stage(h) {
  let example=h,shift,implement=h.data.FORKS
  const plate=h.data.TOW?.fifth_wheel
  if(plate) {
    example=prepare(hosts.find(([n])=>n==='trailer_flatbed_28'))
    shift={x:0,y:plate.coupling_point[1]-example.data.BODY.kingpin_y,z:0}
  }
  const plan=manifest(example.doc),noBay=!plan.length
  const crates=example.doc.cargo.bays.flatMap(b=>b.containerSlots)
    .filter(s=>s.accepts.includes('container.lobster_crate'))
    .map(slot=>({slot,key:'container.lobster_crate',n:Math.min(slot.stack,2)}))
  function scene(level,open=false,cut=false,alt=false){
    const faces=h.body(open,cut,implement?{forks:1,lift:(.3-implement.fork_heel[2])/implement.travel_m}:{})
    if(implement&&level){
      const [x,y]=implement.fork_heel
      faces.push(...art.place(mesh('palletload.fish_totes',level===1),{x,y:y+.6095,z:.3-.105}))
    } else if(!noBay){
      const inside=example.doc.cargo.bays[0].cutaway
      const freight=level&&(!inside||open||cut)?aboard(alt&&crates.length?crates:plan,level===1):[]
      if(plate)faces.push(...art.place(example.body(false,false,{gear:0}).concat(freight),shift))
      else faces.push(...freight)
    }
    return faces
  }
  return {scene,example,implement,plate,noBay,crates}
}
module.exports={art,doors,hosts,loads,mesh,prepare,manifest,aboard,stage}
