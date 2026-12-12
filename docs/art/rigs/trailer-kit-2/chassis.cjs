// write.cjs embeds this function verbatim. The vehicle host evaluates a single
// script in an empty isolate, including when it probes the second body.
function chassis(specs, palette, bodywork, raster) {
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
}
module.exports=chassis
