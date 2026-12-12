// Insulated or dry body, with independent doors. Only the rear frame fills the corners.
function freightBox(ctx){
  const {g,box,bevel,bar,rod,hinge,slide,signs,cargo,opening,lamp,facts}=ctx;
  const a=g.tail+(g.rearInset||.21),b=g.boxFront,w=g.boxW,z=g.deckZ,Z=g.boxTop,inner=w-(g.cold?.106:.066);
  const h=Z-(g.rollup?.354:.17),doorA=b-1.32,doorB=b-.23;
  box('steel',-w,w,a,b,z-(g.deckPlate||.083),z);
  box('enamel',-w,w,b-.082,b,z,g.attic?2.31:Z);
  bevel('enamel',-w,w,a,b,Z-.082,Z,.046);
  for(const t of [-1,1]){
    const x=w*t;
    if(g.curtain&&t===1)curtain(ctx,x,a,b,z,h);
    else{
      if(g.sideDoor&&t===1){
        box('enamel',inner,w,a,doorA,z,Z-.06);
        box('enamel',inner,w,doorB,b,z,Z-.06);
        box('enamel',inner,w,doorA,doorB,h,Z-.06);
        slide('slide',[.08,-1.21,0],()=>{
          box('paint',w+.002,w+.017,doorA,doorB,z,h);
          box('enamel',w+.017,w+.035,doorA+.047,doorB-.047,z+.075,h-.056);
          box('iron',w+.03,w+.07,doorB-.22,doorB-.127,z+.75,z+1.03);
        });
        for(const H of [h+.04,z-.045])box('steel',w,w+.052,doorA-1.22,doorB,H-.026,H+.026);
        box('steel',.82,1.28,doorA,doorB,z-.39,z-.31);
        box('iron',.87,1.16,doorA,doorB,z-.36,z-.076);
        bar('bright',[w+.039,doorB+.091,z+.24],[w+.039,doorB+.091,z+1.21],.046);
      }else box('enamel',t*inner,x,a,b,z,Z-.064);
      const end=g.sideDoor&&t>0?doorA-.08:b-.1;
      for(let y=a+.67;y<end;y+=.81)box('steel',x,x+t*.015,y,y+.027,z+.11,Z-.13,.6);
      box('paint',x,x+t*.022,a+.04,end,z+.23,z+.42);
      box('trim',x,x+t*.022,a+.04,end,z+.43,z+.51);
    }
    box('steel',x,x+t*.029,a,b,Z-.113,Z);
    box('iron',x,x+t*.024,a,b,z-.125,z-.04);
    for(const y of [a+.05,b-.05]){
      box('steel',x,x+t*.027,y-.05,y+.05,z,Z);
      lamp(y<b-.1?'tail':'amber',x,y,Z-.055,.082,.074,.067);
    }
    for(let y=a+.14;y<b-.1;y+=.82)lamp('amber',x,y,z-.084,.078,.111,.06);
    box('steel',x,t*(inner-.035),a-.03,a+.08,z,Z);
    lamp('tail',x*.91,a-.049,h+.09,.13,.06,.089);
  }
  const hw=inner-.042;
  box('steel',-w,w,a-.02,a+.06,h,Z);
  if(g.rollup)shutter(ctx,a,hw,z,h);
  else{
    for(const t of [-1,1]){
      const x=hw*t;
      hinge('barn'+(t<0?'L':'R'),'z',[x,a-.05,z],t*103,()=>{
        box('paint',t*.014,x,a-.045,a+.03,z+.013,h);
        box('enamel',t*.046,x-t*.058,a-.065,a-.04,z+.081,h-.069);
        for(const H of [z+.23,(z+h)/2,h-.24])box('steel',x-t*.26,x+t*.045,a-.088,a-.044,H,H+.069);
        rod('steel',[t*.22,a-.106,z+.05],[t*.22,a-.106,h-.05],.026,6);
        box('iron',t*.18,t*.51,a-.15,a-.086,z+.65,z+.731);
      });
    }
    opening('barn','tail',2*hw,z,h);
    Object.assign(facts.openings[0],{kind:'rear_doors',state:['barnL','barnR']});
  }
  if(g.sideDoor){
    opening('slide','curb',doorB-doorA,z,h);
    facts.openings.at(-1).y=(doorA+doorB)/2;
  }
  if(g.curtain){opening('curtain','curb',b-a-.95,z,h);Object.assign(facts.openings.at(-1),{kind:'curtain_side',state:Array.from({length:12},(_,i)=>'pleat'+i),y:(a+b-.95)/2});}
  if(g.lift)platform(ctx,a,z);
  if(g.attic)attic(ctx,b,w,Z);
  if(g.cold){
    const y=b+.25,base=Z-.54;
    bevel('steel',-.86,.86,b-.02,y+.28,base,g.height-.034,.104);
    bevel('enamel',-.88,.88,b-.04,y+.29,base+.137,g.height-.04,.127);
    for(const t of [-1,1]){
      rod('iron',[t*.414,y,g.height-.05],[t*.414,y,g.height-.021],.218,12);
      for(const x of [-.12,0,.12])bar('steel',[t*.414+x,y-.17,g.height-.021],[t*.414+x,y+.17,g.height-.021],.042);
    }
    for(let i=0;i<4;i++)box('iron',-.62,.62,y+.286,y+.317,base+.22+i*.082,base+.26+i*.082);
    if(g.twin)for(const t of [-1,1]){
      bevel('steel',t*.52-.34,t*.52+.34,b-1.26,b-.36,Z,g.height-.055,.07);
      rod('iron',[t*.52,b-.81,g.height-.056],[t*.52,b-.81,g.height],.27,14);
    }
    facts.extra={chiller:{modules:g.twin?2:1,insulation_m:w-inner}};
  }
  signs(w+.028,a+.26,Math.min(b-(g.sideDoor?2.61:.25),a+2.57),z+.83,.63,g.curtain?[-1]:[-1,1]);
  cargo(inner,a+(g.rollup?.18:.09),b-.082,z,Z-.085-z-(g.rollup?.222:0));
}
