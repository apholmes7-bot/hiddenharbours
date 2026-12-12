const {boat}=require('./sources.cjs')
// Clip a hull triangle to the actual pad footprint. The least separation
// of two planes on the clipped polygon occurs at one of its vertices.
function minimum(faces,x0,x1,y0,y1,slope=0,base=0){
  let z=Infinity
  for(const {v} of faces){
    if(v.every(p=>p[0]<x0)||v.every(p=>p[0]>x1)||v.every(p=>p[1]<y0)||v.every(p=>p[1]>y1))continue
    for(let i=2;i<v.length;i++){
      let poly=[v[0],v[i-1],v[i]]
      for(const [axis,cut,sign] of [[0,x0,1],[0,x1,-1],[1,y0,1],[1,y1,-1]]){
        const out=[]
        for(let j=0;j<poly.length;j++){
          const p=poly[j],q=poly[(j+1)%poly.length]
          const d=(p[axis]-cut)*sign,e=(q[axis]-cut)*sign
          if(d>=0)out.push(p)
          if((d>=0)!==(e>=0))out.push(p.map((k,h)=>k+(q[h]-k)*d/(d-e)))
        }
        poly=out
      }
      for(const [x,y,h] of poly)z=Math.min(z,h-y*slope-base)
    }
  }
  return z
}
function fit(s){
  const hull=boat(s.boat), a=s.l/2
  const rests=[],roller=s.family==='roller'
  const keel=s.deck+.05, x0=s.family==='bunk'?.275:.48
  for(const side of [-1,1])for(const station of [-.7,-.28,.14,.49]){
    const x=x0*side,y=station*a,w=roller?.22:.14,l=roller?.14:s.l*.17
    let z=Infinity
    if(roller){
      for(let i=0;i<6;i++){
        const angle=Math.PI*i/6, next=angle+Math.PI/6
        const u=y-.07*Math.cos(angle),v=y-.07*Math.cos(next)
        const m=.07*(Math.sin(next)-Math.sin(angle))/(v-u)
        z=Math.min(z,minimum(hull.faces,x-w/2,x+w/2,u,v,m,.07*Math.sin(angle)-u*m))
      }
    } else z=minimum(hull.faces,x-w/2,x+w/2,y-l/2,y+l/2)
    if(!Number.isFinite(z))throw Error('Missed '+s.boat+' at '+y)
    rests.push({x,y,z:keel+z,w,l,roller})
  }
  return {kind:hull.kind,rig:hull.file,kg:hull.mass,origin:[0,0,keel],rests}
}
function cradle({s,a,b,box,bar,sides,part}){
  const u=s.under
  for(const side of sides){
    const x=side*(b-.06)
    // A pair of flared guides with white sleeves at the stern.
    bar([x,-a+.18,u],[x+side*.065,-a+.18,u+.79],.036,'galv')
    bar([x+side*.065,-a+.18,u+.76],[x+side*.065,-a+.18,u+1.12],.049,'trim')
    bar([x,-a+.18,u+.42],[x*.64,-a+.18,u],.027,'galv')
  }
  s.cradle.rests.forEach(({x,y,z,w,l,roller},i)=>{
    const h=roller?z:z-.093
    box(x*.5,y,u+.014,Math.abs(x)+.26,.1,.07,'galv')
    bar([x,y,u],[x,y,h],.047,'iron')
    if(roller){
      bar([x-.15,y,z],[x+.15,y,z],.022,'galv')
      part('support'+i,()=>bar([x-w/2,y,z],[x+w/2,y,z],.07,'rubber',12))
    }else{
      box(x,y,z-.068,w-.012,l-.02,.065,'wood')
      part('support'+i,()=>box(x,y,z-.018,w,l,.036,'rubber'))
    }
  })
  // Braced post, spool, crank and bow stop.
  const Y=a+.29,H=s.cradle.origin[2]+.46
  box(0,a+.49,u-.062,.123,1.22,.115,'galv')
  bar([0,a+.53,u-.07],[0,Y,H],.065,'paint')
  bar([0,a-.04,u-.05],[0,Y,H-.14],.045,'galv')
  bar([-.15,Y,H],[.15,Y,H],.104,'iron',12)
  bar([-.105,Y,H],[.105,Y,H],.113,'wood',12)
  bar([.17,Y,H],[.17,Y+.14,H+.115],.025,'galv')
  bar([.17,Y+.14,H+.115],[.29,Y+.14,H+.115],.031,'rubber')
  bar([-.095,Y-.105,H+.06],[.095,Y-.105,H+.06],.06,'rubber')
}
module.exports={fit,cradle,minimum}
