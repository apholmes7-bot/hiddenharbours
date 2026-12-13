'use strict'
const {bounds,sub,dot,cross,move}=require('./motion.cjs')
// Strict edge against triangle interiors. Flush seams and endpoints are not penetrations.
function pierces(v,w){
 for(let i=1;i<w.length-1;i++){
  const a=w[0],u=sub(w[i],a),b=sub(w[i+1],a),n=cross(u,b)
  for(let j=0;j<v.length;j++){
   const p=v[j],q=v[(j+1)%v.length],r=sub(p,a),s=sub(q,a)
   const x=dot(r,n),y=dot(s,n)
   if(x*y>=0||Math.min(Math.abs(x),Math.abs(y))<1e-9)continue
   const h=cross(r,s),d=x-y
   const t=dot(h,b)/d,k=-dot(h,u)/d
   if(t>1e-6&&k>1e-6&&t+k<.999999)return true
  }
 }
 return false
}
const overlaps=(a,b)=>a.every(([l,h],i)=>l<b[i][1]-1e-7&&h>b[i][0]+1e-7)
function collision(A,m){
 const moving=new Set(m.faces)
 const fixed=A.flatMap(({v},i)=>{
  if(moving.has(i))return []
  const box=bounds(v)
  return overlaps(m.sweep,box)?[{i,box,v}]:[]
 })
 const steps=Math.max(16,Math.ceil(Math.abs(m.degrees)/4-1e-7))
 for(let k=1;k<=steps;k++){
  const t=k/steps
  for(const i of moving){
   const v=A[i].v.map(p=>at(p,m,t)),box=bounds(v)
   for(const other of fixed)if(overlaps(box,other.box)&&(pierces(v,other.v)||pierces(other.v,v)))return [i,other.i,t]
  }
 }
}
function at(p,m,t){
 if(m.param!=='slide')return move(p,m,t)
 const [out,start]=m.timing
 return [p[0]+m.delta[0]*Math.min(1,t/out),p[1]+m.delta[1]*Math.max(0,(t-start)/(1-start)),p[2]]
}
module.exports={collision,at}
