// Light road bodies. Positive rotation around +x lays an upright gate aft.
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
}
function hauler({s,a,b,z,sides,box,planks,move,hinge}){
  planks(-a,a,z)
  for(const side of sides){
    const x=side*.735
    box(x,0,z-.007,.49,s.l,.014,'galv')
    box(x,a-.09,z+.08,.51,.12,.16,'paint')
    // Fold-up ladder ramps with locking heel bars.
    const len=1.94
    move(side<0?'rampL':'rampR',hinge([x,-a,z],90+Math.asin(z/len)*180/Math.PI),()=>{
      for(const k of sides)box(x+k*.21,-a,z+len/2,.06,.088,len,'paint')
      for(let i=0;i<11;i++)box(x,-a,z+.055+i*.18,.42,.066,.07,'galv')
    })
    for(let y=-a+.28;y<a;y+=.82)box(side*(b-.032),y,z+.035,.058,.19,.07,'iron')
  }
}
function enclosed({s,a,b,z,sides,part,box,light,planks,move,hinge}){
  const h=s.clear+.08
  planks(-a,a,z)
  part('shell',()=>{
    box(0,a-.033,z+h/2,s.w,.066,h,'paint')
    box(-b+.027,0,z+h/2,.054,s.l,h,'paint')
    box(b-.027,-.64,z+h/2,.054,s.l-1.28,h,'paint')
    box(b-.027,a-.155,z+h/2,.054,.31,h,'paint')
    box(b-.027,a-.78,z+h-.094,.054,.96,.188,'paint')
    for(const e of sides){
      for(const y of [a-.045,-a+.045])box(e*(b-.036),y,z+h/2,.078,.095,h,'galv')
      box(e*b,0,z+.22,.022,s.l,.18,'panel')
      light(e*(b-.12),-a-.024,z+h-.12,'lensR')
    }
  })
  part('roof',()=>{
    box(0,0,z+h,s.w,s.l,.082,'trim')
    for(const e of sides)box(e*(b-.05),0,z+h+.04,.085,s.l,.06,'galv')
    box(0,.2,z+h+.089,.52,.51,.102,'galv')
    box(0,.2,z+h+.145,.45,.44,.034,'trim')
  })
  move('sideDoor',hinge([b,a-.31,z],109,'z'),()=>{
    box(b,a-.791,z+(h-.19)/2,.065,.957,h-.19,'panel')
    box(b+.042,a-1.14,z+.85,.052,.086,.21,'iron')
    for(const y of [a-.32,a-1.25])box(b+.035,y,z+(h-.19)/2,.05,.046,h-.17,'galv')
  })
  move('ramp',hinge([0,-a,z],90+Math.asin(z/s.clear)*180/Math.PI),()=>{
    box(0,-a,z+s.clear/2,s.w-.16,.082,s.clear,'paint')
    for(let i=0;i<9;i++) box(0,-a+.05,z+.12+i*s.clear/9,s.w-.22,.02,.048,'galv')
    for(const e of sides)box(e*(b-.17),-a-.067,z+s.clear/2,.053,.055,s.clear-.14,'galv')
    box(0,-a-.05,z+s.clear-.24,.55,.034,.095,'iron')
  })
}
function dump({s,a,b,z,sides,box,bar,move,hinge}){
  const h=s.sideHeight
  for(const e of sides)bar([e*(b-.14),-a+.07,z-.08],[e*b,-a+.07,z-.08],.082,'galv')
  // Chassis-mounted sill gate. Fully drop it before raising the box.
  move('tailgate',hinge([0,-a-.055,z],108),()=>{
    box(0,-a-.055,z+h/2,s.w-.08,.07,h,'paint')
    for(const e of sides)box(e*(b-.16),-a-.106,z+h/2,.092,.049,h,'galv')
    box(0,-a-.1,z+h-.055,s.w-.07,.067,.11,'panel')
  })
  move('tip',hinge([0,-a+.07,z-.08],42),()=>{
    box(0,0,z-.064,s.w,s.l,.128,'iron')
    for(const e of sides){
      box(e*(b-.05),0,z+h/2,.06,s.l,h,'paint')
      if(e===1)box(0,a-.04,z+h/2,s.w-.08,.07,h,'paint')
      box(e*(b-.042),0,z+h,.115,s.l,.085,'galv')
      for(let i=0;i<=4;i++)box(e*b,(a-.095)*(i/2-1),z+h/2,.076,.092,h,'panel')
    }
    box(0,a-.05,z+h+.08,s.w,.078,.185,'paint')
    box(0,a,z+h+.185,s.w,.31,.055,'iron')
  })
}
function trap({s,a,b,z,sides,box,bar,planks,part}){
  planks(-a,a,z)
  const H=s.clear+.035
  part('potRack',()=>{
    // Fixed stakes, side rails and headboard clear the five-tier envelope.
    for(const side of sides){
      const x=side*(b-.04)
      for(let y=-a+.16;y<a;y+=.72){
        box(x,y,z-.01,.091,.16,.18,'galv')
        box(x,y,z+.085,.055,.105,.012,'iron')
      }
      const bays=s.axles.length===1?3:4
      for(let j=0;j<=bays;j++){
        const y=(a-.065)*(2*j/bays-1)
        box(x,y,z+H/2,.072,.072,H,'paint')
        box(x,y,z+.18,.08,.092,.3,'galv')
        box(x,y,z+H,.08,.086,.066,'galv')
      }
      for(const h of [.29,1.18,H])box(x,0,z+h,.058,s.l-.074,.064,'paint')
      bar([x,a-.06,z+H-.09],[x,a-.96,z+.26],.026)
    }
    for(let i=0;i<9;i++)box(0,a-.046,z+(i+.5)*H/9,s.w,.067,.176,'wood',i%2?-.55:0)
    for(const x of [-.52,.52])box(x,a-.035,z+H/2,.065,.064,H,'paint')
    box(0,a-.04,z+H,s.w,.085,.076,'paint')
  })
}
module.exports={utility,hauler,enclosed,dump,trap}
