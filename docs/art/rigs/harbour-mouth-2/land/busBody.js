/* THE EAST BANK BUS: a body for road-fleet-kit-2's own chassis (its frame, cab, wheels and light; freight length, 8.9 m). Read by land/bus.cjs, which puts it where that kit's
   builder puts freight/body.js. +x the curb side, +y the nose. The board over the windscreen and the panel along the side are blank: words come from the game. */
const model={
  key:'east_bank_bus',label:'East bank bus',job:'coach',reference:'ConvBoxIso',
  nose:4.05,tail:-4.85,width:2.46,height:3.12,cabTop:2.74,cabBack:1.42,cabW:1.06,axF:3.0,axR:-2.55,
  wheelR:.44,frontWX:.86,dual:true,dualXi:.62,dualXo:.92,tireW:.26,tf:.1,tr:.13,lock:36,light:true,floor:.74,
  mass:6100,payload:2100,deckZ:.94,floorType:'bus',cover:'enclosed',seats:20,
  variants:[{id:'country'}]
};
function coachwork({g,box,bevel,bar,lamp,hinge,signs,opening,fender,facts}){
  const a=g.tail+.12,b=g.cabBack+.03,w=1.2,z=g.deckZ,Z=g.height,belt=z+.72,head=Z-.44,A=.42,B=1.3;
  const y=g.axR,half=g.wheelR+.17,arch=2*g.wheelR+g.tr+.2;
  box('iron',-1.1,1.1,a,b,z-.12,z);
  fender(y,w+.012,arch);
  for(const t of [-1,1]){
    const x=t*w,door=t>0;
    // the skirt, open over the wheel, then the wall up to the windows
    for(const [lo,hi] of door?[[a,y-half],[y+half,A-.04]]:[[a,y-half],[y+half,b]])box('paint',t*(w-.06),x,lo,hi,z-.4,arch);
    box('paint',t*(w-.06),x,a,door?A-.04:b,arch,belt);
    box('trim',x,x+t*.018,a,door?A-.04:b,belt-.2,belt-.09);
    box('trim',x,x+t*.018,a,door?A-.04:b,z-.06,z+.02);
    // six windows, each with its own frame, a shallow opening light above
    const end=door?A-.1:b-.06,n=door?5:6,step=(end-a-.1)/n;
    box('paint',t*(w-.05),x,a,door?A-.04:b,belt,belt+.05);
    for(let i=0;i<n;i++){
      const lo=a+.1+i*step;
      box('saloon',t*(w-.045),t*(w-.012),lo+.05,lo+step-.05,belt+.05,head,i%2?0:.5);
      box('trim',t*(w-.02),x,lo+.05,lo+step-.05,head-.2,head-.165);
      box('paint',t*(w-.06),x,lo-.05,lo+.05,belt+.05,head);
    }
    box('paint',t*(w-.06),x,end-.05,door?A-.04:b,belt+.05,head);
    box('paint',t*(w-.06),x,a,b,head,Z-.16);
    for(const k of [a+.3,b-.25])lamp('amber',t*(w+.012),k,head+.13,.04,.11,.07);
    lamp('tail',t*(w-.14),a-.03,z+.02,.17,.05,.15);
    lamp('amber',t*(w-.14),a-.03,z+.2,.17,.05,.1);
  }
  // the folding door on the curb side, a step under it, a grab rail each side
  hinge('door','z',[w,B,z-.34],78,()=>{
    box('trim',w-.05,w,A,B,z-.34,z-.2);
    box('trim',w-.05,w,A,B,head-.07,head);
    for(const e of [A,(A+B)/2-.03,B-.06])box('trim',w-.05,w,e,e+.06,z-.34,head);
    box('saloon',w-.045,w-.012,A+.06,B-.06,z-.2,head-.07);
  });
  box('steel',w-.25,w+.1,A+.03,B-.03,z-.47,z-.41);
  for(const e of [A-.07,B+.06])bar('bright',[w+.05,e,z+.1],[w+.05,e,z+.85],.04);
  facts.openings.length=0;opening('door','curb',B-A,z-.34,head);facts.openings[0].y=(A+B)/2;facts.openings[0].kind='folding_door';
  // the back: one wide window, a spare wheel's cover under it
  box('paint',-w,w,a-.01,a+.05,z-.4,belt+.06);
  box('paint',-w,w,a-.01,a+.05,head-.02,Z-.16);
  for(const t of [-1,1])box('paint',t*.86,t*w,a-.01,a+.05,belt,head);
  box('paint',-.04,.04,a-.01,a+.05,belt,head);
  for(const t of [-1,1])box('saloon',t*.04,t*.86,a,a+.03,belt+.06,head-.02);
  box('trim',-.42,.42,a-.06,a-.01,z+.02,z+.62);
  box('enamel',-.24,.24,a-.07,a-.06,z-.24,z-.1);
  // the roof in two steps, two vents, and the blank board that says where she goes
  bevel('enamel',-w,w,a-.01,b+.02,Z-.16,Z-.07,.05);
  bevel('enamel',-w+.09,w-.09,a+.08,b-.06,Z-.07,Z,.11);
  for(const q of [a+1.3,b-1.7])box('steel',-.28,.28,q,q+.46,Z,Z+.07);
  box('trim',-.86,.86,b-.02,b+.1,Z-.42,Z-.03);
  box('enamel',-.78,.78,b+.1,b+.115,Z-.37,Z-.08,.6);
  signs(w+.02,a+1.5,A-1.1,z+.16,.34);
}
