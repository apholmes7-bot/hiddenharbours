const model={
  key:'ironbound_oil',label:'Island oil delivery',job:'fuel',reference:'ConvBoxIso', workHood:true,
  nose:3.36,tail:-3.95,width:2.42,height:3.07,cabTop:2.66,cabBack:.46,
  axF:2.31,axR:-1.94,wheelR:.421,frontWX:.875,dual:true,
  mass:5280,payload:5100,variants:[{id:'oil',litres:6000},{id:'split',litres:5700,mass:5420,payload:4960}]
};
function coachwork({g,box,rod,loft,bar,face,hinge,lamp,signs,facts}){
  const a=-3.43,b=.31,z=1.96;
  // Elliptical tank with rolled ends, foot saddles, inspection lids and a service walk.
  function ring(y,k){
    return Array.from({length:20},(_,i)=>[1.154*k*Math.cos(i*Math.PI/10),y,z-.881*k*Math.sin(i*Math.PI/10)]);
  }
  loft('enamel',[ring(a-.135,.76),ring(a-.082,.94),ring(a,1),ring(b-.13,1),ring(b-.04,.94),ring(b,.74)]);
  for(const y of [a+.38,b-.46]){
    box('iron',-.76,.76,y-.14,y+.14,.54,1.35);
    loft('steel',[ring(y-.05,1.016),ring(y+.05,1.016)],0,false);
  }
  for(const t of [-1,1]){
    box('paint',t*.49,t*1.13,a,b-.15,1.01,1.094);
    box('steel',t*.48,t*.61,a+.11,b-.26,2.68,2.84);
    box('paint',t*1.10,t*1.169,a+.04,b-.16,z-.18,z+.18);
    box('trim',t*1.11,t*1.175,a+.04,b-.16,z+.19,z+.24);
    for(const y of [a+.15,b-.28])lamp('amber',t*1.13,y,1.06,.065,.128,.086);
    const x=1.18*t,y=a+.68;
    for(const [m,X,d] of [['enamel',x,.244],['redPaint',x+t*.009,.175]])
      face(m,[[X,y,z-d],[X,y+d,z],[X,y,z+d],[X,y-d,z]]);
  }
  for(const y of g.id==='split'?[-2.39,-.77]:[-1.58]){
    rod('steel',[0,y,2.78],[0,y,2.97],.36,12);
    rod('paint',[0,y,2.97],[0,y,3.014],.29,12);
    bar('iron',[-.18,y,3.04],[.18,y,3.04],.06);
  }
  // Rear hose locker, open-backed towards the viewer with both leaves swung clear.
  box('iron',-.87,.87,-3.58,-3.35,.64,1.62);
  for(const t of [-1,1]){
    box('paint',t*.87,t*.93,-3.86,-3.35,.64,1.65);
    lamp('tail',t*.87,-3.876,1.54,.094,.045,.121);
    hinge('locker'+(t<0?'L':'R'),'z',[t*.845,-3.88,1.2],t*111,()=>{
      box('paint',t*.012,t*.845,-3.888,-3.845,.68,1.595);
      box('steel',t*.079,t*.15,-3.93,-3.88,.893,1.24);
      for(let i=0;i<3;i++)box('iron',t*.26,t*.71,-3.91,-3.884,1.22+i*.083,1.259+i*.083);
    });
    bar('steel',[t*.67,-3.57,1.61],[t*.67,-3.57,2.58],.05);
  }
  for(const y of [-3.63,-3.785])rod('steel',[-.28,y,1.13],[-.28,y-.04,1.13],.424,16);
  for(let i=0;i<4;i++)rod('rubber',[-.28,-3.77-i*.016,1.13],[-.28,-3.786-i*.016,1.13],.375-.065*i,16);
  rod('paint',[-.28,-3.81,1.13],[-.28,-3.844,1.13],.11,12);
  for(const x of [.36,.66]){
    rod('bright',[x,-3.56,1.28],[x,-3.73,1.28],.126);
    box('trim',x-.047,x+.047,-3.78,-3.67,.79,1.11);
  }
  box('steel',-.94,.94,-3.91,-3.47,1.59,1.66);
  signs(1.174,-2.36,-.56,1.8,.32);
  facts.extra={tank:{capacityLitres:g.litres,compartmentsLitres:g.id==='split'?[2850,2850]:[6000],
    centre:[0,-1.56,z],outlet:[.36,-3.73,1.28],access:['lockerL','lockerR']}};
}
