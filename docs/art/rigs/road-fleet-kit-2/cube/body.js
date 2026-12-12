const model={
  key:'strait_cube',label:'Cutaway moving van',job:'movers',reference:'BoxIso',
  nose:2.84,tail:-4.19,width:2.32,height:3.25,cabTop:2.146,cabBack:.155,cabW:.987,
  axF:1.96,axR:-2.42,wheelR:.368,frontWX:.808,dual:true,dualXi:.57,dualXo:.832,
  tf:.079,tr:.092,tireW:.238,van:true,light:true,floor:.523,deckZ:.963,
  mass:3620,payload:2120,floorType:'box',cover:'enclosed',attic:true,
  boxTop:3.25,boxFront:.067,boxW:1.114,tow:1800,
  variants:[{id:'moving'},{id:'parcel',sideDoor:true,mass:3690,payload:2050}]
};
function coachwork(ctx){
  freightBox(ctx);
  ctx.facts.extra={attic:{floorZ:2.31,insideWidth:2.04,depth:1.12,clearHeight:.83}};
}
function attic({box,bevel},b,w,Z){
  const y=b+1.28;
  bevel('paint',-w,w,b-.026,y,2.22,2.31,.093);
  for(const t of [-1,1]){
    box('enamel',t*1.02,t*w,b,y-.064,2.31,Z-.057);
    box('trim',t*w,t*(w+.015),b,y-.078,2.38,2.55);
  }
  bevel('enamel',-w,w,y-.136,y,2.31,Z-.073,.049);
  bevel('enamel',-w,w,b-.027,y,Z-.075,Z,.068);
}
