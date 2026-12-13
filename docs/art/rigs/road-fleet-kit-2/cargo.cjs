'use strict';
// fleet-cargo/1, embedded form. Reserve a conservative central rectangle even
// when the walk polygon continues around tyre boxes or into the door recess.
const point=(x,y,z)=>({x,y,z});
module.exports=function layout(g,f,rearEdge){
  const spec={payloadKg:g.payload,basis:'Proposed body rating in kg, including containers and tare',
    axles:[{kind:'front',y:[g.axF]},{kind:g.tandem?'bogie':'rear',y:g.rears}],bays:[]};
  if(f.extra)spec.extra=f.extra;
  const c=f.cargo;
  if(!c)return spec;
  const key=g.key+'_'+g.id, poly=c.floor.polygon, z=c.floor.z;
  const y0=poly[0][1],y1=Math.max(...poly.map(p=>p[1]));
  const a=c.reserveFrom??y0,b=c.reserveTo??y1;
  const door=c.openings[0],cover=g.cover||'open', clearHeight=c.clear_height_m??1.65;
  const span=Math.min(c.floor.size_m[0],door?.clear_width_m||Infinity,c.throat||Infinity);
  const width=door?.clear_width_m||span,height=door?.clear_height_m||clearHeight;
  const state=door?.state||(door?[door.id]:[]);
  const access='access.'+key+'_rear',draw=['enclosed','refrigerated'].includes(cover)?'inside':'deck';
  const bay={id:'bay.'+key,floorType:g.floorType||'flat',cover,poly,z,clearHeight,
    tieDowns:poly.map(([x,y])=>point(x,y,z)),loose:{kg:g.payload,litres:Math.floor((b-a)*span*clearHeight*800)},
    palletSlots:[],containerSlots:[],interact:[],cutaway:draw==='deck'?null:
      {ghost:{loading:['shell']},gate:{loading:['shell','roof']},shows:{loading:'cargo'}}};
  const add=(slots,prefix,count,w,d,accepts)=>{
    const rows=Math.floor((b-a)/(d+.02));
    for(let j=0;j<rows;j++)for(let i=0;i<count;i++){
      const x=(i-(count-1)/2)*(w+.02),y=b-(j+.5)*(d+.02);
      slots.push({id:'slot.'+key+'_'+prefix+slots.length,anchor:point(x,y,z),
        heading:0,access,side:'rear',width:w,depth:d,accepts,stack:1,excludes:[],draw});
    }
  };
  if(!g.noFork&&height>=.14&&clearHeight>=.14){
    const accepts=['pallet.gma'];
    if(Math.min(clearHeight,height)>=1.02)accepts.push('palletload.groceries','palletload.wrapped_cartons');
    if(Math.min(clearHeight,height)>=1.34)accepts.push('palletload.fish_totes');
    add(bay.palletSlots,'p',Math.floor(span/1.036),1.016,1.219,accepts);
  }
  add(bay.containerSlots,'c',Math.floor(span/.96),.94,.65,['container.lobster_crate','container.fish_tray','container.clam_tote']);
  for(const p of bay.palletSlots)for(const t of bay.containerSlots){
    if(Math.abs(p.anchor.x-t.anchor.x)*2<p.width+t.width+.01&&Math.abs(p.anchor.y-t.anchor.y)*2<p.depth+t.depth+.01){
      p.excludes.push(t.id);t.excludes.push(p.id);
    }
  }
  const visible_facings=['N','NE','NW'],first=bay.palletSlots[0];
  const fork=first?{slot:first.id,from:point(first.anchor.x,rearEdge-2,0),to:point(first.anchor.x,rearEdge+.96,z+.08),
    visible_facings,transfer:'relay'}:null;
  const rear={id:access,action:'storage',label:g.label,prompt:'Load from rear',area:'road',at:point(0,y0,z),
    reach:point(0,rearEdge-.78,0),side:'rear',kind:door?.kind||'open',width,height,visible_facings,
    state,clearAt:state.length?1:0,fork};
  bay.interact.push(rear);
  for(const entry of c.openings.slice(1)){
    const x=g.width/2;
    bay.interact.push({...rear,id:'access.'+key+'_side',side:'right',kind:entry.kind||'side_door',
      prompt:'Load from curb',at:point(x,entry.y,z),reach:point(x+.76,entry.y,0),
      width:entry.clear_width_m,height:entry.clear_height_m,visible_facings:['SW','W','NW'],
      state:entry.state||[entry.id],clearAt:1,fork:null});
  }
  spec.bays.push(bay);
  return spec;
};
