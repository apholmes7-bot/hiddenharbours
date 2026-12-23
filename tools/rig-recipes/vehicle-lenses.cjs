// Recover the lamp sockets of the older rigs, whose bakes predate LIGHTS.
// Read the body and fork mesh vertex streams (position, normal, material UV).
// Run from the project root after a vehicle bake. New rigs ship sockets already.
const fs=require('fs'),dir='Assets/_Project/Data/Vehicles/Meshes/';

// These rigs share glass with the bumper pods. Read the complete closed rig:
// some p2Lamp pairs belong to the moving hood or tilting cab, not the body.
const twins = new Set(['ClassicSemi','AeroSemi','ConvBox','CaboverBox','HightopVan']);
const centre = v => [0,1,2].map(i => +(v.reduce((s,p) => s+p[i],0)/v.length).toFixed(5));
const span = (v,i) => Math.max(...v.map(p=>p[i])) - Math.min(...v.map(p=>p[i]));
function rigLenses(id, yaml) {
    const scope = {};
    const path = yaml.match(/^  SourceRigPath: (.+)$/m)[1].trim();
    require('node:vm').runInNewContext(fs.readFileSync(path,'utf8'), scope, {filename:path});
    const rig = Object.values(scope).find(r => r.mesh);
    const mesh = rig.mesh();
    const tail = [];
    const cells = new Map();
    for (const face of mesh.faces || mesh) {
        // The 350's reversing strip splits two red panes. The rig's tail
        // anchor names the upper pane. Select its outward face, never the gap.
        if (id === 'Modern350' && face.material === 'red') {
            const target = rig.anchorPoints({}).tailLightR;
            const [x,y,z] = centre(face.vertices);
            if (Math.hypot(Math.abs(x)-target[0], y-target[1], z-target[2]) < .03)
                tail.push([x,y,z]);
        }
        if ((face.material || face.mat) !== 'head') continue;
        const v = face.vertices || face.v;
        // p2Lamp tubes have twelve sides. The 350 has one round projector,
        // the 2500 a single broad lens over its two inserts.
        if (twins.has(id) ? v.length !== 12 :
            face.group !== 'frontClip' || v.length !== (id === 'Modern350' ? 14 : 4)) continue;
        const [x,y,z] = centre(v);
        // The 3500 has two separate rectangular pockets per side above
        // the fog lamps. Ignore the narrow sides and horizontal edges.
        if (id === 'Modern3500' && (z < 1 || span(v,0) < .08 || span(v,2) < .08)) continue;
        // Two caps per tube, take the exposed face.
        const key = x+','+z;
        if (!cells.has(key) || y > cells.get(key)[1]) cells.set(key,[x,y,z]);
    }
    const heads = [...cells.values()].sort((a,b) => a[0]-b[0]);
    if (heads.length !== ((twins.has(id) || id === 'Modern3500') ? 4 : 2)) throw Error(id+' unexpected projector count');
    if (id === 'Modern350' && tail.length !== 2) throw Error(id+' unexpected tail count');
    return {heads,tail};
}
for(let p of fs.readdirSync(dir).filter(p=>p.endsWith('VehicleMesh.asset')&&!/trailer/i.test(p))){
    let s=fs.readFileSync(dir+p,'utf8');
    const id=p.split('VehicleMesh')[0];
    const fromRig = twins.has(id) || id === 'Modern2500' || id === 'Modern350' || id === 'Modern3500';
    if (!fromRig && /HeadLenses:\s+-/.test(s)) continue;
    function lenses(s,head){
        const a=Buffer.from(s.match(/_typelessdata: (\w+)/)[1],'hex'),n=+s.match(/m_VertexCount: (\d+)/)[1], stride=a.length/n;
        const ramps=s.split('  Ramps:')[1].split('  LightN:')[0].split('  - Colors:').slice(1).map(x=>[...x.matchAll(/rgba: (\d+)/g)].map(m=>Buffer.from((+m[1]).toString(16),'hex').reverse().toString('hex').slice(0,6)));
        const pts=Array.from({length:n},(_,i)=>[0,4,8,24].map(j=>+a.readFloatLE(i*stride+j).toFixed(3)));

        if(stride!==40)throw Error(p);
        const colour=head ? 'b0c7c8' : 'e4573f';
        const mat=ramps.findIndex(r=>r.at(-1)===colour);
        let g=pts.filter(v=>v[3]===mat);
        if(!g.length)throw Error(id+' '+colour);
        const end=head?Math.max(...g.map(v=>v[1])):Math.min(...g.map(v=>v[1]));
        g=g.filter(v=>Math.abs(v[1]-end)<.13);
        const mid=(a,i)=>+(0.5*(Math.min(...a.map(v=>v[i]))+Math.max(...a.map(v=>v[i])))).toFixed(4);
        const groups=/Enduro|Trike/.test(id)?[g]:[g.filter(v=>v[0]<0),g.filter(v=>v[0]>0)];
        return groups.map(a=>[mid(a,0),mid(a,1),mid(a,2)]);
    }
    const rig=fromRig && rigLenses(id,s);
    const head=rig ? rig.heads : lenses(/Enduro|Trike/.test(id)?fs.readFileSync(dir+'../Wheels/'+id.toLowerCase()+'_ForkF.asset','utf8'):s,true);
    const tail=rig && rig.tail.length ? rig.tail : lenses(s,false);
    const yaml=(name,list)=>'  '+name+':\n'+list.map(([x,y,z])=>{
        if(!Number.isFinite(x+y+z)||z<=0)throw Error(id+' invalid socket');
        return '  - {x: '+x+', y: '+y+', z: '+z+'}\n';
    }).join('');
    let result=s;
    if (/HeadLenses:\s+-/.test(s)) {
        result=s.replace(/  (HeadLenses|TailLenses):\r?\n(?:  - \{.*\}\r?\n)+/g,(block,name)=>{
            if (name==='TailLenses' && !rig.tail.length) return block;
            return yaml(name,name==='HeadLenses'?head:tail).replace(/\n/g,block.includes('\r\n')?'\r\n':'\n');
        });
    } else result=s.replace(/  (HeadLenses|TailLenses): \[\]\r?\n/g,'').replace('  MaxInnerSteerDegrees:',yaml('HeadLenses',head)+yaml('TailLenses',tail)+'  MaxInnerSteerDegrees:');
    if(!result.includes('  HeadLenses:'))throw Error(id+' missing chassis');
    if (result === s) continue;
    fs.writeFileSync(dir+p,result);
    console.log(id,head[0],tail[0]);
}
