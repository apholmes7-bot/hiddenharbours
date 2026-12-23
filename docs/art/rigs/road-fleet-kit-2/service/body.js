const model={
  key:'wharf_service',label:'Wharf service pickup',job:'chandler',reference:'ModernTruck350',
  nose:3.04,tail:-3.32,width:2.18,height:2.46,cabTop:2.16,cabBack:.19,
  axF:2.17,axR:-1.896,wheelR:.394,frontWX:.84,rearWX:.834,light:true,cabW:.996,floor:.59,
  mass:3020,payload:1320,tow:2800,deckZ:.866,floorType:'pickup',
  variants:[{id:'rack'},{id:'pipe',carrier:true,height:2.672,mass:3090,payload:1250}]
};
function coachwork({g,box,bar,rod,hinge,lamp,cargo,opening,signs,facts,fender}){
  const a=-3.128,b=.063,z=g.deckZ,w=1.076,y=g.axR;
  box('steel',-.634,.634,a,b,z-.098,z);
  fender(y,w,1.145);
  for(const t of [-1,1]){
    const x=t*w;
    box('iron',t*.61,t*.657,a,b,1.122,1.618);
    box('steel',t*.61,t*.66,a,b,z,1.16);
    box('steel',t*.608,x,a,b,1.616,1.685);
    const bins=[[a,y-.554,.59],[y-.554,y+.554,1.133],[y+.554,b,.59]];
    bins.forEach(([A,B,H],i)=>{
      if(i!==1)box('iron',t*.625,t*.661,A,B,H,1.151);
      for(const p of [A,B-.025])box('steel',t*.646,x,p,p+.025,H,1.614);
      for(const z of [H,H+.23])box('steel',t*.648,x,A,B,z,z+.028);
      hinge('bin'+(t<0?'L':'R')+i,'z',[x,B,H],t*85,()=>{
        box('paint',x,x+t*.042,A+.018,B-.018,H+.028,1.594,.34);
        box('steel',x+t*.042,x+t*.067,A+.11,A+.267,1.356,1.478);
        box('iron',x+t*.065,x+t*.091,A+.138,A+.243,1.383,1.45);
        if(i===2)signs(1.12,-1.244,-.065,.779,.37,[t]);
      });
    });
    for(const Y of [a+.11,b-.11]){
      bar('steel',[t*.867,Y,1.63],[t*.867,Y,g.height-(g.carrier?.261:.049)],.092);
      bar('iron',[t*.866,Y,1.93],[t*.866,Y+(Y< -1?.369:-.369),2.349],.057);
    }
    bar('steel',[t*.862,a,2.35],[t*.862,1.12,2.35],.072);
    lamp('tail',t*.878,a-.024,1.25,.119,.062,.28);
  }
  for(const Y of [a+.1,b-.11,1.07])bar('bright',[-.99,Y,2.414],[.99,Y,2.414],.092);
  if(g.carrier){
    rod('enamel',[.595,a-.061,2.566],[.595,1.41,2.566],.106,12);
    rod('iron',[.595,a-.115,2.566],[.595,a-.055,2.566],.105,12);
  }
  hinge('gate','x',[0,a,z],90,()=>{
    box('paint',-.61,.61,a-.065,a,z,1.379);
    box('iron',-.14,.14,a-.104,a-.065,1.225,1.306);
  });
  opening('gate','tail',1.22,z,null);facts.openings[0].kind='tailgate';
  cargo(.61,a+.02,b,z,2.302-z);
}
