function wagon({s,a,b,z,box,planks,move,hinge,sides,bar}){
  const h=s.sideHeight
  planks(-a,a,z)
  for(const e of sides){
    const x=e*(b-.052)
    for(let j=0;j<5;j++){
      box(x,0,z+.11+j*.217,.064,s.l,.19,'wood',j%2?-.85:0)
      if(e===1)box(0,a-.043,z+.11+j*.217,s.w,.08,.19,'wood',j%2?-.85:0)
    }
    for(let i=-2;i<=2;i++)box(x+e*.044,i*(a-.078)/2,z+h/2,.055,.091,h,'paint')
    box(x,0,z+h,.102,s.l,.078,'paint')
    bar([x,a-.66,z+.06],[x,a-.058,z+h-.13],.036,'galv')
  }
  move('tailgate',hinge([0,-a,z],95),()=>{
    for(let j=0;j<5;j++)box(0,-a,z+.11+j*.217,s.w-.15,.07,.19,'wood',j%2?-.55:0)
    for(const e of sides)box(e*(b-.227),-a-.055,z+h/2,.11,.043,h,'paint')
    box(0,-a-.059,z+.5,.52,.044,.46,'galv')
    box(0,-a-.086,z+.55,.39,.066,.064,'iron')
  })
}
function tub({s,a,b,z,sides,box,bar,loft,move,hinge}){
  const h=s.sideHeight
  box(0,0,z-.056,s.w,s.l,.112,'paint')
  for(const e of sides){
    const x=e*(b-.046),y=a-.047
    const ring=(u,t)=>[[u-.04,-a,t],[u+.04,-a,t],[u+.04,a,t],[u-.04,a,t]]
    loft(ring(x,z),ring(x+.067*e,z+h),'paint')
    bar([x+.067*e,-a,z+h],[x+.067*e,a,z+h],.041,'iron')
    for(const k of [-1,0,1]){
      bar([x+e*.035,k*(a-.104),z],[x+e*.1,k*(a-.104),z+h],.031,'galv')
    }
    box(e*(b-.165),y,z+h+.067,.17,.05,.133,'iron')
  }
  box(0,a-.042,z+h/2,s.w,.078,h,'paint')
  move('tailgate',hinge([0,-a,z],103),()=>{
    box(0,-a,z+h/2,s.w-.15,.065,h,'paint')
    box(0,-a-.057,z+h-.068,.26,.076,.064,'iron')
    for(const e of sides)box(e*(b-.19),-a-.054,z+h/2,.058,.045,h,'galv')
  })
}
module.exports={wagon,tub}
