// Standalone metric rig. Rebuild from the kit sources with write.cjs.
globalThis.UtilityTrailerIso = (function chassis(specs, palette, bodywork, raster) {
  const PX=32, defaultElev=40, KEY='#1a1c22', GAIN=3.1, BIAS=2.55
  const LN=[-.42,.72,.52].map(n=>n/Math.hypot(.42,.72,.52))
  const BAYER=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(row=>row.map(v=>(v+.5)/16))
  const order=['N','NE','E','SE','S','SW','W','NW']
  const list=()=>Object.keys(specs), first=list()[0], rad=Math.PI/180
  const cellOf=(body=first)=>specs[body].cell
  const clamp=t=>Math.max(0,Math.min(1,t))
  function resolve(o={}){
    const body=o.body||first, s=specs[body]
    if(!s) throw Error('Unknown trailer '+body)
    const tow=o.tow||s.mates[0].key, mate=s.mates.find(m=>m.key===tow)
    if(!mate) throw Error('No coupling for '+tow)
    return {...o,body,s,mate,paint:o.paint||'blue',gear:clamp(o.gear??1),
      rack:!!o.rack && !!s.removable,weather:!!o.weather,night:!!o.night}
  }
  function makeMats(o={}){
    const result={}, job=palette.jobs[o.paint]
    for(const [name,ramp] of Object.entries({...palette.materials,paint:palette.paints[o.paint||'blue'],panel:job||palette.materials.trim})){
      result[name]={ramp,off:0,dith:0}
    }
    return result
  }
  function project(dir,[x,y,z],body=first){
    const t=-dir*Math.PI/4, c=Math.cos(t), s=Math.sin(t), e=defaultElev*rad
    const p=cellOf(body).pivot, a=x*c-y*s, b=x*s+y*c
    return {x:p.x+a*PX,y:p.y-(b*Math.sin(e)+z*Math.cos(e))*PX,m:[x,y,z]}
  }
  function anchors(dir,o={}){
    const {s,body,mate}=resolve(o), pts={
      rear:[0,-s.l/2,0], [s.semi?'kingpin':'coupler']:[0,s.pin,mate.z],
      wheelL:[-s.track,s.axles[0],s.radius],wheelR:[s.track,s.axles[0],s.radius]
    }
    const out={}
    for(const [k,p] of Object.entries(pts)) out[k]=project(dir,p,body)
    return out
  }

  function assembly(o){
    const {s,mate}=o, {radius:r,track,axles,semi,deck:z,pin}=s
    const a=s.l/2,b=s.w/2, faces=[], axes={}, lamps=[], ties=[]
    let tag='frame', motion=null
    const part=(name,fn)=>{
      const old=tag
      tag=name
      fn()
      tag=old
    }
    function move(name,law,fn){
      const first=faces.length
      motion=name
      part(name,fn)
      axes[name]={...law,first,count:faces.length-first}
      motion=null
    }
    function emit(v,mat,bias=0){
      const faded=o.weather&&mat==='paint'&&tag!=='frame'
      faces.push({v,mat,b:bias-(faded?.92:0),db:0,part:tag,axis:motion})
    }
    // Right handed fan winding, including the underside.
    function box(x,y,h,w,l,d,mat='galv',bias=0){
      const ring=[[-1,-1],[1,-1],[1,1],[-1,1]].map(([i,j])=>[x+w*i/2,y+l*j/2,h-d/2])
      loft(ring,ring.map(([u,v])=>[u,v,h+d/2]),mat,bias)
    }
    function loft(A,B,mat,bias=0,caps=true){
      if(caps){emit(A.slice().reverse(),mat,bias);emit(B,mat,bias)}
      A.forEach((p,i)=>{
        const j=(i+1)%A.length
        emit([p,A[j],B[j],B[i]],mat,bias)
      })
    }
    function bar(p,q,R,mat='galv',n=8,bias=0){
      const unit=v=>v.map(t=>t/Math.hypot(...v))
      const cross=([x,y,z],[u,v,w])=>[y*w-z*v,z*u-x*w,x*v-y*u]
      const d=unit(q.map((v,i)=>v-p[i]))
      const u=unit(cross(d,Math.abs(d[2])<.9?[0,0,1]:[0,1,0])), v=cross(d,u)
      const ring=at=>Array.from({length:n},(_,i)=>{
        const t=2*Math.PI*i/n
        return at.map((h,k)=>h+R*(u[k]*Math.cos(t)+v[k]*Math.sin(t)))
      })
      loft(ring(p),ring(q),mat,bias)
    }
    function light(x,y,h,mat,front=false){
      lamps.push({pos:[x,y,h],mat,front})
      part(tag==='shell'?'shell':mat,()=>box(x,y,h,mat==='lensR'?.16:.105,.052,.088,mat,o.night?5:0))
    }
    function planks(y0,y1,h,metal=false){
      const n=Math.round(s.w/.22)
      part('floor',()=>{
        box(0,(y0+y1)/2,h-.08,s.w,y1-y0,.072,'iron')
        for(let i=0;i<n;i++)
          box(-b+(i+.5)*s.w/n,(y0+y1)/2,h-.024,s.w/n,y1-y0,.048,
              metal?'galv':'wood',[0,-.6,0,.35,-.3][i%5])
      })
    }
    const hinge=(pivot,degrees,axis='x')=>({pivot,degrees,axis,range:[0,1]})
    const sides=[-1,1]
    const rail=semi?.36:s.inboard?Math.min(b*.61,b-.56):b*.64, under=s.under
    for(const side of sides){
      const x=side*rail
      if(semi){
        const front=a-(s.step||2.65)
        box(x,(front-a)/2,under-.07,.11,a+front,.14,'iron')
        box(x,(front-a)/2,under-.125,.15,a+front,.035,'galv')
        box(x,(a+front)/2,1.225,.12,a-front,.086,'iron')
        if(s.step)box(x,front,(1.22+under)/2,.12,.17,1.22-under,'galv')
      }else{
        box(x,0,under-.07,.11,s.l,.14,'iron')
        box(x,0,under-.125,.15,s.l,.035,'galv')
        bar([x,a-Math.min(.42,s.l*.1),under-.08],[0,pin-.22,mate.z],s.family==='atv'?.044:.072,'galv',6)
      }
    }
    for(let i=0;i<=4;i++){
      const y=(a-.09)*(i/2-1),h=semi&&y>a-(s.step||2.65)?1.26:under
      box(0,y,h-.035,s.inboard?rail*2+.18:s.w-.06,.085,.07,'galv')
    }
    // Fixed outer sleeves, one travelling inner column and shoe per foot.
    const feet=semi?[-.95,.95]:[.135], footY=pin-(semi?2:.5)
    const lift=semi?.42:.215, column=semi?.565:.31
    for(const x of feet){
      box(x,footY,column+.155,.146,.15,.53,'paint')
      box(x,footY,column-.083,.17,.18,.065,'iron')
      bar([x,footY,column+.37],[x+.22,footY,column+.37],.024,'galv')
      bar([x+.22,footY,column+.37],[x+.22,footY,column+.23],.025,'iron')
      if(semi)box(x,footY,1.055,.14,.16,.31,'iron')
      else box(x/2,footY,mate.z,.25,.12,.085,'iron')
      if(semi) bar([x,footY,.62],[x*.4,footY-.6,under-.06],.042)
    }
    move('gear',{translation:[0,0,-lift],range:[0,1]},()=>{
      for(const x of feet){
        box(x,footY,lift+column/2,.101,.105,column,'galv')
        box(x,footY,lift+.023,semi?.33:.22,semi?.36:.21,.046,'iron')
      }
    })
    // Road fleet dual spacing and five-hole pressed centres. Each side turns
    // independently even on a tandem. Phase is in revolutions.
    axles.forEach((y,i)=>{
      bar([-track,y,r],[track,y,r],.064,'iron')
      for(const side of sides){
        const k=side<0?'L':'R', x=side*track, tw=semi?.30:s.tyre
        move('wheel'+k+(i+1),{...hinge([x,y,r],360),units:'revolutions',side:k,axle:i+1},()=>{
          const drum=(at,w,h,mat,n=20,bias=0)=>bar([at-w/2,y,r],[at+w/2,y,r],h,mat,n,bias)
          if(semi) drum(side*.6,.285,r,'rubber')
          const points=palette.points.map(([u,v,w])=>[x+side*r*u,y+r*v,r+r*w])
          for(const [mat,bias,indices] of palette.wheel){
            const q=indices.map(i=>points[i])
            emit(side<0?q.reverse():q,mat,bias)
          }
        })
        if(!semi&&!s.inboard){
          const h=2*r+.075
          box(x,y,h,tw+.1,r*1.65,.055,'paint')
          for(const end of sides) box(x,y+end*r*.87,h-.094,tw+.1,.055,.235,'paint')
          box(x,y-r-.02,r*.81,tw+.015,.035,r*1.03,'rubber')
        }
      }
    })
    if(semi){
      box(0,-a+.06,.44,1.94,.12,.09,'galv')
      for(const x of [-.79,.79]){
        box(x,-a+.06,.75,.09,.11,.57,'iron')
        box(x,-a+.45,.43,.55,.048,.58,'rubber')
      }
    }
    const rub=s.boat&&!o.rack&&!s.inboard?under:z
    if(s.boat&&s.inboard)for(const e of sides)for(const end of sides){
      const y=end*(a-.09)
      bar([e*rail,y,under-.035],[e*(b-.04),y,rub-.076],.05,'galv')
    }
    for(const e of sides){
      const drop=s.step||0
      box(e*(b-.041),-drop/2,rub-.061,.082,s.l-drop,.12,'paint',o.weather?-1:0)
      if(drop)box(e*(b-.041),a-drop/2,1.259,.082,drop,.12,'paint')
      for(let i=0;i<=Math.floor(s.l/1.2);i++){
        const y=(a-.19)*(2*i/Math.max(1,Math.floor(s.l/1.2))-1)
        if(y>a-drop)continue
        box(e*b,y,rub-.065,.028,.19,.057,'trim')
        box(e*b,y+.064,rub-.065,.031,.064,.057,'lensR')
        ties.push([e*(b-.04),y,rub])
      }
      light(e*(b-.13),-a-.019,rub-.085,'lensR')
      light(e*(b-.12),a+.01,(s.step?1.32:rub)-.07,'lensA',true)
    }
    // A separate blank panel on the curb rail. No lettering in the mesh.
    const panelY=a-(s.step||0)-.18, span=Math.min(1.42,s.l*.34)
    part('lettering',()=>emit([[b+.018,panelY-span,rub-.116],[b+.018,panelY,rub-.116],
      [b+.018,panelY,rub-.018],[b+.018,panelY-span,rub-.018]],'panel'))
    const api={o,s,a,b,z,sides,part,box,bar,loft,emit,light,planks,move,hinge}
    if(o.rack){
      if(s.boat)for(const x of [-rail,rail])box(x,0,(z-.1+under)/2,.1,s.l,z-.1-under,'galv')
      planks(-a,a,z)
    }
    else bodywork(api)
    // The point is independent of leg extension. A separately chosen tongue
    // changes height at the socket only. The axle line and bed stay horizontal.
    if(semi){
      box(0,pin,1.205,1.36,1.46,.05,'iron')
      bar([0,pin,1.04],[0,pin,1.18],.045,'galv',12)
    }else{
      box(0,pin-.32,mate.z,.118,.56,.105,'iron')
      if(mate.type==='drawbar_pin'){
        const ring=R=>Array.from({length:12},(_,i)=>[R*Math.cos(i*Math.PI/6),pin+R*Math.sin(i*Math.PI/6)])
        const inner=ring(.027), outer=ring(.078)
        for(let i=0;i<12;i++){
          const j=(i+1)%12, q=[inner[i],outer[i],outer[j],inner[j]]
          loft(q.map(p=>[...p,mate.z-.02]),q.map(p=>[...p,mate.z+.02]),'galv')
        }
      }else{
        bar([0,pin,mate.z-.012],[0,pin,mate.z+.067],.065,'galv',10)
        box(0,pin-.095,mate.z+.084,.055,.18,.042,'iron')
      }
    }
    for(const [name,law] of Object.entries(axes)){
      const t=law.units?(o.roll||0)+(o['w'+law.side]||0)+(o[name]||0):clamp(o[name]||0)
      if(!t)continue
      const angle=(law.degrees||0)*rad*t,c=Math.cos(angle),sn=Math.sin(angle)
      const turn=p=>{
        if(law.translation)return p.map((v,i)=>v+law.translation[i]*t)
        const i={x:1,y:2,z:0}[law.axis],j=(i+1)%3, q=p.slice()
        const u=p[i]-law.pivot[i], v=p[j]-law.pivot[j]
        q[i]=law.pivot[i]+c*u-sn*v
        q[j]=law.pivot[j]+sn*u+c*v
        return q
      }
      for(let i=law.first;i<law.first+law.count;i++)faces[i].v=faces[i].v.map(turn)
    }
    return {faces,axes,lamps,ties}
  }
  const build=s=>assembly(s).faces, mesh=o=>build(resolve(o))
  function render(dir,o={}){
    const s=resolve(o),cell=cellOf(s.body)
    return raster(dir,cell,[{faces:build(s),mats:makeMats(s)}],s.night)
  }
  return {...cellOf(),PX,DIRS:8,order,defaultElev,KEY,KEYLINE_DEFAULT:false,GAIN,BIAS,LN,BAYER,
    F:mesh(),MATS:makeMats(),BODY:palette.paints,BODIES:specs,cellOf,cellFor:cellOf,
    pivotFor:body=>cellOf(body).pivot,list,resolve,assembly,build,mesh,anchors,project,render,makeMats}
})(
{
 "utility_short": {
  "family": "utility",
  "label": "Drop side utility",
  "id": "vehiclemesh.trailer_utility_short",
  "l": 2.84,
  "w": 1.68,
  "deck": 0.68,
  "radius": 0.285,
  "tare": 295,
  "payload": 750,
  "semi": false,
  "sideHeight": 0.455,
  "pin": 2.8,
  "under": 0.56,
  "tyre": 0.171,
  "track": 0.9655,
  "axles": [
   -0.35
  ],
  "mates": [
   {
    "key": "dually",
    "type": "ball",
    "z": 0.55
   },
   {
    "key": "m350",
    "type": "ball",
    "z": 0.62
   },
   {
    "key": "m3500",
    "type": "ball",
    "z": 0.62
   },
   {
    "key": "m2500",
    "type": "ball",
    "z": 0.66
   },
   {
    "key": "high",
    "type": "ball",
    "z": 0.52
   },
   {
    "key": "tractor",
    "type": "drawbar_pin",
    "z": 0.4
   }
  ],
  "removable": false,
  "cell": {
   "W": 320,
   "H": 384,
   "pivot": {
    "x": 160,
    "y": 265
   },
   "defaultElev": 40
  }
 },
 "utility_long": {
  "family": "utility",
  "label": "Drop side utility",
  "id": "vehiclemesh.trailer_utility_long",
  "l": 3.98,
  "w": 1.94,
  "deck": 0.72,
  "radius": 0.3,
  "tare": 385,
  "payload": 1220,
  "semi": false,
  "sideHeight": 0.51,
  "pin": 3.37,
  "under": 0.6,
  "tyre": 0.18,
  "track": 1.1,
  "axles": [
   -0.42125
  ],
  "mates": [
   {
    "key": "dually",
    "type": "ball",
    "z": 0.55
   },
   {
    "key": "m350",
    "type": "ball",
    "z": 0.62
   },
   {
    "key": "m3500",
    "type": "ball",
    "z": 0.62
   },
   {
    "key": "m2500",
    "type": "ball",
    "z": 0.66
   },
   {
    "key": "high",
    "type": "ball",
    "z": 0.52
   },
   {
    "key": "tractor",
    "type": "drawbar_pin",
    "z": 0.4
   }
  ],
  "removable": false,
  "cell": {
   "W": 352,
   "H": 416,
   "pivot": {
    "x": 176,
    "y": 276
   },
   "defaultElev": 40
  }
 }
},
{"paints":{"white":["#8c928c","#a6aaa2","#bfc2b9","#d5d8cf","#e7e9e0","#f3f4ec"],"blue":["#33454a","#43585d","#556d72","#6a848a","#849ea3","#a3b9bd"],"greyShingle":["#4c463f","#5d564c","#6f665a","#82786a","#968b7b","#a99d8c"],"red":["#4a130f","#671b14","#88271c","#a33124","#bd4230","#d25a42"],"fish":["#8c928c","#a6aaa2","#bfc2b9","#d5d8cf","#e7e9e0","#f3f4ec"],"chandler":["#33454a","#43585d","#556d72","#6a848a","#849ea3","#a3b9bd"],"fuel":["#4a130f","#671b14","#88271c","#a33124","#bd4230","#d25a42"],"supply":["#3a4636","#4a5843","#5c6b52","#718063","#889777","#a1ae90"],"movers":["#8a6f3c","#a6884b","#c2a35f","#d8bd7c","#e9d59d","#f5e7c1"]},"jobs":{"fish":["#123a3a","#1b4d4b","#26635e","#357b73","#4d968b","#6cb1a4"],"chandler":["#5e4a12","#7c6119","#987a26","#b39440","#c8ab5e","#dbc182"],"fuel":["#8a6f3c","#a6884b","#c2a35f","#d8bd7c","#e9d59d","#f5e7c1"],"supply":["#8a6f3c","#a6884b","#c2a35f","#d8bd7c","#e9d59d","#f5e7c1"],"movers":["#4a130f","#671b14","#88271c","#a33124","#bd4230","#d25a42"]},"materials":{"trim":["#8c928c","#a6aaa2","#bfc2b9","#d5d8cf","#e7e9e0","#f3f4ec"],"rubber":["#121417","#191c20","#22262b","#2c3137","#383e45","#464d55"],"iron":["#111216","#1c1e23","#2a2d33","#3a3e46","#4d525a","#636970"],"galv":["#565b5f","#6d7276","#868b8f","#a0a5a8","#bbbfc1","#d6d9da"],"wood":["#33261a","#473424","#5c442e","#71543a","#866647","#9b7856"],"lensA":["#4a2c07","#6d420b","#8f5a12","#b0771f","#cc9633","#e5b455"],"lensR":["#3a0c0a","#5a120e","#7d1c14","#a52a1d","#c93c2a","#e4573f"],"teal":["#123a3a","#1b4d4b","#26635e","#357b73","#4d968b","#6cb1a4"],"blue":["#33454a","#43585d","#556d72","#6a848a","#849ea3","#a3b9bd"],"red":["#4a130f","#671b14","#88271c","#a33124","#bd4230","#d25a42"],"cream":["#8a6f3c","#a6884b","#c2a35f","#d8bd7c","#e9d59d","#f5e7c1"],"glass":["#1b262b","#243238","#2f4149","#3d545c","#5d7b82","#96b6ba"]},"points":[[-0.3,0,1],[-0.3,-0.433883739,0.900968868],[0.3,-0.433883739,0.900968868],[0.3,0,1],[-0.3,-0.781831482,0.623489802],[0.3,-0.781831482,0.623489802],[-0.3,-0.974927912,0.222520934],[0.3,-0.974927912,0.222520934],[-0.3,-0.974927912,-0.222520934],[0.3,-0.974927912,-0.222520934],[-0.3,-0.781831482,-0.623489802],[0.3,-0.781831482,-0.623489802],[-0.3,-0.433883739,-0.900968868],[0.3,-0.433883739,-0.900968868],[-0.3,0,-1],[0.3,0,-1],[-0.3,0.433883739,-0.900968868],[0.3,0.433883739,-0.900968868],[-0.3,0.781831482,-0.623489802],[0.3,0.781831482,-0.623489802],[-0.3,0.974927912,-0.222520934],[0.3,0.974927912,-0.222520934],[-0.3,0.974927912,0.222520934],[0.3,0.974927912,0.222520934],[-0.3,0.781831482,0.623489802],[0.3,0.781831482,0.623489802],[-0.3,0.433883739,0.900968868],[0.3,0.433883739,0.900968868],[0.26,0,0.56],[0.26,-0.28,0.484974226],[0.324,-0.28,0.484974226],[0.324,0,0.56],[0.26,-0.484974226,0.28],[0.324,-0.484974226,0.28],[0.26,-0.56,0],[0.324,-0.56,0],[0.26,-0.484974226,-0.28],[0.324,-0.484974226,-0.28],[0.26,-0.28,-0.484974226],[0.324,-0.28,-0.484974226],[0.26,0,-0.56],[0.324,0,-0.56],[0.26,0.28,-0.484974226],[0.324,0.28,-0.484974226],[0.26,0.484974226,-0.28],[0.324,0.484974226,-0.28],[0.26,0.56,0],[0.324,0.56,0],[0.26,0.484974226,0.28],[0.324,0.484974226,0.28],[0.26,0.28,0.484974226],[0.324,0.28,0.484974226],[0.324,0,0.14],[0.324,-0.098994949,0.098994949],[0.424,-0.098994949,0.098994949],[0.424,0,0.14],[0.324,-0.14,0],[0.424,-0.14,0],[0.324,-0.098994949,-0.098994949],[0.424,-0.098994949,-0.098994949],[0.324,0,-0.14],[0.424,0,-0.14],[0.324,0.098994949,-0.098994949],[0.424,0.098994949,-0.098994949],[0.324,0.14,0],[0.424,0.14,0],[0.324,0.098994949,0.098994949],[0.424,0.098994949,0.098994949],[0.34,0,0.7],[0.34,-0.181173332,0.676148078],[0.34,-0.150115046,0.560236979],[0.34,0,0.58],[0.34,-0.35,0.606217783],[0.34,-0.29,0.502294734],[0.34,-0.494974747,0.494974747],[0.34,-0.410121933,0.410121933],[0.34,-0.606217783,0.35],[0.34,-0.502294734,0.29],[0.34,-0.676148078,0.181173332],[0.34,-0.560236979,0.150115046],[0.34,-0.7,0],[0.34,-0.58,0],[0.34,-0.676148078,-0.181173332],[0.34,-0.560236979,-0.150115046],[0.34,-0.606217783,-0.35],[0.34,-0.502294734,-0.29],[0.34,-0.494974747,-0.494974747],[0.34,-0.410121933,-0.410121933],[0.34,-0.35,-0.606217783],[0.34,-0.29,-0.502294734],[0.34,-0.181173332,-0.676148078],[0.34,-0.150115046,-0.560236979],[0.34,0,-0.7],[0.34,0,-0.58],[0.34,0.181173332,-0.676148078],[0.34,0.150115046,-0.560236979],[0.34,0.35,-0.606217783],[0.34,0.29,-0.502294734],[0.34,0.494974747,-0.494974747],[0.34,0.410121933,-0.410121933],[0.34,0.606217783,-0.35],[0.34,0.502294734,-0.29],[0.34,0.676148078,-0.181173332],[0.34,0.560236979,-0.150115046],[0.34,0.7,0],[0.34,0.58,0],[0.34,0.676148078,0.181173332],[0.34,0.560236979,0.150115046],[0.34,0.606217783,0.35],[0.34,0.502294734,0.29],[0.34,0.494974747,0.494974747],[0.34,0.410121933,0.410121933],[0.34,0.35,0.606217783],[0.34,0.29,0.502294734],[0.34,0.181173332,0.676148078],[0.34,0.150115046,0.560236979],[0.34,0,0.7],[0.34,0,0.58],[0.346,0,0.58],[0.346,-0.150115046,0.560236979],[0.346,-0.124233142,0.463644397],[0.346,0,0.48],[0.346,-0.29,0.502294734],[0.346,-0.24,0.415692194],[0.346,-0.410121933,0.410121933],[0.346,-0.339411255,0.339411255],[0.346,-0.502294734,0.29],[0.346,-0.415692194,0.24],[0.346,-0.560236979,0.150115046],[0.346,-0.463644397,0.124233142],[0.346,-0.58,0],[0.346,-0.48,0],[0.346,-0.560236979,-0.150115046],[0.346,-0.463644397,-0.124233142],[0.346,-0.502294734,-0.29],[0.346,-0.415692194,-0.24],[0.346,-0.410121933,-0.410121933],[0.346,-0.339411255,-0.339411255],[0.346,-0.29,-0.502294734],[0.346,-0.24,-0.415692194],[0.346,-0.150115046,-0.560236979],[0.346,-0.124233142,-0.463644397],[0.346,0,-0.58],[0.346,0,-0.48],[0.346,0.150115046,-0.560236979],[0.346,0.124233142,-0.463644397],[0.346,0.29,-0.502294734],[0.346,0.24,-0.415692194],[0.346,0.410121933,-0.410121933],[0.346,0.339411255,-0.339411255],[0.346,0.502294734,-0.29],[0.346,0.415692194,-0.24],[0.346,0.560236979,-0.150115046],[0.346,0.463644397,-0.124233142],[0.346,0.58,0],[0.346,0.48,0],[0.346,0.560236979,0.150115046],[0.346,0.463644397,0.124233142],[0.346,0.502294734,0.29],[0.346,0.415692194,0.24],[0.346,0.410121933,0.410121933],[0.346,0.339411255,0.339411255],[0.346,0.29,0.502294734],[0.346,0.24,0.415692194],[0.346,0.150115046,0.560236979],[0.346,0.124233142,0.463644397],[0.346,0,0.58],[0.346,0,0.48],[0.352,0,0.48],[0.352,-0.124233142,0.463644397],[0.352,-0.103527618,0.386370331],[0.352,0,0.4],[0.352,-0.24,0.415692194],[0.352,-0.2,0.346410162],[0.352,-0.339411255,0.339411255],[0.352,-0.282842712,0.282842712],[0.352,-0.415692194,0.24],[0.352,-0.346410162,0.2],[0.352,-0.463644397,0.124233142],[0.352,-0.386370331,0.103527618],[0.352,-0.48,0],[0.352,-0.4,0],[0.352,-0.463644397,-0.124233142],[0.352,-0.386370331,-0.103527618],[0.352,-0.415692194,-0.24],[0.352,-0.346410162,-0.2],[0.352,-0.339411255,-0.339411255],[0.352,-0.282842712,-0.282842712],[0.352,-0.24,-0.415692194],[0.352,-0.2,-0.346410162],[0.352,-0.124233142,-0.463644397],[0.352,-0.103527618,-0.386370331],[0.352,0,-0.48],[0.352,0,-0.4],[0.352,0.124233142,-0.463644397],[0.352,0.103527618,-0.386370331],[0.352,0.24,-0.415692194],[0.352,0.2,-0.346410162],[0.352,0.339411255,-0.339411255],[0.352,0.282842712,-0.282842712],[0.352,0.415692194,-0.24],[0.352,0.346410162,-0.2],[0.352,0.463644397,-0.124233142],[0.352,0.386370331,-0.103527618],[0.352,0.48,0],[0.352,0.4,0],[0.352,0.463644397,0.124233142],[0.352,0.386370331,0.103527618],[0.352,0.415692194,0.24],[0.352,0.346410162,0.2],[0.352,0.339411255,0.339411255],[0.352,0.282842712,0.282842712],[0.352,0.24,0.415692194],[0.352,0.2,0.346410162],[0.352,0.124233142,0.463644397],[0.352,0.103527618,0.386370331],[0.352,0,0.48],[0.352,0,0.4],[0.364,0,0.615],[0.364,-0.235350311,0.568185912],[0.364,-0.43487067,0.43487067],[0.364,-0.568185912,0.235350311],[0.364,-0.615,0],[0.364,-0.568185912,-0.235350311],[0.364,-0.43487067,-0.43487067],[0.364,-0.235350311,-0.568185912],[0.364,0,-0.615],[0.364,0.235350311,-0.568185912],[0.364,0.43487067,-0.43487067],[0.364,0.568185912,-0.235350311],[0.364,0.615,0],[0.364,0.568185912,0.235350311],[0.364,0.43487067,0.43487067],[0.364,0.235350311,0.568185912],[0.364,-0.158813624,0.541410006],[0.364,-0.270536496,0.495132877],[0.376,-0.270536496,0.495132877],[0.376,-0.158813624,0.541410006],[0.364,-0.316813624,0.383410006],[0.376,-0.316813624,0.383410006],[0.364,-0.270536496,0.271687135],[0.376,-0.270536496,0.271687135],[0.364,-0.158813624,0.225410006],[0.376,-0.158813624,0.225410006],[0.364,-0.047090753,0.271687135],[0.376,-0.047090753,0.271687135],[0.364,-0.000813624,0.383410006],[0.376,-0.000813624,0.383410006],[0.364,-0.047090753,0.495132877],[0.376,-0.047090753,0.495132877],[0.364,-0.383410006,-0.000813624],[0.364,-0.495132877,-0.047090753],[0.376,-0.495132877,-0.047090753],[0.376,-0.383410006,-0.000813624],[0.364,-0.541410006,-0.158813624],[0.376,-0.541410006,-0.158813624],[0.364,-0.495132877,-0.270536496],[0.376,-0.495132877,-0.270536496],[0.364,-0.383410006,-0.316813624],[0.376,-0.383410006,-0.316813624],[0.364,-0.271687135,-0.270536496],[0.376,-0.271687135,-0.270536496],[0.364,-0.225410006,-0.158813624],[0.376,-0.225410006,-0.158813624],[0.364,-0.271687135,-0.047090753],[0.376,-0.271687135,-0.047090753],[0.364,0.158813624,-0.225410006],[0.364,0.047090753,-0.271687135],[0.376,0.047090753,-0.271687135],[0.376,0.158813624,-0.225410006],[0.364,0.000813624,-0.383410006],[0.376,0.000813624,-0.383410006],[0.364,0.047090753,-0.495132877],[0.376,0.047090753,-0.495132877],[0.364,0.158813624,-0.541410006],[0.376,0.158813624,-0.541410006],[0.364,0.270536496,-0.495132877],[0.376,0.270536496,-0.495132877],[0.364,0.316813624,-0.383410006],[0.376,0.316813624,-0.383410006],[0.364,0.270536496,-0.271687135],[0.376,0.270536496,-0.271687135],[0.364,0.383410006,0.316813624],[0.364,0.271687135,0.270536496],[0.376,0.271687135,0.270536496],[0.376,0.383410006,0.316813624],[0.364,0.225410006,0.158813624],[0.376,0.225410006,0.158813624],[0.364,0.271687135,0.047090753],[0.376,0.271687135,0.047090753],[0.364,0.383410006,0.000813624],[0.376,0.383410006,0.000813624],[0.364,0.495132877,0.047090753],[0.376,0.495132877,0.047090753],[0.364,0.541410006,0.158813624],[0.376,0.541410006,0.158813624],[0.364,0.495132877,0.270536496],[0.376,0.495132877,0.270536496]],"wheel":[["rubber",-0.05,[0,1,2,3]],["rubber",-0.05,[1,4,5,2]],["rubber",-0.05,[4,6,7,5]],["rubber",-0.05,[6,8,9,7]],["rubber",-0.05,[8,10,11,9]],["rubber",-0.05,[10,12,13,11]],["rubber",-0.05,[12,14,15,13]],["rubber",-0.05,[14,16,17,15]],["rubber",-0.05,[16,18,19,17]],["rubber",-0.05,[18,20,21,19]],["rubber",-0.05,[20,22,23,21]],["rubber",-0.05,[22,24,25,23]],["rubber",-0.05,[24,26,27,25]],["rubber",-0.05,[26,0,3,27]],["rubber",0.21,[3,2,5,7,9,11,13,15,17,19,21,23,25,27]],["rubber",-0.55,[26,24,22,20,18,16,14,12,10,8,6,4,1,0]],["galv",0.25,[28,29,30,31]],["galv",0.25,[29,32,33,30]],["galv",0.25,[32,34,35,33]],["galv",0.25,[34,36,37,35]],["galv",0.25,[36,38,39,37]],["galv",0.25,[38,40,41,39]],["galv",0.25,[40,42,43,41]],["galv",0.25,[42,44,45,43]],["galv",0.25,[44,46,47,45]],["galv",0.25,[46,48,49,47]],["galv",0.25,[48,50,51,49]],["galv",0.25,[50,28,31,51]],["galv",0.51,[31,30,33,35,37,39,41,43,45,47,49,51]],["galv",-0.25,[50,48,46,44,42,40,38,36,34,32,29,28]],["trim",0.4,[52,53,54,55]],["trim",0.4,[53,56,57,54]],["trim",0.4,[56,58,59,57]],["trim",0.4,[58,60,61,59]],["trim",0.4,[60,62,63,61]],["trim",0.4,[62,64,65,63]],["trim",0.4,[64,66,67,65]],["trim",0.4,[66,52,55,67]],["trim",0.66,[55,54,57,59,61,63,65,67]],["trim",-0.1,[66,64,62,60,58,56,53,52]],["trim",0.45,[68,69,70,71]],["trim",0.45,[69,72,73,70]],["trim",0.45,[72,74,75,73]],["trim",0.45,[74,76,77,75]],["trim",0.45,[76,78,79,77]],["trim",0.45,[78,80,81,79]],["trim",0.45,[80,82,83,81]],["trim",0.45,[82,84,85,83]],["trim",0.45,[84,86,87,85]],["trim",0.45,[86,88,89,87]],["trim",0.45,[88,90,91,89]],["trim",0.45,[90,92,93,91]],["trim",0.45,[92,94,95,93]],["trim",0.45,[94,96,97,95]],["trim",0.45,[96,98,99,97]],["trim",0.45,[98,100,101,99]],["trim",0.45,[100,102,103,101]],["trim",0.45,[102,104,105,103]],["trim",0.45,[104,106,107,105]],["trim",0.45,[106,108,109,107]],["trim",0.45,[108,110,111,109]],["trim",0.45,[110,112,113,111]],["trim",0.45,[112,114,115,113]],["trim",0.45,[114,116,117,115]],["iron",-0.15,[118,119,120,121]],["iron",-0.15,[119,122,123,120]],["iron",-0.15,[122,124,125,123]],["iron",-0.15,[124,126,127,125]],["iron",-0.15,[126,128,129,127]],["iron",-0.15,[128,130,131,129]],["iron",-0.15,[130,132,133,131]],["iron",-0.15,[132,134,135,133]],["iron",-0.15,[134,136,137,135]],["iron",-0.15,[136,138,139,137]],["iron",-0.15,[138,140,141,139]],["iron",-0.15,[140,142,143,141]],["iron",-0.15,[142,144,145,143]],["iron",-0.15,[144,146,147,145]],["iron",-0.15,[146,148,149,147]],["iron",-0.15,[148,150,151,149]],["iron",-0.15,[150,152,153,151]],["iron",-0.15,[152,154,155,153]],["iron",-0.15,[154,156,157,155]],["iron",-0.15,[156,158,159,157]],["iron",-0.15,[158,160,161,159]],["iron",-0.15,[160,162,163,161]],["iron",-0.15,[162,164,165,163]],["iron",-0.15,[164,166,167,165]],["galv",0.32,[168,169,170,171]],["galv",0.32,[169,172,173,170]],["galv",0.32,[172,174,175,173]],["galv",0.32,[174,176,177,175]],["galv",0.32,[176,178,179,177]],["galv",0.32,[178,180,181,179]],["galv",0.32,[180,182,183,181]],["galv",0.32,[182,184,185,183]],["galv",0.32,[184,186,187,185]],["galv",0.32,[186,188,189,187]],["galv",0.32,[188,190,191,189]],["galv",0.32,[190,192,193,191]],["galv",0.32,[192,194,195,193]],["galv",0.32,[194,196,197,195]],["galv",0.32,[196,198,199,197]],["galv",0.32,[198,200,201,199]],["galv",0.32,[200,202,203,201]],["galv",0.32,[202,204,205,203]],["galv",0.32,[204,206,207,205]],["galv",0.32,[206,208,209,207]],["galv",0.32,[208,210,211,209]],["galv",0.32,[210,212,213,211]],["galv",0.32,[212,214,215,213]],["galv",0.32,[214,216,217,215]],["galv",0.95,[218,219,220,221,222,223,224,225,226,227,228,229,230,231,232,233]],["rubber",-0.7,[234,235,236,237]],["rubber",-0.7,[235,238,239,236]],["rubber",-0.7,[238,240,241,239]],["rubber",-0.7,[240,242,243,241]],["rubber",-0.7,[242,244,245,243]],["rubber",-0.7,[244,246,247,245]],["rubber",-0.7,[246,248,249,247]],["rubber",-0.7,[248,234,237,249]],["rubber",-0.44,[237,236,239,241,243,245,247,249]],["rubber",-1.2,[248,246,244,242,240,238,235,234]],["rubber",-0.7,[250,251,252,253]],["rubber",-0.7,[251,254,255,252]],["rubber",-0.7,[254,256,257,255]],["rubber",-0.7,[256,258,259,257]],["rubber",-0.7,[258,260,261,259]],["rubber",-0.7,[260,262,263,261]],["rubber",-0.7,[262,264,265,263]],["rubber",-0.7,[264,250,253,265]],["rubber",-0.44,[253,252,255,257,259,261,263,265]],["rubber",-1.2,[264,262,260,258,256,254,251,250]],["rubber",-0.7,[266,267,268,269]],["rubber",-0.7,[267,270,271,268]],["rubber",-0.7,[270,272,273,271]],["rubber",-0.7,[272,274,275,273]],["rubber",-0.7,[274,276,277,275]],["rubber",-0.7,[276,278,279,277]],["rubber",-0.7,[278,280,281,279]],["rubber",-0.7,[280,266,269,281]],["rubber",-0.44,[269,268,271,273,275,277,279,281]],["rubber",-1.2,[280,278,276,274,272,270,267,266]],["rubber",-0.7,[282,283,284,285]],["rubber",-0.7,[283,286,287,284]],["rubber",-0.7,[286,288,289,287]],["rubber",-0.7,[288,290,291,289]],["rubber",-0.7,[290,292,293,291]],["rubber",-0.7,[292,294,295,293]],["rubber",-0.7,[294,296,297,295]],["rubber",-0.7,[296,282,285,297]],["rubber",-0.44,[285,284,287,289,291,293,295,297]],["rubber",-1.2,[296,294,292,290,288,286,283,282]]]},
function utility({s,a,b,z,sides,box,bar,planks,move,hinge}){
  const h=s.sideHeight, gate=1.5
  planks(-a,a,z)
  for(const side of sides){
    const x=side*(b-.038)
    // Two removable boards on a drop hinge, held by end pins.
    move(side<0?'dropL':'dropR',{...hinge([x,0,z],side*65),axis:'y'},()=>{
      for(let i=0;i<2;i++)box(x,0,z+h*(i+.5)/2,.052,s.l-.115,h/2-.016,'wood',i?0:-.65)
      for(let i=-1;i<=1;i++)box(x+side*.035,i*(a-.12),z+h/2,.04,.095,h+.035,'paint')
      box(x,0,z+h,.074,s.l-.08,.045,'galv')
    })
  }
  box(0,a-.03,z+h/2,s.w,.065,h,'paint')
  move('gate',hinge([0,-a,z],90+Math.asin(z/gate)*180/Math.PI),()=>{
    for(let j=-6;j<=6;j++)box(j*(b-.06)/6,-a,z+gate/2,.036,.053,gate,'galv')
    for(const h of [0,.38,.75,1.12,gate])box(0,-a-.016,z+h,s.w,.063,.054,'paint')
  })
},
function raster(dir,cell,groups,night=false){
  const {W,H,pivot}=cell, pixels=new Uint8ClampedArray(4*W*H)
  const depth=new Float32Array(W*H).fill(Infinity)
  const t=-dir*Math.PI/4,c=Math.cos(t),s=Math.sin(t)
  const se=Math.sin(40*Math.PI/180),ce=Math.cos(40*Math.PI/180)
  for(const {faces,mats,offset=[0,0,0]} of groups){
    const ramps={}
    for(const [name,m] of Object.entries(mats))ramps[name]=m.ramp.map(v=>parseInt(v.slice(1),16))
    function project([x,y,z]){
      x+=offset[0]; y+=offset[1]; z+=offset[2]
      const u=x*c-y*s, v=x*s+y*c
      return [pivot.x+32*u,pivot.y-32*(v*se+z*ce),v*ce-z*se]
    }
    for(const f of faces){
      const P=f.v.map(project), A=P[0], B=P[1], C=P[2]
      const x=(B[0]-A[0])/32,y=(A[1]-B[1])/32,z=A[2]-B[2]
      const X=(C[0]-A[0])/32,Y=(A[1]-C[1])/32,Z=A[2]-C[2]
      const nx=y*Z-z*Y,ny=z*X-x*Z,nz=x*Y-y*X
      const normal=Math.hypot(nx,ny,nz)||1
      const key=(-.42*nx+.72*ny+.52*nz)/normal
      const ramp=ramps[f.mat], n=ramp.length-1
      const lamp=f.mat==='lensA'||f.mat==='lensR'
      let tone=Math.round((2.05+key*2.65+(f.b||0)+(mats[f.mat].off||0))*n/5)
      if(night)tone=lamp?n:tone-2
      const rgb=ramp[Math.min(n,Math.max(0,tone))]
      for(let i=2;i<P.length;i++){
        const p=P[i-1],q=P[i],dx=p[0]-A[0],dy=p[1]-A[1],ex=q[0]-A[0],ey=q[1]-A[1]
        const det=dx*ey-ex*dy
        if(Math.abs(det)<1e-8)continue
        const x0=Math.max(0,Math.floor(Math.min(A[0],p[0],q[0])))
        const x1=Math.min(W,Math.ceil(Math.max(A[0],p[0],q[0])))
        const y0=Math.max(0,Math.floor(Math.min(A[1],p[1],q[1])))
        const y1=Math.min(H,Math.ceil(Math.max(A[1],p[1],q[1])))
        for(let j=y0;j<y1;j++)for(let k=x0;k<x1;k++){
          const u=k+.5-A[0],v=j+.5-A[1],a=(u*ey-v*ex)/det,b=(v*dx-u*dy)/det
          if(a< -1e-8||b< -1e-8||a+b>1+1e-8)continue
          const d=A[2]+a*(p[2]-A[2])+b*(q[2]-A[2]),idx=j*W+k
          if(depth[idx]<d-1e-7)continue
          depth[idx]=d
          pixels[4*idx]=rgb>>16;pixels[4*idx+1]=(rgb>>8)&255
          pixels[4*idx+2]=rgb&255;pixels[4*idx+3]=255
        }
      }
    }
  }
  return pixels
});
