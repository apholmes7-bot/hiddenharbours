const fs=require('fs'),{rows,box,bounds,inside,overlap}=require('./layout.cjs'),hull=require('./hull.cjs')
const {body,freight}=require('./art.cjs'),{Plate,render}=require('../fleet-cargo-kit/raster.cjs')
const dirs='N NE E SE S SW W NW'.split(' ')
function save(p,name){
 for(const n of [1,4])fs.writeFileSync('proof/'+name+'-'+n+'x.png',p.png(n))
}
function headings(id,doc,faces){
 const labels=['empty',...Object.keys(doc.cargo.extra.loads).map(k=>k.replaceAll('_',' '))]
 const sets=[faces,...Object.values(doc.cargo.extra.loads).map(l=>faces.concat(freight(doc,l)))]
 // Keep very large panels within decoder limits at native scale.
 const step=doc.cargo.extra.length>45?1:doc.cargo.extra.length>19?2:4
 for(let start=0;start<8;start+=step){
  const panels=sets.map(set=>dirs.slice(start,start+step).map((_,i)=>render(set,start+i)))
  const widths=panels[0].map((_,i)=>Math.max(104,...panels.map(p=>p[i].w))+16)
  const heights=panels.map(p=>Math.max(...p.map(q=>q.h))+32)
  const sum=a=>a.reduce((x,y)=>x+y,0)
  const p=new Plate(sum(widths),sum(heights)+28)
  p.label(id.replaceAll('_',' '),10,7,8,2)
  let y=28
  panels.forEach((set,j)=>{
   let x=0
   set.forEach((q,i)=>{
    p.rect(x+1,y+1,widths[i]-2,heights[j]-2,1)
    p.label(dirs[i+start]+' / '+labels[j],x+6,y+7,19)
    p.stamp(q,x+(widths[i]-q.w)/2,y+10+(heights[j]-q.h)/2)
    x+=widths[i]
   })
   y+=heights[j]
  })
  save(p,id+'-'+dirs[start].toLowerCase())
 }
}
fs.mkdirSync('proof',{recursive:true})
for(const r of rows.filter(r=>!process.argv[2]||new RegExp(process.argv[2]).test(r.id))){
 const doc=require('./'+(r.def?'boat.':'hull.')+r.id+'.json')
 headings(r.id,doc,body(hull(r).faces))
 console.log(r.id)
}
