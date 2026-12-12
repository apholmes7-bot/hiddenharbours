const model={
  key:'creek_panel',label:'Low roof panel van',job:'chandler',reference:'VanIso',
  nose:2.69,tail:-2.78,width:2.07,height:2.11,cabTop:2.11,cabBack:.041,cabW:.98,
  axF:1.83,axR:-1.44,wheelR:.342,frontWX:.805,rearWX:.808,van:true,light:true,
  tf:.072,tr:.085,tireW:.218,floor:.48,support:.59,deckZ:.585,
  mass:2180,payload:1100,tow:1900,floorType:'box',cover:'enclosed',
  variants:[{id:'blind'},{id:'glazed',glass:true,mass:2210,payload:1070}]
};
function coachwork(ctx){vanShell(ctx);}
