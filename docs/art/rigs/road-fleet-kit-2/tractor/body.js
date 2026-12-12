const model={
  key:'banks_tractor',label:'Island road tractor',job:'supply',reference:'ClassicSemiIso',
  nose:4.5,tail:-3.35,width:2.54,height:3.59,cabTop:2.92,cabBack:-.78,cabW:1.22,
  axF:3.45,axR:-2.2,wheelR:.5,frontWX:.84,dual:true,tandem:true,dualXi:.62,dualXo:.94,
  tireW:.3,floor:1.06,lock:32,tf:.09,tr:.11,
  mass:8420,payload:0,tow:29500,variants:[{id:'sleeper',match:true,sleeper:true},
    {id:'day',cabBack:.65,mass:7440,height:3.23}]
};
function coachwork(ctx){
  const {g,box,bar,rod,bevel,signs}=ctx;
  const y=g.cabBack,top=g.height;
  fifthWheel(ctx,-2.3);
  box('iron',-.423,.423,-3.13,y,.56,.773);
  box('steel',-.43,.43,-1.556,y,.771,.824);
  for(const t of [-1,1]){
    const x=t*1.138;
    rod('steel',[x,y+.134,.94],[x,y+.134,top-.41],.108,12);
    rod('bright',[x,y+.134,top-.57],[x,y+.134,top],.079,12);
    rod('iron',[x,y+.134,top-.018],[x,y+.134,top],.056,12);
    rod('bright',[t*.843,y+.099,.713],[t*.843,1.497,.713],.337,16);
    for(const Y of [y+.195,1.345])rod('iron',[t*.843,Y,.713],[t*.843,Y+.056,.713],.346,16);
    box('steel',t*.468,t*1.119,-3.35,-1.109,1.139,1.158);
    box('iron',t*1.126,t*1.159,-3.277,-1.165,1.105,1.174);
    bar(t===1?'redPaint':'glass',[t*.491,y+.06,1.768],[t*.563,y+.044,1.98],.074);
  }
  if(g.sleeper){
    bevel('paint',-1.18,1.18,y+.051,.886,2.849,3.177,.127);
    bevel('trim',-.516,.516,y+.347,.604,3.164,3.229,.043);
    box('rubber',-.962,.962,y+.059,y+.714,1.227,1.614);
    signs(1.221,y+.42,.904,1.32,.406);
  }else signs(1.221,.81,1.289,1.246,.355);
}
