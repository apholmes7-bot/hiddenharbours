const fs=require('node:fs'),assert=require('node:assert/strict'),crypto=require('node:crypto')
const {boat,tow,source,bounds,read,project}=require('../trailer-kit-2/sources.cjs')
const {layout,png}=require('../trailer-kit-2/plates.cjs'),raster=require('../trailer-kit-2/raster.cjs')
const {minimum,fit}=require('../trailer-kit-2/cradle.cjs'),yard=require('./runtime.cjs')
process.chdir(__dirname)
const write=process.argv.includes('--write')
function emit(file,data){
  if(write)fs.writeFileSync(file,data)
  else assert(fs.readFileSync(file).equals(Buffer.from(data)),file)
}
const json=v=>JSON.stringify(v,null,2)+'\n'
const trailers=k=>Object.values(source('trailer-kit-2/'+k+'/'+k+'.rig.js'))[0]
const {trim,rubber,iron,galv,wood,teal,blue,red,cream,glass}=trailers('bunk').MATS
const mats={trim,rubber,iron,galv,wood,teal,blue,red,cream,glass,rust:{...red,ramp:[...wood.ramp.slice(0,4),...red.ramp.slice(-2)]},grey:{...galv,off:-1}}
const bodies={},records={},sides=[-1,1],dirs=[0,1,2,3,4,5,6,7]
let s,rec,key,part
function begin(name,kg,hulls=[],kind='haulout'){
  key=name;part='fixed'
  s=bodies[key]={parts:[],axes:{},points:{work:[1,0,0]},cell:{W:128,H:128,pivot:{x:64,y:64},defaultElev:40}}
  if(['spares','ladder','washer','jack_dolly','chocks'].includes(key))kind='yard'
  rec=records[key]={id:'yard.'+key,kind,kg,hulls,contacts:[],points:s.points,axes:s.axes}
}
function slide(name,delta,rest=0){part=name;s.axes[name]={delta,rest,range:[0,1],faces:'part='+name}}
function face(m,...v){s.parts.push([m,part,'face',...v])}
function bar(a,b,r,m='galv',n=8){s.parts.push([m,part,'bar',a,b,r,n])}
function box(x,y,z,w,l,h,m='teal',slope=0){
  s.parts.push([m,part,"box",x,y,z,w,l,h,slope])
}
const add=(a,b)=>a.map((x,i)=>x+b[i])
const move=(g,offset=[0,0,0],transform=p=>p)=>({mats:g.mats,faces:g.faces.map(f=>({...f,v:f.v.map(p=>transform(add(p,offset)))}))})
function model(o={}){
  return {faces:yard({[key]:s},mats,raster).build(o),mats}
}
function check(){
  const g=model(),{lo,hi}=bounds(g.faces)
  rec.size=hi.map((x,i)=>x-lo[i])
  let R=0,Z=0
  for(const weather of [false,true])for(const t of [0,.25,.5,.75,1]){
    const f=model({weather,...Object.fromEntries(Object.keys(s.axes).map(k=>[k,t]))}).faces
    rec[weather?'aged':'fresh']=[...new Set(f.map(p=>p.mat))]
    assert(rec[weather?'aged':'fresh'].length<=14)
    f.forEach(({v,mat,axis},i)=>{
      assert(mats[mat]);const a=s.axes[axis]
      v.forEach(([x,y,z],j)=>{
        R=Math.max(R,Math.hypot(x,y));Z=Math.max(Z,Math.abs(z))
        ;[x,y,z].forEach((q,k)=>{
          let d=a?a.delta[k]*(t-a.rest):0
          if(f[i].part==='payout'&&k===1&&g.faces[i].v[j][1]<s.cable.from[1]-.1)d=-s.cable.paidOutPerUnit*t
          assert(Math.abs(q-g.faces[i].v[j][k]-d)<1e-8,key)
        })
      })
    })
  }
  const x=Math.ceil(R*32)+6,y=Math.ceil((R*.65+Z*.77)*32)+6
  s.cell={W:2*x,H:2*y,pivot:{x,y},defaultElev:40}
  return g
}
function tile(name,groups,dir=1){
  const c=Math.cos(-dir*Math.PI/4),sn=Math.sin(-dir*Math.PI/4),e=40*Math.PI/180
  let l=Infinity,r=-Infinity,t=Infinity,b=-Infinity
  for(const g of groups)for(const f of g.faces)for(const [x,y,z] of f.v){
    const u=32*(x*c-y*sn),v=-32*((x*sn+y*c)*Math.sin(e)+z*Math.cos(e))
    l=Math.min(l,u);r=Math.max(r,u);t=Math.min(t,v);b=Math.max(b,v)
  }
  const W=Math.max(80,Math.ceil(r-l)+16),H=Math.max(56,Math.ceil(b-t)+16)
  const rgba=raster(dir,{W,H,pivot:{x:(W-l-r)/2,y:(H-t-b)/2}},groups)
  return {name,im:{w:W,h:H,rgba}}
}
function sheet(name,rows){
  const study=records[name]?.hulls.find(id=>id.startsWith('hull.'))
  const image=layout(study?name.split('_')[0]+' / '+study:name.replaceAll('_',' '),rows)
  for(const scale of [1,4])emit(name+'-'+scale+'x.png',png(image,scale))
}
function headings(g){
  const tiles=dirs.map(i=>tile(['N','NE','E','SE','S','SW','W','NW'][i],Array.isArray(g)?g:[g],i))
  return [tiles.slice(0,4),tiles.slice(4)]
}
const cos=1/Math.hypot(1,.15),sin=.15*cos
const incline=([x,y,z])=>[x,y*cos-z*sin,y*sin+z*cos]
function band(g,h){
  const faces=[...g.faces]
  for(const f of g.faces){
    let v=f.v
    for(const sign of [-1,1]){
      let out=[]
      for(let i=0;i<v.length;i++){
        const p=v[i],q=v[(i+1)%v.length],a=sign*(p[2]-h)+.032,b=sign*(q[2]-h)+.032
        if(a>=0)out.push(p)
        if((a>=0)!=(b>=0))out.push(p.map((x,j)=>x+(q[j]-x)*a/(a-b)))
      }
      v=out
    }
    if(v.length>=3)faces.push({v,mat:'water'})
  }
  return {faces,mats:{...g.mats,water:{ramp:[teal.ramp.at(-1)]}}}
}
const {profiles,launchAt,assign,auditFleet}=require('./routes.cjs')
const defs={}
for(const file of fs.readdirSync(project+'/Data/Boats').filter(k=>k.endsWith('.asset'))){
  const raw=read(project+'/Data/Boats/'+file),field=k=>raw.match(new RegExp('  '+k+': (\\S+)'))?.[1]
  const id=field('Id')
  if(id?.startsWith('boat.'))defs[id]={id,L:+field('LengthMeters'),draft:+field('DraughtMeters'),kg:+field('MassKg')}
}
function launch(){
 for(const k of ['bunk','roller','tandem']){
  const V=trailers(k)
  for(const [body,T] of Object.entries(V.BODIES)){
    const B=boat(T.boat),D=defs[B.kind],Z=T.cradle.origin[2]
    const truck=tow('dually'),dy=T.pin-truck.pos[1]
    const trailer={faces:V.mesh({body,tow:'dually'}),mats:V.makeMats(V.resolve({body}))}
    const origin=[0,0,Z]
    begin('launch_'+body,2,[B.kind],'towed_bodies')
    rec.parent=T.id;rec.tow={key:'dually',offset:[0,dy,0],enabled:false,hitch:truck.pos,source:truck.sidePath}
    rec.trailerKg=T.tare;rec.boatOrigin=origin
    const Y=T.l/2+.29,H=Z+.46
    const bow=B.faces.flatMap(f=>f.v).filter(([x,y,z])=>Math.abs(x)<.12&&z<.72&&z>.22).sort((a,b)=>b[1]-a[1])[0]
    const eye=add(bow,origin)
    s.points={...s.points,work:[.78,Y,0],spool:[0,Y,H],eye,stop:[0,Y-.105,H+.06]}
    rec.points=s.points
    bar(s.points.spool,eye,.029,'red')
    bar(s.points.stop,[eye[0],eye[1]+.04,eye[2]],.05,'rubber')
    rec.contacts=T.cradle.rests
    rec.cg=[0,0];rec.margin=Math.min(...rec.contacts.map(p=>Math.abs(p.x)-p.w/2))
    assert(rec.margin>0&&rec.contacts.some(p=>p.y>rec.margin)&&rec.contacts.some(p=>p.y< -rec.margin))
    const measured=fit(T).rests
    for(const [i,p] of measured.entries()){
      const gap=p.z-rec.contacts[i].z
      assert(gap>=-1e-8&&gap<=.01)
    }
    for(const side of ['L','R'])T.axles.forEach((_,i)=>{
      const wheel=trailer.faces.filter(f=>f.axis==='wheel'+side+(i+1))
      assert(Math.abs(bounds(wheel).lo[2])<1e-6)
    })
    const gear=check()
    const village=launchAt(profiles.village,T,D,dy)
    const stock=launchAt(profiles.launch,T,D,dy)
    const reach=body==='tandem_bowrider'?2.25:body==='tandem_go_fast'?1.25:0
    const improved=launchAt(profiles.launch,T,D,dy,reach)
    Object.assign(rec,village,{profiles:{village,launch:improved},stockLaunch:stock,unlock:'later'})
    const rows=headings([move(trailer,undefined,incline),move(B,origin,incline),move(gear,undefined,incline)])
    const addition=rec
    if(reach){
      begin('extension_'+body,Math.round(14*reach),[B.kind],'towed_bodies')
      rec.parent=T.id;rec.enabled=false;rec.reach=reach
      addition.extensionBody=key
      s.points={work:[.7,0,0],socket:[0,0,.55],ball:[0,reach,.55]}
      rec.points=s.points
      box(0,reach/2,.55,.11,reach,.105,'galv')
      for(const y of [.10,reach-.10]){
        box(0,y,.55,.14,.19,.14,'teal')
        bar([-.105,y,.56],[.105,y,.56],.024,'iron')
      }
      const ext=check()
      sheet(key,headings(ext))
      key='launch_'+body
    }
    for(const [name,p] of Object.entries(addition.profiles)){
      const c=1/Math.hypot(1,p.slip.grade),u=c*p.slip.grade
      const tilt=([x,y,z])=>[x,y*c-z*u,y*u+z*c]
      const rig=[move(trailer,undefined,tilt),move(B,origin,tilt),move(gear,undefined,tilt)]
      if(p.extension)rig.push(move(built(addition.extensionBody),[0,T.pin,0],tilt))
      const vehicle=move(truck,[0,dy+p.extension,0],tilt)
      for(const [state,v] of Object.entries({...p.states,release:p.release})){
        const marked=rig.map(g=>band(g,v.water))
        const label=name+' / '+state.replaceAll('_',' ')+' / '+v.depth.toFixed(2)+' M'
        rows.push([tile(label,[...marked,vehicle],2),tile(v.stop?'STOP':p.extension?'DRY / EXTENSION':'DRY TYRES',marked,7)])
      }
    }
    sheet('launch_'+body,rows)
  }
 }
}
launch()
const {load,extras}=require('./fleet.cjs')
for(const [id,kg] of Object.entries(extras))defs['hull.'+id]={id:'hull.'+id,kg,study:true}
function supportPlan(D,g){
  // Swap horizontal axes so the same triangle clip can measure a transverse slope.
  const F=g.faces.map(f=>({v:f.v.map(([x,y,z])=>[y,x,z])}))
  const B=D.beam,L=D.L,h=.62-Math.min(0,D.lo[2]),w=Math.min(.32,B*.1)
  function pad(x,y,width,length){
    const at=(u,r,m=0)=>minimum(F,y-length/2,y+length/2,u-r,u+r,m,-m*u)
    const m=x?Math.max(-1.2,Math.min(1.2,(at(x+width*.34,.002)-at(x-width*.34,.002))/(width*.68))):0
    const z=at(x,width/2,m)+h-.001
    assert(Number.isFinite(z),D.id+' '+x+' '+y)
    return {x,y,z,width,length,m,angle:Math.atan(m)*180/Math.PI}
  }
  const n=Math.max(2,Math.ceil(L/5)),count=Math.max(3,Math.ceil(.6*L/1.8)+1)
  const rests=[]
  for(let i=0;i<n;i++)for(const side of sides)rests.push(pad(side*B*.265,L*(i/(n-1)-.5)*.48,w,.32))
  for(let i=0;i<count;i++)rests.push(pad(0,L*(i/(count-1)-.5)*.6,Math.min(.34,B*.14),.26))
  return {h,rests,n,count}
}
function stand(p,i,base=0,mode='stand'){
  const {x,y,z,width:w,length:l,m}=p
  const size=Math.min(.5,Math.abs(x)*.48),nut=z-.24-Math.abs(w*m/2)
  if(mode==='stand'){
    for(let j=0;j<3;j++){
      const a=j*2*Math.PI/3+.5,X=x+size*Math.cos(a),Y=y+size*Math.sin(a)
      bar([X,Y,.035],[x,y,nut-.08],.028,'teal',6)
      box(X,Y,.018,.105,.105,.036,'iron')
    }
  }else box(x,y,(nut+base)/2,.105,.12,nut-base,mode==='wood'?'wood':'teal')
  bar([x,y,base+.08],[x,y,nut],.051,'teal')
  box(x,y,nut,.14,.14,.06,'iron')
  if(mode==='stand')slide('screw_'+i,[0,0,-.1])
  bar([x,y,nut-.055],[x,y,z-.055],.028)
  box(x,y,z-.03,w,l,.06,'wood',m)
  part='fixed'
}
function blocks({x,y,z,width,length},base=0){
  const n=Math.max(1,Math.round((z-base-.08)/.2))
  const a=(z-base-.08)/n
  for(let i=0;i<n;i++)box(x,y,base+(i+.5)*a,width*(i%2?1.4:1.1),length*(i%2?1.1:1.45),a,'wood')
  box(x,y,z-.04,width,length,.08,'wood')
}
function verify(D,g,P){
  const {h,rests}=P
  const rotated=g.faces.map(f=>({v:f.v.map(([x,y,z])=>[x,y,z+h])}))
  for(const p of rests){
    const {x,y,z,width:w,length:l,m}=p
    const flat=rotated.map(f=>({v:f.v.map(([a,b,c])=>[a,b,c-z-m*(a-x)])}))
    p.gap=minimum(flat,x-w/2,x+w/2,y-l/2,y+l/2)
    assert(p.gap>=0&&p.gap<=.01,D.id)
  }
  rec.contacts=rests;rec.origin=[0,0,h]
  rec.cg=[0,0];rec.margin=Math.min(...rests.filter(p=>p.x).map(p=>Math.abs(p.x)-p.width/2),.24*D.L-.16)
  assert(rec.margin>0)
  s.points.work=[D.beam/2+.5,0,0]
}
function set(D,g,P,mode){
  const {h,rests,n,count}=P
  begin(mode+'_'+D.id.slice(5),Math.round(n*2*22+count*19+(mode==='stand'?0:D.L*(mode==='wood'?12:42))),[D.id])
  verify(D,g,P)
  if(mode!=='stand'){
    const m=mode==='wood'?'wood':'teal'
    for(const side of sides)box(side*D.beam*.24,0,.08,.14,D.L*.68,.16,m)
    for(const p of rests.filter(p=>p.x>0))box(0,p.y,.21,D.beam*.62,.14,.1,m)
  }
  rests.forEach((p,i)=>p.x?stand(p,i,mode==='stand'?0:.26,mode):blocks(p,mode==='stand'?0:.26))
  if(mode!=='stand')for(const p of rests.filter(p=>!p.x))box(0,p.y,.21,D.beam*.6,.12,.1,mode==='wood'?'wood':'teal')
  const gear=check(),hull=move(g,rec.origin)
  const rows=headings(gear)
  rows.push([tile('FITTED / '+D.id.slice(5).replaceAll('_',' '),[gear,hull],2)])
  if(D.L<=20)rows.push([tile('WEATHERED',[model({weather:true}),hull],5)])
  sheet(key,rows)
}
const fleet=new Map()
for(const D of Object.values(defs)){
 const g=load(D),P=supportPlan(D,g)
 D.ashore=assign(D,P)
 fleet.set(D.id.slice(5),{D,g,P})
 {
   console.log(D.id)
   set(D,g,P,'stand')
   if(D.L<=15&&D.beam>=1.4)set(D,g,P,['boat.dory','boat.dory_outboard','boat.punt','boat.punt_upgraded'].includes(D.id)?'wood':'steel')
 }
}
emit('fleet.json',json(defs))
// The rail plane is the local horizontal. Rotate the complete group once.
function carriage({D,g,P}){
  const {grade}=profiles[D.ashore.profile],cos=1/Math.hypot(1,grade),sin=cos*grade
  const incline=([x,y,z])=>[x,y*cos-z*sin,y*sin+z*cos]
  const gauge=Math.max(1.5,Math.min(D.beam*.72,9)),L=D.L,run=20/cos
  const y=L*.31,travel=run-2*y,head=L*.54
  begin('ways_'+D.id.slice(5),Math.round(115*L),[D.id])
  verify(D,g,P)
  rec.rail={gauge,run,grade,travel,head,topFromCrest:y}
  s.cable=rec.cable={from:[0,head,.47],to:[0,y,.47],paidOutPerUnit:travel}
  s.points.work=[.8,head,0]
  box(0,head,.11,1,1,.22,'iron')
  bar([0,head,.22],[0,head,.78],.26,'teal',12)
  for(const z of [.28,.68])bar([0,head,z],[0,head,z+.08],.35,'galv',12)
  for(let i=0;i<3;i++)bar([0,head,.4+i*.07],[0,head,.465+i*.07],.29,'wood',12)
  slide('travel',[0,-travel,0])
  for(const side of sides){
    const x=side*gauge/2
    box(x,0,.43,.18,2*y,.18)
    for(const Y of [-.24*L,.24*L]){
      bar([x-.09,Y,.26],[x+.09,Y,.26],.16,'iron',12)
      bar([x-.12,Y,.26],[x+.12,Y,.26],.085,'galv')
    }
  }
  box(0,y,.47,gauge,.14,.12)
  for(const p of P.rests){
    if(p.x>=0)box(0,p.y,.46,gauge+.22,.13,.12)
    box(p.x,p.y,(p.z+.46)/2,.12,.14,p.z-.58)
    box(p.x,p.y,p.z-.03,p.width,p.length,.06,'wood',p.m)
  }
  const g0=check(),rows=headings(g0)
  const {inspect,ShipyardIso}=source('shipyard-iso-kit/shipyardIsoRig.js','slipway,makeMats')
  const faces=[],opts=ShipyardIso.resolve('slipway',{growth:{}})
  inspect.slipway(faces,{width:D.beam+3.4,run,crestZ:0,toeZ:0,gauge,deck:'conc'},opts,{})
  const way=move({faces,mats:inspect.makeMats(opts)},[0,-y,0],([x,Y,z])=>incline([-x,-Y,z]))
  for(const travelT of [0,.5,1]){
    const gear=model({travel:travelT}),hull=move(g,[0,-travelT*travel,P.h],incline)
    for(const f of gear.faces.filter(f=>f.axis))for(const p of f.v){
      const [,u,v]=incline(p)
      assert(Math.abs(v*cos-u*sin-p[2])<1e-8)
    }
    const expected=incline([0,-travelT*travel,0])
    gear.faces.forEach((f,i)=>{
      if(!f.axis)return
      f.v.forEach((v,j)=>{
        const base=incline(g0.faces[i].v[j]),now=incline(v)
        assert(now.every((x,k)=>Math.abs(x-base[k]-expected[k])<1e-8))
      })
    })
    const road=bounds(gear.faces.filter(f=>f.axis)).lo[2]
    assert(Math.abs(road-.1)<1e-7)
    rows.push([tile(['HEAD','MID','FOOT'][travelT*2],[way,move(gear,undefined,incline),hull],3)])
  }
  sheet(key,rows)
}
const service=[...fleet.values()].filter(item=>item.D.ashore.method==='village_service')
for(const item of service)carriage(item)
function hydraulic({D,g,P}){
  const L=D.L,B=D.beam,X=B*.42,Y=L*.41
  begin('hydraulic_'+D.id.slice(5),Math.round(175*L),[D.id],'towed_bodies')
  verify(D,g,P)
  rec.coupling={type:'drawbar_pin',pos:[0,Y+1.4,.4],vehicle:'tractor',enabled:false}
  s.points.pin=rec.coupling.pos
  s.points.work=[X+.7,Y,0]
  for(const side of sides){
    const x=X*side
    box(x,0,.29,.22,2*Y,.29)
    box(x,0,.44,.21,2*Y,.025,'galv')
    bar([x,Y-.5,.28],s.points.pin,.11,'teal')
    for(const y of [-L*.15,-L*.15+.8]){
      const a=x+side*.12,b=x+side*.38
      bar([a,y,.37],[b,y,.37],.37,'rubber',16)
      bar([a,y,.37],[b+side*.015,y,.37],.215,'galv',12)
      bar([a,y,.37],[b+side*.055,y,.37],.11,'iron')
    }
    for(const p of P.rests.filter(p=>side*p.x>0)){
      box(x,p.y,.43,.28,.38,.17,'iron')
      bar([x,p.y,.49],[x-side*.19,p.y,.49],.086,'red')
    }
    slide(side>0?'starboard':'port',[side*.24,0,-.14])
    for(const p of P.rests.filter(p=>side*p.x>0)){
      bar([x,p.y,.49],[p.x,p.y,p.z-.125],.066)
      bar([p.x,p.y,p.z-.16],[p.x,p.y,p.z-.05],.06,'teal')
      box(p.x,p.y,p.z-.03,p.width,p.length,.06,'wood',p.m)
    }
    part='fixed'
  }
  for(const p of P.rests.filter(p=>!p.x)){
    box(0,p.y,.34,2*X,.16,.14)
    blocks(p,.41)
  }
  bar([0,Y+1.35,.4],[0,Y+1.5,.4],.085,'iron')
  box(X,Y-.24,.62,.38,.57,.34,'red')
  for(const y of [Y-.36,Y-.23])bar([X,y,.79],[X+.055,y,.92],.024,'iron')
  for(const p of P.rests.filter(p=>p.x)){
    const F=g.faces.map(f=>({v:f.v.map(([u,v,z])=>[v,u,z+P.h])}))
    for(let j=0;j<=20;j++){
      const t=j/20,x=p.x+Math.sign(p.x)*.24*t
      const gap=minimum(F,p.y-p.length/2,p.y+p.length/2,x-p.width/2,x+p.width/2,p.m,p.z-.14*t-x*p.m)
      assert(gap>=0,D.id+' ram')
    }
  }
  const gear=check()
  assert(Math.abs(bounds(gear.faces).lo[2])<1e-8)
  const tractor=tow('tractor'),delta=s.points.pin.map((x,i)=>x-tractor.pos[i])
  assert(tractor.type==='drawbar_pin'&&delta[2]===0)
  rec.coupling.source=tractor.sidePath;rec.coupling.offset=delta
  const row=[tile('PAID SERVICE / YARD MOVE',[gear,move(g,rec.origin),move(tractor,delta)],2)]
  sheet(key,[...headings(gear),row,[tile('OPEN',[model({port:1,starboard:1})]),tile('CLOSED',[gear,move(g,rec.origin)],2)]])
}
for(const item of service)hydraulic(item)
function built(name,o={}){
  return {faces:yard({[name]:bodies[name]},mats,raster).build(o),mats}
}
// Bound every facet in each transverse bay, including long edges crossing
// the bay without a vertex inside. Neighbouring bays share the larger rib.
function cover({D,g,P},wrap=false){
  const id=D.id.slice(5),n=Math.ceil(D.L/.78),start=D.lo[1]-.08,step=(D.hi[1]+.16-D.lo[1])/n
  const bays=Array.from({length:n},(_,i)=>{
    const low=start+step*i,high=low+step
    let w=.08,z=.1
    function sample([x,,h]){w=Math.max(w,Math.abs(x));z=Math.max(z,h)}
    for(const f of g.faces)f.v.forEach((a,j)=>{
      const b=f.v[(j+1)%f.v.length]
      if(a[1]>=low&&a[1]<=high)sample(a)
      for(const Y of [low,high])if((a[1]<Y)!==(b[1]<Y))sample(a.map((x,k)=>x+(b[k]-x)*(Y-a[1])/(b[1]-a[1])))
    })
    return {w,z}
  })
  const ribs=Array.from({length:n+1},(_,i)=>{
    const a=bays[Math.max(0,i-1)],b=bays[Math.min(n-1,i)],w=Math.max(a.w,b.w)+.09
    const y=start+i*step,H=Math.max(a.z,b.z)+.12,hem=Math.min(D.beam*.24,H*.45)
    return [[-w,y,hem],[-w,y,H],[0,y,H+w*.44],[w,y,H],[w,y,hem]]
  })
  begin((wrap?'wrap_':'cover_')+id,Math.ceil(D.L*D.beam*1.6),[D.id])
  rec.kind='yard';rec.frameOnly=true;rec.origin=[0,0,P.h];s.points.work=[D.beam/2+.6,0,-P.h]
  const canvas=wrap?'trim':'blue'
  for(let i=0;i<=n;i++){
    const r=ribs[i]
    for(let j=0;j<4;j++){
      part='frame'
      bar(r[j],r[j+1],.028,'wood')
      if(i){
        const q=ribs[i-1]
        if(j===2)bar(q[j],r[j],.033,'wood')
        part='cloth'
        face(canvas,q[j],q[j+1],r[j+1],r[j])
        if(j===0||j===3)bar(q[j===0?0:4],r[j===0?0:4],.024,'cream')
      }
    }
    part='cloth'
    if(!i||i===n)face(canvas,...(i?r:[...r].reverse()))
    if(i%2===0)for(let j=0;j<4;j++)bar(r[j],r[j+1],.035,wrap?'galv':'cream')
  }
  const gear=check(),rows=headings(gear),base=[built('stand_'+id),move(g,rec.origin)]
  const frame=model({frameOnly:true})
  rows.push([tile('BOWS',[...base,move(frame,rec.origin)]),tile('WINTER',[...base,move(gear,rec.origin)],6)])
  sheet(key,rows)
}
function pieces(){
  const {D,g,P}=fleet.get('lobster_boat')
  begin('ladder',13,[D.id])
  const pitch=Math.tan(Math.PI/12)
  const [x,y,h]=g.faces.flatMap(f=>f.v).filter(([x,y,z])=>Math.abs(y)<.85&&z<1.9).sort((a,b)=>b[0]+b[2]*pitch-a[0]-a[2]*pitch)[0]
  const z=h+P.h,X=x+z*pitch+.04,at=t=>X-t*pitch
  rec.contacts=[[x,y,z]];s.points.work=[X+.4,y,0]
  for(const side of sides)bar([X,y+side*.26,.01],[at(z+.72),y+side*.26,z+.72],.038)
  for(let t=.23;t<z+.5;t+=.25)bar([at(t),y-.26,t],[at(t),y+.26,t],.03,'teal')
  bar([at(z),y-.28,z],[at(z),y+.28,z],.04,'rubber')
  const ladder=check()
  sheet(key,[...headings(ladder),[tile('75 DEG',[ladder,built('stand_lobster_boat'),move(g,[0,0,P.h])],2)]])
  begin('washer',32)
  box(0,0,.21,.46,.56,.11,'iron')
  box(0,0,.4,.4,.38,.32,'red')
  box(0,-.07,.59,.34,.26,.09,'cream')
  for(const d of sides){
    bar([.23*d,-.14,.14],[.32*d,-.14,.14],.14,'rubber',12)
    bar([.2*d,-.18,.25],[.2*d,-.35,.94],.029)
  }
  bar([-.23,-.35,.94],[.23,-.35,.94],.036,'iron')
  for(let i=0;i<24;i++){
    const p=t=>[.29+.016*t,.28*Math.cos(t*Math.PI/4),.45+.28*Math.sin(t*Math.PI/4)]
    bar(p(i),p(i+1),.026,'rubber')
  }
  bar([-.28,0,.1],[-.28,-.31,1.08],.02)
  bar([-.28,-.31,1.08],[-.28,-.18,.94],.04,'iron')
  sheet(key,headings(check()))
  begin('spares',168)
  for(let i=0;i<3;i++)stand({x:1,y:i*1.15-1.15,z:.91,width:.32,length:.32,m:0},i)
  for(let i=0;i<4;i++)for(let j=-1;j<=1;j++)box(-.32+(i%2?j*.45:0),i%2?0:j*.45,.1+i*.2,i%2?.24:1.2,i%2?1.2:.24,.2,'wood')
  s.points.work=[1.95,0,0]
  sheet(key,headings(check()))
  begin('chocks',5)
  for(const d of sides){
    const r=x=>[[x,0,0],[x,.33,0],[x,.33,.18]]
    const a=r(d*.16-.1),b=r(d*.16+.1)
    face('wood',...a);face('wood',...b)
    a.forEach((p,i)=>face(i===1?'red':'wood',p,a[(i+1)%3],b[(i+1)%3],b[i]))
  }
  sheet(key,headings(check()))
  begin('jack_dolly',19)
  bar([-.075,0,.115],[.075,0,.115],.115,'rubber',12)
  for(const d of sides)box(.09*d,0,.2,.03,.06,.22,'galv')
  box(0,0,.3,.22,.14,.04,'teal')
  bar([0,0,.31],[0,0,.64],.06,'teal')
  slide('jack',[0,0,.23])
  bar([0,0,.42],[0,0,.75],.038)
  box(0,0,.76,.2,.14,.04,'iron')
  bar([0,0,.81],[.18,0,.81],.022)
  bar([.18,0,.81],[.18,0,.92],.026,'rubber')
  sheet(key,headings(check()))
}
// Two timber runners pass under a removable roller bed. Carry the existing
// dory cradle as one piece and lead the hand line uphill from its crossbeam.
function handLaunch(){
  const {g,P}=fleet.get('dory')
  begin('hand_slip',42,['boat.dory','boat.dory_outboard'])
  const z=.16
  rec.profile='village';rec.default=true;rec.cradle='wood_dory'
  rec.cradleOffset=[0,0,z];rec.hullOffset=[0,0,P.h+z]
  rec.points.work=[.55,8.4,0]
  for(const side of sides)box(side*.64,0,.06,.09,3.45,.12,'wood')
  for(let i=-3;i<=3;i++){
    const y=i*.48
    bar([-.59,y,.09],[.59,y,.09],.07,'wood',12)
    bar([-.7,y,.09],[.7,y,.09],.027,'galv')
  }
  for(const side of sides)bar([side*.36,1.51,z+.09],[0,2.12,.28],.023,'cream')
  bar([0,2.12,.28],[0,8.45,.78],.024,'cream')
  bar([-.22,8.45,.78],[.22,8.45,.78],.036,'wood')
  const gear=check(),rows=headings(gear)
  const {inspect,ShipyardIso}=source('shipyard-iso-kit/shipyardIsoRig.js','slipway,makeMats')
  const faces=[],opts=ShipyardIso.resolve('slipway',{growth:{}})
  inspect.slipway(faces,{width:3.6,run:20/cos,crestZ:0,toeZ:0,rails:false,deck:'conc'},opts,{})
  const way=move({faces,mats:inspect.makeMats(opts)},[0,-10/cos,0],([x,y,h])=>incline([-x,-y,h]))
  const cradle=move(built(rec.cradle),rec.cradleOffset)
  for(const [name,y] of [['HEAD',1.5],['LINE OUT',-2],['FLOAT',-6]]){
    const offset=[0,y,0],boatOrigin=add(offset,rec.hullOffset)
    const water=.95-2.2+1.5
    const hull=name==='FLOAT'?move(g,[0,y*cos-1,water-defs['boat.dory'].draft]):move(g,boatOrigin,incline)
    rows.push([tile('DEFAULT / '+name,[way,move(gear,offset,incline),move(cradle,offset,incline),band(hull,water)],2)])
  }
  rows.push([tile('REPAIR / OPEN',[built('stand_dory'),move(g,[0,0,P.h]),move(built('washer'),[1.4,0,0]),move(built('spares'),[-2.3,0,0])])])
  sheet(key,rows)
}
function serviceSet(){
  const tractor=tow('tractor'),id='lobster_boat'
  const {D,g,P}=fleet.get(id),route=D.ashore
  const sets=Object.fromEntries(service.map(({D})=>[D.id,D.ashore]))
  emit('service.json',json({id:'yard.village_service',kind:'haulout',paid:true,operator:'village',
    hauler:{key:'tractor',sidecar:tractor.sidePath,hitch:tractor.pos,enabled:false},
    winch:'fixed capstan and payout line on each carriage',sets}))
  const rows=headings(tractor)
  rows.push([tile('RAIL CRADLE AND CAPSTAN',[built(route.carriage)],2)])
  rows.push([tile('HANDOVER / YARD TRACTOR',[built(route.carrier),move(tractor,records[route.carrier].coupling.offset)],2)])
  rows.push([tile('WINTER / FITTED WRAP',[built('stand_'+id),move(g,[0,0,P.h]),move(built('wrap_'+id),[0,0,P.h])],2)])
  sheet('village_service',rows)
}
function scene(){
  const groups=[]
  for(const [id,x,y,base,cover] of [['dory',-6,-3,'wood',true],['punt',-3,-3,'wood',true],['sport_skiff',.6,-3,'steel',true],['lobster_boat',6,0,'stand'],['oyster_skiff',-5,5,'stand'],['lobster_inshore_open_fundy',0,7,'hydraulic']]){
    const {g,P}=fleet.get(id),origin=[x,y,P.h]
    groups.push(move(built(base+'_'+id,{weather:x<0}),[x,y,0]),move(g,origin))
    if(cover)groups.push(move(built('cover_'+id),origin))
  }
  for(const [name,x,y] of [['ladder',6,0],['washer',9,-2],['washer',-6.7,4],['spares',-8,1],['chocks',2,5],['jack_dolly',-2,1]])groups.push(move(built(name),[x,y,0]))
  sheet('winter_yard',[[tile('SIX BERTHS / WORKING AISLE',groups,1)]])
}
{
  for(const [id,item] of fleet)if(item.D.L<=8||id==='go_fast'||id==='lobster_boat')cover(item,id==='lobster_boat')
  pieces()
  handLaunch()
  serviceSet()
  scene()
}
auditFleet(defs,records)
require('./publish.cjs')({bodies,records,emit,json,mats,yard,raster})
