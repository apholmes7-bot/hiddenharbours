'use strict'
const fs=require('node:fs'),z=require('node:zlib'),{pngBytes}=require('../character/rig12/tools/kit.js')
const {sources}=require('./sources.cjs')
const {camera,project,meshBounds,raster,placed,visible,shade}=require('./projection.cjs')
const {colours}=require('./lights.cjs')
const policy=require('./policy.json'),{entry}=require('./state.cjs')
function dim(c,strength){
 return [16,8,0].reduce((sum,k)=>sum+(Math.round(((c>>k)&255)*strength)<<k),0)
}
const rgb=c=>parseInt(c.slice(1),16)
function image(w,h,bg=0x141d2b){
 const data=new Uint32Array(w*h).fill(bg)
 function put(x,y,c){x=Math.floor(x);y=Math.floor(y);if(x>=0&&x<w&&y>=0&&y<h)data[x+y*w]=c}
 function line([x,y],[a,b],c){
  const n=Math.ceil(Math.hypot(x-a,y-b)*1.5)||1
  for(let j=0;j<=n;j++)put(x+(a-x)*j/n,y+(b-y)*j/n,c)
 }
 function blit(img,x,y){for(let j=0;j<img.h;j++)data.set(img.data.subarray(j*img.w,(j+1)*img.w),x+(y+j)*w)}
 return {w,h,data,line,put,blit}
}
function save(name,{w,h,data}){
 for(const n of [1,4]){
  const stride=w*4*n+1,raw=Buffer.alloc(stride*h*n)
  for(let y=0;y<h;y++){
   const base=stride*y*n
   for(let x=0;x<w;x++){
    const val=(data[y*w+x]*256+255)>>>0
    for(let j=0;j<n;j++)raw.writeUInt32BE(val,base+1+4*(x*n+j))
   }
   for(let i=1;i<n;i++)raw.copy(raw,base+stride*i,base,base+stride)
  }
  fs.writeFileSync('proof/'+name+'.'+n+'x.png',pngBytes(w*n,h*n,z.deflateSync(raw,{level:5})))
 }
}
function frame(o,F,mats,d,mode,view,fig,panes){
 const day=mode==='day',lit=mode==='open'||mode==='occupied'||mode==='before',dark=mode==='dark'
 const {w,h,l,t,index,depth}=view,im=image(w,h,day?0x96b6ba:0x1d2a3d),proj=camera(d)
 const point=p=>{const [x,y]=proj(p);return [x-l,y-t]}
 const pal=F.map(f=>shade(f,mats,d,!day))
 const active=[]
 if(!day&&!dark){
  const tone=lit&&o.tones.dome||o.tones.dash
  const strength=mode==='before'?1:policy.paneStrength[lit&&o.tones.dome?'dome':'dash']
  if(tone)for(const i of panes)pal[i]=dim(rgb(colours[tone]),strength)
  for(const a of o.light.lights){
   if(mode!=='occupied'&&mode!=='before'&&(a.when==='running'||a.when==='low'&&mode!=='high'||mode==='brake'&&a.when==='braking'||mode==='high'&&a.when==='high')){
    const col=rgb(a.colour)
    pal[a.face]=col
    active.push([a,col])
   }
  }
 }
 for(let p=0;p<index.length;p++)if(index[p]>=0)im.data[p]=pal[index[p]]
 if(lit&&fig){
  const actor=raster(project(fig.faces,d),[l,l+w,t,t+h]),col=fig.faces.map(f=>shade(f,fig.mats,d,false))
  for(let p=0;p<index.length;p++)if(actor.index[p]>=0&&(actor.depth[p]>depth[p]||panes.has(index[p])))im.data[p]=col[actor.index[p]]
 }
 for(const [a,col] of active){
  const [x,y,Z]=proj(a.at),X=Math.floor(x-l),Y=Math.floor(y-t)
  if(proj(a.facing)[2]<-.01||depth[Y*w+X]>Z+.14)continue
  const size=a.when==='braking'?3:a.when==='low'||a.when==='high'?2:1
  for(let j=-size+1;j<size;j++)for(let i=-size;i<=size;i++)if(Math.abs(i)+Math.abs(j)<=size+1)im.put(X+i,Y+j,col)
 }
 if(day){
  for(const m of o.doors){
   const pts=m.arc.map(([x,y])=>point([x,y,0]))
   for(let i=1;i<pts.length;i++)im.line(pts[i-1],pts[i],m.review.kind==='fault'?0xff8529:0xfafaff)
   if(m.pivot)im.line(point([...m.pivot.slice(0,2),0]),pts.at(-1),0xffbd6b)
  }
  for(const seat of o.STATIONS){
   const [x,y]=point(seat.hip),c=seat.role==='driver'?0xff8529:0xfafaff
   im.line([x-3,y],[x+3,y],c);im.line([x,y-3],[x,y+3],c)
  }
 }
 return im
}
function road(o,F,mats,panes){
 const d=2,M=project(F,d),[l,r,t,b]=meshBounds(M),pools=o.pools
 const w=r-l+Math.ceil(32*(pools[1].length+.8)),h=Math.max(148,68-t),plate=image(w,h*2)
 pools.forEach((a,i)=>{
  const v=raster(M,[l,l+w,-h+58,58]),im=frame(o,F,mats,d,i?'high':'low',v,null,panes)
  const [x,y]=camera(d)([...a.offset,0])
  for(let j=0;j<a.length*32;j++){
   const k=j/(a.length*32),radius=(.9+k*(a.width/2-.9))*32*Math.sin(40*Math.PI/180)
   const X=Math.floor(x-l+j),Y=Math.floor(y-v.t)
   for(let u=-Math.floor(radius);u<=radius;u++)if(v.index[(Y+u)*w+X]===-1)im.put(X,Y+u,rgb(a.tones[+(k<.62&&Math.abs(u)<.76*radius)]))
  }
  plate.blit(im,0,i*h)
 })
 save(o.id+'.road',plate)
}
fs.mkdirSync('proof',{recursive:true})
// Same camera, without the opaque roof. Two views show limb clearance and skull height.
function study(s,o){
 const p=o.regularDriver,seat=o.STATIONS[0],roof=o.volume[2][1]
 const img=image(4*88,102)
 for(const after of [0,1]){
  const drop=after?p.drop:0
  const fig=placed(s,{...seat,preview:p.key,spread:after?p.spread:0,hip:seat.hip.map((x,i)=>i===2?x-drop:x)})
  const controls=s.mesh().filter((_,i)=>p.fittings.includes(i))
  const mats=s.r.makeMats(s.state())
  for(const [col,d] of [2,4].entries()){
   const X=(after*2+col)*88,proj=camera(d)
   const [x,y]=proj(seat.pos),l=Math.floor(x)-44,t=Math.floor(y)-55
   const mask=raster(project([...fig.faces,...controls],d),[l,l+88,t,t+102])
   const colour=[...fig.faces.map(f=>shade(f,fig.mats,d,false)),...controls.map(f=>shade(f,mats,d,false))]
   if(roof!=null)img.line([X+5,y-t-(roof-seat.pos[2])*32*Math.cos(40*Math.PI/180)],[X+82,y-t-(roof-seat.pos[2])*32*Math.cos(40*Math.PI/180)],0xffbd6b)
   const z=y-t+drop*32*Math.cos(40*Math.PI/180)
   img.line([X+35,z],[X+52,z],after?0xc2d1ba:0xff8529)
   for(let i=0;i<mask.index.length;i++)if(mask.index[i]>=0)img.put(X+i%88,Math.floor(i/88),colour[mask.index[i]])
  }
 }
 save(o.id+'.fit',img)
}
function camper(s){
 const clipper=s.b.variant==='clipper'
 const pos=clipper?[.60,.85,1.14]:[-.57,-.25,1.10]
 return placed(s,{role:'passenger',preview:'fisher',hip:[pos[0],pos[1],pos[2]+.1]})
}
const pages=[]
let page=[],width=0
function flush(){
 const fleet=image(width,Math.max(...page.map(f=>f.img.h)))
 let x=0
 for(const {img} of page){fleet.blit(img,x,fleet.h-img.h);x+=img.w}
 pages.push(page.map(f=>f.id))
 save('fleet_'+String(pages.length).padStart(2,'0'),fleet)
 page=[];width=0
}
for(const [i,s] of sources.entries()){
 const file='use/'+s.id+'.json',o=JSON.parse(fs.readFileSync(file))
 const A=s.mesh(),mats=s.r.makeMats(s.state()),panes=new Set(Object.values(o.windows).flat())
 const door=entry(o)
 const B=door?s.mesh({[door.param]:door.review.limit}):A
 const figs=o.STATIONS.map(seat=>seat.preview?placed(s,seat):null)
 const plan=o.regularDriver,seat=o.STATIONS[0]
 const proposal=plan?.drop?placed(s,{...seat,preview:plan.key,hip:seat.hip.map((x,i)=>i===2?x-plan.drop:x)}):null
 const figure=figs[0]||(s.b.hull?camper(s):proposal)
 const compare=[]
 const cols=[]
 const selected=!process.argv[2]||new RegExp(process.argv[2]).test(s.id)
 for(let d=0;d<8;d++){
  if(!selected&&d!==4)continue
  const M=project(A,d),N=project(B,d),ext=[...M,...N]
  if(figure)ext.push(...project(figure.faces,d))
  for(const m of o.doors)ext.push(m.arc.map(p=>camera(d)([...p,0])))
  const rect=meshBounds(ext),view=raster(M,rect),open=raster(N,rect)
  figs.forEach((fig,j)=>o.STATIONS[j].visible[d]=!!fig&&visible(view,project(fig.faces.filter(f=>f.part==='head'),d),panes))
  cols.push(['day','running','brake','open'].map(mode=>frame(o,mode==='open'?B:A,mats,d,mode==='open'&&!door?'occupied':mode,mode==='open'?open:view,figure,panes)))
  if(o.id==='vehicle.family_van'&&[4,5,6].includes(d))
   compare.push(['before','occupied'].map(mode=>frame(o,A,mats,d,mode,view,figure,panes)))
  if(d===4){
   const img=frame(o,A,mats,d,'dark',view,null,panes)
   if(width+img.w>1000||(sources.length-i===6&&page.length>=6))flush()
   page.push({img,id:o.id});width+=img.w
  }
 }
 if(!selected)continue
 if(compare.length){
  const h=Math.max(...compare.map(c=>c[0].h)),pair=image(compare.reduce((w,c)=>w+c[0].w,0),2*h)
  let left=0
  for(const col of compare){
   col.forEach((img,y)=>pair.blit(img,left,y*h+Math.floor((h-img.h)/2)))
   left+=col[0].w
  }
  save('family_van_glass',pair)
 }
 if(plan?.drop||plan?.spread)study(s,o)
 const h=Math.max(...cols.map(c=>c[0].h))+4,w=cols.reduce((a,c)=>a+c[0].w+4,0),sheet=image(w,h*4)
 let x=2
 for(const col of cols){
  col.forEach((img,j)=>sheet.blit(img,x,j*h+Math.floor((h-img.h)/2)))
  x+=col[0].w+4
 }
 save(o.id,sheet)
 if(o.pools.length)road(o,A,mats,panes)
 fs.writeFileSync(file,JSON.stringify(o,null,2)+'\n')
 console.log(s.id,o.STATIONS[0]?.visible.filter(Boolean).length)
}
flush()
fs.writeFileSync('pages.json',JSON.stringify(pages,null,2)+'\n')
