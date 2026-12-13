// FleetCargoIso must be loaded first. Each return entry is a fixed face set.
// Poses are evaluated from rest in metres, never accumulated.
(function(root) {
  'use strict'
  const {F,box}=root.FleetCargoIso
  const radians=Math.PI/180
  const clip=x=>Math.min(1,Math.max(0,x))
  function turn(axis,a,b,degrees,delta=[0,0,0]){
    const i=axis==='x'?1:0,j=i+1
    const c=Math.cos(degrees*radians),s=Math.sin(degrees*radians)
    return v=>{
      const p=v.slice(), u=v[i]-a,w=v[j]-b
      p[i]=a+c*u-s*w
      p[j]=b+s*u+c*w
      return p.map((x,k)=>x+delta[k])
    }
  }

  // Door keys in interact.state refer to these axes on the original body.
  function axes(pick,G,s) {
    switch(pick){
      case 'familyVan': return {gate:t=>turn('x',G.gateHinge.y,G.gateHinge.z,-80*t)}
      case 'suv4door': return {gate:t=>turn('z',G.hwGate,G.tailY,90*t)}
      case 'dually3500': return {gate:t=>turn('x',G.tailY+.05,1,92*t)}
      case 'modern350': return {gate:t=>turn('x',G.tailY+.06,.97,92*t)}
      case 'modern2500': return {gate:t=>turn('x',G.tailY+.06,1.03,92*t)}
      case 'modern3500': return {gate:t=>turn('x',-3.285,1.055,92*t)}
      case 'hightopVan': return {
        barnL:t=>turn('z',-.98,G.tailY,-96*t),barnR:t=>turn('z',.98,G.tailY,96*t),
        slide:t=>turn('z',0,0,0,[.085*clip(t*6),-1.16*clip((t-.1)/.9),0])}
      case 'reefer28': case 'reefer53': return {
        barnL:t=>turn('z',-1.19,-s.S.L/2+.02,-255*t),barnR:t=>turn('z',1.19,-s.S.L/2+.02,255*t)}
      default:return {}
    }
  }
  function lid(G,t) {
    const xf=turn('x',G.deckY,G.deckZf,-78*t)
    const v=[[-.82,G.tailY,G.deckZr],[.82,G.tailY,G.deckZr],[.82,G.deckY,G.deckZf],[-.82,G.deckY,G.deckZf]]
    return {lid:[F(v.map(xf),'paint')]}
  }

  // Centres run up the rear jamb, around a 0.10 m quarter circle, then
  // forward under the ceiling. +z on a closed slat turns into +y.
  function shutters(G,t) {
    const out={},r=.10, rise=G.stackZ-G.sillZ-r, elbow=Math.PI*r/2
    const travel=rise+elbow+.025
    for(let i=0;i<G.slats;i++) {
      const run=(i+.5)*G.slatH+travel*t
      const a=clip((run-rise)/elbow)*Math.PI/2
      const y=G.boxR+.03+r*(1-Math.cos(a))+Math.max(0,run-rise-elbow)
      const z=G.sillZ+Math.min(run,rise)+r*Math.sin(a)
      const part=[]
      box(part,0,0,-.078,2*G.openHW-.012,.024,.156,i%2?'paint':'white')
      if(i===0) box(part,0,-.034,-.035,.32,.044,.07,'iron')
      const xf=turn('x',0,0,-a/radians,[0,y,z])
      out['rollup_'+i]=part.map(f=>({...f,v:f.v.map(xf)}))
    }
    return out
  }

  // Two rigid liftgate plates. Root follows the stock deployment track,
  // then a vertical slide. Each ram is four rigid parts sliding past each
  // other. No vertex of either part stretches to reach the other pin.
  function lift(g,t) {
    const swing=clip(t/.45), unfold=clip((t-.45)/.25), lower=clip((t-.70)/.30)
    const theta=g.stowDeg*(1-swing), fold=180*(1-unfold)
    const y=g.stowY+(g.deployY-g.stowY)*swing
    const z=g.stowZ+(g.dockZ-g.stowZ)*swing+(g.groundZ-g.dockZ)*lower
    const rootPose=turn('x',0,0,theta,[0,y,z])
    const tip=rootPose([0,-g.mainD,.055*(1-Math.cos(fold*radians))])
    const leafPose=turn('x',0,0,theta-fold,tip)
    const out={}
    function plate(name,w,d,pose) {
      const faces=[]
      box(faces,0,-d/2,-g.th,w,d,g.th,'steel')
      box(faces,0,-d+.04,-.005,w,.08,.005,'amber')
      out[name]=faces.map(f=>({...f,v:f.v.map(pose)}))
    }
    plate('gate_base',2*g.hwPlat,g.mainD,rootPose)
    plate('gate_flip',2*g.hwPlat-.04,g.flipD,leafPose)
    const [,ey,ez]=rootPose([0,-.06,-.02])
    // Recess the socket 0.50 m forward of the original short pivot so
    // the collapsed ram clears the underside of the deck.
    const py=g.pivotY+.5
    const a=Math.atan2(ez-g.pivotZ,ey-py)/radians
    for(const s of [-1,1])for(let i=0;i<4;i++){
      const faces=[],r=.065-.01*i,t=i/3
      box(faces,s*.72,.23-.46*t,0,r,.46,r,i%2?'steel':'iron')
      const xf=turn('x',0,0,a,[0,py+t*(ey-py),g.pivotZ+t*(ez-g.pivotZ)])
      out['gate_ram_'+(s<0?'l':'r')+i]=faces.map(f=>({...f,v:f.v.map(xf)}))
    }
    return out
  }
  function parts(G,o={}) {
    if(G.slats) return {...shutters(G,o.rollup||0),...lift(G.gate,o.gate||0)}
    if(G.deckZr) return lid(G,o.lid||0)
    return {}
  }
  const resolve=(o={})=>o
  const build=(o={})=>Object.values(parts(o.G||{deckY:-1.58,deckZf:.92,deckZr:.9,tailY:-2.12},o)).flat()
  root.CargoDoors={...root.FleetCargoIso,axes,parts,resolve,build,faces:build,geometry:o=>({faces:build(o||{})})}
})(globalThis)
