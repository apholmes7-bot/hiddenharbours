'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),{execFileSync}=require('node:child_process');
const {source,dirs,legacy,sha}=require('./generate.cjs');
const json=f=>JSON.parse(fs.readFileSync(f));
const rad=Math.PI/180, close=(a,b,tol=1e-8)=>assert(Math.abs(a-b)<tol,a+' vs '+b);
const globals=new Set(),ids=new Set(), wanted=process.argv.slice(2);
const required='W H PX pivot defaultElev KEY LN GAIN BIAS MATS F BAYER BODY makeMats resolve build anchors G steer travel render'.split(' ');
const kinds=fs.readFileSync('../../../../Assets/_Project/Code/Core/Vehicles/VehicleKind.cs','utf8');
const defs=execFileSync('git',['grep','-hE','^  Id: ','HEAD','--','../../../../Assets/_Project/Data'],{encoding:'utf8',maxBuffer:16e6});
const priorGlobals=execFileSync('git',['grep','-hoE','root\\.[A-Za-z0-9_]+[[:space:]]*=', 'HEAD','--','../*.js',':!./*'],{encoding:'utf8',maxBuffer:16e6});
function unique(id){
  assert(/^[a-z]+\.[a-z][a-z_0-9]*$/.test(id)&&!ids.has(id)&&!defs.includes('Id: '+id+'\n'),'collision or invalid '+id);
  ids.add(id);
}
// Independent transform oracle. Keep all stationary faces in the comparison.
function rotate(p,a,q,deg){
  const [x,y,z]=p.map((v,i)=>v-q[i]), c=Math.cos(deg*rad),s=Math.sin(deg*rad);
  const r=a==='x'?[x,c*y-s*z,s*y+c*z]:a==='z'?[c*x-s*y,s*x+c*y,z]:[c*x+s*z,y,c*z-s*x];
  return r.map((v,i)=>v+q[i]);
}
function motion(A,B,axes,expected){
  assert.equal(A.length,B.length);
  let moved=0,worst=0;
  for(let i=0;i<A.length;i++){
    const axis=axes.find(a=>a.faces[0]<=i&&i<=a.faces[1]);
    const f=A[i],g=B[i];assert.equal(f.mat,g.mat);assert.equal(f.v.length,g.v.length);
    let diff=false;
    for(let j=0;j<f.v.length;j++){
      const p=f.v[j],q=g.v[j],e=axis?expected(axis,p):p;
      for(let k=0;k<3;k++){worst=Math.max(worst,Math.abs(e[k]-q[k]));if(p[k]!==q[k])diff=true;}
    }
    if(diff)moved++;
    if(!axis)assert(!diff,'unclaimed face '+i+' of '+f.group);
  }
  assert(moved>0&&worst<1e-8,'motion '+axes[0].param+' residual '+worst);
  return worst;
}
// Intersect the actual body polygons with a solid circular tyre in the turned
// hub frame. Clip to the two sidewalls, then test edges AND disk centre.
function clip(poly,s,half){
  const out=[];
  for(let i=0;i<poly.length;i++){
    const a=poly[i],b=poly[(i+1)%poly.length],d=s*a[0]-half,e=s*b[0]-half;
    if(d<=0)out.push(a);
    if((d<=0)!==(e<=0))out.push(a.map((v,j)=>v+(b[j]-v)*d/(d-e)));
  }
  return out;
}
function intersects(poly,r,half){
  if(poly.every(p=>p[2]>r)||poly.every(p=>p[2]<-r)||poly.every(p=>p[1]>r)||poly.every(p=>p[1]<-r))return false;
  const pts=clip(clip(poly,1,half),-1,half);
  let inside=false;
  for(let i=0;i<pts.length;i++){
    const [,y,z]=pts[i],[,Y,Z]=pts[(i+1)%pts.length],u=Y-y,v=Z-z;
    const t=Math.min(1,Math.max(0,-(y*u+z*v)/(u*u+v*v||1)));
    if(Math.hypot(y+t*u,z+t*v)<r-1e-6)return true;
    if((z>0)!==(Z>0)&&y-z*u/v>0)inside=!inside;
  }
  return inside;
}
function clearance(r,g,sc,A,variant){
  const wheels=sc.WHEELS.list;
  for(const susF of [-1,1])for(const susR of [-1,1])for(const steer of [-1,1]){
    const B=r.mesh({variant,susF,susR,steer});
    const locks=r.chassis(variant).steer.angles(steer);
    const pitch=Math.asin((-susF*g.tf+susR*g.tr)/g.wheelbase)/rad;
    for(let i=0;i<B.length;i++){
      const f=B[i],wheel=f.group.startsWith('w');
      for(const p of A[i].v.keys()){
        const e=wheel?A[i].v[p]:rotate(A[i].v[p],'x',[0,g.axR,g.wheelR],pitch);
        if(!wheel)e[2]-=susR*g.tr;
        if(!f.group.startsWith('wF'))for(let k=0;k<3;k++)close(e[k],f.v[p][k]);
      }
      if(wheel||f.v.every(p=>p[2]>2*g.wheelR+.001))continue;
      for(const w of wheels){
        const [x,y,z]=w.pos,a=(w.role==='steer'?locks[w.id[1]]:0)*rad,c=Math.cos(a),s=Math.sin(a);
        const local=f.v.map(([X,Y,Z])=>[(X-x)*c+(Y-y)*s,(Y-y)*c-(X-x)*s,Z-z]);
        if(intersects(local,z,g.tireW/2))throw Error(variant+' '+w.id+' intersects face '+i+' '+JSON.stringify(f));
      }
    }
  }
}
function connections(g,A,sc){
  const fifth=sc.TOW.fifth_wheel;
  if(!fifth)return;
  const pin=json('../gameplay/vehicles/trailerIsoRig.trailers.gameplay.json').KINGPIN;
  const [x,y,z]=fifth.coupling_point;
  close(z,pin.coupled_deck_z);
  assert(fifth.slot.half_width>=pin.pin.r);
  if(g.tandem){
    const radius=Math.hypot(pin.width_m/2,pin.set_from_nose_m);
    const first=Math.min(...A.flatMap(f=>f.v.filter(p=>p[2]>z+1e-8).map(p=>p[1])));
    assert(first-y>radius,'nose sweep obstruction at '+first);
    close(first-y,sc.TOW.swing_clearance.kingpin_to_cabback_m,.001);
    for(const p of Object.values(pin.coupling_point_by_body))close(p[2],z);
  }else assert(sc.cargo.extra.coupling.includes('rails'));
}
function nested(r,A,axes,variant){
  // Test simultaneous inner and outer moves, including every face
  // outside the subtree, without taking the rig's posed pivots on trust.
  for(const child of axes.filter(a=>a.parent!=='body')){
    const base=axes.find(a=>a.param===child.parent);
    assert(child.faces[0]>=base.faces[0]&&child.faces[1]<=base.faces[1]);
    const t=.66,B=r.mesh({variant,[child.param]:t,[base.param]:t});
    function apply(a,p){
      return a.delta?p.map((v,i)=>v+t*a.delta[i]):rotate(p,a.axis,a.pivot,a.degrees*t);
    }
    motion(A,B,[child,base],(a,p)=>apply(base,a===child?apply(a,p):p));
  }
  for(const key of ['wRL','wRR']){
    const rear=axes.filter(a=>a.probe===key);
    motion(A,r.mesh({variant,[key]:.25}),rear,(a,p)=>rotate(p,'x',a.pivot,-90));
  }
  const spinning=axes.filter(a=>a.probe),locks=r.chassis(variant).steer.angles(-1);
  motion(A,r.mesh({variant,roll:.25,steer:-1}),spinning,(a,p)=>{
    const q=rotate(p,'x',a.pivot,-90);
    return a.steers?rotate(q,'z',a.pivot,locks[a.param[2]]):q;
  });
}
function measure(r,sc,variant){
  const {G:g,steer,travel}=r.chassis(variant),A=r.mesh({variant}),axes=sc.ARTICULATION;
  const {WHEELS:w,STEERING:t,BODY:b,SUSPENSION:s}=sc;
  // A lens is a six-face solid. Other hardware must never light at night.
  const lenses=new Set();
  for(const lamp of sc.LIGHTS.lenses)for(let j=0;j<6;j++){
    const index=lamp.face+j;
    assert.equal(A[index].mat,lamp.lens);
    assert.equal(A[index].group,lamp.parent);
    lenses.add(index);
  }
  for(const [i,face] of A.entries())assert.equal(lenses.has(i),['head','tail','amber'].includes(face.mat));
  assert.equal(w.list.length,g.wheels);
  const [fl,fr]=w.list.filter(w=>w.role==='steer').map(w=>w.pos);
  const rear=[...new Set(w.list.filter(w=>w.role!=='steer').map(w=>w.pos[1]))];
  const ry=rear.reduce((a,b)=>a+b)/rear.length;
  for(const [u,v] of [[fl[1],g.axF],[ry,g.axR],[w.axles.front_y,g.axF],[w.axles.rear_y,g.axR],
    [w.axles.wheelbase_m,g.wheelbase],[b.wheelbase_m,fl[1]-ry],[w.radius_m,g.wheelR],[w.tire_width_m,g.tireW],
    [t.track_m,fr[0]-fl[0]],[t.track_m,2*g.frontWX],[s.travel_m.front,travel.F],[s.travel_m.rear,travel.R],
    [t.max_deg.inner,steer.maxInnerDeg],[t.max_deg.outer,steer.maxOuterDeg]])close(u,v,.001);
  for(const wheel of w.list){
    const tyre=A.filter(f=>f.group===wheel.roll&&f.mat==='rubber').flatMap(f=>f.v);
    const part=tyre.filter(p=>Math.abs(p[0]-wheel.pos[0])<g.tireW/2+.0001);
    close(Math.min(...part.map(p=>p[2])),0);
    for(let i=0;i<3;i++){
      const ns=part.map(p=>p[i]);close((Math.max(...ns)+Math.min(...ns))/2,wheel.pos[i],.001);
    }
  }
  const [start,end]=r.inspect({variant}).facts.fenders;
  const xs=A.slice(start,end+1).flatMap(f=>f.v.map(p=>p[0]));
  close(Math.max(...xs)-Math.min(...xs),g.width,.001);
  close(b.width_over_fenders_m,g.width,.001);
  close(b.loa_m,g.loa,.001);close(b.height_m,g.height,.001);
  const points=A.flatMap(f=>f.v);
  close(Math.max(...points.map(p=>p[2])),g.height,.001);
  close(Math.max(...points.map(p=>p[1]))-Math.min(...points.map(p=>p[1])),g.loa,.01);
  assert(sc.SEATS[0].seat_ref[2]+.90<=g.cabTop-.14&&sc.INTERACT[0].reach_point[0]<-g.width/2);
  for(let d=0;d<8;d++){
    const a=r.anchors(d,{variant}),angle=d*45*rad;
    for(const [p,q,u,v] of [[a.wheelFL,a.wheelFR,1,0],[a.hitch,a.hoodLatch,0,1]]){
      const x=q.x-p.x,y=(-(q.y-p.y)-(q.m[2]-p.m[2])*32*Math.cos(40*rad))/Math.sin(40*rad),len=Math.hypot(x,y);
      close(x/len,u*Math.cos(angle)-v*Math.sin(angle));close(y/len,v*Math.cos(angle)+u*Math.sin(angle));
    }
  }
  let error=0;
  for(const key of new Set(axes.map(a=>a.control||a.param))){
    const group=axes.filter(a=>(a.control||a.param)===key);
    for(const t of [.25,.6,1]){
      const B=r.mesh({variant,[key]:t});
      error=Math.max(error,motion(A,B,group,(a,p)=>{
        if(a.path){
          const [y,z,deg]=a.path[[0,.25,.6,1].indexOf(t)];
          const q=rotate(p,'x',a.pivot,deg);return [q[0],q[1]+y,q[2]+z];
        }
        if(a.pop)return [p[0]+a.delta[0]*Math.min(1,t/a.pop),p[1]+a.delta[1]*Math.max(0,(t-a.pop)/(1-a.pop)),p[2]];
        return a.delta?p.map((v,i)=>v+t*a.delta[i]):rotate(p,a.axis,a.pivot,t*a.degrees);
      }));
    }
  }
  for(const input of [-1,-.36,1]){
    const B=r.mesh({variant,steer:input}), pair=axes.filter(a=>a.steers),locks=steer.angles(input);
    motion(A,B,pair,(a,p)=>rotate(p,'z',a.pivot,locks[a.param[2]]));
    if(input===1)for(const a of pair){
      const i=a.faces[0],bearing=p=>Math.atan2(p[1]-a.pivot[1],p[0]-a.pivot[0]);
      const angle=bearing(B[i].v[0])-bearing(A[i].v[0]);
      close(t.radius_rear_centre_m,g.wheelbase/Math.tan(angle)-a.pivot[0],.001);
    }
  }
  clearance(r,g,sc,A,variant);
  nested(r,A,axes,variant);connections(g,A,sc);
  if(g.match){
    const old=legacy(g.reference).dims();
    for(const key of ['loa','width','height','wheelbase','wheels'])close(g[key],old[key],.01);
  }
  return error;
}
for(const dir of wanted.length?wanted:dirs()){
  const {r,rig,text}=source(dir),c=json(dir+'/'+dir+'.contract.json');
  assert.equal(fs.readFileSync(dir+'/'+rig,'utf8'),text,'stale rig '+rig);
  assert.equal(c.rigSha256,sha(text));
  assert(!globals.has(c.exportSymbol)&&!priorGlobals.includes('root.'+c.exportSymbol+' '),'global '+c.exportSymbol);
  globals.add(c.exportSymbol);
  for(const k of required)assert(r[k]!=null,k);
  assert.equal(r.BAYER.flat().length,16);assert.equal(r.PX,32);assert.equal(r.defaultElev,40);
  assert.deepEqual(r.F,r.build(r.resolve({})));
  for(const variant of r.list()){
    const sc=json(dir+'/'+c.builds[variant].sidecar);
    unique(sc.id);assert.equal(sc.derivedFromRigSha256,c.rigSha256);
    assert.equal(sc.kind,'road_vehicle');assert(kinds.includes('["'+sc.kind+'"]'));
    assert.equal(sc.schema,'fleet-cargo/1');
    for(const b of sc.cargo.bays){
      for(const obj of [b,...b.palletSlots,...b.containerSlots,...b.interact])unique(obj.id);
      for(const slot of [...b.palletSlots,...b.containerSlots]){
        assert(b.interact.some(a=>a.id===slot.access));close(slot.anchor.z,b.z);
        for(const id of slot.excludes)assert([...b.palletSlots,...b.containerSlots].find(p=>p.id===id).excludes.includes(slot.id));
      }
    }
    const counts=[];
    for(const paint in r.BODY)for(const weather of [0,1])for(const night of [false,true]){
      const o=r.resolve({variant,paint,weather,night}),m=r.makeMats(o),F=r.build(o),used=new Set();
      for(const f of F){
        assert(m[f.mat]&&!f.tex&&f.v.length>=3&&m[f.mat].dith===0&&f.v.every(p=>p.every(Number.isFinite)));
        used.add(f.mat);
      }
      assert(used.size<=14);counts.push(used.size);
    }
    const err=measure(r,sc,variant);
    console.log(dir,variant,counts.length+' combinations',Math.min(...counts)+'–'+Math.max(...counts)+' materials, rigid error '+err.toExponential(2));
  }
}
