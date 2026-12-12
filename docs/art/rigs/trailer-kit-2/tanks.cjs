// The shell is opaque in service. 'fill' reads the protected level gauge.
// On proof plates remove the near half for a true section through the liquid.
module.exports=function tank({s,a,b,z,sides,o,box,bar,loft,emit,part,planks,light}){
  const R=s.R,H=z+R+.1,L=a-.41
  planks(-a,a,z,true)
  const ring=(y,r)=>Array.from({length:24},(_,i)=>{
    const t=-i*Math.PI/12
    return [r*Math.cos(t),y,H+r*Math.sin(t)]
  })
  part('tank',()=>{
    const sections=[[-L-.19,.74],[-L-.12,.92],[-L,1],[L,1],[L+.12,.92],[L+.19,.74]]
    for(let i=1;i<sections.length;i++){
      const [u,ru]=sections[i-1], [v,rv]=sections[i]
      const A=ring(u,R*ru),B=ring(v,R*rv)
      if(o.section){
        for(let j=0;j<12;j++)emit([A[j],A[(j+1)%24],B[(j+1)%24],B[j]],'galv')
      }else loft(A,B,'galv',0,false)
      if(i===1)emit((o.section?A.slice(0,13):A).slice().reverse(),'paint')
      if(i===5)emit(o.section?B.slice(0,13):B,'paint')
    }
    for(const t of s.semi?[-.81,-.32,.32,.81]:[-.65,.65]){
      box(0,t*L,z+.175,1.44*R,.16,.35,'iron')
      if(!o.section)loft(ring(t*L-.047,R+.03),ring(t*L+.047,R+.03),'paint',0,false)
    }
    for(const e of sides){
      box(e*(R+.006),0,H,.046,L*1.98,R*.28,'panel')
      bar([e*(R+.04),-L,z+.23],[e*(R+.04),L,z+.23],.058,'galv')
    }
    if(!o.section)for(const t of s.semi?[-.61,0,.61]:[0]){
      bar([0,L*t,H+R-.025],[0,L*t,H+R+.105],.23,'iron',12)
      bar([0,L*t,H+R+.1],[0,L*t,H+R+.16],.26,'paint',12)
      box(0,L*t,H+R+.184,.33,.055,.053,'galv')
    }
    // Rear ladder, hose reel, drain and stop valve
    const y=-L-.24
    for(const x of [-.52,-.18])bar([x*R,y,z+.09],[x*R,y,H+R+.13],.028)
    for(let h=z+.24;h<H+R+.135;h+=.25)bar([-.52*R,y,h],[-.18*R,y,h],.024)
    bar([.3*R,y-.125,z+.33],[.3*R,y+.22,z+.33],.083,'iron')
    box(.3*R,y,z+.445,.25,.046,.048,'lensR')
    box(.42*R,y,H,.124,.065,1.22*R,'iron')
    const f=Math.max(0,Math.min(1,o.fill||0))
    for(let i=0;i<8;i++)
      box(.42*R,y-.041,H+R*((i+.5)*.145-.58),.071,.035,.135*R,i<Math.round(f*8)?'cream':'iron')
    if(o.section){
      // Diagram at the equator. The coloured length reads the fraction of rated volume.
      box(0,0,H,1.78*R,2*L,.02,'iron')
      if(f)box(0,(f-1)*L,H+.018,1.68*R,2*L*f,.022,'teal')
      for(const j of [-.5,0,.5])box(0,L*j,H+.035,1.72*R,.04,.015,'galv')
    }
    if(s.semi&&!o.section){
      box(-.3,0,H+R,.4,2*L,.035,'galv')
      for(let y=-L;y<=L;y+=1.32)bar([-.46,y,H+R],[-.46,y,H+R+.3],.023)
      bar([-.46,-L,H+R+.3],[-.46,L,H+R+.3],.026)
    }
  })
}
