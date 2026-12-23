const model={
  key:'banks_boom',label:'Island crane truck',job:'supply',reference:'ConvBoxIso',
  nose:3.7,tail:-4.446,width:2.505,height:3.19,cabTop:2.774,cabBack:.7,
  axF:2.536,axR:-2.517,wheelR:.43,frontWX:.88,dual:true,deckZ:1.169,
  mass:6780,payload:3890,tow:2400,variants:[{id:'boom'},{id:'bolsters',mass:6940,payload:3730}]
};
function coachwork({g,box,bar,bevel,rod,hinge,signs,deck,cargo,facts}){
  const z=g.deckZ,a=g.tail+.215,b=.579,q=[0,.07,z+.436];
  deck(1.226,a,b,z);
  for(const t of [-1,1]){
    box('iron',t*.43,t*1.109,-.23,.4,.4,.984);
    box('trim',t*.815,t*1.166,-.13,.248,.25,z+.232);
    rod('iron',[t*1.013,.065,.174],[t*1.013,.065,.41],.155,10);
    if(g.id==='bolsters')for(const y of [a+.116,-.736])bar('steel',[t*1.134,y,z],[t*1.134,y,2.25],.083);
  }
  rod('iron',[0,.07,z],[0,.07,q[2]],.46,16);
  hinge('slew','z',q,92,()=>{
    rod('trim',q,[0,.07,q[2]+.258],.426,16);
    bevel('trim',-.244,.244,-.165,.354,q[2]+.236,3.12,.082);
    box('iron',-.37,.37,.19,.421,1.79,2.52);
    rod('steel',[-.314,.07,2.99],[.314,.07,2.99],.169,12);
    hinge('lift','x',[0,.07,2.99],-48,()=>{
      box('trim',-.182,.182,-2.28,.163,2.816,3.19);
      box('steel',-.134,.134,-3.27,-2.211,2.859,3.12);
      box('iron',-.146,.146,-2.32,-2.17,2.821,3.17);
      bar('iron',[0,-.48,2.713],[0,-1.975,2.713],.216);
      rod('iron',[-.175,-3.274,2.946],[.175,-3.274,2.946],.149,12);
      for(const x of [-.061,.061])bar('rubber',[x,-3.28,2.94],[x,-3.28,2.535],.031);
      box('trim',-.106,.106,-3.396,-3.164,2.3,2.563);
      bar('iron',[0,-3.28,2.30],[0,-3.28,2.095],.064);
      bar('iron',[0,-3.28,2.095],[0,-3.16,2.157],.064);
    });
  });
  signs(1.228,-3.09,-1,.992,.166);
  cargo(g.id==='bolsters'?1.086:1.201,a,-.48,z,.88);
  facts.extra={crane:{slewPivot:q,stowedClearance:.88,hook:'pinned for transport'}};
}
