const model={
  key:'banks_pickup',label:'Island work pickup',job:'chandler',reference:'ModernTruck350',
  nose:3.38,tail:-3.38,width:2.11,height:2,cabTop:2,cabBack:-.8,cabW:1.015,
  axF:2.52,axR:-2,wheelR:.435,frontWX:.87,rearWX:.87,tireW:.28,light:true,
  floor:.55,deckZ:.96,tf:.11,tr:.13,lock:30,
  mass:2970,payload:1350,tow:3280,floorType:'pickup',cab:'crew',
  variants:[
    {id:'crew_long',match:true},
    {id:'crew_short',tail:-2.86,axR:-1.65,mass:2900},
    {id:'regular_short',cab:'regular',cabBack:.532,tail:-1.528,axR:-.318,mass:2450},
    {id:'regular_long',cab:'regular',cabBack:.532,tail:-2.048,axR:-.668,mass:2530},
    {id:'extended_short',cab:'extended',cabBack:-.086,tail:-2.146,axR:-.936,mass:2660},
    {id:'extended_long',cab:'extended',cabBack:-.086,tail:-2.666,axR:-1.286,mass:2730},
    {id:'topper',match:true,cap:true,mass:3110,payload:1210,cover:'enclosed'},
    {id:'deck',match:true,deck:true,deckZ:1.165,floorType:'flat'},
    {id:'plate',match:true,plate:true,tow:5650,payload:0}
  ]
};
function coachwork(ctx){
  const {g,box,hinge,fender,deck,signs,lamp,opening,cargo,facts}=ctx;
  const a=g.tail+.182,b=g.cabBack-.06,z=g.deckZ,Y=g.axR,w=1.015,h=1.427;
  if(g.cab!=='regular'){
    box('rubber',-.856,.856,g.cabBack+.078,g.cabBack+.441,.766,.94);
    box('iron',-.826,.826,g.cabBack+.071,g.cabBack+.154,.94,1.51);
  }
  if(g.deck){
    deck(1.031,a,b,z);cargo(1.031,a,b,z,null);
    signs(1.036,a+.21,b-.21,z-.174,.166);
    return;
  }
  box('steel',-.612,.612,a,b,z-.083,z);
  box('paint',-w,w,b-.073,b,z,h);
  fender(Y,1.055,1.245);
  for(const t of [-1,1]){
    const x=t*w;
    for(const [lo,hi] of [[a,Y-.595],[Y+.595,b]])box('paint',t*.6,x,lo,hi,.516,1.249);
    box('iron',t*.606,t*.658,Y-.595,Y+.595,z,1.182);
    box('steel',t*.614,x,Y-.595,Y+.595,1.144,1.251);
    box('paint',t*.928,x,a,b,1.244,h);
    box('rubber',t*.922,x,a,b,h,h+.039);
    lamp('tail',t*.962,a-.027,h-.254,.126,.062,.38);
    if(g.cap){
      box('paint',x,t*.92,a,b,h+.033,1.953);
      box('glass',x,x+t*.027,a+.123,b-.103,1.548,1.876);
    }
  }
  signs(w+.008,a+.143,b-.146,h-.167,.149);
  hinge('gate','x',[0,a,z],90,()=>{
    box('paint',-.893,.893,a-.063,a,z,h);
    box('iron',-.143,.143,a-.112,a-.059,h-.176,h-.095);
  });
  opening('gate','tail',1.786,z,g.cap?1.95:null);
  facts.openings[0].kind='tailgate';
  if(g.cap){
    box('paint',-w,w,a,b,1.95,2);
    box('glass',-.92,.92,b-.038,b,h,1.957);
    hinge('cap','x',[0,a,1.953],-101,()=>{
      box('glass',-.896,.896,a-.054,a,h+.014,1.952);
      box('steel',-.897,.897,a-.076,a,h,h+.056);
    });
    facts.openings[0].state=['cap','gate'];
  }
  if(g.plate){
    fifthWheel(ctx,g.axR-.4);
    facts.extra={coupling:'Display-only fifth wheel until a compatible raised-neck trailer has been measured. Bed rails reach 1.466 m. The rear receiver is separate.'};
  }else{
    cargo(.927,a+.04,b-.075,z,g.cap?.984:null);
    const p=facts.cargo.floor.polygon;
    p.splice(2,0,[.927,Y-.595],[.606,Y-.595],[.606,Y+.595],[.927,Y+.595]);
    p.push([-.927,Y+.595],[-.606,Y+.595],[-.606,Y-.595],[-.927,Y-.595]);
    facts.cargo.throat=1.212;
  }
}
