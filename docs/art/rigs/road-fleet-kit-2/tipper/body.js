const model={
  key:'quarry_tipper',label:'Single rear axle tipper',job:'supply',reference:'ConvBoxIso', workHood:true,
  nose:3.47,tail:-3.58,width:2.51,height:2.92,cabTop:2.72,cabBack:.52,
  axF:2.36,axR:-1.92,wheelR:.458,frontWX:.913,dual:true,deckZ:1.29,
  mass:6240,payload:6980,noFork:true,variants:[{id:'gravel',wall:.84},{id:'high',wall:1.225,mass:6510,payload:6710}]
};
function coachwork({g,box,bar,rod,hinge,lamp,cargo,opening,signs,facts}){
  const a=-3.39,b=.36,z=g.deckZ,h=z+g.wall,axle=[0,a+.19,z-.13];
  rod('iron',[-1.16,axle[1],axle[2]],[1.16,axle[1],axle[2]],.102);
  for(const t of [-1,1]){
    box('steel',t*.44,t*.51,a+.12,b-.14,.58,z-.205);
    box('iron',t*.53,t*.95,-.98,-.34,.55,1.09);
  }
  hinge('tip','x',axle,43,()=>{
    box('steel',-1.16,1.16,a,b,z-.15,z,-.6);
    box('paint',-1.225,1.225,b-.089,b,z,g.height-.065);
    box('paint',-1.225,1.225,b-.12,b+.69,g.height-.065,g.height);
    for(const t of [-1,1]){
      box('paint',t*1.127,t*1.17,a,b,z,h);
      for(const H of [z,h-.086])box('trim',t*1.17,t*1.226,a,b,H,H+.086);
      for(let i=0;i<6;i++){
        const y=a+.071+i*.71;
        bar('paint',[t*1.197,y,z+.021],[t*1.197,y+.172,h-.064],.095,.43);
      }
      lamp('amber',t*1.211,b-.12,z+.05,.067,.14,.082);
      lamp('tail',t*1.19,a-.013,z+.08,.096,.047,.153);
    }
    signs(1.244,-2.49,-1.05,z+.19,.42);
    hinge('gate','x',[0,a,h],-101,()=>{
      box('paint',-1.13,1.13,a-.066,a,z,h);
      for(const x of [-1,-.5,0,.5,1])box('steel',x-.045,x+.045,a-.12,a-.066,z,h);
      rod('iron',[-1.22,a,h],[1.22,a,h],.058);
    });
  });
  opening('gate','tail',2.25,z,null);facts.openings[0].kind='tailgate';
  cargo(1.127,a,b-.089,z,g.wall);
  facts.extra={tilt:{parent:'tip',pivot:axle,maxDegrees:43,gate:'gate',loadOnlyAtRest:true}};
}
