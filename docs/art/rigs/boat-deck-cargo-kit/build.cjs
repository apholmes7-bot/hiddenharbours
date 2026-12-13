const fs=require('fs'),hull=require('./hull.cjs')
const {rows,loads,pot,crate,tote,bait,fuel,bucket,pallet,coil,inside,box,overlap,fits,bounds,deck,round,point,rect}=require('./layout.cjs')
const facings='N NE E SE S SW W NW'.split(' ')
function build(row){
 const {d,id,rig,length,def}=row,{b,hash,faces}=hull(row)
 const {poly,z,extra:e}=deck(row,b,faces)
 const [x0,y0,x1,y1]=bounds(poly),{keep,lane,gear}=e
 const root=(def?'boat.':'hull.')+id
 const doc={schema:'fleet-cargo/1',id:root,rig,sidecar:d.file,pick:d.hull?.key||d.variant?.hull||({dory_outboard:'motor',sport_skiff_twin:'twin',punt_upgraded:'upgraded'})[id]||d.walk&&d.hull||id,derivedFromRigSha256:hash,
 cargo:{payloadKg:0,basis:'Proposed review ceiling at heaviest illustrated booking. No sailing rating.',axles:[],bays:[],extra:e}}
 e.gameplayPin=d.derivedFromRigSha256
 e.clearM2=0
 for(let x=x0+.025;x<x1;x+=.05)for(let y=y0+.025;y<y1;y+=.05)if(fits([x,y,x,y],poly,keep))e.clearM2++
 e.clearM2=round(e.clearM2*.0025)
 const bay={id:'bay.deck_'+id,floorType:'flat',cover:'open',poly,z,clearHeight:2.55,tieDowns:[],loose:{litres:0,kg:0},palletSlots:[],containerSlots:[],interact:[],cutaway:null}
 const {containerSlots:C,palletSlots:P,interact:I}=bay
 const fixed=keep.filter(k=>!['passage','forward sight','bait','hauler','working rail','hatch','sole hatch'].includes(k.reason))
 const dist=s=>Math.hypot(s.anchor.x-(gear?.x??x1),s.anchor.y-(gear?.y??y0))
 // Search port and starboard independently. Each column can turn its entire row.
 function pack(key,prior=[]){
 const {width,depth}=loads[key],found=[]
 for(const sign of [-1,1]){
  const cols=[]
  for(const heading of [0,90]){
   const [w,h]=heading?[depth,width]:[width,depth]
   for(let a=.26;a+w<=(sign<0?lane-x0:x1-lane);a+=.04){
    const x=round(lane+sign*(a+w/2)),wx=round(x-sign*(w/2+.24))
    const slots=[]
    for(let y=y0+h/2+.061;y<y1-h/2;y+=.025){
     const anchor=point(x,y,z),r=rect(x,anchor.y,w,h)
     if(!fits(r,poly,keep)||prior.some(s=>overlap(r,box(s)))||!fits(rect(wx,anchor.y,.38,.38),poly,fixed,0))continue
     slots.push({anchor,width,depth,heading,side:sign<0?'right':'left',reach:point(wx,anchor.y,z)})
     y+=h
    }
    if(slots.length)cols.push({a,end:a+w+.02,slots})
   }
  }
  const best=[[]]
  cols.sort((a,b)=>a.end-b.end)
  for(let i=0;i<cols.length;i++){
   const col=cols[i]
   let j=i
   while(j&&cols[j-1].end>col.a)j--
   const pick=best[j].concat(col.slots)
   best.push(pick.length>best[i].length?pick:best[i])
  }
  found.push(...best.at(-1))
 }
 // Use the furthest accessible position first. A footprint supporting a
  // later walker must wait until that walker has finished.
  const ordered=[]
  found.sort((a,b)=>dist(b)-dist(a))
  while(found.length){
   const i=found.findIndex(s=>!found.some(t=>s!==t&&overlap(box(s),rect(t.reach.x,t.reach.y,.46,.46))))
   if(i<0)throw Error(id+' cyclic access')
   ordered.push(found.splice(i,1)[0])
  }
  return ordered
 }
 function add(s,list,keys){
  const name='deck_'+id+'_'+(list===P?'p':'c')+(list.length+1)
  const {reach,...rest}=s
  const accepts=keys.filter(k=>loads[k].width<=s.width&&loads[k].depth<=s.depth)
  const slot={...rest,id:'slot.'+name,access:'access.'+name,accepts,stack:Math.max(...accepts.map(k=>loads[k].stack)),excludes:[],draw:'deck'}
  list.push(slot)
  I.push({id:slot.access,action:'storage',label:'Deck '+(list.length),prompt:'Move cargo',area:'road',at:s.anchor,reach,side:s.side,kind:'open',width:s.depth,height:2.55,visible_facings:facings,state:[],clearAt:0,fork:null})
 }
 const keys=[pot,crate,'container.lobster_crate',bait,tote,bucket,coil,fuel,'fuelstore.gas_jerry_s20','load.fleet_wire',...Object.keys(loads).filter(k=>k.includes('research_')&&!k.includes('hand'))]
 const pots=pack(pot)
 for(const s of pots)add(s,C,keys)
 for(const key of [crate,tote,bucket,fuel]){
  if(C.length>=Math.max(pots.length+3,5))break
  for(const s of pack(key,C).slice(0,3))add(s,C,keys)
 }
 for(const key of ['container.research_fish_tub_660','load.fleet_wire']){
  for(const s of pack(key).slice(0,1))add(s,C,keys.filter(k=>k!==pot))
 }
 if(length>=12||id==='lease_scow')for(const s of pack(pallet))add(s,P,Object.keys(loads).filter(k=>k.startsWith('pallet')))
 const all=[...P,...C]
 for(const s of all)for(const t of all)if(s!==t){
  const first=all.indexOf(s)<all.indexOf(t)?s:t,last=first===s?t:s
  const q=I.find(p=>p.id===last.access).reach
  if(overlap(box(s),box(t))||overlap(box(first),rect(q.x,q.y,.46,.46)))s.excludes.push(t.id)
 }
 if(I.length)doc.cargo.bays.push(bay)
 e.rejected=keep.map(({reason,box:[a,b,c,d]})=>({reason,anchor:point((Math.max(a,x0)+Math.min(c,x1))/2,(Math.max(b,y0)+Math.min(d,y1))/2,z)})).filter(s=>inside(s.anchor.x,s.anchor.y,poly))
 const load=()=>({items:[],kg:0,centre:null})
 const setting=load(),home=load(),supply=load()
 function put(l,s,key,n=1){
  if(!s||!s.accepts.includes(key)||l.items.some(i=>i.slot===s.id||s.excludes.includes(i.slot)))return false
  l.items.push({slot:s.id,key,n,grossKg:round(n*(key===bucket?8:loads[key].kg))})
  return true
 }
 function find(l,key,slots=C,n=1){return slots.some(s=>put(l,s,key,n))}
 for(const s of C)put(setting,s,pot,5)
 find(home,crate)||find(home,tote)||find(home,bait)||find(home,bucket)
 find(home,pot,C,2)
 for(const s of C.slice(0,5))put(home,s,tote)
 if(length>=14)find(supply,pallet,P)
 for(const key of [bait,fuel,coil,bucket,tote])find(supply,key)
 e.loads={setting_day:setting,coming_home:home,supply_run:supply}
 for(const l of Object.values(e.loads)){
  let x=0,y=0,h=0
  l.items.sort((a,b)=>all.findIndex(s=>s.id===a.slot)-all.findIndex(s=>s.id===b.slot))
  for(const {slot,key,n,grossKg} of l.items){
   const s=all.find(s=>s.id===slot),m=grossKg
   x+=s.anchor.x*m;y+=s.anchor.y*m;h+=n*loads[key].height/2*m;l.kg+=m
  }
  if(l.kg)l.centre=point(x/l.kg,y/l.kg,h/l.kg)
  l.kg=round(l.kg)
  l.warnings=[]
  if(l===setting&&l.kg)l.warnings.push('High unsecured tiers, windage and roll. Do not sail.')
  if(l.centre&&Math.abs(l.centre.x)>.15*e.beam)l.warnings.push('Off centre, check list.')
  if(l.centre&&Math.abs(l.centre.y)>.25*length)l.warnings.push('End loading, check trim.')
  if(l.items.some(i=>i.key===fuel))l.warnings.push('Separate fuel from food and ignition.')
  doc.cargo.payloadKg=Math.max(doc.cargo.payloadKg,l.kg)
 }
 e.traps=pots.length*5
 e.rejected=e.rejected.map(s=>({...s,blocked:true,key:pot,width:loads[pot].width,depth:loads[pot].depth}))
 e.handling={area:e.area,order:'pallets first, then hand slots, reverse to discharge',transfer:'sling pallet or high tier, hand off at reach',restraint:'unrated, lash before sailing',hold:'separate, no booking'}
 e.stack={source:'potstack.lobster_wood',trap:'trap.lobster',tiers:5,step:.51,nestedStep:.44}
 e.deckZ=z
 e.sight=!e.traps?'none':pots.every(s=>box(s)[3]<e.eye.y)?'aft quarters':pots.some(s=>box(s)[3]>e.eye.y&&z+2.55>=e.eye.z)?'forward quarters':'near deck'
 return doc
}
module.exports=build
if(require.main===module)for(const row of rows){
 const doc=build(row),e=doc.cargo.extra
 require('../fleet-cargo-kit/schema.cjs').validate(doc)
 fs.writeFileSync(doc.id+'.json',JSON.stringify(doc,null,2)+'\n')
 console.log(row.id,e.traps,...Object.values(e.loads).map(l=>l.kg))
}
