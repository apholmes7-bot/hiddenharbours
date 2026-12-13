// Deterministic layout authoring. Run again only after checking any changed source.
const fs = require('node:fs')
const path = require('node:path')
const {hosts,source} = require('./source.cjs')
const loads = require('./loads.json')
const round = x => +x.toFixed(5)
const point = (x,y,z=0) => ({x:round(x),y:round(y),z:round(z)})
const rectangle = (w,a,b) => [[-w,a],[w,a],[w,b],[-w,b]]
const ids = Object.keys(loads)
const pallets = ids.filter(k=>k.startsWith('pallet'))
const small = ids.filter(k=>!pallets.includes(k) && loads[k].width<=.9 && loads[k].depth<=.6)
const heavy = ['container.research_fish_tub_460','container.research_fish_tub_660','trap.lobster','load.fleet_wire']
const facings = {rear:['N','NE','NW'],right:['SW','W','NW'],left:['NE','E','SE'],front:['SE','S','SW']}

// Proposed kg and litres except for the documented carrier matches. Separate
// passenger loads from occupants and implements from permanently stowed freight.
const estimates = {
  dually_3500:[1500,1250],modern_350:[1400,1400],modern_3500:[1800,1350],
  modern_2500:[1000,1700,'carrier.pickup_bed'],hightop_van:[1500,3600],
  cabover_box:[3400,9000],conv_box:[8200,16800],
  trailer_flatbed_28:[11000,12000],trailer_reefer_28:[10000,26000],
  trailer_flatbed_53:[23000,25000],trailer_reefer_53:[21500,49000],
  family_van:[75,95],suv_4door:[200,310],sedan_4door:[110,180],
  otter_8x8:[25,0],trike_200:[10,0],utility_quad:[135,0,'carrier.atv_front_rack (45 kg) + carrier.atv_rear_rack (90 kg)']
}

function supports({BODY,WHEELS}) {
  if (BODY.kingpin_y) return [{kind:'pin',y:[BODY.kingpin_y]},{kind:'bogie',y:BODY.axles_y}]
  const positions = WHEELS.axles_y || WHEELS.list.map(w=>(w.centre||w.pos)[1])
  const all = [...new Set(positions)].sort((a,b)=>b-a)
  const split = all.length===4 ? 2 : 1
  return [{kind:'front',y:all.slice(0,split)},{kind:'rear',y:all.slice(split)}]
}

function floors(h) {
  const {name, data:{CARGO:c},api:{G}} = h
  if(c?.rack || c?.rear) return Object.entries(c).filter(([,r])=>r.platform).map(([key,r])=>{
    const {x,y,z}=r.platform
    // The trike seat piping reaches -0.729. The quad grips overhang its front rail.
    return {key,w:x[1],a:key==='front'?.46:y[0],b:name==='trike_200'?-.73:y[1],
      z:round(z+(c.rack ? .024 : .014)),height:.62,type:'rack',door:'open'}
  })
  if (name==='sedan_4door') return [{w:.6,a:-2.04,b:round(G.doorR[0]-.04),z:.46,height:G.deckZr-.46,
    type:'boot',door:'lid',entry:1.2,head:.43}]
  if (name==='family_van') return [{w:G.hwGate,a:-2.22,b:-1.98,z:G.floorZ,height:.76,
    type:'boot',door:'liftgate',head:1.12}]
  if (name==='suv_4door') return [{w:.60,a:G.tailY+.04,b:-1.26,z:G.floorZ,height:G.glassTop-G.floorZ,
    type:'boot',door:'rear_doors',head:1}]
  if(!c || c._no_rack) return []
  const f=c.floor||c.deck||c.bay
  const [[,a],[w],[,b]]=f.polygon||f.floor_polygon
  const z=f.z||f.floor_z
  if(c.deck) return [{w,a,b:round(b-.115),z:round(z+.015),height:2.65,type:'flat',door:'open'}]
  if(c.bay) return [{w,a,b,z,height:f.headroom_m,type:'box',door:'rear_doors',
    entry:c.door_entry.clear_width_m,head:c.door_entry.clear_height_m,cold:true}]
  if(c.door_entry && G.slats) return [{w,a,b,z,height:c.walls.headroom_m,type:'box',door:'roll_up',
    entry:G.openHW*2,head:round(G.headZ-z)}]
  const tub=c.obstructions?.[0].footprint||{}
  const [lo,hi]=c.wheel_tubs?.[0].bbox||[]
  const wells=lo?[Math.abs(hi[0]),lo[1],hi[1]]:[Math.abs(tub.x[1]),...tub.y]
  if(name==='hightop_van') return [{w,a,b,z,wells,height:c.walls.headroom_m,type:'box',
    door:'rear_doors',entry:2*G.barnHW,head:round(G.roofHigh-G.barnDrop-z)}]
  return [{w,a,b,z,wells,height:1.6,type:'pickup',door:'tailgate'}]
}

function bay(h,f,litres,payloadKg) {
  const {name,api:{G},data:{BODY}}=h
  const {w,a,b,z,height,type,door,key='main',wells,entry=2*w,head=height}=f
  const suffix = 'fleet_'+name+'_'+key
  const [r,l,u] = wells||[w]
  const poly=wells ? [[-w,a],[w,a],[w,l],[r,l],[r,u],[w,u],[w,b],[-w,b],[-w,u],[-r,u],[-r,l],[-w,l]] : rectangle(w,a,b)
  const inside=type==='box'||type==='boot'
  const cover=inside?(f.cold?'refrigerated':'enclosed'):'open'
  const cutaway=inside?{ghost:{loading:['shell']},gate:{loading:['shell']},shows:{loading:'hold'}}:null
  const tieDowns=[]
  if(type==='flat') {
    for(let i=0;i<Math.floor(-2*a/1.35);i++)
      for(const s of [-1,1])tieDowns.push(point(s*w,a+.85+i*1.35,1.06))
  } else for(const y of [a+.04,b-.04]) for(const s of [-1,1])tieDowns.push(point(s*(w-.03),y,z))

  const interact=[], palletSlots=[], containerSlots=[], counts={}
  function access(side,kind,at,reach,width,clear,state=[]) {
    const x={id:'access.'+suffix+'_'+kind+'_'+side,action:'storage',label:kind.replace('_',' '),
      prompt:'Load or retrieve',area:'road',at,reach,side,kind,width,height:clear,
      visible_facings:facings[side],state,clearAt:state.length?1:0,fork:null}
    interact.push(x)
    return x
  }
  const front=key==='front'
  const rearY=BODY.collider_bbox.y[0]
  const published=h.data.INTERACT||h.root.INTERACT||[]
  const reach=(key,fallback)=>{
    const p=key && published.find(i=>i.id===key)?.reach_point
    return Array.isArray(p)?point(...p):fallback
  }
  const rearKey={tailgate:'tailgate',roll_up:'rollup',rear_doors:'barn',open:key==='rear'?'rack_rear':'rack'}[door]
  const offset=f.cold?1.6:door==='liftgate'?1.24:door==='tailgate'?.84:.62
  const states={tailgate:['gate'],rear_doors:name==='suv_4door'?['gate']:['barnL','barnR'],
    roll_up:['rollup'],liftgate:['gate'],lid:['lid']}
  const primary=front?access('front','open',point(0,b,z),reach('rack_front',point(0,BODY.collider_bbox.y[1]+.5)),entry,head):
    access('rear',door,point(0,a,z),reach(rearKey,point(0,rearY-offset)),entry,head,states[door])
  if(door==='roll_up') {
    const edge=G.gate.deployY-G.gate.mainD-G.gate.flipD
    access('rear','liftgate',point(0,edge,G.gate.groundZ),point(0,edge-.5),round(G.gate.hwPlat*2-.04),head,['rollup','gate'])
  }
  if(name==='hightop_van') access('right','side_door',point(1.01,-.02,z),reach('slide',point(1.63,-.02)),1.16,1.51,['slide'])
  if(type==='flat') for(const s of [-1,1])
    access(s<0?'left':'right','open',point(s*w,0,z),point(s*(w+.55),0),b-a,height)

  function slot(tag,x,y,width,depth,heading,accepts,stack=1,via=primary) {
    const list=tag==='p'?palletSlots:containerSlots
    counts[tag]=(counts[tag]||0)+1
    // Use a sequence per family so adding another family does not renumber a booking.
    list.push({id:'slot.'+suffix+'_'+tag+counts[tag],
      anchor:point(x,y,z),heading,access:via.id,side:via.side,width,depth,accepts,stack,excludes:[],draw:inside?'inside':'deck'})
  }
  const span=b-a
  if(type==='rack'||name==='family_van'){
    const allowed=small.filter(k=>loads[k].width<2*w-.02&&loads[k].depth<span-.02&&
      loads[k].height<height&&loads[k].kg<=(front?45:payloadKg) && !(name==='otter_8x8'&&loads[k].kg>12.5))
    const width=Math.max(...allowed.map(k=>loads[k].width))
    const depth=Math.max(...allowed.map(k=>loads[k].depth))
    const n=Math.floor(2*w/(width+.02))
    for(let i=0;i<n;i++)slot('c',((i+.5)/n*2-1)*w,(a+b)/2,width,depth,0,allowed)
  } else {
    // Centre the grid in the narrowest continuous lane. Reserve the door skin
    // and sill at the rear. Cartons and tubs use the same floor as the pallets.
    const aft=a+(type==='pickup'?.065:.025)
    // The trailer glad-hand line crosses the front right lane. At the
    // flatbed rail we can shift the front pallet clear. Reefers are narrower.
    const len=b-aft-.015
    function grid(dx,dy,place) {
      const cols=Math.floor((2*r-.015)/(dx+.012)), rows=Math.floor((len+.012)/(dy+.012))
      for(let j=0;j<rows;j++) for(let i=0;i<cols;i++) {
        let x=(i-(cols-1)/2)*(dx+.018)
        const y=aft+len/2+(rows-1-2*j)*(dy+.012)/2
        if(BODY.kingpin_y && x+dx/2>.08 && x-dx/2<.18 && y+dy/2>BODY.collider_bbox.y[0]*-1-.32){
          if(type==='flat' && dx===1.016) x=.7
          else continue
        }
        place(x,y)
      }
    }
    if(type!=='boot') {
      grid(1.016,1.219,(x,y)=>slot('p',x,y,1.016,1.219,0,pallets))
      grid(1.03,1.256,(x,y)=>slot('h',x,y,1.256,1.03,90,heavy))
      grid(.48,1.2,(x,y)=>slot('l',x,y,.48,1.2,0,['load.fleet_lumber']))
      const first=palletSlots[0]
      const x=first.anchor.x
      // Keep the carriage clear of the lowered tailgate or bumper. These
      // are withdrawal positions on a supported bridge, not free reaches.
      const heel=door==='tailgate' ? Math.min(rearY,a-.56)-.06 : rearY-.08
      primary.fork={slot:first.id,from:point(x,rearY-2),to:point(x,heel+1.07,z+.08),
        visible_facings:facings.rear,transfer:'relay'}
    }
    const size=small.filter(k=>loads[k].height<Math.min(head,height)-.005)
    if(name==='sedan_4door') {
      grid(.56,.38,(x,y)=>slot('c',x,y,.56,.38,0,size.filter(k=>loads[k].width<=.56&&loads[k].depth<=.38)))
    } else grid(.9,.6,(x,y)=>{
      const via=type==='flat'?interact[x<0?1:2]:name==='hightop_van'&&y>-.35?interact[1]:primary
      slot('c',x,y,.9,.6,0,size,2,via)
    })
  }
  const slots=palletSlots.concat(containerSlots)
  const extent=(q,k)=>q.heading===90?q[k==='width'?'depth':'width']:q[k]
  for(const p of slots) for(const q of slots) {
    if(p!==q && Math.abs(p.anchor.x-q.anchor.x)*2 < extent(p,'width')+extent(q,'width')+.01 &&
        Math.abs(p.anchor.y-q.anchor.y)*2 < extent(p,'depth')+extent(q,'depth')+.01) p.excludes.push(q.id)
  }
  return {id:'bay.'+suffix,floorType:type,cover,poly,z,clearHeight:height,tieDowns,
    loose:{litres,kg:litres?Math.min(payloadKg,Math.floor(litres*.65)):0},palletSlots,containerSlots,interact,cutaway}
}

function layout(h) {
  const [payloadKg,litres,carrier]=estimates[h.name]||[0,0]
  const bays=floors(h).map(f=>bay(h,f,litres,payloadKg))
  // Keep provenance on the existing basis field so embedded readers need no
  // new keys. Distinguish sourced ratings from our proposed operating limits.
  const notes=[]
  if(!bays.length)notes.push('No stowage surface. Coupling, saddle and lifting implements are separate.')
  else {
    notes.push(carrier?'Payload '+payloadKg+' kg from '+carrier+'.':
      'Proposed payload '+payloadKg+' kg for balance review.')
    if(h.name==='modern_2500')notes.push('Loose volume '+litres+' L from '+carrier+'.')
    else notes.push('Proposed loose volume '+litres+' L per bay.')
    notes.push('Proposed loose mass '+bays[0].loose.kg+' kg per bay.')
    if(bays[0].cover==='open')notes.push('Proposed open height cap '+bays[0].clearHeight+' m.')
    if(bays[0].floorType==='boot'){
      notes.push('Proposed boot envelope within the measured body. Passenger fuel restricted pending a ruling. Empty cans only.')
      if(h.name==='sedan_4door')notes.push('Proposed liner at z '+bays[0].z+' m. Check actual gross mass across all four positions.')
    }
    notes.push('Proposed slot layouts and stack limits, restraint points, hand offsets without a source and relay positions where applicable.')
    notes.push('Real ratings require sign-off before release.')
  }
  return {...h.meta,cargo:{payloadKg,basis:notes.join(' '),axles:supports(h.data),bays}}
}

if(require.main===module) for(const row of hosts) {
  const doc=layout(source(row))
  // Keep each booking on its own line, including on the long trailers.
  const text=JSON.stringify(doc,null,2).replace(/\{\n +"id": "slot\.[\s\S]*?\n          \}/g,
    part=>JSON.stringify(JSON.parse(part)))
  fs.writeFileSync(path.join(__dirname,doc.id+'.json'),text+'\n')
  console.log(doc.id,...doc.cargo.bays.map(b=>[b.palletSlots.length,b.containerSlots.length,b.z]))
}
module.exports={layout}
