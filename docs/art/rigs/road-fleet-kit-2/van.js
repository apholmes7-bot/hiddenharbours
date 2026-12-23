function vanShell({g,box,bevel,rod,bar,lamp,hinge,slide,signs,opening,cargo,facts,fender}){
  const a=g.tail+.19,b=g.cabBack+.017,z=g.deckZ,Z=g.shellTop||g.height,w=g.cabW;
  const y=g.axR,half=g.wheelR+.16,high=2*g.wheelR+g.tr+.241;
  const A=y+half+.036,B=b-.04,h=Z-.141;
  box('iron',-.595,.595,a,b,z-.09,z);
  fender(y,g.width/2,high);
  for(const t of [-1,1]){
    const x=t*w;
    for(const [lo,hi] of [[a,y-half],[y+half,b]])
      box('paint',t*.58,x,lo,hi,z-.115,z);
    box('iron',t*.573,t*.616,y-half,y+half,z-.058,high);
    box('paint',t*.58,x,y-half,y+half,high-.065,high);
    box('paint',t*(w-.055),x,a,a+.087,z,h);
    const wall=(lo,hi,base,glass)=>{
      box('paint',t*(w-.057),x,lo,hi,base,h-.69);
      if(glass){
        box('glass',t*(w-.047),x,lo,hi,h-.69,h-.13);
        for(const p of [lo,hi-.075])box('paint',x,x+t*.014,p,p+.075,h-.7,h-.12);
      }else box('paint',t*(w-.057),x,lo,hi,h-.69,h-.13);
      box('paint',t*(w-.057),x,lo,hi,h-.13,h);
      box('trim',x,x+t*.014,lo,hi,high+.015,high+.097);
    };
    wall(a+.081,y-half,z,g.crew);
    wall(y-half,y+half,high,g.crew);
    wall(y+half,A,z,false);
    if(t<0)wall(A,b,z,g.crew);
    else{
      wall(B,b,z,false);
      slide('slide',[.152,A-B-.04,0],()=>{
        wall(A+.008,B-.006,z,g.crew||g.glass);
        box('iron',x,x+.052,B-.33,B-.106,h-.873,h-.793);
      });
      for(const H of [z-.076,h+.016])box('steel',x,x+.059,2*A-B,B,H,H+.042);
    }
    box('paint',x,t*(w-.089),a,b,h,Z-.096);
    lamp('tail',t*(w-.049),a-.032,z+.45,.091,.06,.47);
    lamp('amber',t*(w-.049),a-.032,z+.763,.091,.06,.123);
    const hw=w-.105;
    hinge('barn'+(t<0?'L':'R'),'z',[t*hw,a-.04,z],t*104,()=>{
      box('paint',t*.01,t*hw,a-.054,a,z,h);
      if(g.glass||g.crew)box('glass',t*.074,t*(hw-.076),a-.074,a-.053,h-.711,h-.134);
      box('iron',t*.05,t*.234,a-.097,a-.06,z+.488,z+.565);
      for(const H of [z+.18,h-.21])box('steel',t*(hw-.075),t*(hw+.063),a-.077,a-.048,H,H+.062);
    });
  }
  bevel('paint',-w,w,a-.052,b+.075,h,Z-.074,.066);
  bevel('paint',.07-w,w-.07,a,b+.074,Z-.074,Z-.026,.127);
  for(const x of [-.6,-.3,0,.3,.6])box('paint',x-.036,x+.036,a+.21,b-.07,Z-.03,Z,-.61);
  const end=g.crew?b-.855:b-.049;
  if(g.crew){
    box('iron',-.82,.82,end,end+.47,z+.24,z+.43);
    box('rubber',-.82,.82,end,end+.113,z+.42,z+1.08);
  }
  if(g.rack||g.cold)roofGear({g,box,bevel,rod,bar},a,b,w,Z);
  opening('barn','tail',2*(w-.105),z,h);
  Object.assign(facts.openings[0],{kind:'rear_doors',state:['barnL','barnR']});
  opening('slide','curb',B-A-.014,z,h);
  facts.openings[1].y=(A+B)/2;
  signs(w+.021,a+.13,Math.min(A-.09,a+1.46),high+.139,.303);
  cargo(w-.057,a+.025,end,z,h-z);
  const p=facts.cargo.floor.polygon;
  const X=w-.057,cut=.573;
  p.splice(2,0,[X,y-half],[cut,y-half],[cut,y+half],[X,y+half]);
  p.push([-X,y+half],[-cut,y+half],[-cut,y-half],[-X,y-half]);
  facts.cargo.throat=cut*2;
}
