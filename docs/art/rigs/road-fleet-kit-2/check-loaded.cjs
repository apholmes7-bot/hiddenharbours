'use strict';
// Cross-draft proof. Read object bytes into a separate context, never a checkout.
const fs=require('node:fs'),assert=require('node:assert/strict'),vm=require('node:vm');
const {execFileSync}=require('node:child_process');
const {source,dirs}=require('./generate.cjs');
const ref=process.env.CARGO_REF||'df03a4713571dacc8f12debf8362dba18fc9d05f';
const read=f=>execFileSync('git',['show',ref+':docs/art/rigs/fleet-cargo-kit/'+f],{encoding:'utf8'});
const ctx={};
for(const f of ['solid.js','containers.js'])vm.runInNewContext(fs.readFileSync('../carry-shellfish-kit/'+f,'utf8'),ctx);
vm.runInNewContext(read('fleetCargoIsoRig.js'),ctx);
const art=ctx.FleetCargoIso,loads=JSON.parse(read('loads.json'));
const map={white:'enamel',cream:'enamel',tan:'wood',green:'cargoBlue',blue:'cargoBlue',teal:'cargoBlue',red:'cargoRed'};
const cache=new Map();
const schemaModule={exports:{}};
vm.runInNewContext(read('schema.cjs'),{module:schemaModule,require:name=>{
  assert.equal(name,'node:assert/strict');return assert;
}});
const {validate,cargo}=schemaModule.exports;
const tineLength=require('../gameplay/vehicles/forkliftIsoRig.forklift.gameplay.json').FORKS.tines.length;
const rearClearances=[];
function fit(sc,F,r){
  validate(sc.cargo,cargo);
  const boxes=F.map(f=>{
    const span=i=>{const n=f.v.map(p=>p[i]);return [Math.min(...n),Math.max(...n)];};
    return [...span(0),...span(1),...span(2)];
  });
  for(const bay of sc.cargo.bays){
    for(const entry of bay.interact){
      if(entry.fork){
        const {from,to}=entry.fork;
        const rear=sc.BODY.collider_bbox.y[0];
        // Straight rear approaches put the heel closest to the truck at transfer.
        assert(entry.side==='rear'&&from.y<to.y&&from.x===to.x,entry.id);
        const heel=to.y-tineLength;
        let edge=rear;
        if(['tailgate','liftgate'].includes(entry.kind)){
          const [a,b]=sc.ARTICULATION.find(a=>a.param==='gate').faces;
          const gate=r.mesh({variant:sc.variant,gate:1}).slice(a,b+1);
          edge=Math.min(edge,...gate.flatMap(face=>face.v.map(p=>p[1])));
        }
        assert(edge-heel>=.110-1e-9,entry.id+' fork heel clearance '+(edge-heel)+' m');
        rearClearances.push({collider:rear-heel,deployed:edge-heel});
        assert(from.y<edge&&entry.reach.y<edge&&to.y>edge&&Math.abs(to.x)+.508<=entry.width/2);
        assert(Math.abs(to.z-bay.z-.08)<1e-9&&entry.fork.transfer==='relay');
      }
      for(const k of entry.state)assert(sc.ARTICULATION.some(a=>a.param===k||a.control===k));
    }
    for(const q of [...bay.palletSlots,...bay.containerSlots]){
      const {x,y,z}=q.anchor,w=q.width/2,d=q.depth/2,H=Math.max(...q.accepts.map(k=>loads[k].height));
      for(const [X,Y] of [[x-w,y-d],[x-w,y+d],[x+w,y-d],[x+w,y+d]]){
        const right=bay.poly.filter(([u,v],i)=>{
          const [,b]=bay.poly[(i+1)%bay.poly.length];
          return (v>Y)!==(b>Y)&&u>X;
        });
        assert(right.length%2,q.id+' outside floor');
      }
      const hit=boxes.findIndex(([a,b,c,e,h,H0])=>a<x+w-1e-6&&b>x-w+1e-6&&c<y+d-1e-6&&e>y-d+1e-6&&h<z+H-1e-6&&H0>z+1e-6);
      if(hit>=0)throw Error('Occupied '+q.id+' '+[x,y,z,H]+' intersects '+F[hit].group+' '+boxes[hit]);
    }
  }
}
function load(key){
  if(!cache.has(key))cache.set(key,art.cargo(key).map(f=>({...f,mat:map[f.mat]||f.mat})));
  return cache.get(key);
}
const pictures=[],rows=[];
const sharedNames=new Set();
for(const file of execFileSync('git',['ls-tree','--full-tree','--name-only',ref+':docs/art/rigs/fleet-cargo-kit'],{encoding:'utf8'}).split('\n')){
  if(!/^vehicle.*\.json$/.test(file))continue;
  for(const m of read(file).matchAll(/"id"\s*:\s*"([^"]+)"/g))sharedNames.add(m[1]);
}
assert(sharedNames.size>0,'Missing cargo ids');
for(const dir of dirs()){
  const {r}=source(dir);
  for(const variant of r.list()){
    const sc=JSON.parse(fs.readFileSync(dir+'/'+variant+'.gameplay.json'));
    for(const m of JSON.stringify(sc).matchAll(/"id":"([a-z]+\.[^"]+)"/g))assert(!sharedNames.has(m[1]),m[1]);
    const F=r.mesh({variant}),g=r.chassis(variant).G;
    fit(sc,F,r);
    // Union of every accepted look bounds even a mixed manifest on this build.
    const used=new Set(F.map(f=>f.mat)),base=used.size;
    let full=[],count=0;
    for(const b of sc.cargo.bays){
      for(const slots of [b.palletSlots,b.containerSlots]){
        let mass=0,faces=[];
        for(const [i,slot] of slots.entries()){
          const entry=b.interact.find(a=>a.id===slot.access);
          for(const key of slot.accepts){
            const item=loads[key];assert(item&&item.width<=slot.width&&item.depth<=slot.depth);
            assert(item.height<=b.clearHeight&&item.height<=entry.height,key+' too tall on '+variant);
            for(const face of load(key))used.add(face.mat);
          }
          const choices=slot.accepts.filter(k=>mass+loads[k].kg<=sc.cargo.payloadKg);
          const preferred=g.job==='fish'?'palletload.fish_totes':'palletload.groceries';
          const key=choices.includes(preferred)?preferred:choices.includes('palletload.fish_totes')?'palletload.fish_totes':choices[i%choices.length];
          assert(key,'rating exceeded on '+variant);
          faces.push(...art.place(load(key),slot.anchor,slot.heading));mass+=loads[key].kg;
        }
        if(!full.length)full=faces;count=Math.max(count,slots.length);
      }
    }
    const mats={...r.MATS,cargoBlue:art.MATS.blue,cargoRed:art.MATS.red};
    assert(used.size<=14&&[...used].every(k=>mats[k]));
    rows.push([dir,variant,base,used.size,count].join(' | '));
    if(!process.argv.includes('--write')||!count||variant!==r.G.id)continue;
    const cutaway=sc.cargo.bays[0].cutaway;
    const visible=cutaway?F.filter(f=>f.role!=='roof'&&f.role!=='shell'&&f.group!=='gate'&&!f.group.startsWith('slat')):F;
    pictures.push([variant,r.raster(1,visible.concat(full),mats)]);
  }
}
assert.equal(rearClearances.length,28,'Check every published rear fork approach');
const least=key=>Math.min(...rearClearances.map(r=>r[key])).toFixed(3);
console.error(rearClearances.length+' rear fork approaches, minimum heel clearance '+least('collider')+
  ' m behind collider, '+least('deployed')+' m with gates deployed');
console.log(rows.join('\n'));
if(process.argv.includes('--write')){
  const {png}=require('./sheets.cjs'),cw=318,ch=246,W=3*cw,H=ch*Math.ceil(pictures.length/3),out=Buffer.alloc(W*H*4);
  for(const [i,[id,p]] of pictures.entries()){
    let x0=480,x1=0,y0=416,y1=0;
    for(let y=0;y<416;y++)for(let x=0;x<480;x++)if(p[(y*480+x)*4+3]){
      x0=Math.min(x0,x);x1=Math.max(x1,x);y0=Math.min(y0,y);y1=Math.max(y1,y);
    }
    assert(x1-x0<cw&&y1-y0<ch,id);
    const X=(i%3)*cw+Math.floor((cw-x1+x0)/2),Y=Math.floor(i/3)*ch+Math.floor((ch-y1+y0)/2);
    for(let y=0;y<=y1-y0;y++){
      const k=((y+y0)*480+x0)*4;
      out.set(p.subarray(k,k+(x1-x0+1)*4),((Y+y)*W+X)*4);
    }
  }
  for(const n of [1,4])fs.writeFileSync('loaded'+n+'.png',png(W,H,out,n));
  fs.writeFileSync('loads.md','# Full layouts\n\nShared cargo at `'+ref+'`. Each bay was filled separately with pallets and with containers. The upper bound includes every accepted load material, even across mutually exclusive slots. Pictures show the pallet layout where available and containers elsewhere for each default bay, in row order. Closed bodies are cut away.\n\n'+pictures.map(x=>x[0]).join(' · ')+'\n\nModel | Build | Empty | With loads, upper bound | Most occupied slots\n---|---|---|---|---\n'+rows.join('\n')+'\n');
}
