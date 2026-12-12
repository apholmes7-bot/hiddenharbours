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
