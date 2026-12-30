// Rebuild the review tables after the paired plates have been checked.
const fs=require('fs'),z=require('zlib'),{rows}=require('./layout.cjs')
const headings='N NE E SE S SW W NW'.split(' ')
// Compare only equal-height silhouettes. Omit background rows and the label band.
function review(id,e){
 if(e.noCargoReason)return 'Empty by design'
 const step=e.length>45?1:e.length>19?2:4
 let best=Infinity,note='Changing silhouette'
 for(let i=0;i<8;i+=step){
  const b=fs.readFileSync('proof/'+id+'-'+headings[i].toLowerCase()+'-1x.png')
  const w=b.readUInt32BE(16)+1,h=b.readUInt32BE(20),at=b.indexOf('IDAT')
  const a=z.inflateSync(b.subarray(at+4,at+4+b.readUInt32BE(at-4)))
  function spans(n,on){
   const out=[]
   let start
   for(let j=0;j<=n;j++){
    if(j<n&&on(j))start??=j
    else if(start!==undefined){out.push([start,j]);start=undefined}
   }
   return out
  }
  const ys=spans(h,j=>j>27&&a[j*w+2]),xs=spans(w,j=>a[29*w+j])
  for(const [k,[x,t]] of xs.entries()){
   const frames=ys.map(([y,u])=>{
    const rows=[]
    for(let j=y+16;j<u;j++){
     const line=a.subarray(j*w+x,j*w+t)
     if(line.some(c=>c!==1))rows.push(line)
    }
    return Buffer.concat(rows)
   })
   for(let j=1;j<frames.length;j++){
    const f=frames[j],empty=frames[0]
    if(f.length!==empty.length)continue
    let count=0
    for(let q=0;q<f.length;q++)if(f[q]!==empty[q])count++
    if(count<best){
     best=count
     note=headings[i+k]+' '+Object.keys(e.loads)[j-1].replaceAll('_',' ')+(count?' changes '+count+' px':' hidden')
    }
   }
  }
 }
 return note
}
let table='| Hull | Length m | Beam m | Surface | Clear m² | Existing stowage |\n|---|---:|---:|---|---:|---|\n'
let loads='| Hull | Pots working / setting | Working | Setting day | Coming home | Supply run | Eye z / hidden | Sheet issue |\n|---|---|---|---|---|---|---|---|\n'
const fmt=l=>!l?'—':!l.kg?'0':l.kg+' ('+Object.values(l.centre).join(', ')+')'
for(const r of rows){
 const id=r.id,key=(r.def?'boat.':'hull.')+id,e=require('./'+key+'.json').cargo.extra,s=e.storage
 const st=[s.holdUnits==null?'no Def':s.holdUnits+' HU',s.deckContainer?'deck container':'',s.potStowage?'pot reserves':'',...Object.keys(s).filter(k=>!['holdUnits','deckContainer','potStowage'].includes(k)).map(k=>k==='hold'?'hold hatch':k+' '+s[k])].filter(Boolean).join(', ')
 table+='| '+['['+key+']('+key+'.json) · [plan](proof/'+id+'-plan-1x.png) · [views](proof/'+id+'-n-1x.png)',e.length,e.beam,e.area,e.clearM2,st].join(' | ')+' |\n'
 const {working,setting_day,coming_home,supply_run}=e.loads
 loads+='| '+[id,e.traps+' / '+(e.settingDayTraps||'—'),...[working,setting_day,coming_home,supply_run].map(fmt),e.eye.z+' / '+e.sight,review(id,e)].join(' | ')+' |\n'
}
const prefix=fs.readFileSync('README.md','utf8').split('## Hull index')[0]
fs.writeFileSync('README.md',prefix+'## Hull index\n\n'+table+'\n## Loads by hull\n\nGross kg followed by (starboard, forward, above deck) metres. A dash means no fifth tier. Eye z is keel-relative. The last column reports the smallest visible change against empty for equal-height silhouettes at native scale, omitting labels. A hidden run matches empty from that heading. The full manifest still applies.\n\n'+loads)
