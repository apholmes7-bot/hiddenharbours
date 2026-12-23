// 2.44 m freight bodies, 0.90 m set. Keep all the nose furniture
// inside the swept radius of the tractor's 1.52 m clear circle.
function van({s,a,b,z,sides,box,bar,move,hinge,light,planks,part}){
  const h=s.clear+.085, top=z+h, curtain=s.family==='curtain', cold=s.family==='reefer'
  planks(-a,a,z,true)
  part('shell',()=>{
    box(0,a-.035,z+h/2,s.w,.07,h,'paint')
    for(let i=-5;i<=5;i++)box(i*.205,a+.007,z+h/2,.058,.026,h-.14,'galv')
    for(const e of sides){
      const x=e*(b-.038)
      box(x,0,z+h/2,.052,s.l-.06,h,'paint')
      const n=Math.ceil(s.l/(curtain?.51:1.18))
      for(let j=0;j<n;j++){
        const y=(j+.5)*s.l/n-a
        if(curtain){
          box(x+e*.028,y,z+h/2,.022,.16,h-.12,'paint',j%2?-1:-.65)
          box(x+e*.047,y,z+.32,.023,.053,.61,'iron')
          box(x+e*.056,y,z+.31,.024,.105,.104,'galv')
        }else{
          box(x+e*.031,y,z+h/2,.025,.042,h-.08,'galv')
        }
      }
      if(!curtain)box(x+e*.037,0,z+.45,.024,s.l-.1,.22,'panel')
      for(const y of [a-.05,-a+.05])box(x,y,z+h/2,.076,.1,h,'trim')
      box(x,0,top-.035,.076,s.l,.115,'galv')
      box(x,0,z+.064,.076,s.l,.13,'galv')
      light(e*1.06,-a-.019,top-.079,'lensR')
    }
    box(0,-a+.037,top-.04,s.w,.085,.083,'iron')
    for(const x of [-.96,0,.96]) light(x,a+.019,top-.085,'lensA',true)
  })
  part('roof',()=>{
    box(0,0,top,2*b-.06,s.l,.068,'trim')
    for(let y=-a+.46;y<a;y+=1.1)box(0,y,top+.04,2*b-.105,.044,.023,'galv')
  })
  for(const e of sides){
    const x=e*(b-.048),y=-a+.018
    move(e<0?'barnL':'barnR',hinge([x,y,z],e*255,'z'),()=>{
      box(x/2,y,z+s.clear/2,Math.abs(x)-.019,.062,s.clear-.025,'paint')
      for(const i of [.07,.91])box(x*i,y-.04,z+s.clear/2,.05,.042,s.clear-.06,'trim')
      for(const i of [.24,.68]){
        bar([x*i,y-.067,z+.042],[x*i,y-.067,top-.13],.026,'galv')
        box(x*i,y-.094,z+.81,.239,.045,.053,'iron')
      }
      for(const height of [.18,.85,1.56,2.33])box(x*.89,y-.066,z+height,.255,.055,.082,'galv')
    })
  }
  if(cold){
    // Projecting compressor, condenser grille and return air slots.
    box(0,a+.144,top-.905,1.22,.288,1.48,'trim')
    box(0,a+.305,top-.71,1.03,.042,.85,'iron')
    for(let i=0;i<7;i++)box(0,a+.334,top-.37-i*.119,.97,.032,.048,'galv')
    box(0,a+.309,top-1.34,.91,.053,.145,'panel')
    for(const x of [-.38,.38])bar([x,a+.12,top-1.59],[x,a+.12,z+.38],.042,'galv')
    box(0,a+.105,z+.24,.91,.21,.48,'iron')
  }
}
function deck({s,a,b,z,sides,box,bar,planks,part}){
  const step=s.step||0, front=step?1.32:z, fish=s.family==='live_fish'
  planks(-a,a-step,z)
  if(step){
    planks(a-step,a,front)
    box(0,a-step+.035,(front+z)/2,s.w,.074,front-z,'paint')
  }
  for(const e of sides){
    for(let y=-a+.24;y<a-step;y+=1.02){
      box(e*(b-.034),y,z-.04,.073,.155,.187,'galv')
      box(e*(b-.034),y,z+.058,.046,.104,.012,'iron')
      if(fish)box(e*(b-.047),y,z+.32,.065,.065,.67,'paint')
    }
    if(fish){
      box(e*(b-.042),0,z+.63,.075,s.l,.064,'galv')
      box(e*(b-.042),0,z+.19,.075,s.l,.093,'paint')
    }
    box(e*(b-.051),a-.064,front+.65,.1,.095,1.32,'paint')
    for(let y=-a+.8;y<a-step;y+=2.16){
      bar([e*(b-.205),y,z-.185],[e*b,y,z-.185],.086,'iron')
      bar([e*(b-.13),y,z-.185],[e*(b-.05),y,z-.185],.103,'panel')
    }
  }
  for(let i=0;i<5;i++)box(0,a-.064,front+.15+i*.26,s.w-.122,.078,.163,fish?'galv':'wood',i%2?-.4:0)
  if(fish){
    // Behind the headboard: the circulation manifold, two screened returns.
    for(const x of [-.73,.73]){
      bar([x,a+.097,front+.08],[x,a+.097,front+1.04],.076,'teal')
      bar([x,a,front+1.04],[x,a+.19,front+1.04],.123,'iron')
    }
    bar([-.73,a+.097,front+.22],[.73,a+.097,front+.22],.058,'galv')
    box(0,a+.117,front+.68,.63,.19,.62,'panel')
    for(let i=0;i<4;i++)box(0,a+.22,front+.52+i*.107,.54,.026,.048,'iron')
  }
}
module.exports={van,deck}
