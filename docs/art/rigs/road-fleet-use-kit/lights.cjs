'use strict'
const {center,bounds,sub,cross,norm}=require('./motion.cjs')
const colours={navigation:'#ff1f1a',incandescent:'#ffbd6b',sodium:'#ff8529',metalHalide:'#bddbff',led:'#fafaff',fluorescent:'#c2d1ba'}
function lighting(s,F,box,people){
 const {id,b}=s
 const driver=people.STATIONS[0],camper=!!b.hull
 const [w,front,h]=box.map(r=>r[1]),rear=box[1][0]
 const surfaces=F.map(({v,mat},face)=>{
  const n=cross(sub(v[1],v[0]),sub(v[2],v[0]))
  return {face,mat,at:center(v),n:n.map(t=>Math.abs(t)/(norm(n)||1))}
 })
 const key=([x,y,z])=>[x,y,z].map(a=>Math.round(a*1e5)).join()
 const lookup=new Map(surfaces.map(f=>[key(f.at),f]))
 const pairs=surfaces.filter(f=>f.at[0]<-.04&&lookup.get(key([-f.at[0],...f.at.slice(1)]))?.mat===f.mat)
 const lights=[]
 function lamp(name,f,lampType,reachM,when,facing,missing,intensity=1){
  lights.push({id:'lamp.'+name,at:f.at,face:f.face,facing,lampType,colour:colours[lampType],reachM,intensity,when,castsShadows:false,...(missing?{fallback:missing}:{})})
 }
 function nearest(set,target,k){
  let best,score=Infinity
  for(const f of set){
   const cost=norm(sub(target,f.at))+.22*(1-f.n[k])
   if(cost<score){score=cost;best=f}
  }
  return best
 }
 function pair(name,pattern,target,token,reach,when,dir,intensity=1){
  const mask=f=>pattern.test(f.mat)&&Math.abs(f.at[1]-target[1])<Math.max(1.15,(front-rear)*.25)
  const single=target[0]===0
  const pool=single?surfaces.filter(f=>Math.abs(f.at[0])<1e-6):pairs
  const lens=nearest(pool.filter(mask),target,1)
  const l=lens||nearest(pool,target,1)||nearest(surfaces,target,1)
  const r=lookup.get(key([-l.at[0],...l.at.slice(1)]))
  for(const f of single?[l]:[l,r]){
   const side=single?'':f===l?'_l':'_r'
   lamp(name+side,f,token,reach,when==='signal'?when+side:when,[0,dir,0],lens?null:'No dedicated '+name+' lens. Share '+f.mat+' surface.',intensity)
  }
  return l.at
 }
 const amber=/^(amber|lensA)$/,red=/^(red|lensR|tail)$/
 const bike=/enduro|trike/.test(id)
 const ty=b.LIGHTS?.taillights?.[0]||[-w*.78,rear,.87]
 const tail=pair('tail',red,bike?[0,rear,.8]:ty,'navigation',1.5,'running',-1,.45)
 pair('brake',red,tail,'navigation',3,'braking',-1,1.3)
 if(id==='vehicle.modern_3500')pair('reverse',/^badge$/,[-1.0275,-3.379,1.275],'led',3,'reversing',-1)
 else pair('reverse',/^reverse$/,[0,tail[1],tail[2]],'led',3,'reversing',-1)
 pair('rear_indicator',amber,[-w*.77,tail[1],tail[2]],'sodium',1.8,'signal',-1)
 if(b.LIGHTS?.third_brake){
  const f=nearest(surfaces.filter(f=>red.test(f.mat)),b.LIGHTS.third_brake,1)
  lamp('brake_center',f,'navigation',2,'braking',[0,-1,0],null,1.3)
 }
 const pools=[]
 if(driver){
  const target=b.LIGHTS?.headlights?.[0]||b.LIGHTS?.work_lamps?.[0]||[bike?0:-w*.67,front,1.05]
  for(const [mode,length,width] of [['low',5,3.6],['high',9,4.5]]){
   const p=pair(mode,/^head$/,target,mode==='low'?'led':'metalHalide',length,mode,1)
   pools.push({when:mode,length,width,offset:[0,p[1]+.16],tones:['#3d545c','#5d7b82']})
  }
  pair('front_indicator',amber,[-w*.74,target[1],target[2]],'sodium',1.8,'signal',1)
  if(/tractor|forklift|service|boom|tipper|ironbound/.test(id)){
   pair('work',/^work$/,[-w*.68,rear,h*.75],'metalHalide',7,'working',-1)
   const beacon=b.LIGHTS?.beacon
   lamp('beacon',nearest(surfaces,beacon||[0,driver.pos[1],people.volume[2][1]||h],2),'sodium',4,'working',[0,0,1],beacon?null:'No beacon lens. Upper support.')
  }
  const c=people.steering_wheel.centre||center(people.steering_wheel.grips)
  lamp('dash',nearest(surfaces,[c[0],c[1]+.13,c[2]],1),'fluorescent',.55,'ignition',[0,-1,0],'Instrument surface')
 }
 if(!driver||!(/sedan|family_van|suv|enduro|trike|forklift|otter/.test(id))){
  pair('marker',amber,[-w*.82,front,.9],'sodium',1,'running',1)
  const roof=s.state().g?.cabTop
  const upper=pairs.filter(f=>amber.test(f.mat)&&f.at[2]>1.8).sort((a,b)=>b.at[2]-a.at[2])[0]
  const roofY=upper?.at[1]??(roof?driver.pos[1]+.512:front)
  pair('clearance',amber,[-.8,roofY,upper?.at[2]??(roof||h)-.03],'sodium',1,'running',1)
  pair('rear_clearance',red,[-w*.84,rear,h-.1],'navigation',1,'running',-1)
 }
 if(b.CAB||camper){
  const top=people.volume?.[2][1]||h-.1
  lamp('dome',nearest(surfaces,[0,driver?.pos[1]||0,top],2),'incandescent',2.3,'door_open',[0,0,-1],'Headliner surface')
 }else if(!driver&&Object.keys(b.DOORS||{}).length||!driver&&s.body.startsWith('reefer')){
  lamp('cargo',nearest(surfaces,[0,rear,h-.12],2),'incandescent',2,'door_open',[0,0,-1],'Rear loading edge')
 }
 const windows={}
 for(const {mat,face,at:[x,y,z]} of surfaces){
  if(!/glass/i.test(mat)||(!driver&&!camper))continue
  const span=bounds(F[face].v).map(([a,b])=>b-a)
  if(!camper&&(Math.max(...span)<.33||Math.abs(x)>(people.volume[0][1]+.21)))continue
  const name=mat+'_'+(Math.abs(x)>.45&&span[1]>span[0]?x<0?'street':'curb':y>(driver?.pos[1]||0)?'front':'rear')
  ;(windows[name]??=[]).push(face)
 }
 const tones=Object.keys(windows).length?{...(b.CAB||camper?{dome:'incandescent'}:{}),...(driver?{dash:'fluorescent'}:{})}:{}
 return {light:{lights},windows,tones,pools}
}
module.exports={lighting,colours}
