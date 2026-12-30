'use strict'
const {bounds,sub,dot,cross,move}=require('./motion.cjs')
// Strict edge against triangle interiors. Flush seams and endpoints are not penetrations.
function pierces(v,w,accept=()=>true){
 for(let i=1;i<w.length-1;i++){
  const a=w[0],u=sub(w[i],a),b=sub(w[i+1],a),n=cross(u,b)
  for(let j=0;j<v.length;j++){
   const p=v[j],q=v[(j+1)%v.length],r=sub(p,a),s=sub(q,a)
   const x=dot(r,n),y=dot(s,n)
   if(x*y>=0||Math.min(Math.abs(x),Math.abs(y))<1e-9)continue
   const h=cross(r,s),d=x-y
   const t=dot(h,b)/d,k=-dot(h,u)/d
   if(t>1e-6&&k>1e-6&&t+k<.999999&&accept(a.map((v,i)=>v+u[i]*t+b[i]*k)))return true
  }
 }
 return false
}
const overlaps=(a,b)=>a.every(([l,h],i)=>l<b[i][1]-1e-7&&h>b[i][0]+1e-7)
function collision(A,m,ignoreJoint=false,limit=1){
 const moving=new Set(m.faces)
 const fixed=A.flatMap(({v},i)=>{
  if(moving.has(i))return []
  const box=bounds(v)
  return overlaps(m.sweep.map(([a,b])=>[a-.15,b+.15]),box)?[{i,box,v}]:[]
 })
 // Ignore only contacts within one native pixel of the hinge axis.
 const axis='xyz'.indexOf(m.axis)
 const accept=p=>!ignoreJoint||!m.pivot||Math.hypot(...p.map((v,i)=>i===axis?0:v-m.pivot[i]))>1/32
 const steps=Math.max(16,Math.ceil(Math.abs(m.degrees)/4-1e-7))
 for(let k=1;k<=steps;k++){
  const t=k/steps*limit
  for(const i of moving){
   const v=A[i].v.map(p=>at(p,m,t)),box=bounds(v)
   for(const other of fixed)if(overlaps(box,other.box)&&(pierces(v,other.v,accept)||pierces(other.v,v,accept)))return [i,other.i,t]
  }
 }
}
function at(p,m,t){
 if(m.param!=='slide')return move(p,m,t)
 const [out,start]=m.timing
 return [p[0]+m.delta[0]*Math.min(1,t/out),p[1]+m.delta[1]*Math.max(0,(t-start)/(1-start)),p[2]]
}
function classify(A,m){
 if(!m.contact)return {kind:'clear',limit:1}
 const hit=collision(A,m,true)
 if(!hit)return {kind:'joint',limit:1}
 // Keep one full sample of clearance. Recheck the shorter motion at full density.
 // Do not activate a sliver of opening or break up a coupled lift or curtain.
 let limit=Math.floor(100*(hit[2]-1/Math.max(16,Math.ceil(Math.abs(m.degrees)/4-1e-7))))/100
 if(/^(pleat|lower)/.test(m.param))limit=0
 while(limit>=.4&&collision(A,m,true,limit))limit=+(limit-.05).toFixed(2)
 return {kind:'fault',hit,limit:limit>=.4?limit:0}
}
module.exports={collision,at,classify,pierces,overlaps}
