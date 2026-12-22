// Run with node from the project root. Use the production float3/float3/float4
// vehicle mesh layout and the pickup's Unity serialization version.
const fs = require('node:fs'), crypto = require('node:crypto')
require('../doryIsoRig.js')
require('../fleet-cargo-kit/fleetCargoIsoRig.js')
require('./bunk/bunk.rig.js')
require('./utility/utility.rig.js')
const folder = 'Assets/_Project/Data/Vehicles/'
const ledger = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/'
const read = file => fs.readFileSync(file, 'utf8').replaceAll('\r','')
const write = (file,text) => fs.writeFileSync(file,text)
const vec = ([x,y,z]) => '{x: '+x+', y: '+y+', z: '+z+'}'
function meta(path, importer) {
  const file = path+'.meta'
  if (!fs.existsSync(file)) write(file,'fileFormatVersion: 2\nguid: '+crypto.randomUUID().replaceAll('-','')+'\n'+importer+'\n')
  return read(file).match(/guid: (\w+)/)[1]
}
function bake(rig, body) {
  const s = rig.BODIES[body], key = 'trailer_'+body
  const opts = {body, paint:'red', tow:'dually', gear:1}
  const faces = rig.assembly(rig.resolve(opts)).faces
  const mats = rig.makeMats(opts), cargo = FleetCargoIso
  // At 32 px/m a 36 mm upright can disappear between samples. Thicken
  // the lattice on both axes, with bright end uprights against the load.
  if (s.family === 'utility') {
    const spacing = (s.w/2-.06)/6
    for (const f of faces.filter(f=>f.part==='gate' && f.mat==='galv')) {
      const j = Math.round(f.v[0][0]/spacing)
      f.v = f.v.map(([x,y,z])=>[j*spacing+(x-j*spacing)*1.9, -s.l/2+(y+s.l/2)*1.5, z])
      if (Math.abs(j)===6 || j===0) f.mat='trim'
    }
  } else {
    // A contrasting cap, reflective stripe and handle on the rig's winch post.
    const y = s.l/2+.29, z = s.cradle.origin[2]+.46
    cargo.box(faces,0,y,z+.11,.18,.16,.31,'paint')
    cargo.box(faces,0,y,z+.30,.185,.165,.06,'trim')
    cargo.box(faces,0,y,z+.42,.22,.19,.08,'lensA')
    cargo.box(faces,.25,y+.14,z+.085,.16,.07,.075,'lensA')
  }
  function load(list,at,colors) {
    for (const f of cargo.place(list,at)) {
      if (f.mat !== 'iron') {
        const name = 'load_'+f.mat
        let ramp = colors[f.mat].ramp
        if (ramp.length === 3) ramp = ramp.flatMap(c=>[c,c])
        mats[name] = {ramp}
        f.mat = name
      }
      faces.push(f)
    }
  }
  if (s.cradle) {
    const [x,y,z] = s.cradle.origin
    load(DoryIso.faceList(),{x,y,z},DoryIso.matsFor().MATS)
  } else {
    const slots = require('./utility/utility.gameplay.json').bodies[body].cargo.bays[0].palletSlots
    for (const slot of slots) load(cargo.faces({key:'palletload.fish_totes'}),slot.anchor,cargo.MATS)
  }
  const pieces = ['wheelL1','wheelR1','gear']
  const paths = []
  function asset(part, pivot) {
    const list = faces.filter(f=>part ? f.part===part : !pieces.includes(f.part))
    const names = [...new Set(list.map(f=>f.mat))]
    if (names.length>16 || !list.length) throw Error(names)
    let vertices=[], indices=[], lo=[Infinity,Infinity,Infinity], hi=lo.map(x=>-x)
    for (const f of list) {
      const [a,b,c]=f.v, u=b.map((x,i)=>x-a[i]), v=c.map((x,i)=>x-a[i])
      const n=[0,1,2].map(i=>u[(i+1)%3]*v[(i+2)%3]-v[(i+1)%3]*u[(i+2)%3])
      const normal=n.map(x=>x/(Math.hypot(...n)||1)), base=vertices.length/10
      for (let i=2;i<f.v.length;i++) indices.push(base,base+i-1,base+i)
      for (const p of f.v) {
        p.forEach((x,i)=>{lo[i]=Math.min(lo[i],x);hi[i]=Math.max(hi[i],x)})
        vertices.push(...p,...normal,names.indexOf(f.mat),f.b||0,f.db||0,0)
      }
    }
    const file = part ? 'Wheels/'+key+'_'+part : 'Meshes/'+key+'VehicleMesh'
    const name = file.split('/')[1], path=folder+file+'.asset'
    const id = part ? 'vehicleprop.'+key+'_'+part.toLowerCase() : s.id
    const guid = meta(path,'NativeFormatImporter:\n  mainObjectFileID: 11400000')
    const record = ledger+guid+'.json'
    write(record,JSON.stringify({Type:'HiddenHarbours.Core.'+(part?'HullPropMeshDef':'VehicleMeshDef'),Guid:guid,Id:id},null,2)+'\n')
    meta(record,'TextScriptImporter: {}')
    let yaml = read(folder+(part?'Wheels/banks_pickup_crew_short_WheelRL':'Meshes/banks_pickup_crew_shortVehicleMesh')+'.asset')
    yaml=yaml.slice(0,yaml.indexOf('  Ramps:'))
    const field = (k,v)=>{yaml=yaml.replace(new RegExp('('+k+': ).*','g'),'$1'+v)}
    field('m_Name',name)
    field('Id',id)
    field('SourceRigPath','docs/art/rigs/trailer-kit-2/'+s.family+'/'+s.family+'.rig.js')
    field('SourceFaceBuilder','assembly(resolve('+JSON.stringify(opts)+')).faces')
    field('indexCount',indices.length)
    field('vertexCount',vertices.length/10)
    field('m_VertexCount',vertices.length/10)
    field('m_Center',vec(lo.map((x,i)=>(x+hi[i])/2)))
    field('m_Extent',vec(lo.map((x,i)=>(hi[i]-x)/2)))
    field('m_IndexBuffer',Buffer.from(new Uint16Array(indices).buffer).toString('hex'))
    field('m_DataSize',vertices.length*4)
    field('_typelessdata',Buffer.from(new Float32Array(vertices).buffer).toString('hex'))
    yaml+='  Ramps:\n'
    for (const mat of names) {
      yaml+='  - Colors:\n'
      for(const hex of mats[mat].ramp) {
        const [r,g,b] = hex.slice(1).match(/../g).map(x=>parseInt(x,16))
        yaml+='    - serializedVersion: 2\n      rgba: '+(r+256*g+65536*b+4278190080)+'\n'
      }
      yaml+='    Offset: 0\n    _hasDitherWeight: 1\n    _ditherWeight: 0\n'
    }
    const {W,H,pivot:p,defaultElev} = s.cell
    yaml+='  LightN: '+vec(rig.LN)+'\n  Gain: '+rig.GAIN+'\n  Bias: '+rig.BIAS+'\n  Bayer16:\n'
    for(const n of rig.BAYER.flat()) yaml+='  - '+n+'\n'
    yaml+='  PivotPx: {x: '+p.x+', y: '+p.y+'}\n  PxPerMetre: '+rig.PX+'\n  CellW: '+W+'\n  CellH: '+H+'\n  ElevationDeg: '+defaultElev+'\n'
    if (part) yaml+='  PivotLocalMeters: '+vec(pivot)+'\n'
    else {
      yaml+='  AzimuthCounterClockwise: 1\n  WheelbaseMeters: '+(s.pin-s.axles[0])+'\n  FrontTrackMeters: '+2*s.track+'\n  WheelRadiusMeters: '+s.radius+'\n  RearAxleY: '+s.axles[0]+'\n  TireWidthMeters: '+s.tyre+'\n'
      yaml+='  ColliderMinMeters: '+vec(lo)+'\n  ColliderMaxMeters: '+vec(hi)+'\n'
      yaml+='  DoorGroups:\n  - Id: gear\n    Slots:\n    - gear\n    Work: 1\n  Wheels:\n'
      pieces.forEach((slot,i)=>{
        yaml+='  - Slot: '+slot+'\n    Prop: {fileID: 11400000, guid: '+paths[i]+', type: 2}\n    Motion: '+(i===2?4:2)+'\n    Side: '+i+'\n'
        if (i===2) yaml+='    SlidePath:\n    - T: 0\n      OffsetMeters: {x: 0, y: 0, z: 0}\n    - T: 1\n      OffsetMeters: {x: 0, y: 0, z: 0.215}\n'
      })
    }
    yaml+='  FlatTones: 1\n'
    write(path,yaml)
    return guid
  }
  for (const [i,slot] of pieces.entries()) paths.push(asset(slot,i===2?[0,0,0]:[i?s.track:-s.track,s.axles[0],s.radius]))
  console.log(body,asset(null))
}
bake(BunkTrailerIso,'bunk_dory')
bake(UtilityTrailerIso,'utility_short')