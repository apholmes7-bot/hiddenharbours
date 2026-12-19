const fs=require('fs'),rows=require('./files.cjs'),hull=require('./hull.cjs')
const loads={...require('../fleet-cargo-kit/loads.json'),...require('./loads.json')}
const pot='load.deck_wood_pot',crate='load.deck_slatted_crate',tote='container.clam_tote',
 bait='container.fish_tray',fuel='fuelstore.gas_jerry_s5',bucket=Object.keys(loads).find(k=>loads[k].source.startsWith('Bucket')),
 pallet='palletload.groceries',coil='load.fleet_coil'
const round=x=>+x.toFixed(4),point=(x,y,z)=>({x:round(x),y:round(y),z:round(z)})
const rect=(x,y,w,h)=>[x-w/2,y-h/2,x+w/2,y+h/2]
const box=s=>rect(s.anchor.x,s.anchor.y,...(s.heading?[s.depth,s.width]:[s.width,s.depth]))
const overlap=([a,b,c,d],[e,f,g,h])=>a<g&&e<c&&b<h&&f<d
const bounds=p=>[Math.min(...p.map(q=>q[0])),Math.min(...p.map(q=>q[1])),Math.max(...p.map(q=>q[0])),Math.max(...p.map(q=>q[1]))]
function inside(x,y,p){
 let yes=false
 for(let i=0,j=p.length-1;i<p.length;j=i++){
  const [a,b]=p[i],[c,d]=p[j]
  if((b>y)!==(d>y)&&x<a+(y-b)*(c-a)/(d-b))yes=!yes
 }
 return yes
}
// Reject any boundary entering the padded rectangle, including a concave notch.
function fits([a,b,c,d],p,no,pad=.0599){
 a-=pad;b-=pad;c+=pad;d+=pad
 if(no.some(r=>overlap([a,b,c,d],r.box))||!inside(a,b,p))return false
 for(let i=0,j=p.length-1;i<p.length;j=i++){
  const [x,y]=p[i],[u,v]=p[j]
  if(Math.max(x,u)<a||Math.min(x,u)>c||Math.max(y,v)<b||Math.min(y,v)>d)continue
  if(x===u||y===v)return false
  const l=(a-x)/(u-x),r=(c-x)/(u-x),s=(b-y)/(v-y),t=(d-y)/(v-y)
  if(Math.max(0,Math.min(l,r),Math.min(s,t))<=Math.min(1,Math.max(l,r),Math.max(s,t)))return false
 }
 return true
}
const stow='../../../../Assets/_Project/Data/Boats/DeckGear/PotStowage/'
const rules=fs.readdirSync(stow).filter(f=>f.endsWith('.asset')).map(f=>fs.readFileSync(stow+f,'utf8'))
const areas={tanker:'poop_aft',coastal_packet:'midship_gap',island_landing_craft:'well_deck',side_dragger:'trawl_deck',
 stern_trawler:'trawl_deck',stern_trawler_mk2:'trawl_deck',motor_yacht_84:'aft_deck_aft',expedition_yacht_120:'aft_deck'}
function deck({d,id,length,def='',rig},b,faces){
 const a=d.anchors||d.ANCHORS||{},all=d.walk?.areas||d.DECK
 const area=all.find(k=>k.id===(areas[id]||all[0].id))
 let poly=(area.poly||area.polygon||area.polygon3d).map(([x,y])=>[x,y])
 if(poly.reduce((s,[x,y],i)=>s+x*poly[(i+1)%poly.length][1]-y*poly[(i+1)%poly.length][0],0)<0)poly.reverse()
 const z=area.z??area.ramp?.z0??.06
 const beam=d.beam_m||d.hull?.beam||d.variant?.beam_over_tubes_m||({punt:1.58,punt_upgraded:1.58,console_skiff:2.3,coastal_packet:10.4,tanker:17.4,cape_islander:4.2,lobster_boat:4.4})[id]
 const xyz=p=>Array.isArray(p)?point(...p):point(p.x,p.y,p.z)
 const helm=xyz(a.helm||b.HELM?.x!=null&&b.HELM||d.STATIONS?.[0].pos||b.HELM||d.INTERACT?.[0].reach_point)
 const gear=a.hauler||a.davit?.post||b.HAULER
 const [xmin,ymin,xmax,ymax]=bounds(poly)
 const keep=[],reserve=(reason,box)=>keep.push({reason,box:box.map(round)})
 const rule=rules.find(s=>s.includes('/'+d.file+'\n')||s.includes('SourceSidecar: docs/art/rigs/'+rig+' '))
 for(const m of rule?.matchAll(/Kind: (\d)\s+Min: \{x: (.*?), y: (.*?)\}\s+Max: \{x: (.*?), y: (.*?)\}/g)||[])
  reserve(['house','passage','hauler','bait'][m[1]],m.slice(2).map(Number))
 for(const h of area.holes||[])reserve('walk hole',bounds(h))
 const lane=rule?keep.find(r=>r.reason==='passage'&&r.box[1]===-99)?.box[0]+.3:
  length<8?xmax-.27:0
 if(!rule)reserve('passage',[lane-.26,ymin,lane+.26,ymax])
 reserve('helm',rect(helm.x,helm.y,.8,.9))
 const sight=id.startsWith('punt')?.04:.25
 reserve('forward sight',[helm.x-sight,helm.y,helm.x+sight,120])
 if(gear&&!rule)reserve('working rail',gear.x>0?[gear.x-1,gear.y-.9,12,gear.y+.9]:[-12,gear.y-.9,gear.x+1,gear.y+.9])
 const door=d.house?.door||b.DOOR
 if(door&&Number.isFinite(door.x0))reserve('door',[door.x0-.3,door.y-1,door.x1+.3,door.y+1])
 for(const h of a.holdHatches||[a.holdHatch].filter(Boolean))reserve('hatch',rect(h.x,h.y,2*(h.halfW||1),2*(h.halfL||1)))
 for(const s of [...a.seats||[],...d.STATIONS||[]]){
  const q=s.pos?xyz(s.pos):s
  if(Number.isFinite(q.x))reserve('seat',rect(q.x,q.y,/thwart/.test(s.id)?beam:.54,.42))
 }
 if(/skiff|zodiac/.test(id)&&id!=='oyster_skiff')reserve('console',rect(0,helm.y+.55,.88,1.25))
 if(d.hull?.key||id==='lobster_boat'){
  // The gameplay polygon includes flush lids. Read the iron frames 8 mm above the sole.
  const frames=faces.filter(f=>f.mat==='iron'&&f.v.every(v=>Math.abs(v[2]-z-.008)<.0001))
  if(frames.length!==(d.variant?.size==='inshore'?2:5))throw Error(id+' hatch count')
  for(const f of frames)reserve('hatch',bounds(f.v))
 }
 if(id==='cape_islander')reserve('engine hatch',rect(0,-1.25,1.32,1.52))
 if(id==='console_skiff')reserve('sole hatch',[-.304,-2.204,.304,-1.536])
 if(id==='sport_skiff_mk2')for(const r of [[-.88,-2.88,-.16,-2.08],[.16,-2.88,.88,-2.08],[-.34,-1.86,.34,-1.28]])reserve('sole hatch',r)
 if(id==='lobster_boat')reserve('door apron',[xmin,-.12,xmax,ymax])
 if(id==='jet_ski'||id==='go_fast')reserve('boarding or ramp only',bounds(poly))
 if(id==='banks_schooner')reserve('forward rigging',[xmin,-12,xmax,ymax])
 if(id.startsWith('punt'))reserve('rising boards',[xmin,.35,xmax,ymax])
 const storage={holdUnits:Number(def.match(/HoldUnits: (\d+)/)?.[1]??0),deckContainer:/DeckContainer: \{fileID: [1-9]/.test(def),
  potStowage:rule?.match(/Id: (.*)/)[1]||null}
 for(const [k,v] of Object.entries({...a,tubs:a.tubs||b.TUBS}))if(v&&/tubs|crates|cargo|holdHatch|hatches|stow/i.test(k))storage[k]=v.stacks?.length??v.length??1
 if(!def)storage.holdUnits=null
 if(b.HOLD)storage.hold=b.HOLD
 const extra={area:area.id,length,beam,storage,keep,lane,helm,gear:gear||null,door:door||null,walkAreas:all.map(a=>a.id)}
 const support=require('./small.cjs')(id,extra,poly,z)
 const seated=length<8||/go_fast|bowrider/.test(id)
 const eye=point(helm.x,helm.y,helm.z+(seated? .78:1.55))
 return {...support,z,extra:{...extra,eye}}
}
module.exports={rows,loads,pot,crate,tote,bait,fuel,bucket,pallet,coil,inside,box,overlap,fits,bounds,deck,round,point,rect}
