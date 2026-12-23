// fleet-cargo/1. The ordering and all exclusions are real data (no implicit
// mutual exclusion by category). Half loads refer to fill, not a new Def.
const {read,project}=require('./sources.cjs')
const {rack,potId,unitKg}=require('./pots.cjs')
const goods=id=>read(project+'/Data/GoodsModelResearch/'+id+'Research.asset')
const cargoTypes={
  'pallet.gma':[1.016,1.219,.14,20,1],
  'palletload.groceries':[1.016,1.219,1.02,448,1],
  'palletload.wrapped_cartons':[1.016,1.219,1.02,448,1],
  'palletload.fish_totes':[1.016,1.219,1.34,320,1],
  'palletload.propane':[1.016,1.219,1.06,396.032,1],
  'container.lobster_crate':[.9,.6,.35,45,2],
  'container.fish_tray':[.8,.5,.2,25,1],
  'container.clam_tote':[.56,.38,.28,29,1],
  'fuelstore.gas_jerry_s20':[.356,.188,.546,17.1,1],
  'load.fleet_lumber':[.48,1.2,.27,80,1],
  'load.fleet_sacks':[.78,.48,.22,25,2],
  [potId]:[1.128,.69,.51,unitKg,1]
}
for(const kind of ['HandPail','PortableTote65','PortableTote70','LowPan','FishTub460','FishTub660']){
  const data=goods(kind), value=k=>data.match(new RegExp(k+': (\\S+)'))[1]
  const size=data.match(/Outside: .LengthMm: (\d+), WidthMm: (\d+), HeightMm: (\d+)/).slice(1).map(n=>n/1000)
  cargoTypes[value('Id')]=[...size,+value('MaxGrossMassG')/1000,+value('MaxStackCount')]
}
const pt=(x,y,z)=>({x,y,z})
function intersects(a,b,gap=.005){
  return Math.abs(a.anchor.x-b.anchor.x)<(a.width+b.width)/2+gap &&
    Math.abs(a.anchor.y-b.anchor.y)<(a.depth+b.depth)/2+gap
}
function cargo(s,axes,ties){
  const inside=['enclosed','refrigerated'].includes(s.cover), z=s.deck, a=s.l/2, b=s.w/2-.09, high=s.clear||1.65
  const y0=-a+.105, y1=a-(s.step?s.step+.21:s.family==='hauler'?.21:.105), length=y1-y0
  const prefix=s.id.split(".")[1]+"_"
  const access='access.'+prefix+'rear'
  const palletSlots=[],containerSlots=[]
  function grid(key,w,d,accepts,stack=1){
    const nx=Math.floor((2*b-.02)/(w+.025)), ny=Math.floor((length-.02)/(d+.025))
    const out=key==='gma'?palletSlots:containerSlots
    const ids=accepts.filter(id=>cargoTypes[id][2]*stack<=high && (key==='gma'||cargoTypes[id][3]<=s.payload))
    if(!ids.length)return
    for(let j=0;j<ny;j++)for(let i=0;i<nx;i++){
      const x=(i-(nx-1)/2)*(w+.025),y=(y0+y1)/2+((ny-1)/2-j)*(d+.025)
      out.push({id:'slot.'+prefix+key+'_'+(1+j*nx+i),anchor:pt(x,y,z),heading:0,access,side:'rear',
        width:w,depth:d,accepts:ids,stack,excludes:[],draw:inside?'inside':'deck'})
    }
  }
  grid('gma',1.016,1.219,Object.keys(cargoTypes).filter(k=>k.startsWith('pallet')))
  grid('crate',.91,.61,['container.lobster_crate','container.fish_tray','container.clam_tote',
    'container.research_portable_tote_70','container.research_low_pan','container.research_hand_pail','fuelstore.gas_jerry_s20','load.fleet_sacks'])
  grid('plank',.48,1.2,['load.fleet_lumber'])
  grid('tote',.75,.4,['container.research_portable_tote_65'],2)
  grid('tub',1.23,1.03,['container.research_fish_tub_460','container.research_fish_tub_660'])
  if(s.family==='trap')grid('pot',1.128,.69,['trap.lobster'])
  const slots=[...palletSlots,...containerSlots]
  for(const x of slots) x.excludes=slots.filter(y=>x!==y&&intersects(x,y)).map(y=>y.id)
  const state=['gate','ramp','rampL','rampR','barnL','barnR','tailgate'].filter(k=>axes[k])
  const drop=state.includes('ramp')||state.includes('gate')||state.includes('rampL')
  const forkAt=palletSlots[0], forkZ=z+.08
  const facing=['N','NE','NW']
  const interact=[{id:access,action:'storage',label:'Rear sill',prompt:'Load or unload',area:'road',
    at:pt(0,-a,z),reach:pt(0,-a-(drop?2.9:state.includes('tailgate')?1.55:.84),0),side:'rear',
    kind:drop?'ramp':s.cover?'rear_doors':state.length?'tailgate':'open',width:2*b,height:high,
    visible_facings:facing,state,clearAt:state.length?1:0,
    fork:forkAt?{slot:forkAt.id,from:pt(forkAt.anchor.x,-a-3.4,0),
      to:pt(forkAt.anchor.x,-a+.89,forkZ),visible_facings:facing,transfer:length>1.8?'relay':'direct'}:null}]
  if(axes.sideDoor)interact.push({...interact[0],id:'access.'+prefix+'curb_door',label:'Curb door',at:pt(b,a-.77,z),
    reach:pt(b+.88,a-.77,0),side:'right',kind:'side_door',width:.88,visible_facings:['NE','E','SE'],
    state:['sideDoor'],fork:null})
  const bay={id:'bay.'+prefix+'deck',floorType:s.cover?'box':s.removable?'rack':'flat',
    cover:s.cover||'open',poly:[[-b,y0],[b,y0],[b,y1],[-b,y1]],z,clearHeight:high,
    tieDowns:ties.filter(p=>p[1]<y1).map(([x,y])=>pt(x,y,z)),
    loose:{litres:Math.floor(2*b*length*(s.sideHeight||.25)*1000),kg:s.payload},
    palletSlots,containerSlots,interact,
    cutaway:inside?{ghost:{loading:['shell']},gate:{loading:['roof','shell','barnL','barnR','ramp']},shows:{loading:'floor'}}:null}
  const extra={drawOrder:'Depth-sort anchors back to front per heading, then bottom to top within a stack. Break ties by slot id.'}
  if(s.removable)extra.changeover={workshopOnly:true,requiresEmpty:true,exclusive:true,generalBuild:{rack:true},dedicatedBuild:{rack:false}}
  if(s.boat)extra.cradle={...s.cradle,specialistDrawingOnly:s.boat==='fast',
    needsTowAndRouteApproval:s.boat==='fast'}
  if(s.tank)extra.tank={litres:s.tank,fluid:['water','fuel'],grossMaxKg:s.payload,centre:pt(0,0,z+s.R+.1)}
  if(s.family==='dump')extra.transfer='Open the chassis gate fully before transfer or tip. Lower the box before latching. Tip empty or loose only.'
  if(s.family==='live_fish')extra.liveWell='Use palletload.fish_totes for the visible stacks. Closed circulation is a proposal.'
  if(s.pots)extra.potRack=rack(s,bay)
  if(s.family==='curtain')extra.access='Rear only. Side curtain fixed.'
  if(s.step)extra.upperDeck={z:1.32,length:s.step,stowage:false}
  if(s.cover==='refrigerated')extra.reefer={setPointC:2}
  if(axes.tip)extra.tip={part:'tip',pivot:axes.tip.pivot,degrees:axes.tip.degrees,travel:'empty or loose only'}
  return {payloadKg:s.payload,basis:'Proposed gross cargo limit including carriers. Apply it across all slots and tiers.',
    bays:[bay],axles:[{kind:'pin',y:[s.pin]},{kind:'bogie',y:s.axles}],extra}
}
module.exports={cargo,cargoTypes,intersects}
