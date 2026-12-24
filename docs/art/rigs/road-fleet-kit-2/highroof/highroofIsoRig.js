// Shared metric construction. Each stand-alone rig in this kit inlines this file.
(function(root){
'use strict';
const model={
  key:'creek_highroof',label:'High-roof work van',job:'chandler',reference:'VanIso',
  nose:3,tail:-3.04,width:2.18,height:2.76,cabTop:2.41,cabBack:.391,cabW:1.01,
  axF:2.2,axR:-1.76,wheelR:.36,frontWX:.82,rearWX:.82,van:true,light:true,
  tf:.08,tr:.10,tireW:.24,lock:24,floor:.52,support:.549,deckZ:.55,shellTop:2.76,
  mass:2740,payload:1460,tow:2200,floorType:'box',cover:'enclosed',
  variants:[{id:'crew',match:true,crew:true},{id:'ladder',rack:true,height:2.988,mass:2810,payload:1390},
    {id:'cold',cold:true,height:3.091,mass:2980,payload:1220,cover:'refrigerated'}]
};
function coachwork(ctx){
  vanShell(ctx);
  const {g,box,bevel,facts}=ctx;
  bevel('paint',-.984,.984,g.cabBack,1.34,2.389,2.721,.108);
  bevel('paint',-.918,.918,g.cabBack,1.289,2.72,2.76,.093);
  if(g.cold)facts.extra={chiller:{modules:1}};
}
function roofGear({g,box,bevel,rod,bar},a,b,w,Z){
  if(g.rack){
    for(const t of [-1,1]){
      for(const y of [a+.14,b-.057,b+1.17])bar('iron',[t*.813,y,Z-.112],[t*.813,y,2.988],.044);
      bar('steel',[t*.806,a+.016,2.938],[t*.806,b+1.32,2.938],.063);
    }
    for(let y=a+.14;y<b+1.25;y+=.846)bar('steel',[-.866,y,2.914],[.866,y,2.914],.066);
  }else{
    bevel('steel',-.735,.735,b-.618,b+.496,Z,2.889,.083);
    bevel('enamel',-.781,.781,b-.657,b+.535,2.871,3.062,.123);
    for(const x of [-.369,.369]){
      rod('iron',[x,b-.026,3.05],[x,b-.026,3.091],.277,12);
      rod('steel',[x,b-.026,3.09],[x,b-.026,3.091],.128,10);
    }
    for(let i=0;i<3;i++)box('iron',-.564,.564,b+.531,b+.555,2.891+i*.049,2.922+i*.049);
  }
}

function vanShell({g,box,bevel,rod,bar,lamp,hinge,slide,signs,opening,cargo,facts,fender}){
  const a=g.tail+.19,b=g.cabBack+.017,z=g.deckZ,Z=g.shellTop||g.height,w=g.cabW;
  const y=g.axR,half=g.wheelR+.16,high=2*g.wheelR+g.tr+.241;
  const A=y+half+.036,B=b-.04,h=Z-.141;
  box('iron',-.595,.595,a,b,z-.09,z);
  fender(y,g.width/2,high);
  for(const t of [-1,1]){
    const x=t*w;
    for(const [lo,hi] of [[a,y-half],[y+half,b]])
      box('paint',t*.58,x,lo,hi,z-.115,z);
    box('iron',t*.573,t*.616,y-half,y+half,z-.058,high);
    box('paint',t*.58,x,y-half,y+half,high-.065,high);
    box('paint',t*(w-.055),x,a,a+.087,z,h);
    const wall=(lo,hi,base,glass)=>{
      box('paint',t*(w-.057),x,lo,hi,base,h-.69);
      if(glass){
        box('glass',t*(w-.047),x,lo,hi,h-.69,h-.13);
        for(const p of [lo,hi-.075])box('paint',x,x+t*.014,p,p+.075,h-.7,h-.12);
      }else box('paint',t*(w-.057),x,lo,hi,h-.69,h-.13);
      box('paint',t*(w-.057),x,lo,hi,h-.13,h);
      box('trim',x,x+t*.014,lo,hi,high+.015,high+.097);
    };
    wall(a+.081,y-half,z,g.crew);
    wall(y-half,y+half,high,g.crew);
    wall(y+half,A,z,false);
    if(t<0)wall(A,b,z,g.crew);
    else{
      wall(B,b,z,false);
      slide('slide',[.152,A-B-.04,0],()=>{
        wall(A+.008,B-.006,z,g.crew||g.glass);
        box('iron',x,x+.052,B-.33,B-.106,h-.873,h-.793);
      });
      for(const H of [z-.076,h+.016])box('steel',x,x+.059,2*A-B,B,H,H+.042);
    }
    box('paint',x,t*(w-.089),a,b,h,Z-.096);
    lamp('tail',t*(w-.049),a-.032,z+.45,.091,.06,.47);
    lamp('amber',t*(w-.049),a-.032,z+.763,.091,.06,.123);
    const hw=w-.105;
    hinge('barn'+(t<0?'L':'R'),'z',[t*hw,a-.04,z],t*104,()=>{
      box('paint',t*.01,t*hw,a-.054,a,z,h);
      if(g.glass||g.crew)box('glass',t*.074,t*(hw-.076),a-.074,a-.053,h-.711,h-.134);
      box('iron',t*.05,t*.234,a-.097,a-.06,z+.488,z+.565);
      for(const H of [z+.18,h-.21])box('steel',t*(hw-.075),t*(hw+.063),a-.077,a-.048,H,H+.062);
    });
  }
  bevel('paint',-w,w,a-.052,b+.075,h,Z-.074,.066);
  bevel('paint',.07-w,w-.07,a,b+.074,Z-.074,Z-.026,.127);
  for(const x of [-.6,-.3,0,.3,.6])box('paint',x-.036,x+.036,a+.21,b-.07,Z-.03,Z,-.61);
  const end=g.crew?b-.855:b-.049;
  if(g.crew){
    box('iron',-.82,.82,end,end+.47,z+.24,z+.43);
    box('rubber',-.82,.82,end,end+.113,z+.42,z+1.08);
  }
  if(g.rack||g.cold)roofGear({g,box,bevel,rod,bar},a,b,w,Z);
  opening('barn','tail',2*(w-.105),z,h);
  Object.assign(facts.openings[0],{kind:'rear_doors',state:['barnL','barnR']});
  opening('slide','curb',B-A-.014,z,h);
  facts.openings[1].y=(A+B)/2;
  signs(w+.021,a+.13,Math.min(A-.09,a+1.46),high+.139,.303);
  cargo(w-.057,a+.025,end,z,h-z);
  const p=facts.cargo.floor.polygon;
  const X=w-.057,cut=.573;
  p.splice(2,0,[X,y-half],[cut,y-half],[cut,y+half],[X,y+half]);
  p.push([-X,y+half],[-cut,y+half],[-cut,y-half],[-X,y-half]);
  facts.cargo.throat=cut*2;
}


const PX=32, W=480, H=416, pivot={x:240,y:246}, defaultElev=40;
const order=['N','NE','E','SE','S','SW','W','NW'], rad=Math.PI/180;
const KEY='#1a1c22', GAIN=2.65, BIAS=2.35, LN=[-.42,.72,.52].map(x=>x/Math.hypot(.42,.72,.52));
const BAYER=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(row=>row.map(n=>(n+.5)/16));
// Cabover fleet paint keys, harbour metal, lens and window ramps.
const BODY={
  white:['#8c928c','#a6aaa2','#bfc2b9','#d5d8cf','#e7e9e0','#f3f4ec'],
  red:['#4a130f','#671b14','#88271c','#a33124','#bd4230','#d25a42'],
  blue:['#33454a','#43585d','#556d72','#6a848a','#849ea3','#a3b9bd'],
  greyShingle:['#4c463f','#5d564c','#6f665a','#82786a','#968b7b','#a99d8c']
};
const companies={
  fish:['East Point Landings','white','teal'], chandler:['Creek Chandlery','blue','gold'],
  fuel:['Ironbound Oils','red','cream'], supply:['Banks Island Supply','sage','cream'],
  movers:['Cove & Strait Removals','cream','red']
};
const extra={
  sage:['#3a4636','#4a5843','#5c6b52','#718063','#889777','#a1ae90'],
  cream:['#8a6f3c','#a6884b','#c2a35f','#d8bd7c','#e9d59d','#f5e7c1'],
  teal:['#123a3a','#1b4d4b','#26635e','#357b73','#4d968b','#6cb1a4'],
  gold:['#5e4a12','#7c6119','#987a26','#b39440','#c8ab5e','#dbc182']
};
const [company,base,accent]=companies[model.job], livery=model.job;
BODY[livery]=BODY[base]||extra[base];
function makeMats(s){
  const paint=BODY[s.paint], trim=s.paint===livery?(BODY[accent]||extra[accent]):paint;
  const m={
    paint, trim, enamel:BODY.white, redPaint:BODY.red,
    iron:['#111216','#1c1e23','#2a2d33','#3a3e46','#4d525a','#636970'],
    rubber:['#121417','#191c20','#22262b','#2c3137','#383e45','#464d55'],
    steel:['#565b5f','#6d7276','#868b8f','#a0a5a8','#bbbfc1','#d6d9da'],
    bright:['#27343c','#465862','#788e97','#a6bac0','#d5e1df','#f2f4e9'],
    glass:s.night?['#141d2b','#1d2a3d','#2a3c53','#3d5570','#6b7f9c','#95a8c0']:
      ['#1b262b','#243238','#2f4149','#3d545c','#5d7b82','#96b6ba'],
    wood:['#241A14','#5A4632','#8A6F4E','#B49A74','#D8C39A','#D8C39A'],
    head:s.night?Array(6).fill('#fdf0b6'):['#27343c','#465862','#788e97','#a6bac0','#d5e1df','#f2f4e9'],
    tail:s.night||s.brake?Array(6).fill('#e4573f'):['#3a0c0a','#5a120e','#7d1c14','#a52a1d','#c93c2a','#e4573f'],
    amber:s.night?Array(6).fill('#E8B23A'):['#4a2c07','#6d420b','#8f5a12','#b0771f','#cc9633','#e5b455']
  };
  const out={};
  for(const k in m)out[k]={ramp:m[k],off:s.night&&!['head','amber','tail'].includes(k)?-2:0,dith:0};
  return out;
}
const clamp=(v,lo=-1,hi=1)=>Math.max(lo,Math.min(hi,v||0));
const sides=[-1,1], side=s=>s<0?'L':'R';
const add=(p,q)=>p.map((n,i)=>n+q[i]), sub=(p,q)=>p.map((n,i)=>n-q[i]), scale=(p,s)=>p.map(n=>n*s);
const cross=([a,b,c],[x,y,z])=>[b*z-c*y,c*x-a*z,a*y-b*x], unit=p=>scale(p,1/Math.hypot(...p));
function rotate(p,axis,q,a){
  if(!a)return p;
  const i=axis==='x'?1:axis==='y'?2:0, j=(i+1)%3;
  const x=p[i]-q[i],y=p[j]-q[j],out=p.slice();
  out[i]=q[i]+x*Math.cos(a)-y*Math.sin(a);
  out[j]=q[j]+x*Math.sin(a)+y*Math.cos(a);
  return out;
}
function spec(id){
  const v=model.variants.find(v=>v.id===(id||model.variants[0].id));
  if(!v)throw Error('Unknown variant '+id);
  const g=Object.assign({tireW:.25,dualXi:.64,dualXo:.92,rearWX:.84,lock:32,
    cabW:1.02,floor:.78,tf:.09,tr:.11,tow:0},model,v);
  g.wheelbase=g.axF-g.axR;
  g.loa=g.nose-g.tail;
  g.rears=g.tandem?[g.axR+.6,g.axR-.6]:[g.axR];
  if(g.tandem)[g.tandA,g.tandB]=g.rears;
  g.wheels=2+g.rears.length*(g.dual?4:2);
  return g;
}
function angles(v,g=G){
  const inner=Math.abs(v)*g.lock,outer=Math.atan2(1,1/Math.tan(inner*rad)+2*g.frontWX/g.wheelbase)/rad;
  return v>0?{L:inner,R:outer}:{L:-outer,R:-inner};
}
function resolve(o={}){
  const g=spec(o.variant);
  const s=Object.assign({paint:g.job,roll:0,weather:0},o,{g,variant:g.id,steer:clamp(o.steer),susF:clamp(o.susF),susR:clamp(o.susR)});
  if(!BODY[s.paint])throw Error('Unknown scheme '+s.paint);
  return s;
}
function assemble(s){
  const g=s.g,F=[],axes=[],lamps=[],lettering=[],wheels=[],doors=[],openings=[];
  const {axF,axR,nose,tail,wheelR:r,cabW:c,cabBack:back,cabTop:roof,floor}=g;
  const bump=tail+.14, w=g.width/2, arch=r+.115, cowl=axF-arch-.07;
  const belt=floor+(g.light?.77:.86), top=roof-.14;
  const seat=[-c*.53,cowl-.81,floor+.39], way=[-c-.62,seat[1],0];
  const hitch=g.tandem?[0,-2.3,1.18]:[0,tail+.053,g.van?.52:.55], latch=[0,nose-.17,belt-.14];
  const facts={axes,lamps,lettering,wheels,doors,openings,seat,way,hitch,latch,cowl};
  let group='body';
  function face(mat,v,b=0){F.push({mat,v,b,db:0,group});}
  // Join parallel, counter-clockwise sections. End caps are convex.
  function loft(mat,rings,b=0,caps=true){
    if(caps)face(mat,rings[0].slice().reverse(),b);
    for(let k=1;k<rings.length;k++){
      const a=rings[k-1], d=rings[k];
      for(let i=0;i<a.length;i++){
        const j=(i+1)%a.length;
        face(mat,[a[i],a[j],d[j],d[i]],b);
      }
    }
    if(caps)face(mat,rings[rings.length-1],b);
  }
  function box(mat,x,X,y,Y,z,Z,b=0){
    if(x>X)[x,X]=[X,x];
    if(y>Y)[y,Y]=[Y,y];
    if(z>Z)[z,Z]=[Z,z];
    loft(mat,[z,Z].map(h=>[[x,y,h],[X,y,h],[X,Y,h],[x,Y,h]]),b);
  }
  function bevel(mat,x,X,y,Y,z,Z,d,b=0){
    loft(mat,[z,Z].map(h=>[[x+d,y,h],[X-d,y,h],[X,y+d,h],[X,Y-d,h],[X-d,Y,h],[x+d,Y,h],[x,Y-d,h],[x,y+d,h]]),b);
  }
  function rod(mat,a,b,r,n=10,tone=0){
    const d=unit(sub(b,a)),u=unit(cross(d,Math.abs(d[2])>.95?[0,1,0]:[0,0,1])),v=cross(d,u);
    const ring=Array.from({length:n},(_,i)=>{
      const t=(i+(n===4?.5:0))*2*Math.PI/n;
      return add(scale(u,r*Math.cos(t)),scale(v,r*Math.sin(t)));
    });
    loft(mat,[a,b].map(p=>ring.map(q=>add(p,q))),tone);
  }
  const bar=(m,a,b,size,tone)=>rod(m,a,b,size/Math.sqrt(2),4,tone);
  function move(k,params,fn,apply){
    const first=F.length, parent=group;
    group=k;fn();group=parent;
    axes.push({param:k,parent,faces:[first,F.length-1],...params});
    for(let i=first;i<F.length;i++)F[i].v=F[i].v.map(apply);
  }
  const value=k=>clamp(s[k],0,1);
  function hinge(k,axis,pivot,degrees,fn){
    move(k,{axis,pivot,degrees,range:[0,1]},fn,p=>rotate(p,axis,pivot,value(k)*degrees*rad));
  }
  function slide(k,delta,fn){
    const pop=k==='slide'?.18:0, u=value(k);
    const displacement=pop?[delta[0]*Math.min(1,u/pop),delta[1]*Math.max(0,(u-pop)/(1-pop)),0]:scale(delta,u);
    move(k,{delta,pop,range:[0,1]},fn,p=>add(p,displacement));
  }
  function lamp(m,x,y,z,X,Y,Z){
    lamps.push({lens:m,pos:[x,y,z],size:[X,Y,Z],parent:group,face:F.length});
    box(m,x-X/2,x+X/2,y-Y/2,y+Y/2,z-Z/2,z+Z/2,1.4);
  }
  function signs(x,y,Y,z,h,which=sides){
    for(const sign of which){
      box('trim',sign*(x+.003),sign*(x+.022),y,Y,z,z+h);
      const X=sign*(x+.024);
      lettering.push({face:F.length,side:side(sign),parent:group});
      const q=[[X,y+.055,z+.035],[X,Y-.055,z+.035],[X,Y-.055,z+h-.035],[X,y+.055,z+h-.035]];
      face('trim',sign===1?q:q.reverse(),.3);
    }
  }
  function cargo(hw,a,b,z,h){
    facts.cargo={floor:{polygon:[[-hw,a],[hw,a],[hw,b],[-hw,b]],size_m:[hw*2,b-a],z,load_height_m:z},
      clear_height_m:h,deck_height_m:z,openings};
  }
  function opening(id,side,width,z,head){
    openings.push({id,side,clear_width_m:width,sill_z:z,head_z:head,clear_height_m:head==null?null:head-z});
  }
  function deck(hw,a,b,z){
    box('iron',-hw,hw,a,b,z-.15,z-.055);
    for(let i=0;i<10;i++){
      const x=-hw+i*hw*.2;
      box('wood',x,x+hw*.2,a,b,z-.055,z,-.65*(i%3));
    }
    for(const t of sides){
      box('paint',t*(hw-.02),t*hw,a,b,z-.18,z);
      for(let y=a+.2;y<b;y+=.74)box('steel',t*hw,t*(hw+.018),y,y+.12,z-.15,z-.04);
      for(const y of [a+.12,b-.12])lamp('amber',t*hw,y,z-.07,.05,.11,.07);
    }
  }
  // Twin rails leave room for the inner rear tyre and the steering envelope.
  for(const t of sides){
    box('iron',t*.28,t*.39,bump,nose-.22,g.van?.323:.41,g.van?.481:.59);
    const y=back-.32;
    if(!g.van&&!g.light&&!g.tandem){
      rod('steel',[t*.76,y-.22,.62],[t*.76,y+.22,.62],.24,12);
      for(const d of [-.15,.15])rod('iron',[t*.76,y+d-.02,.62],[t*.76,y+d+.02,.62],.25,12);
    }
    box('rubber',t*(g.dual?.51:.7),t*(g.dual?1.06:.97),g.rears[g.rears.length-1]-(g.tandem?r+.014:arch)-.03,g.rears[g.rears.length-1]-(g.tandem?r+.014:arch),.14,r+.25);
    box('steel',t*.68,t*.95,g.rears[g.rears.length-1]-(g.tandem?r+.014:arch)-.036,g.rears[g.rears.length-1]-(g.tandem?r+.014:arch)-.031,.19,.235);
  }
  if(!g.tandem){
    rod('iron',[.31,bump+.6,.36],[.57,bump,.36],.064);
    rod('steel',[.57,bump,.36],[.6,bump-.08,.36],.07);
    box('steel',-.87,.87,bump-.03,bump+.12,.51,.68);
    for(const t of sides)box('iron',t*.27,t*.39,bump+.02,bump+.175,.52,g.support||g.deckZ||.97);
    box('iron',-.11,.11,tail+.04,bump+.12,.41,.52);
    rod('bright',[0,tail+.053,.456],[0,tail+.053,hitch[2]+.05],.053);
    box('iron',-.48,-.1,bump-.055,bump,.52,.66);
    box('enamel',-.45,-.13,bump-.058,bump-.055,.54,.64);
    for(const t of sides){
      lamp('tail',t*.75,bump-.045,.596,.19,.05,.11);
      lamp('amber',t*.59,bump-.045,.596,.09,.05,.11);
    }
  }else{
    box('iron',-.42,.42,tail,tail+.17,.51,.74);
    box('steel',-.21,.21,tail-.001,tail+.014,.53,.696);
    box('enamel',-.166,.166,tail-.002,tail,.55,.666);
    for(const t of sides)lamp('tail',t*.31,tail+.023,.622,.147,.051,.117);
  }
  // Open wheel wells. The cheeks end outside the tyre's swept half-width.
  function fender(y,hw,high,front=false){
    const half=arch+.045, base=r+.035, rise=r+(front?g.tf:g.tr)+.095;
    const profile=[[-half,base],[-half*.92,base+rise*.50],[-half*.59,base+rise*.87],
      [-half*.26,base+rise],[half*.26,base+rise],[half*.59,base+rise*.87],[half*.92,base+rise*.50],[half,base]];
    for(const t of sides){
      const x=t*hw;
      for(let i=1;i<profile.length;i++){
        const [a,A]=profile[i-1], [b,B]=profile[i];
        const q=[[x,y+a,A],[x,y+b,B],[x,y+b,high],[x,y+a,high]];
        face('paint',t>0?q:q.reverse());
        bar('paint',[x-t*.026,y+a,A],[x-t*.026,y+b,B],.052,.4);
      }
      if(front){
        box('paint',t*.42,x,y-half,y+half,high-.05,high);
        box('paint',t*.41,x,cowl,y-half,r,high);
        box('paint',t*.41,x,y+half,nose-.14,r,high);
      }
    }
  }
  const fenderStart=F.length;
  const hoodZ=Math.max(belt-.13,2*r+g.tf+.205);
  fender(axF,w,hoodZ,true);
  facts.fenders=[fenderStart,F.length-1];
  const grille=nose-.145, hoodW=c*.77;
  box('iron',-.41,.41,cowl,grille,.53,hoodZ);
  bevel('paint',-hoodW,hoodW,cowl-.04,grille,hoodZ-.11,hoodZ+.065,.075);
  if(g.van){
    // Shallow full-width pressing on the short van nose.
    loft('paint',[
      [[-.79,cowl,hoodZ+.048],[.79,cowl,hoodZ+.048],[.74,grille-.02,hoodZ+.048],[-.74,grille-.02,hoodZ+.048]],
      [[-.71,cowl,hoodZ+.125],[.71,cowl,hoodZ+.125],[.63,grille-.09,hoodZ+.067],[-.63,grille-.09,hoodZ+.067]]
    ]);
    box('iron',-.69,.69,cowl+.033,cowl+.106,hoodZ+.12,hoodZ+.134);
  }else if(g.tandem||g.workHood){
    // Raised radiator, centre hinge and side inlet louvres.
    const cap=g.tandem?.315:.185;
    bevel('paint',-.575,.575,cowl,grille+.03,hoodZ+.051,hoodZ+cap,.069);
    box('steel',-.024,.024,cowl+.02,grille-.025,hoodZ+cap,hoodZ+cap+.018);
    for(const t of sides)for(let j=0;j<5;j++){
      const y=grille-.252-.083*j;
      box('iron',t*.575,t*.592,y,y+.042,hoodZ+.078,hoodZ+cap-.014);
    }
  }else loft('paint',[
    [[-.56,cowl,hoodZ+.06],[.56,cowl,hoodZ+.06],[.48,grille-.06,hoodZ+.06],[-.48,grille-.06,hoodZ+.06]],
    [[-.43,cowl,hoodZ+.15],[.43,cowl,hoodZ+.15],[.37,grille-.11,hoodZ+.085],[-.37,grille-.11,hoodZ+.085]]
  ]);
  const lightZ=hoodZ-.185;
  bevel('steel',-w,w,grille-.025,nose,r-.02,r+.21,.07);
  box('iron',-.31,.31,nose-.009,nose+.001,r+.02,r+.17);
  box('enamel',-.17,.17,nose,nose+.002,r+.034,r+.15);
  const upright=g.tandem||g.workHood;
  const surround=g.van?'iron':g.workHood?'paint':'steel';
  const crown=hoodZ+(g.tandem?.315:g.workHood?.185:g.van?-.081:0);
  const span=g.tandem?.576:c*.61;
  box(surround,-span,span,grille-.01,grille+.04,r+.22,crown);
  box('iron',.055-span,span-.055,grille+.04,grille+.054,r+.25,crown-.055);
  if(upright){
    for(let i=-4;i<=4;i++)box(g.tandem?'bright':'steel',i*.11-.021,i*.11+.021,grille+.054,grille+.083,r+.25,crown-.055);
    for(const z of [r+.26,crown-.12])box('steel',-span,span,grille+.084,grille+.095,z,z+.046);
  }else{
    const pitch=g.van?.178:g.light?.153:.128;
    for(let z=r+.31;z<crown-.09;z+=pitch)box(g.van?'bright':'steel',.074-span,span-.074,grille+.053,grille+.073,z,z+.048);
    if(g.light)box('paint',-span,span,grille+.078,grille+.091,crown-.058,hoodZ+.007);
  }
  for(const t of sides){
    const inner=span+.03,outer=w-.066;
    box('iron',t*inner,t*outer,grille-.015,grille+.039,lightZ-.14,lightZ+.12);
    if(upright){
      const d=(outer-inner)/2;
      for(const i of [.5,1.5])lamp('head',t*(inner+d*i),grille+.058,lightZ+.022,d-.034,.045,.149);
      lamp('amber',t*(inner+outer)/2,grille+.052,lightZ-.092,outer-inner-.064,.042,.052);
    }else{
      lamp('head',t*(inner+outer-.087)/2,grille+.052,lightZ+.013,outer-inner-.114,.035,.153);
      lamp('amber',t*(outer-.045),grille+.052,lightZ,.074,.042,.182);
    }
    box('rubber',t*.52,t*.79,nose-.01,nose,r+.02,r+.15);
  }

  // Cab. A glazed header and sill frame a clear centre, including on the opaque mesh path.
  const yTop=cowl-.31, doorBack=cowl-1.115;
  bevel('paint',-c,c,back,cowl,floor-.12,floor,.05);
  box('iron',-.88,.88,back+.05,cowl-.43,floor,floor+.045);
  box('paint',-c,c,cowl-.06,cowl+.03,floor,belt);
  box('iron',-c+.05,c-.05,cowl-.33,cowl-.04,belt-.2,belt+.03);
  box('paint',-c,c,back,back+.055,floor,belt);
  box(g.sleeper?'paint':'glass',-c+.08,c-.08,back,back+.034,belt,top);
  bevel('paint',-c,c,back-(g.tandem?0:.016),yTop+.06,top,roof-.097,.095);
  bevel('paint',-c+.05,c-.05,back+.026,yTop+.022,roof-.097,roof-.053,.11,.4);
  for(const x of [-.8,-.27,0,.27,.8])lamp('amber',x,yTop+.012,roof-.027,.1,.117,.054);
  const wind=(x,k)=>[x,cowl-.31*k,belt+(top-belt)*k];
  for(const [a,b] of [[0,.15],[.75,1]])face('glass',[wind(c,a),wind(-c,a),wind(-c,b),wind(c,b)],-.4);
  for(const t of sides){
    const x=t*c;
    bar('paint',wind(x-t*.046,0),wind(x-t*.046,1),.09);
    bar('rubber',wind(x-t*.103,0),wind(x-t*.103,1),.028);
    bar('iron',wind(t*.19,.03),wind(t*.64,.21),.028);
    bar('rubber',wind(t*.36,.14),wind(t*.84,.22),.042);
    box('paint',x-t*.09,x,back,back+.095,floor,top);
    if(g.cab==='crew'||g.cab==='extended'){
      const Y=doorBack-.057,A=back+.099,key='dR'+side(t);
      doors.push({id:key,side:side(t),clear_width_m:Y-A,sill_z:floor,head_z:top,clear_height_m:top-floor});
      box('paint',x-t*.07,x,Y,doorBack,floor,top);
      hinge(key,'z',[x,Y,floor],t*64,()=>{
        box('paint',x-t*.08,x,A,Y-.013,floor,belt);
        box('trim',x,x+t*.019,A,Y-.019,belt-.19,belt-.092);
        box('glass',x-t*.063,x,A,Y-.017,belt,top);
        box('paint',x,x+t*.018,A,A+.072,belt,top);
        box('iron',x,x+t*.045,A+.119,A+.324,belt-.127,belt-.059);
      });
    }else if(doorBack>back+.1){
      box('paint',x-t*.08,x,back+.09,doorBack,floor,belt);
      box(g.sleeper?'paint':'glass',x-t*.055,x,back+.09,doorBack,belt,top);
      if(g.sleeper)box('glass',x,x+t*.027,back+.26,back+.84,belt+.21,top-.15);
    }
    // Seats, head restraints, steering column and rim.
    const sx=t*Math.abs(seat[0]),sy=seat[1],sz=seat[2];
    box('iron',sx-.21,sx+.21,sy-.22,sy+.24,floor,sz);
    box('rubber',sx-.24,sx+.24,sy-.25,sy-.13,sz,sz+.56);
    bevel('glass',sx-.16,sx+.16,sy-.24,sy-.1,sz+.54,sz+.75,.035);
    if(t<0){
      const hub=[sx,cowl-.47,belt+.04];
      bar('iron',hub,[sx,cowl-.21,belt-.23],.073);
      const point=a=>add(hub,[.195*Math.cos(a),.074*Math.sin(a),.178*Math.sin(a)]);
      for(let i=0;i<12;i++){
        bar('rubber',point(i*Math.PI/6),point((i+1)*Math.PI/6),.037);
        if(i%4===0)bar('steel',hub,point(i*Math.PI/6),.035);
      }
    }
    const k='d'+side(t);
    doors.push({id:k,side:side(t),clear_width_m:1.01,sill_z:floor,head_z:top,clear_height_m:top-floor});
    hinge(k,'z',[x,cowl-.055,floor],t*67,()=>{
      // Flush lower strip. A raised lip catches intermittent light at 32 px/m.
      box(s.weather>=.5?'steel':'paint',x-t*.063,x,doorBack+.015,cowl-.06,floor,floor+.137,s.weather>=.5?-1:0);
      box('paint',x-t*.063,x,doorBack+.015,cowl-.06,floor+.137,belt);
      box('trim',x,x+t*.022,doorBack+.031,cowl-.085,belt-.19,belt-.092);
      box('glass',x-t*.05,x,doorBack+.033,yTop,belt, belt+.086);
      box('paint',x-t*.064,x,doorBack+.015,doorBack+.086,belt,top);
      box('paint',x-t*.065,x,doorBack+.015,yTop,top-.054,top);
      bar('paint',[x,cowl-.079,belt],[x,yTop-.05,top],.051);
      box('iron',x,x+t*.045,doorBack+.08,doorBack+.29,belt-.13,belt-.061);
      for(const h of [belt+.02,belt+.28])
        bar('iron',[x,cowl-.26,h],[x+t*.228,cowl-.24,h+.08],.039);
      box('iron',x+t*.19,x+t*.32,cowl-.31,cowl-.205,belt+.059,belt+.448);
      box('bright',x+t*.208,x+t*.304,cowl-.325,cowl-.31,belt+.11,belt+.423);
    });
    bar('bright',[x+t*.033,doorBack-.023,belt-.38],[x+t*.033,doorBack-.023,belt+.092],.041);
    for(const z of [belt-.38,belt+.092])bar('steel',[x-t*.045,doorBack-.023,z],[x+t*.04,doorBack-.023,z],.04);
    box('steel',x-t*.21,x+t*.14,doorBack-.01,cowl-.03,floor-.23,floor-.157);
    if(floor>.71)box('iron',x-t*.12,x+t*.163,doorBack+.08,cowl-.12,floor-.43,floor-.364);
  }
  const fillerY=g.cab?back+.045:doorBack-.063;
  rod('steel',[-c,fillerY,belt-.32],[-c-.054,fillerY,belt-.32],.089);
  rod('iron',[-c-.056,fillerY,belt-.32],[-c-.073,fillerY,belt-.32],.059);
  if(!g.light){
    // Rain visor and cowl vents.
    bevel('paint',-c,c,yTop-.063,yTop+.167,top-.013,top+.043,.042);
    if(!upright)for(const t of sides){
      box('iron',t*.482,t*.712,cowl+.09,cowl+.316,hoodZ+.061,hoodZ+.074);
      for(let i=0;i<3;i++)box('steel',t*.515,t*.708,cowl+.117+i*.07,cowl+.152+i*.07,hoodZ+.073,hoodZ+.086);
    }
  }
  const startBody=F.length;
  coachwork({g,s,box,bevel,bar,rod,loft,face,hinge,slide,lamp,cargo,opening,signs,deck,fender,facts,move,value});
  // Cutaway roles are metadata only. Keep these tags out of the hull level namespace.
  if(facts.cargo){
    const z=facts.cargo.floor.z;
    for(let i=startBody;i<F.length;i++){
      const f=F[i];
      f.role=f.v.every(p=>p[2]>g.height-.144)?'roof':f.v.some(p=>p[2]>z+.17)?'shell':'cargo';
    }
  }
  // Body heave and pitch: exactly rigid, with requested vertical offsets at both axle stations.
  const rear=-s.susR*g.tr, pitch=Math.asin((-s.susF*g.tf-rear)/g.wheelbase);
  if(rear||pitch)for(const f of F) f.v=f.v.map(p=>add(rotate(p,'x',[0,axR,r],pitch),[0,0,rear]));

  const locks=angles(s.steer,g);
  for(const t of sides){
    function corner(front,y,i){
      const id=(front?'F':'R')+side(t), k='w'+id, name=k+(g.tandem&&!front?i+1:'');
      const xs=front?[g.frontWX]:g.dual?[g.dualXi,g.dualXo]:[g.rearWX];
      const center=[t*(xs[0]+xs[xs.length-1])/2,y,r], steer=front?locks[side(t)]:0;
      const roll=s.roll+(s[k]||0)+(name!==k?s[name]||0:0);
      move(name,{axis:'x',pivot:center,degrees:-360,range:[0,1],probe:k,steers:front},()=>{
        xs.forEach((at,j)=>{
          const x=t*at, pos=[x,y,r], half=g.tireW/2;
          wheels.push({id:id+(g.tandem&&!front?i+1:'')+(xs.length===1?'':j?'o':'i'),pos,
            role:front?'steer':xs.length===1?'drive':j?'dual_outer':'dual_inner',roll:name});
          const disc=(m,a,b,R,n=16,bias=0)=>rod(m,[x+t*a,y,r],[x+t*b,y,r],R,n,bias);
          disc('rubber',-half,half,r,20,-.85);
          if(j===xs.length-1){
            disc('steel',half,half+.018,r*.67);
            // The pressed centre sits inside the rim. Keep the axle cap proud.
            disc('steel',half+.018,half+.025,r*.605,16,1);
            disc('bright',half+.025,half+.05,r*.21,10);
            if(g.key==='banks_pickup'){
              // Three flared alloy pockets. Face winding follows the outboard side.
              for(let i=0;i<3;i++){
                const a=i*2*Math.PI/3;
                const point=(angle,rad)=>[x+t*(half+.029),y+Math.cos(a+angle)*r*rad,r+Math.sin(a+angle)*r*rad];
                const vent=[point(-.43,.24),point(-.62,.48),point(-.40,.56),
                            point(.40,.56),point(.62,.48),point(.43,.24)];
                face('iron',t>0?vent:vent.reverse(),-.6);
              }
            }else{
              for(let i=0;i<4;i++){
                const a=Math.PI/8+i*Math.PI/2, Y=y+Math.cos(a)*r*.415,Z=r+Math.sin(a)*r*.415;
                rod('iron',[x+t*(half+.025),Y,Z],[x+t*(half+.031),Y,Z],r*.158,8,-.6);
              }
            }
          }
        });
      },p=>rotate(rotate(p,'x',center,-roll*2*Math.PI),'z',center,steer*rad));
    }
    corner(true,axF,0);
    g.rears.forEach((y,i)=>corner(false,y,i));
  }
  return {F,facts};
}
function project(dir,p,elev=40,yaw=0){
  const a=(dir*45+yaw)*rad, e=elev*rad, x=p[0]*Math.cos(a)-p[1]*Math.sin(a), y=p[0]*Math.sin(a)+p[1]*Math.cos(a);
  return {x:pivot.x+PX*x,y:pivot.y-PX*(y*Math.sin(e)+p[2]*Math.cos(e)),d:p[2]*Math.sin(e)-y*Math.cos(e)};
}
function anchors(dir,o={}){
  const s=resolve(o),a={},g=s.g;
  const ref=neutral(s.variant).facts;
  const put=(k,m)=>{a[k]={...project(dir,m,40,o.yaw),m};};
  for(const w of ref.wheels)put('wheel'+w.id,w.pos);
  put('hoodLatch',ref.latch);put('hitch',ref.hitch);put('seat',ref.seat);put('drive',ref.way);
  if(ref.fifth)put('fifthWheel',ref.fifth.coupling_point);
  return a;
}
// Pixel-centre triangles, flat per-face lighting. No post-processing or edge pass.
function raster(dir,faces,mats,yaw=0){
  const data=new Uint8ClampedArray(W*H*4), depth=new Float64Array(W*H).fill(-Infinity);
  function tri(a,b,c,rgb){
    const u=b.x-a.x,v=b.y-a.y,h=c.x-a.x,k=c.y-a.y,det=u*k-v*h;
    if(Math.abs(det)<1e-8)return;
    const x0=Math.max(0,Math.floor(Math.min(a.x,b.x,c.x))), x1=Math.min(W-1,Math.ceil(Math.max(a.x,b.x,c.x)));
    const y0=Math.max(0,Math.floor(Math.min(a.y,b.y,c.y))), y1=Math.min(H-1,Math.ceil(Math.max(a.y,b.y,c.y)));
    for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){
      const X=x+.5-a.x,Y=y+.5-a.y, l=(X*k-Y*h)/det,m=(Y*u-X*v)/det;
      if(l< -1e-8||m< -1e-8||l+m>1+1e-8)continue;
      const z=a.d+l*(b.d-a.d)+m*(c.d-a.d),i=y*W+x;
      if(z<depth[i]-1e-9)continue;
      depth[i]=z;data[i*4]=rgb>>16;data[i*4+1]=(rgb>>8)&255;data[i*4+2]=rgb&255;data[i*4+3]=255;
    }
  }
  for(const f of faces){
    const m=mats[f.mat],p=f.v.map(q=>project(dir,q,40,yaw));
    const delta=q=>[(q.x-p[0].x)/PX,(p[0].y-q.y)/PX,q.d-p[0].d];
    const n=unit(cross(delta(p[1]),delta(p[2])));
    const dot=n.reduce((a,v,i)=>a+v*LN[i],0)||0;
    const tone=clamp(Math.round(BIAS+dot*GAIN+(f.b||0)+(m.off||0)),0,m.ramp.length-1);
    const rgb=parseInt(m.ramp[tone].replace('#',''),16);
    for(let i=2;i<p.length;i++)tri(p[0],p[i-1],p[i],rgb);
  }
  return data;
}
function build(s){return assemble(s).F;}
function mesh(o){return build(resolve(o));}
function render(dir,o={}){const s=resolve(o);return raster(dir,build(s),makeMats(s),o.yaw);}
const cache={};
function neutral(id){return cache[id]||(cache[id]=assemble(resolve({variant:id})));}
function chassis(id){
  const G=spec(id), travel={F:G.tf,R:G.tr};
  const steer={maxInnerDeg:G.lock,maxOuterDeg:angles(1,G).R,angles:v=>angles(v,G)};
  return {G,travel,steer};
}
const {G,travel,steer}=chassis(), F=neutral(G.id).F, MATS=makeMats(resolve());
root.HighroofIso = { W,H,PX,DIRS:8,pivot,defaultElev,order,KEY,GAIN,BIAS,LN,BAYER,F,MATS,
  BODY,model,company,livery,G,travel,steer,chassis,resolve,build,mesh,makeMats,render,project,anchors,raster,
  inspect:o=>assemble(resolve(o)),dims:id=>spec(id),list:()=>model.variants.map(v=>v.id) };
})(globalThis);
