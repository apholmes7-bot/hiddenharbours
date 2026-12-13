const model={
  key:'landings_reefer',label:'Fish buyer reefer',job:'fish',reference:'ConvBoxIso',
  nose:3.64,tail:-4.81,width:2.48,height:3.72,cabTop:2.76,cabBack:.56,
  axF:2.51,axR:-2.69,wheelR:.43,frontWX:.88,dual:true,
  mass:6130,payload:5300,floorType:'box',cover:'refrigerated',deckZ:1.16,
  boxTop:3.56,boxFront:.43,boxW:1.205,sideDoor:true,cold:true,
  variants:[{id:'coastal'},{id:'overnight',twin:true,mass:6250,payload:5180}]
};
function coachwork(ctx){freightBox(ctx);}
