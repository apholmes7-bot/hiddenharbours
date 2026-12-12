// A wharf hauler. All side boards, pockets and rear stakes lift out as one kit.
const model = {
  key:'wharf_stake', label:'Wharf stake truck', job:'supply', reference:'ConvBoxIso', workHood:true,
  nose:3.5, tail:-4.19, width:2.46, height:2.87, cabTop:2.73, cabBack:.61,
  axF:2.48, axR:-2.18, wheelR:.42, frontWX:.89, dual:true,
  mass:4340, payload:4200, tow:3000,
  variants:[{id:'stake', sides:true}, {id:'flat', mass:4100, payload:4440}]
};

function coachwork({g, facts, box, bar, hinge, cargo, opening, signs, deck}) {
  const a=-3.99, b=.51, z=1.14, w=1.21;
  deck(w,a,b,z);
  // Tall welded headboard with a barred sightline through to the cab.
  for(const x of [-1.16,-.67,.67,1.16]) box('iron',x-.045,x+.045,b-.09,b,z,g.height);
  for(const h of [z+.25,z+.5,z+.75,2.66,2.8]) box('paint',-w,w,b-.11,b-.02,h,h+.07);
  for(let i=-4;i<=4;i++) bar('steel',[i*.24,b-.06,1.94],[i*.24,b-.06,2.68],.04);
  if(g.sides) {
    for(const s of [-1,1]) {
      for(let i=0;i<6;i++) {
        const y=a+.11+i*.85;
        box('iron',s*1.145,s*1.22,y,y+.075,z-.16,z+1.05);
        box('steel',s*1.13,s*1.23,y-.022,y+.097,z-.14,z+.025);
      }
      for(let j=0;j<4;j++) box(j===3?'paint':'wood',s*1.1,s*1.15,a+.09,b-.12,z+.07+j*.245,z+.25+j*.245);
    }
    hinge('gate','x',[0,a,z],94,()=>{
      for(let i=0;i<4;i++) box('wood',-1.1,1.1,a,a+.058,z+.07+i*.245,z+.25+i*.245);
      for(const x of [-1,-.48,.48,1]) box('paint',x-.04,x+.04,a-.04,a,z,z+1.04);
    });
    opening('gate','tail',2.2,z,null);
    facts.openings[0].kind='tailgate';
  }
  cargo(g.sides?1.1:w,a+.06,b-.11,z,null);
  signs(g.sides?1.23:w,-2.5,-1.03,g.sides?1.46:.96,g.sides?.45:.17);
}
