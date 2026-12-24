'use strict'
const sub=(a,b)=>a.map((x,i)=>x-b[i])
const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
const cross=([x,y,z],[a,b,c])=>[y*c-z*b,z*a-x*c,x*b-y*a]
const norm=a=>Math.sqrt(dot(a,a))
function bounds(v){
 return [0,1,2].map(k=>[Math.min(...v.map(p=>p[k])),Math.max(...v.map(p=>p[k]))])
}
const center=v=>[0,1,2].map(i=>v.reduce((s,p)=>s+p[i],0)/v.length)
function controls(s){
 if(s.b.ARTICULATION)return [...new Set(s.b.ARTICULATION.map(a=>a.control||a.param).filter(k=>!/^(w|tip|lift|slew)/.test(k)))]
 if(s.file.startsWith('trailer-'))return Object.keys(s.b.DOORS).filter(k=>k!=='tip')
 return Object.keys(s.state()).filter(k=>/^(d[LRF]|gate|slide|rollup|barn|swing)/.test(k)&&!s.body.startsWith('flatbed'))
}
function diff(A,B){
 return A.flatMap((f,i)=>!B[i]||f.v.length!==B[i].v.length||f.v.some((p,j)=>norm(sub(p,B[i].v[j]))>1e-8)?[i]:[])
}
// Recover a principal-axis hinge from the perpendicular bisectors of two vertex chords.
function fit(P,Q){
 const d=sub(Q[0],P[0])
 if(P.every((p,i)=>norm(sub(sub(Q[i],p),d))<1e-7))return {delta:d,degrees:0}
 for(let k=0;k<3;k++){
  const a=(k+1)%3,b=(k+2)%3
  let j=1
  while(j<P.length&&Math.hypot(P[j][a]-P[0][a],P[j][b]-P[0][b])<.01)j++
  if(j===P.length)continue
  const u=sub(P[j],P[0]),v=sub(Q[j],Q[0])
  const t=Math.atan2(u[a]*v[b]-u[b]*v[a],u[a]*v[a]+u[b]*v[b])
  if(Math.abs(t)<1e-7)continue
  const pivot=center([P[0],Q[0]]),h=.5/Math.tan(t/2)
  pivot[a]-=d[b]*h;pivot[b]+=d[a]*h
  const m={axis:'xyz'[k],pivot,degrees:t*180/Math.PI}
  if(P.every((p,i)=>norm(sub(move(p,m,1),Q[i]))<1e-7))return m
 }
}
function move(p,m,t){
 if(m.delta)return p.map((x,i)=>x+t*m.delta[i])
 const k='xyz'.indexOf(m.axis),a=(k+1)%3,b=(k+2)%3
 const r=m.degrees*Math.PI*t/180,c=Math.cos(r),s=Math.sin(r),d=sub(p,m.pivot),q=p.slice()
 q[a]=m.pivot[a]+d[a]*c-d[b]*s
 q[b]=m.pivot[b]+d[a]*s+d[b]*c
 return q
}
function measure(s,A,param){
 const pose=t=>s.mesh({[param]:t})
 const B=pose(1),ids=param==="swing"?diff(A,pose(.25)):diff(A,B),P=ids.flatMap(i=>A[i].v)
 if(!P.length)return {param,reason:'no motion'}
 const box=bounds(P),mid=center(P)
 const revision={param,faces:ids,axis:'x',pivot:[0,mid[1],box[2][1]],reason:'compound path'}
 if(A.length!==B.length)return {...revision,reason:'topology changes'}
 const m=fit(P,ids.flatMap(i=>B[i].v))
 if(!m)return revision
 const path=[P]
 for(const t of [.25,.5,.75,1]){
  const C=t===1?B:pose(t),Q=ids.flatMap(i=>C[i]?.v||[])
  if(C.length!==A.length||P.length!==Q.length||param!=="swing"&&diff(A,C).some(i=>!ids.includes(i)))return revision
  const step=fit(P,Q)
  if(!step)return revision
  if(t===.25&&m.axis&&Math.abs(step.degrees*4-m.degrees)>350)m.degrees=step.degrees*4
  if(!m.delta&&P.some((p,i)=>norm(sub(move(p,m,t),Q[i]))>1e-6))return {...revision,...m,reason:'nonlinear rotation'}
  path.push(Q)
 }
 const sweep=[0,1].map(k=>[Infinity,-Infinity])
 const arc=[]
 for(let n=0;n<=64;n++){
  const V=m.delta?path[Math.round(n/16)]:P.map(p=>move(p,m,n/64))
  const box=bounds(V)
  for(let i=0;i<2;i++){
   sweep[i][0]=Math.min(sweep[i][0],box[i][0])
   sweep[i][1]=Math.max(sweep[i][1],box[i][1])
  }
  if(n%4===0)arc.push(center(V).slice(0,2))
 }
 return {param,faces:ids,...m,closed:0,sweep,arc}
}
module.exports={controls,measure,move,sub,dot,cross,norm,bounds,center,diff}
if(require.main===module)for(const s of require('./sources.cjs').sources){
 const A=s.mesh()
 console.log(s.id,controls(s).map(k=>{let m=measure(s,A,k);return k+'='+(m.reason||Math.round(m.degrees))}).join(' '))
}
