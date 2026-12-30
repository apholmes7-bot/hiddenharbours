'use strict'
const {cross,norm,sub}=require('./motion.cjs')
const {actor,saddleActor}=require('./people.cjs')
const el=40*Math.PI/180,sn=Math.sin(el),cs=Math.cos(el)
function camera(d){
 const t=d*Math.PI/4,c=Math.cos(t),s=Math.sin(t)
 return ([x,y,z])=>{
  const north=y*c-x*s
  return [32*(x*c+y*s),-32*(north*sn+z*cs),z*sn-north*cs]
 }
}
function project(faces,d){
 const project=camera(d)
 return faces.map(f=>f.v.map(project))
}
function meshBounds(mesh){
 let l=Infinity,r=-Infinity,t=Infinity,b=-Infinity
 for(const v of mesh)for(const [x,y] of v){
  l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y)
 }
 return [Math.floor(l)-6,Math.ceil(r)+6,Math.floor(t)-6,Math.ceil(b)+6]
}
function raster(mesh,[l,r,t,b]){
 const w=r-l,h=b-t,depth=new Float32Array(w*h).fill(-Infinity),index=new Int32Array(w*h).fill(-1)
 for(let f=0;f<mesh.length;f++){
  const V=mesh[f],[x,y,z]=V[0]
  for(let j=2;j<V.length;j++){
   const [a,b1,c]=V[j-1],[e,g,k]=V[j]
   const u=a-x,v=b1-y,m=e-x,n=g-y,D=u*n-v*m
   if(Math.abs(D)<1e-8)continue
   const x0=Math.max(l,Math.floor(Math.min(x,a,e))),x1=Math.min(r,Math.ceil(Math.max(x,a,e)))
   const y0=Math.max(t,Math.floor(Math.min(y,b1,g))),y1=Math.min(b,Math.ceil(Math.max(y,b1,g)))
   for(let Y=y0;Y<y1;Y++)for(let X=x0;X<x1;X++){
    const i=(X+.5-x)*n-(Y+.5-y)*m,q=(Y+.5-y)*u-(X+.5-x)*v
    const U=i/D,V=q/D
    if(U<0||V<0||U+V>1)continue
    const Z=z+U*(c-z)+V*(k-z),p=(Y-t)*w+X-l
    if(Z>=depth[p]){index[p]=f;depth[p]=Z}
   }
  }
 }
 return {depth,index,w,h,l,t}
}
function placed(s,seat){
 const a=s.b.SADDLE
 const fig=a?saddleActor(a):actor(seat.preview||'fisher','regular',seat.role==='driver'?'drive':'sitIdle',{spread:seat.spread})
 const offset=a?[0,0,0]:sub(seat.hip,fig.hip)
 return {faces:fig.faces.map(f=>({...f,v:f.v.map(p=>p.map((x,i)=>x+offset[i]))})),mats:fig.mats}
}
function visible(view,head,panes){
 const [l,r,t,b]=meshBounds(head)
 const mask=raster(head,[l,r,t,b])
 let count=0
 for(let j=0;j<mask.index.length;j++)if(mask.index[j]>=0){
  const x=j%mask.w+l-view.l,y=Math.floor(j/mask.w)+t-view.t,p=y*view.w+x
  if(x<0||x>=view.w||y<0||y>=view.h||view.depth[p]<mask.depth[j]||panes.has(view.index[p]))count++
 }
 return count>=4
}
function shade(f,mat,d,night){
 const [a,b,c]=f.v,n=cross(sub(b,a),sub(c,a)),r=mat[f.mat].ramp
 const j=(n[2]*.86-n[1]*.43-n[0]*.28)/(norm(n)||1)
 const k=Math.round((night?.21:.55)*(r.length-1)+j*1.3+(f.b||0)*.6)
 return parseInt(r[Math.max(0,Math.min(r.length-1,k))].slice(1),16)
}
module.exports={camera,project,meshBounds,raster,placed,visible,shade}
