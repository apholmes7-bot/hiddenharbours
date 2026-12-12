'use strict';
const fs=require('node:fs'),crypto=require('node:crypto'),vm=require('node:vm');
process.chdir(__dirname);
const read=f=>fs.readFileSync(f,'utf8');
const sha=data=>crypto.createHash('sha256').update(data).digest('hex');
const dirs=()=>fs.readdirSync('.').filter(d=>fs.existsSync(d+'/body.js'));
function source(dir){
  const symbol=({fish:'LandingsReeferIso',tractor:'BanksTractorIso'})[dir]||dir[0].toUpperCase()+dir.slice(1)+'Iso';
  const rig=symbol[0].toLowerCase()+symbol.slice(1)+'Rig.js';
  const body=read(dir+'/body.js');
  const parts=['freight','van','coupler'].filter(k=>body.includes({freight:'freightBox(',van:'vanShell(',coupler:'fifthWheel('}[k]));
  const text=read('chassis.js').replace('/* MODEL */',[body,...parts.map(k=>read(k+'.js'))].join('\n')).replace('root.SYMBOL','root.'+symbol);
  const ctx={};vm.compileFunction(text,['globalThis'])(ctx);
  return {r:ctx[symbol],rig,symbol,text};
}
module.exports={source,dirs,sha};
const layout=require('./cargo.cjs');
function sidecar(dir,src,variant){
  const {r,rig,symbol,text}=src,{G:g,steer,travel}=r.chassis(variant);
  const {F,facts:f}=r.inspect({variant}), {axF,axR,frontWX,wheelR,wheelbase}=g;
  const radius=wheelbase/Math.tan(steer.maxInnerDeg*Math.PI/180)+frontWX;
  const hitch=g.tow&&!g.tandem?{id:'hitch_rear',type:'receiver_ball',default:true,coupling_point:f.hitch,
    ball_top_z:f.hitch[2]+.05,receiver:{x:[-.11,.11],y:[g.tail+.04,g.tail+.26],z:[.41,.52]}}:null;
  // Work from the outer edge of the deployed gate, including its hardware.
  const rearEdge=f.cargo?.openings[0]?.kind?.endsWith('gate')&&!g.noFork
    ?Math.min(g.tail,...r.mesh({variant,gate:1}).filter(face=>face.group==='gate').flatMap(face=>face.v.map(p=>p[1])))
    :g.tail;
  const xs=F.flatMap(f=>f.v.map(p=>Math.abs(p[0])));
  return {schema:'fleet-cargo/1',id:'vehicle.'+g.key+(variant===r.G.id?'':'_'+variant),
    rig:'road-fleet-kit-2/'+dir+'/'+rig,sidecar:'road-fleet-kit-2/'+dir+'/'+variant+'.gameplay.json',
    exportSymbol:symbol,pick:variant,variant,kind:'road_vehicle',label:g.label,derivedFromRigSha256:sha(text),
    frame:{units:'metres',scale_px_per_m:r.PX,axes:'+x curb side, +y nose, +z up',origin:'road at z=0'},
    BODY:{loa_m:g.loa,width_over_fenders_m:g.width,width_over_mirrors_m:2*Math.max(...xs),height_m:g.height,
      wheelbase_m:wheelbase,wheels:g.wheels,mass_kg:g.mass,payload_kg:g.payload,
      collider_bbox:{x:[-g.width/2,g.width/2],y:[g.tail,g.nose],z:[0,g.height]}},
    CAB:{floor:{z:g.floor,headroom_m:g.cabTop-.14-g.floor},helm:{side:'street',seat_ref:f.seat}},
    SEATS:[{id:'driver',seat_ref:f.seat}],INTERACT:[{id:'drive',action:'enter_drive',at:'driver',reach_point:f.way},
      ...f.openings.map(e=>({id:e.id,at:e.id,action:'open_close_load',reach_point:e.side==='tail'?[0,rearEdge-.78,0]:[g.width/2+.76,e.y,0]}))],
    THRESHOLD:[...f.doors,...f.openings],ARTICULATION:f.axes,
    WHEELS:{radius_m:wheelR,tire_width_m:g.tireW,axles:{front_y:axF,rear_y:axR,stations_y:[axF,...g.rears],wheelbase_m:wheelbase},list:f.wheels},
    STEERING:{param:'steer',range:[-1,1],sense:'+1 left',track_m:frontWX*2,max_deg:{inner:steer.maxInnerDeg,outer:steer.maxOuterDeg},
      radius_rear_centre_m:radius,radius_outer_tyre_centre_m:Math.hypot(wheelbase,radius+frontWX)},
    SUSPENSION:{input_range:[-1,1],travel_m:{front:travel.F,rear:travel.R},applies_to:'body only, positive compresses'},
    TOW:{hitch,max_kg:g.tow,front_hooks:[],...(f.fifth?{fifth_wheel:f.fifth,swing_clearance:{kingpin_to_cabback_m:g.cabBack-f.fifth.coupling_point[1]}}:{})},
    LIGHTS:{lenses:f.lamps,world_light_emitters:[]},LETTERING:{company:r.company,paint:r.livery,quads:f.lettering},
    CARGO:f.cargo||null,cargo:layout(g,f,rearEdge),_excluded:{loads:'Separate shared artwork',physics:'No drive or tow simulation'},
    _confirm:{ratings:'Author estimates for mass, payload and towing. Confirm before import.'}};
}
function legacy(name){
  const files={ConvBoxIso:'road-fleet-kit/boxtruck-conventional/convBoxIsoRig.js',
    VanIso:'road-fleet-kit/hightop-van/vanIsoRig.js',ModernTruck350:'modern350-kit/modern350.rig.js',
    ClassicSemiIso:'road-fleet-kit/semi-classic/classicSemiIsoRig.js',VehicleIso:'dually-iso-kit/vehicleIsoRig.js',
    BoxIso:'road-fleet-kit/boxtruck-cabover/boxIsoRig.js'};
  const ctx={};vm.runInNewContext(read('../'+files[name]).replace(/root\.\w+\s*=\s*\{/,m=>m+'build,makeMats,'),ctx);
  return ctx[name];
}
module.exports.legacy=legacy;
const stringify=o=>JSON.stringify(o,(_,v)=>typeof v==='number'?+v.toFixed(12):v,2)+'\n';
if(require.main===module){
  for(const dir of process.argv.length>2?process.argv.slice(2):dirs()){
    const src=source(dir),{r,rig,symbol,text}=src,write=(name,data)=>fs.writeFileSync(dir+'/'+name,data);
    write(rig,text);
    const builds={};
    for(const id of r.list()){
      const sc=sidecar(dir,src,id);write(id+'.gameplay.json',stringify(sc));
      builds[id]={sidecar:id+'.gameplay.json',dims:sc.BODY,articulation:sc.ARTICULATION};
    }
    const c={kit:'road-fleet-kit-2/'+dir,rig,exportSymbol:symbol,body:r.model.key,label:r.model.label,kind:'road_vehicle',
      rigSha256:sha(text),bake:{scale_px_per_m:r.PX,cell:{W:r.W,H:r.H},pivot:r.pivot,dirs:8,order:r.order,
      camera:{elev_deg:r.defaultElev,step_deg:45,projection:'orthographic from south, flat facets'},keyline:{default:false}},
      paints:Object.keys(r.BODY),anchors:r.anchors(0),builds,sidecar:r.G.id+'.gameplay.json',reference:r.model.reference};
    Object.assign(c,require('./sheets.cjs')(r,legacy(c.reference),write));
    write(dir+'.contract.json',stringify(c));
    write('harness.html',read('harness.template').replaceAll('SYMBOL',symbol).replace('SCRIPT',rig));
    console.log(dir,r.list().join(', '));
  }
}
