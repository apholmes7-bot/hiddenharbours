// node write.cjs [family] --write    or omit --write for a read-only comparison
const fs=require('node:fs'),vm=require('node:vm'),crypto=require('node:crypto')
const assert=require('node:assert/strict'), cp=require('node:child_process')
const {bounds,tow,source}=require('./sources.cjs')
const chassis=require('./chassis.cjs'),raster=require('./raster.cjs'), models=require('./models.cjs')
const {cargo}=require('./cargo.cjs'), {proofs}=require('./proofs.cjs'), {verify}=require('./check.cjs')
process.chdir(__dirname)
const write=process.argv.includes('--write')
const pick=process.argv.slice(2).find(a=>!a.startsWith('--'))
if(pick&&!models[pick])throw Error('Unknown family')
const format=(x,space=2)=>JSON.stringify(x,(_,v)=>typeof v==='number'?+v.toFixed(9):v,space)
// Use one compact record per slot so that a geometry change has a local diff.
function sidecarText(data){
  const lines=[]
  return JSON.stringify(data,(_,v)=>{
    if(v&&v.excludes&&v.accepts){lines.push(format(v,0));return '@slot'+(lines.length-1)}
    return typeof v==='number'?+v.toFixed(9):v
  },2).replace(/"@slot(\d+)"/g,(_,i)=>lines[i])+'\n'
}
function output(path,data){
  if(write)fs.writeFileSync(path,data)
  else assert(fs.readFileSync(path).equals(Buffer.from(data)),'Stale '+path)
}
const {BODY}=source('road-fleet-kit/boxtruck-conventional/convBoxIsoRig.js').ConvBoxIso
const {TrailerIso:shared,inspect:{LENSR,LENSA,wheelAt}}=source('road-fleet-kit/trailers/trailerIsoRig.js','LENSR,LENSA,wheelAt')
const jobs={fish:['white','teal'],chandler:['blue','gold'],fuel:['red','cream'],supply:['sage','cream'],movers:['cream','red']}
const palette={paints:{},jobs:{},materials:{trim:BODY.white,rubber:shared.RUBBER,iron:shared.IRON,
  galv:shared.GALV,wood:shared.WOOD,lensA:LENSA,lensR:LENSR,teal:BODY.teal,blue:BODY.blue,red:BODY.red,
  cream:BODY.cream,glass:shared.GLASSD}}
// Reuse the fleet's wheel directly. Re-index the outer hub once, then mirror
// it on the street side. Turn the 14-sided tyre a quarter revolution so a
// vertex actually meets the road at rest. Keep no procedural tread closures.
const wheel=[]
wheelAt(wheel,0,0,1,0,0)
const indices=new Map()
palette.points=[]
palette.wheel=wheel.map(({v,mat,b})=>[({alloy:'galv',chrome:'trim'})[mat]||mat,b,v.map(([x,y,z])=>{
  const point=[2*x,1-2*z,2*y], key=point.join()
  if(!indices.has(key)){indices.set(key,indices.size);palette.points.push(point)}
  return indices.get(key)
})])
for(const k of ['white','blue','greyShingle','red'])palette.paints[k]=BODY[k]
for(const [k,[paint,panel]] of Object.entries(jobs)){
  palette.paints[k]=BODY[paint];palette.jobs[k]=BODY[panel]
}
const ids=Object.values(models).flatMap(m=>Object.values(m.specs).map(s=>s.id))
assert.equal(new Set(ids).size,ids.length)
for(const id of ids)assert.match(id,/^[a-z]+\.[a-z][a-z0-9_]+$/)
const scan=cp.spawnSync('git',['grep','-I','-F','-l',...ids.flatMap(id=>['-e',id]),'--',
  '../../../../Assets/_Project/Data','../',':!./'],{encoding:'utf8'})
assert.equal(scan.status,1,scan.stdout+scan.stderr)
function body(V,key){
  const s=V.BODIES[key],{faces,axes,ties,lamps}=V.assembly(V.resolve({body:key}))
  const {lo,hi}=bounds(faces)
  const WHEELS={},DOORS={}
  for(const [name,law] of Object.entries(axes)){
    if(law.units)WHEELS[name]=law
    else if(name!=='gear')DOORS[name]=law
  }
  const C=s.mates.map(({key:vehicle,type,z})=>{
    const t=tow(vehicle)
    return {vehicle,type,pos:[0,s.pin,z],height_m:z,target:t.pos,sidecar:t.sidePath,
      ratedTowKg:null,ratedVerticalKg:null,enabled:false,status:'disabled',
      reasons:['missing tow rating','missing vertical rating',...(s.boat==='fast'?['specialist drawing pending tow and route approval']:[])]}
  })
  const info=cargo(s,axes,ties)
  const bay=info.bays[0], index=faces.findIndex(f=>f.part==='lettering')
  return {id:s.id,schema:'fleet-cargo/1',pick:key,label:s.label,kind:'towed_bodies',BODY:{loa_m:hi[1]-lo[1],width_m:hi[0]-lo[0],height_m:hi[2],
    deck_z:s.deck,axles_y:s.axles,wheels:s.axles.length*(s.semi?4:2),tare_kg:s.tare,payload_kg:s.payload,
    collider_bbox:{x:[lo[0],hi[0]],y:[lo[1],hi[1]],z:[0,hi[2]]}},
    COUPLING:C,GEAR:{...axes.gear,parked:1,coupled:0},WHEELS:{source:'road-fleet-kit/trailers/trailerIsoRig.js / wheelAt',radius_m:s.radius,track_m:s.track*2,
      tyre_width_m:s.tyre,duals:s.semi,roll:'roll + wL or wR + individual key, revolutions',parts:WHEELS},
    DOORS,ATTACH:{lamps,tie_downs:ties},LETTERING:[{side:'right',face:index,quad:faces[index].v}],
    CARGO:{deck:{polygon:bay.poly,z:s.deck},tie_downs:ties},cargo:info,
    THRESHOLD:bay.interact.map(k=>k.at),
    INTERACT:bay.interact.map(k=>({id:k.id,action:k.action,at:k.at,reach_point:k.reach}))}
}
function run(family,{label,draw,specs}){
  const globalName=family.split('_').map(v=>v[0].toUpperCase()+v.slice(1)).join('')+'TrailerIso'
  const rig=family+'.rig.js'
  const script='// Standalone metric rig. Rebuild from the kit sources with write.cjs.\n'+
    'globalThis.'+globalName+' = ('+chassis.toString()+')(\n'+format(specs,1)+',\n'+format(palette,0)+',\n'+draw.toString()+',\n'+raster.toString()+');\n'
  const ctx={}
  vm.runInNewContext(script,ctx,{filename:rig})
  const V=ctx[globalName], each=fn=>Object.fromEntries(V.list().map(key=>[key,fn(V.BODIES[key],key)]))
  const meta={rig,exportSymbol:globalName,kind:'towed_bodies',label,derivedFromRigSha256:crypto.createHash('sha256').update(script).digest('hex')}
  const sidecar={...meta,variant:family,cargo_schema:'fleet-cargo/1',
    frame:{units:'metres',scale_px_per_m:32,origin:'body centre on road',axes:'+x curb, +y nose, +z up',
      heading_independent:true,cells:each(s=>s.cell)},
    bodies:each((s,k)=>({...body(V,k),rig:'trailer-kit-2/'+family+'/'+rig,
      sidecar:'trailer-kit-2/'+family+'/'+family+'.gameplay.json',derivedFromRigSha256:meta.derivedFromRigSha256}))}
  if(Object.values(specs)[0].semi) sidecar.KINGPIN={
    coupling_point_by_body:each(s=>[0,s.pin,1.18]),width_m:2.44,set_from_nose_m:.9,coupled_deck_z:1.18,
    pin:{r:.045,z:[1.04,1.18]},nose_swing_r_m:Math.hypot(.9,1.22),
    off_tracking_inputs:{kingpin_to_axle_centre_m:each(s=>s.pin-s.axles.reduce((a,b)=>a+b)/s.axles.length),
      tail_swing_r_m:each(s=>s.pin+s.l/2)}}
  const contract={...meta,kit:'trailer-kit-2/'+family,bake:{scale_px_per_m:32,dirs:8,order:V.order,
    camera:{elev_deg:40,step_deg:45,projection:'orthographic, clockwise from north, 1 pixel samples'},
    keyline:{default:false},shading:{gain:V.GAIN,bias:V.BIAS,dith:0},cells:sidecar.frame.cells},
    paints:Object.keys(V.BODY),exports:Object.keys(V),bodies:{}}
  const dir=family+'/'
  if(write)fs.mkdirSync(family,{recursive:true})
  output(dir+rig,script)
  output(dir+family+'.gameplay.json',sidecarText(sidecar))
  const disk=JSON.parse(fs.readFileSync(dir+family+'.gameplay.json'))
  output(dir+'harness.html',fs.readFileSync('harness.in','utf8').replaceAll('@RIG@',rig).replaceAll('@NAME@',globalName).replaceAll('@LABEL@',label))
  for(const key of V.list()){
    const d=disk.bodies[key]
    const checks=verify(V,key,d)
    const names=[key+'-1x.png',key+'-4x.png']
    contract.bodies[key]={id:d.id,viewOptions:{body:key},dims:d.BODY,proofs:names,...checks}
    const images=proofs(V,key,d)
    names.forEach((n,i)=>output(dir+n,images[i]))
    console.log(key,checks.faces,'faces',checks.used,'materials',checks.full,'loaded',checks.worst_m.toExponential(2),'m')
  }
  output(dir+family+'.contract.json',JSON.stringify(contract,null,2)+'\n')
}
for(const [family,m] of Object.entries(models))if(!pick||pick===family)run(family,m)
