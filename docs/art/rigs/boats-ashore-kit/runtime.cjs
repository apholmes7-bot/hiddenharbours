// Serialized into the standalone browser and mesh entry point by make.cjs.
module.exports=function yard(BODIES,MATS,raster){
  const order=['N','NE','E','SE','S','SW','W','NW'],list=Object.keys(BODIES)
  const cellOf=(key=list[0])=>BODIES[key].cell
  function resolve(o={}){
    const body=o.body||list[0]
    return {...o,body,s:BODIES[body]}
  }
  function assembly(o={}){
    const {s}=resolve(o),faces=[],axes=s.axes
    const parts=s.parts.slice()
    if(s.cable){
      const {from,to,paidOutPerUnit}=s.cable
      const end=[to[0],to[1]-paidOutPerUnit*Math.min(1,Math.max(0,o.travel||0)),to[2]]
      parts.push(['rubber','payout','bar',from,end,.028,6])
    }
    for(const [mat,part,kind,...args] of parts){
      if(o.frameOnly&&part==='cloth')continue
      const law=axes[part], t=law?Math.max(0,Math.min(1,o[part]??law.rest)):0
      const shift=law?law.delta.map(x=>x*t):[0,0,0]
      const face=v=>faces.push({v:v.map(p=>p.map((x,i)=>x+shift[i])),mat:o.weather?({teal:'rust',wood:'grey'}[mat]||mat):mat,b:0,db:0,part,axis:law?part:null})
      if(kind==='face'){face(args);continue}
      if(kind==='box'){
        const [x,y,z,w,l,h,slope]=args
        const ring=t=>[[-1,-1],[1,-1],[1,1],[-1,1]].map(([i,j])=>[x+i*w/2,y+j*l/2,z+t*h/2+i*w/2*slope])
        const a=ring(-1),b=ring(1)
        face(b);face([...a].reverse())
        a.forEach((p,i)=>{let j=(i+1)%4;face([p,a[j],b[j],b[i]])})
        continue
      }
      const [a,b,r,n]=args
      const unit=v=>v.map(x=>x/Math.hypot(...v))
      const cross=([x,y,z],[u,v,w])=>[y*w-z*v,z*u-x*w,x*v-y*u]
      const d=unit(b.map((x,i)=>x-a[i])),u=unit(cross(d,Math.abs(d[2])>.98?[0,1,0]:[0,0,1])),v=cross(d,u)
      const ring=p=>Array.from({length:n},(_,i)=>p.map((x,j)=>x+r*(u[j]*Math.cos(i*2*Math.PI/n)+v[j]*Math.sin(i*2*Math.PI/n))))
      const A=ring(a),B=ring(b)
      face(B);face([...A].reverse())
      A.forEach((p,i)=>{const j=(i+1)%n;face([p,A[j],B[j],B[i]])})
    }
    return {faces,axes}
  }
  const build=o=>assembly(o).faces
  function project(dir,[x,y,z],o={}){
    const a=-dir*Math.PI/4,e=40*Math.PI/180,p=cellOf(typeof o==="string"?o:o.body).pivot
    return {x:p.x+32*(x*Math.cos(a)-y*Math.sin(a)),y:p.y-32*((x*Math.sin(a)+y*Math.cos(a))*Math.sin(e)+z*Math.cos(e)),m:[x,y,z]}
  }
  function anchors(dir,o={}){
    return Object.fromEntries(Object.entries(resolve(o).s.points).map(([k,m])=>[k,project(dir,m,o)]))
  }
  return {...cellOf(),KEY:"#1a1c22",PX:32,DIRS:8,order,KEYLINE_DEFAULT:false,GAIN:3.1,BIAS:2.55,
    LN:[-.4275044441062873,.732864761325064,.5292912165125462],BAYER:[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(row=>row.map(x=>(x+.5)/16)),
    F:build(),MATS,BODIES,BODY:BODIES[list[0]],list:()=>list,cellOf,cellFor:cellOf,pivotFor:body=>cellOf(body).pivot,
    resolve,assembly,build,mesh:build,anchors,project,makeMats:()=>MATS,
    render:(dir,o={})=>raster(dir,cellOf(o.body),[{faces:build(o),mats:MATS}])}
}
