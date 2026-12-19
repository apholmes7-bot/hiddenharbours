const fs=require('fs')
process.chdir(__dirname)
module.exports=['gameplay','gameplay/sail'].flatMap(p=>fs.readdirSync('../'+p).filter(f=>/\.(walk|gameplay)\.json$/.test(f)).map(f=>({...require('../'+p+'/'+f),file:p+'/'+f})))
const data='../../../../Assets/_Project/Data/Boats/'
const names={dory_iso:'dory',sport_skiff_iso:'sport_skiff',convertible:'sport_fisher_convertible',skybridge:'sport_fisher_skybridge',console:'console_skiff',sloop:'sloop_30',sloop88:'sloop_88'}
const defs={}
for(const f of fs.readdirSync(data).filter(f=>f.endsWith('.asset'))){
 const s=fs.readFileSync(data+f,'utf8'),id=s.match(/Id: boat\.(\w+)/)?.[1]
 if(id)defs[id]=s
}
const rows=[]
for(const d of module.exports.filter(d=>d.DECK||d.walk)){
 let id=d.walk?d.hull:d.file.split('/').pop().split('Iso')[0].replace(/[A-Z]/g,c=>'_'+c.toLowerCase())
 id=names[id]||id
 for(const key of [id,...({punt:['punt_upgraded'],dory:['dory_outboard'],sport_skiff:['sport_skiff_twin']}[id]||[])]){
 const rig=(d.file.includes('/sail/')?'sail-rig-kit/sloop-'+key.slice(-2)+'/':'')+d.rig
 rows.push({d,id:key,rig,def:defs[key],length:d.loa_m||d.frame.LOA_m||d.hull?.loa||d.hull?.loa_m})
 }
}
for(const id in defs)if(!rows.some(r=>r.id===id))throw Error(id)
module.exports=rows.sort((a,b)=>a.length-b.length)
