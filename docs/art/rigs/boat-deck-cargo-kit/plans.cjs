const fs=require('fs'),{Plate}=require('../fleet-cargo-kit/raster.cjs')
const {rows,bounds,box,inside,overlap,pot}=require('./layout.cjs')
function save(p,name){
 for(const n of [1,4])fs.writeFileSync('proof/'+name+'-'+n+'x.png',p.png(n))
}
fs.mkdirSync('proof',{recursive:true})
for(const row of rows){
 const {id,d}=row,doc=require('./'+(row.def?'boat.':'hull.')+id+'.json')
 const e=doc.cargo.extra,b=doc.cargo.bays[0],a=(d.walk?.areas||d.DECK).find(q=>q.id===e.area)
 const poly=b?.poly||a.poly||a.polygon||a.polygon3d
 const [l,t,r,u]=bounds(poly)
 const panels=[]
 // Across the sheet, stern to bow. Separate any mutually exclusive overlays.
 for(const [name,list] of [['HAND',b?.containerSlots||[]],['PALLET',b?.palletSlots||[]]]){
  const layers=[]
  for(const [i,s] of list.entries()){
   if(e.rejected.some(k=>k.slot===s.id))continue
   let layer=layers.find(layer=>!layer.some(o=>overlap(box(o.s),box(s))))
   if(!layer)layers.push(layer=[])
   layer.push({s,i})
  }
  for(const layer of layers)panels.push({name,layer})
 }
 if(!panels.length)panels.push({name:'NO BOOKING',layer:[]})
 const w=Math.ceil((u-t)*32),h=Math.ceil((r-l)*32),p=new Plate(Math.max(420,w+98),66+(h+20)*panels.length)
 p.label(id.replaceAll('_',' '),10,8,8,2)
 p.label(e.area.replaceAll('_',' ')+' / BOW RIGHT / 32 PX PER M',10,29,4)
 p.label('RED KEEP CLEAR   + WALKER   GREEN POT   BLUE OTHER   TEAL FUEL',10,44,19)
 let y=64
 for(const {name,layer} of panels){
  p.label(name,5,y+1,4)
  const X=v=>80+(v-t)*32,Y=v=>y+(v-l)*32
  for(let i=0;i<w;i++)for(let j=0;j<h;j++){
   const x=l+(j+.5)/32,v=t+(i+.5)/32
   if(!inside(x,v,poly))continue
   const stop=e.keep.find(({box:[a,b,c,d]})=>x>=a&&x<=c&&v>=b&&v<=d)
   p.rect(i+80,j+y,1,1,stop?stop.reason==='passage'?18:17:7)
  }
  for(const {s,i} of layer){
   const [x0,y0,x1,y1]=box(s)
   p.rect(X(y0),Y(x0),(y1-y0)*32,(x1-x0)*32,s.id===e.fuel.slot?20:s.accepts.includes(e.stack.look)?14:2)
   p.label(i+1,X(s.anchor.y)-String(i+1).length*3,Y(s.anchor.x)-3,8)
  }
  for(const {s} of layer){
   const q=b.interact.find(k=>k.id===s.access).reach
   p.rect(X(q.y)-3,Y(q.x),7,2,21);p.rect(X(q.y),Y(q.x)-3,2,7,21)
  }
  y+=h+20
 }
 save(p,id+'-plan')
}
const doc=require('./boat.lobster_inshore_open_fundy.json')
const b=doc.cargo.bays[0],{eye}=doc.cargo.extra
const p=new Plate(400,216)
p.label('INSHORE OPEN FUNDY / HELM',10,9,8,2)
p.label('PROFILE / STACKS PROJECTED ACROSS BEAM',10,31,4)
const X=y=>Math.round(180+y*32),Z=z=>Math.round(152-(z-b.z)*32)
p.rect(X(-4.3),152,275,5,6)
for(const s of b.containerSlots.filter(s=>s.accepts.includes(pot))){
 const [,y,,t]=box(s)
 for(let n=0;n<5;n++)p.rect(X(y),Z(b.z+(n+1)*.51),X(t)-X(y)-1,15,n===4?19:n%2?11:12)
}
p.rect(X(eye.y)-2,Z(eye.z),4,152-Z(eye.z),8)
p.rect(X(eye.y),Z(eye.z),X(4.3)-X(eye.y),2,20)
p.rect(X(-4.3),Z(eye.z),X(eye.y)-X(-4.3),2,17)
p.label('FIFTH / 2.55 M',41,56,19);p.label('WORKING / 2.04 M',171,72,13);p.label('EYE '+(eye.z-b.z).toFixed(2)+' M',X(eye.y),Z(eye.z)-15,8)
p.label('AFT / OBSCURED',42,168,18);p.label('FORWARD / CLEAR',233,168,20)
p.label('DECK DATUM / LEVEL RAY / CARGO ONLY',12,193,4)
save(p,'helm')
