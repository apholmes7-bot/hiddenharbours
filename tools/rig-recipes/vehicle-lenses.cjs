// Recover the lamp sockets of the older rigs, whose bakes predate LIGHTS.
// Read the body and fork mesh vertex streams (position, normal, material UV).
// Run from the project root after a vehicle bake. New rigs ship sockets already.
const fs=require('fs'),dir='Assets/_Project/Data/Vehicles/Meshes/';
for(let p of fs.readdirSync(dir).filter(p=>p.endsWith('VehicleMesh.asset')&&!/trailer/i.test(p))){
    let s=fs.readFileSync(dir+p,'utf8');if(/HeadLenses:\s+-/.test(s))continue;
    const id=p.split('VehicleMesh')[0];
    function lenses(s,head){
        const a=Buffer.from(s.match(/_typelessdata: (\w+)/)[1],'hex'),n=+s.match(/m_VertexCount: (\d+)/)[1], stride=a.length/n;
        const ramps=s.split('  Ramps:')[1].split('  LightN:')[0].split('  - Colors:').slice(1).map(x=>[...x.matchAll(/rgba: (\d+)/g)].map(m=>Buffer.from((+m[1]).toString(16),'hex').reverse().toString('hex').slice(0,6)));
        const pts=Array.from({length:n},(_,i)=>[0,4,8,24].map(j=>+a.readFloatLE(i*stride+j).toFixed(3)));

        if(stride!==40)throw Error(p);
        const colour=head ? id==='Modern3500'?'edf1eb':'b0c7c8' : 'e4573f';
        const mat=ramps.findIndex(r=>r.at(-1)===colour);
        let g=pts.filter(v=>v[3]===mat);
        if(!g.length)throw Error(id+' '+colour);
        const end=head?Math.max(...g.map(v=>v[1])):Math.min(...g.map(v=>v[1]));
        g=g.filter(v=>Math.abs(v[1]-end)<.13);
        const mid=(a,i)=>+(0.5*(Math.min(...a.map(v=>v[i]))+Math.max(...a.map(v=>v[i])))).toFixed(4);
        const groups=/Enduro|Trike/.test(id)?[g]:[g.filter(v=>v[0]<0),g.filter(v=>v[0]>0)];
        return groups.map(a=>[mid(a,0),mid(a,1),mid(a,2)]);
    }
    const head=lenses(/Enduro|Trike/.test(id)?fs.readFileSync(dir+'../Wheels/'+id.toLowerCase()+'_ForkF.asset','utf8'):s,true);
    const tail=lenses(s,false);
    const yaml=(name,list)=>'  '+name+':\n'+list.map(([x,y,z])=>{
        if(!Number.isFinite(x+y+z)||z<=0)throw Error(id+' invalid socket');
        return '  - {x: '+x+', y: '+y+', z: '+z+'}\n';
    }).join('');
    const result=s.replace(/  (HeadLenses|TailLenses): \[\]\r?\n/g,'').replace('  MaxInnerSteerDegrees:',yaml('HeadLenses',head)+yaml('TailLenses',tail)+'  MaxInnerSteerDegrees:');
    if(!result.includes('  HeadLenses:'))throw Error(id+' missing chassis');
    fs.writeFileSync(dir+p,result);
    console.log(id,head[0],tail[0]);
}
