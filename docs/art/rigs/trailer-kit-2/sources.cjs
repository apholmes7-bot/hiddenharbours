// Read the same metric faces as the mesh extractor. Widen private exports in
// the proof VM only. No changes to a builder, its inputs, or a file on disk.
const fs = require('node:fs'), vm = require('node:vm'), path = require('node:path')
const root = path.resolve(__dirname, '..'), project = path.resolve(root, '../../../Assets/_Project')
const read = file => fs.readFileSync(path.resolve(root, file), 'utf8')
const json = file => JSON.parse(read(file))
function source(file, names = '', context = {}) {
  let src = read(file)
  if (names) {
    const end = src.indexOf('})(typeof')
    if (end < 0) throw Error(file)
    src = src.slice(0,end) + '\nroot.inspect={' + names + '};\n' + src.slice(end)
  }
  vm.runInNewContext(src, context, {filename:file})
  return context
}
function bounds(faces) {
  const lo=[Infinity,Infinity,Infinity], hi=lo.map(n=>-n)
  for(const f of faces) for(const p of f.v) for(let i=0;i<3;i++){
    lo[i]=Math.min(lo[i],p[i])
    hi[i]=Math.max(hi[i],p[i])
  }
  return {lo,hi}
}
const paths = {
  dually:'dually-iso-kit/vehicleIsoRig', high:'road-fleet-kit/hightop-van/vanIsoRig',
  m350:'modern350-kit/modern350.rig', m2500:'modern2500-kit/modern2500.rig',
  m3500:'modern3500-kit/modern3500.rig', tractor:'tractor-kit/tractorIsoRig',
  quad:'atv-pack/atvIsoRig', aero:'road-fleet-kit/semi-aero/aeroSemiIsoRig',
  classic:'road-fleet-kit/semi-classic/classicSemiIsoRig'
}
const cache = {}
function tow(key){
  if (cache[key]) return cache[key]
  const file=paths[key], stem=file.split('/').pop()
  const sidePath='gameplay/vehicles/'+fs.readdirSync(root+'/gameplay/vehicles').find(p=>p.startsWith(stem+'.'))
  const doc=json(sidePath), T=(doc.bodies?.quad || doc).TOW
  const type=T.fifth_wheel?'kingpin':T.drawbar_pin?'drawbar_pin':'ball'
  const pos=T.fifth_wheel?.coupling_point || T.drawbar_pin?.pos || T.ball || T.hitch.ball || T.hitch.coupling_point
  const context=source(file+'.js','build,makeMats,resolve'), {build,makeMats,resolve}=context.inspect
  const opts={hitch:true,weather:0,...key==='quad'?{body:'quad'}:{}}
  const rig=context[doc.exportSymbol || 'ModernTruck3500'], s=resolve(opts)
  const anchor=rig.anchors(0,opts)[{ball:'hitch',kingpin:'fifthWheel',drawbar_pin:'drawbarPin'}[type]].m
  return cache[key]={key,pos,type,anchor,sidePath,faces:build(s),mats:makeMats(s)}
}
const hulls={
  dory:['dory','Dory'], punt:['punt','Punt'], oyster:['oysterSkiff','OysterSkiff'],
  sport:['sportSkiff','SportSkiff'], bowrider:['bowrider','Bowrider'], fast:['goFast','GoFast']
}
function boat(id){
  if(cache[id]) return cache[id]
  const [stem,asset]=hulls[id], file=stem+'IsoRig.js'
  const def=read(project+'/Data/Boats/'+asset+'.asset')
  const mass=Number(def.match(/  MassKg: ([\d.]+)/)[1]), kind=def.match(/  Id: (\S+)/)[1]
  const ctx=source(file,id==='punt'?'F,palette,motorFaces':'')
  const rig=Object.values(ctx)[0]
  let faces, mats
  if(id==='punt'){
    faces=ctx.inspect.F.concat(ctx.inspect.motorFaces({tilt:28}))
    mats=ctx.inspect.palette({}).mats
  } else {
    faces=rig.faceList({})
    mats=rig.matsFor(rig.defaultScheme).MATS
    if(id==='sport'){
      const motor=source('skiffMotorRig.js','motorFaces,MATS').inspect
      faces=faces.concat(motor.motorFaces({tilt:35}).map(f=>({...f,mat:'motor_'+f.mat})))
      for(const [k,v] of Object.entries(motor.MATS)) mats['motor_'+k]=v
    }
  }
  return cache[id]={file,kind,mass,faces,mats,...bounds(faces)}
}
function gear(id){
  if(cache[id])return cache[id]
  let faces, mats
  const iso=source('deck-loop-kit/Art/isoSolid.js')
  const pot=source('deck-crate-kit/deckPotRig.js','',iso).DeckPot
  faces=pot.faces(false)
  mats=pot.MATS
  return cache[id]={faces,mats,stack:pot.STACK,dims:pot.DIMS,...bounds(faces)}
}
module.exports={read,source,project,bounds,tow,boat,gear}
