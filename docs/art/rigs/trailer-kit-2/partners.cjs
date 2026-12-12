// Optional cross-draft check and plate. Reads Git objects, never another
// kit's working directory. Fetch the two review heads first (see README).
const cp=require('node:child_process'),fs=require('node:fs'),vm=require('node:vm')
const assert=require('node:assert/strict')
const {layout,png,canvas}=require('./plates.cjs')
const {cargoTypes}=require('./cargo.cjs')
const {bounds}=require('./sources.cjs')
const raster=require('./raster.cjs')
process.chdir(__dirname)
const cargoRev='ac4efd4835f2b91b930a0f517d03518d92cb0d54'
const truckRev='ac210b23b7c01125810f90b4b779b9d98b276b20'
const write=process.argv.includes('--write')
const git=(...args)=>cp.execFileSync('git',args,{encoding:'utf8',maxBuffer:12e6})
const folder=rev=>'docs/art/rigs/'+(rev===cargoRev?'fleet-cargo-kit':'road-fleet-kit-2')+'/'
const show=(rev,file)=>git('show',rev+':'+folder(rev)+file)
const files=rev=>git('ls-tree','-r','--name-only','--full-tree',rev,'--',':(top)'+folder(rev))
  .trim().split('\n').map(f=>f.slice(folder(rev).length))
function output(name,b){
  if(write)fs.writeFileSync(name,b)
  else assert(fs.readFileSync(name).equals(Buffer.from(b)),name)
}
const json=file=>JSON.parse(fs.readFileSync(file))
const scope={require:id=>{assert.equal(id,'node:assert/strict');return assert},module:{}}
vm.runInNewContext(show(cargoRev,'schema.cjs'),scope)
const schema=scope.module.exports
vm.runInNewContext(show(cargoRev,'fleetCargoIsoRig.js'),scope)
const art=scope.FleetCargoIso,loads=JSON.parse(show(cargoRev,'loads.json'))
for(const [key,[w,d,h,m,n]] of Object.entries(cargoTypes)){
  const l=loads[key]
  assert(l,key)
  assert.deepEqual([w,d,h,m],[l.width,l.depth,l.height,l.kg],key)
  assert(n<=l.stack,key)
}
const ids=new Set(),vehicles=[],peers={cargoRev,truckRev,vehicles:[],bodies:{}}
function collect(data,unique=false){
  if(!data||typeof data!=='object')return
  if(data.id&&data.id.includes('.')){
    if(unique)assert(!ids.has(data.id),'Duplicate '+data.id)
    ids.add(data.id)
  }
  for(const v of Object.values(data))collect(v,unique)
}
for(const file of files(cargoRev).filter(p=>p.startsWith('vehicle')&&p.endsWith('.json'))){
  const data=JSON.parse(show(cargoRev,file))
  collect(data)
}
for(const file of files(truckRev).filter(p=>p.endsWith('.gameplay.json'))){
  const doc=JSON.parse(show(truckRev,file))
  collect(doc)
  const hitch=doc.TOW?.hitch, fifth=doc.TOW?.fifth_wheel
  for(const [type,target] of [['ball',hitch?.coupling_point||hitch?.ball],['kingpin',fifth?.coupling_point]]){
    const blocked=type==='kingpin'&&doc.cargo.extra?.coupling?.includes('1.466')
    if(!target&&(hitch||fifth||type==='kingpin'))continue
    peers.vehicles.push({id:doc.id,file,blocked:!!blocked,type:target?type:null,target:target||null,towKg:blocked?null:doc.TOW?.max_kg??null})
    if(!target)continue
    const ctx={}
    vm.runInNewContext(show(truckRev,doc.rig.replace('road-fleet-kit-2/','')),ctx)
    const V=ctx[doc.exportSymbol],o={variant:doc.pick,hitch:true}
    const actual=V.anchors(0,o)[type==='kingpin'?'fifthWheel':'hitch'].m
    assert(Math.hypot(...actual.map((v,i)=>v-target[i]))<=.01,doc.id)
    vehicles.push({id:doc.id,type,target,blocked,
      max:doc.TOW.max_kg,faces:V.mesh(o),mats:V.makeMats(V.resolve(o))})
  }
}
function shot(dir,groups,name){
  const t=-dir*Math.PI/4,e=40*Math.PI/180
  const lo=[Infinity,Infinity],hi=[-Infinity,-Infinity]
  for(const {faces,offset:[a,b,c]} of groups)for(const f of faces)for(const [i,j,k] of f.v){
    const x=i+a,y=j+b,z=k+c
    const uv=[(x*Math.cos(t)-y*Math.sin(t))*32,
      -32*((x*Math.sin(t)+y*Math.cos(t))*Math.sin(e)+z*Math.cos(e))]
    for(let i=0;i<2;i++){lo[i]=Math.min(lo[i],uv[i]);hi[i]=Math.max(hi[i],uv[i])}
  }
  const W=Math.ceil(hi[0]-lo[0])+14,H=Math.ceil(hi[1]-lo[1])+14
  const pivot={x:7-Math.floor(lo[0]),y:7-Math.floor(lo[1])}
  const im=canvas(W,H,0xe7e9e0)
  im.blit({w:W,h:H,rgba:raster(dir,{W,H,pivot},groups)},0,0)
  return {name,im}
}
const cache={}
function loaded(host,bay,kind,slots,kg){
  const props=cache[kind]??=art.cargo(kind)
  const translate={steel:'galv',white:'trim',amber:'lensA',green:'teal',tan:'cream'}
  const faces=props.map(f=>({...f,mat:translate[f.mat]||f.mat}))
  const {lo,hi}=bounds(faces),l=loads[kind]
  assert(hi[0]-lo[0]<=l.width+1e-6&&hi[1]-lo[1]<=l.depth+1e-6&&hi[2]-lo[2]<=l.height+1e-6,kind)
  const groups=[host]
  for(const s of slots){
    const {x,y,z}=s.anchor
    groups.push({faces,mats:host.mats,offset:[x,y,z]})
  }
  const used=new Set(groups.flatMap(g=>g.faces.map(f=>f.mat)))
  assert([...used].every(k=>host.mats[k])&&used.size<=14)
  return {groups,load:{kind,count:slots.length,grossKg:kg*slots.length,materials:used.size}}
}
for(const family of fs.readdirSync('.').filter(k=>fs.existsSync(k+'/'+k+'.gameplay.json'))){
  const doc=json(family+'/'+family+'.gameplay.json'), ctx={}
  vm.runInNewContext(fs.readFileSync(family+'/'+doc.rig,'utf8'),ctx)
  const V=ctx[doc.exportSymbol],rows=[]
  for(const [key,d] of Object.entries(doc.bodies)){
    const s=V.BODIES[key],bay=d.cargo.bays[0],mates=[]
    collect({id:d.id,cargo:{bays:d.cargo.bays}},true)
    const {schema:version,id,rig,sidecar,pick,derivedFromRigSha256,cargo}=d
    schema.validate({schema:version,id,rig,sidecar,pick,derivedFromRigSha256,cargo})
    const options={body:key,paint:s.job||'chandler'}
    const shots=[]
    for(const v of vehicles){
      const link=d.COUPLING.find(k=>k.type===v.type&&Math.abs(k.height_m-v.target[2])<=.01)
      if(!link)continue
      const opts={...options,gear:0,tow:link.vehicle},A=V.anchors(0,opts)
      const p=(A.kingpin||A.coupler).m
      const offset=[p[0]-v.target[0],p[1]-v.target[1],0]
      const error=Math.hypot(...p.map((x,i)=>x-offset[i]-v.target[i]))
      assert(error<=.01)
      const gross=s.tare+s.payload
      const status=v.blocked?'rails foul':v.max<s.tare?'over empty':v.max==null?'unrated':v.max>=gross?'within gross':'over gross'
      mates.push({truck:v.id,type:v.type,tongue:link.vehicle,error_m:error,status,
        enabled:false,reasons:['missing vertical rating',...(v.blocked?['display-only plate and rail conflict']:[]),
          ...(s.boat==='fast'?['specialist drawing pending tow and route approval']:[])],
        towKg:v.blocked?null:v.max??null,verticalRatingKg:null,maxCargoKg:v.blocked||v.max==null?null:Math.min(s.payload,Math.max(0,v.max-s.tare))})
      shots.push(shot(shots.length%2?7:1,[{faces:V.mesh(opts),mats:V.makeMats(opts),offset:[0,0,0]},{...v,offset}],
        key+' / '+v.id.split('.')[1]+' / '+status))
    }
    for(let i=0;i<shots.length;i+=4)rows.push(shots.slice(i,i+4))
    const opts={...options,rack:s.removable}
    let faces=V.mesh(opts)
    if(s.cover)faces=faces.filter(f=>!['roof','barnL','barnR','ramp'].includes(f.part)&&
      (f.part!=='shell'||f.v.every(([x,y])=>x>0||y>s.l/2-.2)))
    const host={faces,mats:V.makeMats(opts),offset:[0,0,0]}
    // Count against the uncut host, including all hidden panels. The same
    // palette keys are present for all paint, weather and night selections.
    const complete={...host,faces:V.mesh(opts)}
    const palletMaterials={}
    for(const k of bay.palletSlots[0].accepts)
      palletMaterials[k]=loaded(complete,bay,k,bay.palletSlots,0).load.materials
    const kind=s.family==='live_fish'?'palletload.fish_totes':'palletload.groceries'
    const count=bay.palletSlots.length,kg=Math.min(loads[kind].kg,Math.floor(s.payload/count))
    const {groups,load}=loaded(host,bay,kind,bay.palletSlots,kg)
    assert(load.grossKg<=s.payload)
    load.materials=palletMaterials[kind]
    for(const m of mates){
      assert(!m.enabled&&m.verticalRatingKg===null)
      if(m.status==='rails foul')assert(m.maxCargoKg===null&&m.towKg===null)
    }
    peers.bodies[key]={id:d.id,mates,load,palletMaterials}
    rows.push([shot(7,groups,key+' / '+count+' X '+kg+' KG / '+load.materials+' MATERIALS'),
      shot(2,groups,'PROFILE / '+load.grossKg+' KG')])
  }
  const im=layout(family.replaceAll('_',' ')+' / FIT ONLY / TOW OFF',rows)
  for(const n of [1,4])output(family+'/fleet-'+n+'x.png',png(im,n))
}
output('partners.json',JSON.stringify(peers,null,2)+'\n')
console.log(Object.keys(peers.bodies).length,'layouts checked against',cargoRev,'and',vehicles.length,'tow builds at',truckRev)
