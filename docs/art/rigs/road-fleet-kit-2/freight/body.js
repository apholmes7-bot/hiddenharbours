// Retain the conventional chassis as the middle length. Each recipe is one
// complete build, so the fleet entry always has a definite rest pose.
const model={
  key:'strait_freight',label:'Island freight box',job:'supply',reference:'ConvBoxIso',
  nose:4.3,tail:-5.3,width:2.50,height:3.72,cabTop:2.86,cabBack:1.30,axF:3.2,axR:-2.9,
  wheelR:.45,frontWX:.86,dual:true,dualXi:.62,dualXo:.92,tireW:.28,tf:.1,tr:.14,lock:35,
  mass:7400,payload:8200,floorType:'box',cover:'enclosed',deckZ:1.10,deckPlate:.043,
  boxTop:3.72,boxFront:1.1,boxW:1.22,rearInset:.24,
  variants:[
    {id:'dock',match:true,rollup:true,lift:true},
    {id:'short',tail:-4.1,axR:-2.22,sideDoor:true,mass:6630,payload:6300},
    {id:'barn',match:true,sideDoor:true},
    {id:'long',tail:-6.32,axR:-3.616,rollup:true,sideDoor:true,mass:7920,payload:8520},
    {id:'curtain',match:true,curtain:true,cover:'covered',mass:7080}
  ]
};
function coachwork(ctx){freightBox(ctx);}
function shutter({box,facts,move,value,opening},a,w,z,h){
  const step=(h-z)/17,r=.198;
  function track(u){
    const run=u-(h-z);
    const angle=clamp(run/r,0,Math.PI/2);
    return [r*(1-Math.cos(angle))+Math.max(0,run-r*Math.PI/2),Math.min(u,h-z)+r*Math.sin(angle),-angle/rad];
  }
  for(let i=0;i<17;i++){
    const start=(i+.5)*step,pivot=[0,a+.098,z+start];
    const at=t=>{
      const [y,Z,deg]=track(start+t*(h-z+.196));
      return [y,Z-start,deg];
    };
    const [dy,dz,angle]=at(value('rollup'));
    move('slat'+i,{control:'rollup',axis:'x',pivot,range:[0,1],path:[0,.25,.6,1].map(at)},()=>{
      box('enamel',-w,w,a+.079,a+.118,pivot[2]-step*.488,pivot[2]+step*.488,i%2?-.8:0);
      box('steel',-w,w,a+.064,a+.079,pivot[2]-step*.49,pivot[2]-step*.155);
      if(i===1)box('iron',-.242,.242,a+.014,a+.071,pivot[2]-.034,pivot[2]+.041);
    },p=>add(rotate(p,'x',pivot,angle*rad),[0,dy,dz]));
  }
  opening('rollup','tail',2*w,z,h-.175);
  facts.openings[0].kind='roll_up';
}
function platform({box,bar,hinge,slide,facts},a,z){
  const y=a-.188;
  slide('lower',[0,0,.105-z],()=>{
    hinge('gate','x',[0,y,z-.057],90,()=>{
      box('steel',-1.09,1.09,y-.043,y+.045,z-.056,z+1.172);
      for(const x of [-.92,-.46,0,.46,.92])box('iron',x-.026,x+.026,y-.052,y-.04,z+.017,z+1.11);
      box('amber',-1.09,1.09,y-.05,y+.04,z+1.093,z+1.17);
    });
  });
  for(const x of [-1.145,1.145])bar('iron',[x,y,.214],[x,y,z+1.225],.087);
  facts.openings[0].state=['gate','rollup'];
  facts.openings[0].kind='liftgate';
  facts.extra={platform:{width:2.18,depth:1.228,deckZ:z-.012,groundZ:.093,sequence:['gate','lower']}};
}
function curtain({slide,box,bar},x,a,b,z,h){
  // Independent curtain battens gather forward in shallow staggered channels.
  const n=12,d=(b-a-.22)/n;
  for(let i=0;i<n;i++){
    const y=a+.11+i*d,X=x-.095+i*.008;
    slide('pleat'+i,[0,(n-1-i)*(d-.055)+.022,0],()=>{
      box('paint',X-.006,X,y,y+d,z,h,i%2?-.64:.31);
      box('trim',X,X+.008,y,y+d,z+.8,z+1.09);
      bar('steel',[X,y+.029,z+.023],[X,y+.029,h],.021);
      box('iron',X,X+.023,y+.018,y+.077,z+.031,z+.27);
    });
  }
  box('steel',x-.105,x,a,b,h,h+.16);
}
