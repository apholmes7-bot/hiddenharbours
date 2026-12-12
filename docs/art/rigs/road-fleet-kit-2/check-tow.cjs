'use strict';
// Compare physical anchor planes and proposed gross limits with the other draft.
// A matching receiver or pin is only a candidate for a later dynamic check.
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const {execFileSync}=require('node:child_process');
const {dirs,source,sha}=require('./generate.cjs');
const ref=process.env.TRAILER_REF||'ba32fa13c5fef23c49930cdc242c00044c744863';
const root=ref+':docs/art/rigs/trailer-kit-2';
const git=(...args)=>execFileSync('git',args,{encoding:'utf8',maxBuffer:16e6});
const read=path=>git('show',root+'/'+path);
function near(p,q){assert(Math.hypot(...p.map((x,i)=>x-q[i]))<.001,p+' vs '+q);}
const types=new Map(),ids=new Set();
for(const dir of dirs()){
  const {r}=source(dir);
  for(const variant of r.list()){
    const data=fs.readFileSync(dir+'/'+variant+'.gameplay.json','utf8');
    const {id,TOW}=JSON.parse(data),anchors=r.anchors(0,{variant});
    for(const m of data.matchAll(/"id": "([a-z]+\.[^"]+)"/g))ids.add(m[1]);
    for(const [type,part,key] of [['ball',TOW.hitch,'hitch'],['kingpin',TOW.fifth_wheel,'fifthWheel']]){
      if(!part)continue;
      near(anchors[key].m,part.coupling_point);
      const family=dir==='pickup'&&variant==='plate'?'plate':dir;
      if(!types.has(family))types.set(family,[]);
      types.get(family).push({id,type,part,TOW});
    }
  }
}
const rows=[];
let accepted=0,reduced=0,rejected=0;
for(const file of git('ls-tree','-r','--full-tree','--name-only',root).trim().split('\n').filter(f=>f.endsWith('.gameplay.json'))){
  const text=read(file),d=JSON.parse(text);
  for(const m of text.matchAll(/"id": "([a-z]+\.[^"]+)"/g))assert(!ids.has(m[1]),m[1]);
  const code=read(d.variant+'/'+d.rig),ctx={};
  assert.equal(sha(code),d.derivedFromRigSha256);
  vm.runInNewContext(code,ctx);
  const rig=ctx[d.exportSymbol];
  for(const b of Object.values(d.bodies)){
    const {tare_kg:tare,payload_kg:limit}=b.BODY;
    const cells=[b.pick,tare,limit];
    const seen=new Map();
    for(const group of types.values()){
      const values=new Set();
      for(const {id,type,part,TOW} of group){
        const [x,,z]=part.coupling_point;
        const link=b.COUPLING.find(k=>k.type===type&&Math.abs(k.height_m-z)<.001);
        if(!link)continue;
        if(!seen.has(link)){
          const a=rig.anchors(0,{body:b.pick,tow:link.vehicle,gear:0});
          const p=(a.kingpin||a.coupler).m;
          // At equal nose headings the two projected fore-aft directions must
          // agree. The trailers count clockwise and these road rigs count left.
          for(let step=0;step<8;step++){
            const o=rig.anchors((8-step)%8,{body:b.pick,tow:link.vehicle,gear:0});
            const h=o.kingpin||o.coupler,angle=step*Math.PI/4;
            const dy=h.m[1]-o.rear.m[1],dz=h.m[2]-o.rear.m[2],e=40*Math.PI/180;
            near([(h.x-o.rear.x)/rig.PX,(o.rear.y-h.y)/rig.PX],
              [-dy*Math.sin(angle),dy*Math.cos(angle)*Math.sin(e)+dz*Math.cos(e)]);
          }
          near(p,link.pos);seen.set(link,p);
        }
        // Align y only. A vertical adjustment would mask an incompatible tongue.
        const p=seen.get(link);
        near(p,[x,p[1],z]);
        if(type==='kingpin'){
          assert(part.slot.half_width>=d.KINGPIN.pin.r);
          if(id==='vehicle.banks_pickup_plate'){
            rejected++;values.add('rails');continue;
          }
          assert(TOW.swing_clearance.kingpin_to_cabback_m>d.KINGPIN.nose_swing_r_m);
        }
        const cap=Math.min(limit,TOW.max_kg-tare);
        assert(cap>=0);
        if(cap<limit)reduced++;else accepted++;
        values.add(cap);
      }
      assert(values.size<=1);
      cells.push(values.size?[...values][0]:'—');
    }
    rows.push(cells.join(' | '));
  }
}
assert(rows.length>0&&accepted>0);
const counts=accepted+' at full gross, '+reduced+' needing a lighter load, '+rejected+' rejected for rail interference.';
console.log(rows.length+' trailer builds. '+counts);
const headers=['Trailer','Tare','Payload',...types.keys()];
const markdown=['# Trailer matches','','Trailer draft at `'+ref+'`. Figures in kg. Each vehicle column gives the maximum added trailer load after subtracting tare and applying both limits. A dash means no matching coupling. The plate column covers the pickup’s rear ball only. Its fifth wheel is display-only until a compatible raised-neck trailer has been measured. The bed rails obstruct every current semi. Fish, freight, oil and tipper have no rated tow point.','',
  'Counts across individual vehicle builds and matching hardware include '+counts+' These are static proposals. Check actual load distribution, vertical ratings, ball size, working clearance and braking locally before allowing any combination.','',
  headers.join(' | '),headers.map(()=>'---').join('|'),...rows,''].join('\n');
if(process.argv.includes('--write'))fs.writeFileSync('towing.md',markdown);
else assert.equal(fs.readFileSync('towing.md','utf8'),markdown);
