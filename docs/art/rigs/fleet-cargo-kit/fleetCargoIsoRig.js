// Metric load meshes. No face callbacks, outlines, illumination or baked shadows.
// The optional donors supply the original pot, trap, can and carry dimensions.
(function(root) {
  'use strict'
  const PX=32, DEG=Math.PI/180
  const BAYER=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+.5)/16))
  const F=(v,mat,b=0,db=0)=>({v,mat,b,db,flat:true})
  // North Atlantic master ramp, art bible §4. These are shared slots for
  // the entire composite, including the vehicle. Index 0 is the body paint.
  const colors='16242E 1E3A4C 2F6079 4A8AA6 A9C7D4 3A4248 6E7A80 A7B0B3 E8EEF0 241A14 5A4632 8A6F4E B49A74 D8C39A 243A2E 4F8A6B 7FA87E C0392B E07B27 E8B23A 2BA39A F4D58D'.split(' ').map(x=>'#'+x)
  const ramp=(...steps)=>({ramp:steps.map(i=>colors[i])})
  const MATS={paint:ramp(6,7,8),rubber:ramp(0,0,5),iron:ramp(5,5,6),steel:ramp(5,6,4),
    glass:ramp(1,2,4),white:ramp(7,4,8),wood:ramp(10,11,12),tan:ramp(11,12,13),
    red:ramp(17,17,18),amber:ramp(18,19,21),green:ramp(14,15,16),blue:ramp(2,3,4),
    teal:ramp(2,15,20),cream:ramp(12,13,21)}
  function box(out,x,y,z,w,d,h,mat) {
    const a=w/2,b=d/2
    const bottom=[[-a,-b],[a,-b],[a,b],[-a,b]].map(([u,v])=>[x+u,y+v,z])
    const top=bottom.map(([u,v])=>[u,v,z+h])
    out.push(F(top,mat),F(bottom.slice().reverse(),mat))
    for(let i=0;i<4;i++){
      const j=(i+1)%4
      out.push(F([bottom[i],bottom[j],top[j],top[i]],mat))
    }
  }
  function ring(x,y,z,rx,ry,n=12){
    return Array.from({length:n},(_,i)=>{
      const a=i*2*Math.PI/n
      return [x+rx*Math.cos(a),y+ry*Math.sin(a),z]
    })
  }
  function band(out,lo,hi,mat) {
    for(let i=0;i<lo.length;i++){
      const j=(i+1)%lo.length
      out.push(F([lo[i],lo[j],hi[j],hi[i]],mat))
    }
  }
  function cylinder(out,x,y,z,r,h,mat){
    const bottom=ring(x,y,z,r,r),top=ring(x,y,z+h,r,r)
    band(out,bottom,top,mat)
    out.push(F(bottom.reverse(),mat),F(top,mat))
  }
  function place(faces,{x,y,z},heading=0) {
    const c=Math.cos(heading*DEG),s=Math.sin(heading*DEG)
    return faces.map(f=>({...f,v:f.v.map(([u,v,w])=>[x+c*u+s*v,y-s*u+c*v,z+w])}))
  }
  function pallet(out) {
    for(const x of [-.489,0,.489]) box(out,x,0,.016,.038,1.219,.089,'wood')
    for(const s of [-1,1])box(out,0,s*.5395,0,1.016,.14,.016,'wood')
    for(const i of [-1,0,1])box(out,0,i*.27,0,1.016,.089,.016,'wood')
    // Two 140 mm end boards, five 89 mm internal boards, six equal gaps.
    for(const s of [-1,1])box(out,0,s*.5395,.105,1.016,.14,.035,'tan')
    for(let i=-2;i<=2;i++)box(out,0,i*(.089+.494/6),.105,1.016,.089,.035,i%2?'tan':'wood')
  }
  function tray(out,x,y,z,w,d,h,m,lid=false) {
    const lip=Math.min(.045,h*.16)
    box(out,x,y,z,w-.046,d-.046,h-lip,m)
    box(out,x,y,z+h-lip,w,d,lip,m==='blue'?'glass':m)
    if(!lid) {
      box(out,x,y,z+h-.012,w-.08,d-.08,.012,'white')
      for(const s of [-1,1]) box(out,x+s*w*.21,y,z+h-.006,w*.31,d*.32,.006,'steel')
    } else box(out,x,y,z+h-.009,w-.06,d-.06,.009,'teal')
    for(const s of [-1,1]) box(out,x+s*(w/2-.004),y,z+h-lip,.008,d*.32,lip,'iron')
  }
  function loaded(out,key,half) {
    pallet(out)
    if(key==='pallet.gma') return
    if(key==='palletload.fish_totes'){
      for(let i=0;i<(half?3:6);i++)for(const s of [-1,1])
        tray(out,0,s*.25,.14+.2*i,.8,.5,.2,i===1&&s===-1?'red':'blue')
    } else if(key==='palletload.propane'){
      for(let j=0;j<4;j++)for(let i=0;i<(j%2?2:3);i++)for(let k=0;k<(half?1:2);k++){
        const x=(i-(j%2 ? .5 : 1))*.305,y=(j-1.5)*.2641,z=.14+.46*k
        cylinder(out,x,y,z,.1525,.38,'white')
        cylinder(out,x,y,z+.38,.078,.08,'steel')
      }
      for(const s of [-1,1]){
        for(const y of [-.5845,0,.5845]) box(out,s*.483,y,.14,.05,.05,.92,'green')
        for(const z of [.14,.48,.68,1.01]){
          box(out,s*.483,0,z,.05,1.219,.05,'green')
          box(out,0,s*.5845,z,1.016,.05,.05,'green')
        }
      }
    } else {
      const n=half?2:4
      for(let i=0;i<n;i++)for(let j=-1;j<=1;j++)for(let k=-1;k<=1;k++)
        box(out,.30*j,.40*k,.14+i*.22,.30,.40,.22,(i+j+2*k)%3?'tan':'white')
      for(const z of [.17,.14+n*.22-.115])box(out,0,0,z,.91,1.21,.08,'white')
    }
  }
  function cargo(key,half=false,donors=root,empty=false) {
    const out=[]
    const importFaces=(faces,map)=>faces.map(f=>F(f.v,map[f.mat]))
    if(key.startsWith('pallet')) loaded(out,key,half)
    else if(key==='trap.lobster') return importFaces(donors.DeckPot.faces(),{
      SILL:'wood',VOID:'rubber',NET:'green',HEAD:'tan',SIDE:'wood',MID:'tan',LIT:'cream'})
    else if(key==='load.fleet_wire') return importFaces(donors.wire({build:'wire'}),{
      OAK:'wood',WIRE:'teal',NET:'green',ROPE:'cream',VOID:'iron'})
    else if(key.startsWith('fuelstore.'))return importFaces(
      donors.fuel('jerry',key.split('_').pop(),{fill:empty?0:1,wear:'new'}).F,
      {body:'red',wet:'red',men:'amber',code:'cream'})
    else if(key==='container.lobster_crate'){
      const {length:w,width:d,height:h}=donors.CarryContainers.PIECES.lobsterCrate.DIMS
      box(out,0,0,0,w-.05,d-.05,h-.02,'iron')
      for(let i=-2;i<=2;i++)box(out,0,i*.12,h-.05,w-.02,.087,.05,i%2?'wood':'tan')
      for(const s of [-1,1]){
        for(const z of [.025,.14,.255]) box(out,0,s*(d/2-.01),z,w,.02,.066,'tan')
        for(const t of [-1,1])box(out,s*(w/2-.04),t*(d/2-.035),0,.08,.07,h,'wood')
        box(out,s*(w/2-.03),0,h-.035,.06,d,.035,'cream')
        for(const z of [.025,.14,.255])box(out,s*(w/2-.01),0,z,.02,d-.09,.066,'wood')
        box(out,s*(w/2-.02),0,.16,.04,.235,.055,'cream')
      }
    } else if(key==='container.fish_tray'||key==='container.clam_tote'){
      const fish=key==='container.fish_tray'
      const d=donors.CarryContainers.PIECES[fish?'fishTray':'clamTote'].DIMS
      tray(out,0,0,0,d.length,d.width,d.height,fish?'blue':'green')
    } else if(key==='container.research_hand_pail'){
      const lo=ring(0,0,0,.119,.119),hi=ring(0,0,.335,.16,.16)
      band(out,lo,hi,'steel')
      cylinder(out,0,0,.335,.16,.045,'white')
      cylinder(out,0,0,.359,.126,.021,'blue')
    } else if(key==='load.fleet_coil'){
      for(let i=0;i<3;i++){
        const a=.21-i*.034,b=.12-i*.034
        const lo=ring(0,0,0,a,b),hi=ring(0,0,.12,a,b)
        band(out,lo,hi,'wood')
        band(out,hi,ring(0,0,.12,a-.031,b-.031),i===1?'tan':'cream')
      }
      for(const s of [-1,1])box(out,s*.15,0,.08,.115,.05,.04,'red')
    } else if(key==='load.fleet_lumber'){
      for(let i=0;i<4;i++)for(let j=0;j<4;j++)
        box(out,(i-1.5)*.118,0,j*.065,.116,1.2,.065,(i+j)%2?'tan':'wood')
      for(const s of [-1,1])box(out,0,s*.39,0,.48,.055,.27,'teal')
    } else if(key==='load.fleet_sacks'){
      const seam=ring(0,0,.11,.39,.24,8)
      band(out,ring(0,0,0,.32,.16,8),seam,'tan')
      const top=ring(0,0,.22,.32,.16,8)
      band(out,seam,top,'cream')
      out.push(F(top,'tan'))
      box(out,0,0,.202,.14,.33,.018,'red')
    } else {
      const sizes={portable_tote_65:[.75,.4,.41],portable_tote_70:[.75,.5,.34],
        fish_tub_460:[1.23,1.03,.58],fish_tub_660:[1.23,1.03,.75],low_pan:[.65,.45,.16]}
      const [w,d,h]=sizes[key.replace('container.research_','')]
      tray(out,0,0,0,w,d,h,h>.5?'blue':'teal',key.endsWith('65'))
      if(h>.5)for(const s of [-1,1])for(const i of [-1,0,1])
        box(out,i*.42,s*(d/2-.016),.05,.055,.032,h-.12,'glass')
    }
    return out
  }
  const resolve=(o={})=>({key:o.key||'pallet.gma',half:!!o.half,empty:!!o.empty})
  const build=(o=resolve())=>cargo(o.key,o.half,root,o.empty)
  root.FleetCargoIso={PX,W:128,H:128,pivot:{x:64,y:96},defaultElev:40,KEY:colors[0],
    BAYER,BIAS:1,GAIN:1,LN:[0,0,1],MATS,F,colors,box,place,cargo,resolve,build,
    geometry:(o)=>({faces:build(resolve(o))}),faces:o=>build(resolve(o))}
})(globalThis)
