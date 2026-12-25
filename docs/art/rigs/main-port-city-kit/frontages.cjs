'use strict';

// A frontage begins at its street door. Depth runs inland, as in the plaza bake.
const frontages = {
  grocer: {
    id: 'kettle', w: 9, d: 9, fl: [4.20,2.70], clad: 'clapG', dress: 'trimW',
    top: {t: 'gable', rise: 2.55, ov: .35, roof: 'roofA', rtex: 'roofSh', attic: 'cap'},
    bays: [{w: 9, n: 3, up: 'cap', s: {word: 'KETTLE STORES', sign: 'awnG', ink: 'cream', frame: 'green',
      door: 'C', dw: 1.24, disp: 'shelves', goose: true, aw: {t: 'stripe', m: ['awnG','cream'], pj: 1.05, drop: .40}}}],
    roof: {chim: [[-4,6.8]]},
  },
  draper: {
    id: 'bolt', w: 8, d: 9, fl: [4.20,2.85], clad: 'clapB', up: 'hood',
    top: {t:'false',rise:1.45,par:.55,roof:'seam',rtex:'seam',cor:'bracket'},
    bays: [{w:8,n:2,ww:1.14,shut:'trimW',s:{word:'BOLT HOUSE',sign:'cream',
      ink:'navy',frame:'navy',door:'L',dw:1.24,disp:'clothes',goose:true}}],
    roof:{chim:[[3.55,3.2],[3.55,6.8]]},
  },
  tap: {
    id: 'latch', w: 10, d: 10, fl: [4.25,3.05], clad: 'brick', dress: 'stoneL', up: 'round', darkFlats:.38, seed:13,
    top: {t: 'gable', rise: 2.15, roof: 'roofA', rtex: 'roofSh', ov: .25},
    bays: [{w: 10, n: 4, ww: .98, s: {word: 'LATCH & KEG', sign: 'brickD', ink: 'cream',
      frame: 'awnK', door: 'R', dw: 1.24, disp: 'wine', goose: true, aw:{t:'solid',m:['awnG'],word:'PUBLIC HOUSE',ink:'cream',pj:1.27,drop:.48}}}],
    roof: {chim: [[-4.55,2.8]]},
  },
};
module.exports = frontages;

// Fit cross-ridge roofs to the market and public house. Keep the street builder's
// shop fit-out intact. The local builder exists only in this proof's host.
function fitRoofs(host) {
  const ns=host.NmcStores, build=ns.B.msBlock;
  const {F,box,plate,stick,TEX,md}=ns.lib;
  function shingles(u,v) {
    const row=Math.floor(v/.2);
    const courseU=u+(row%2)*.17;
    if(md(v,.2)<.035 || md(courseU,.34)<.024) return -1;
    const tile=Math.floor(courseU/.34);
    return ns.lib.hsh(tile,row,19)<.14 ? 1 : 0;
  }
  function fitOpenings(C){
    // Keep the street-kit sill, fascia and upper storeys. The screenshot door
    // leaf is 2.33 m, with a separate transom to the original shop head.
    const floor=.15, head=3.3;
    const {id,w}=C.s.o;
    // Keep the passage over each entrance open. The market has two blinds.
    if(id==='kettle'){
      C.out=C.out.filter(f=>!['awning','awning.valance'].includes(f.tag) ||
        Math.abs(f.v.reduce((sum,p)=>sum+p[0],0)/f.v.length)>.96);
    }
    const gap=1.72, fixedEnd=w/2;
    for(const f of C.out){
      const cloth=f.tag==='awning'||f.tag==='awning.valance'||f.tag==='awning.arm';
      const valanceWord=id==='latch' && f.tag==='sign.letter' && f.v.every(p=>p[1]>1.2);
      if(id==='latch' && (cloth||valanceWord)){
        f.v=f.v.map(([x,y,z])=>[fixedEnd+(x-fixedEnd)*(1-gap/w),y,z]);
      }
    }
    for(const f of C.out){
      f.v=f.v.map(([x,y,z])=>{
        const h=z-floor;
        if(h<=0 || h>=head) return [x,y,z];
        const drop=h<2.62 ? .29*h/2.62 : .29*(head-h)/(head-2.62);
        return [x,y,z-drop];
      });
    }
  }
  ns.B.msBlock=function(C) {
    const o=C.s.o;
    if(o.id!=='kettle' && o.id!=='latch'){
      build(C);
      if(o.id==='bolt') fitOpenings(C);
      return;
    }
    const rise=o.top.rise;
    const base={...C.s,o:{...o,top:{...o.top,rise:.02},roof:{}}};
    const shell={...C,s:base};
    build(shell);
    C.out=shell.out.filter(f=>!(/^(roof\.|gable\.barge)/.test(f.tag||'')));
    C.dims=shell.dims;
    fitOpenings(C);
    const z=o.fl.reduce((a,b)=>a+b), l=-o.w/2-.25,r=-l;
    const back=o.d+.25,front=-.28, ridge=o.d*.49, high=z+rise;
    const inset=o.id==='latch'?2.5:0, left=l+inset,right=r-inset;
    const mat=o.id==='latch'?'slateK':'roofA';
    function pitch(p,side=false,backSlope=false) {
      F(C,p,mat,{tag:'roof.plane',uv:p.map(([x,y,h])=>[side?y:x,(h-z)*Math.hypot(ridge-front,rise)/rise]),tex:backSlope ? (u,v)=>md(v,.20)<.04?-1:0 : shingles});
    }
    pitch([[l,front,z],[r,front,z],[right,ridge,high],[left,ridge,high]]);
    pitch([[r,back,z],[l,back,z],[left,ridge,high],[right,ridge,high]],false,true);
    for(const [end,tip] of [[l,left],[r,right]]) {
      const p=[[end,front,z],[end,back,z],[tip,ridge,high]];
      if(inset) pitch(p,true);
      else F(C,p,o.clad,{tag:'roof.end',tex:TEX.clap,uv:p.map(([x,y,h])=>[y,h])});
    }
    stick(C,[left,ridge,high+.035],[right,ridge,high+.035],.14,mat,{tag:'roof.ridge'});
    box(C,l,r,front-.04,front+.12,z-.18,z+.01,o.dress,{tag:'roof.fascia'});
    function chimney(x,y,h) {
      box(C,x-.34,x+.34,y-.30,y+.30,z,h,'brick',{tag:'roof.chimney',tex:TEX.brick});
      box(C,x-.41,x+.41,y-.37,y+.37,h,h+.15,'stoneL',{tag:'roof.chimneyCap'});
      for(const dx of [-.17,.17]) box(C,x+dx-.10,x+dx+.10,y-.13,y+.13,h+.15,h+.48,'brickD',{tag:'roof.pot'});
    }
    chimney(o.id==='kettle'?l+1:r-1.4,ridge+.8,high+.95);
    if(o.id==='kettle'){
      const y=1.7, half=1.03, sill=z+.69, eave=sill+.91;
      box(C,-half,half,y,y+1.8,sill,eave,'clapG',{tag:'dormer.cheek',tex:TEX.clap});
      plate(C,-.64,.64,y-.01,sill+.08,eave-.08,'trimW');
      plate(C,-.54,.54,y-.03,sill+.17,eave-.16,'glass',{em:'dim:attic'});
      box(C,-.04,.04,y-.05,y,sill+.12,eave-.10,'trimW');
      F(C,[[-half,y,eave],[half,y,eave],[0,y,eave+.52]],'clapG');
      for(const x of [-half-.12,half+.12]) pitch([[x,y-.15,eave],[x,y+1.85,eave],[0,y+1.85,eave+.57],[0,y-.15,eave+.57]],true);
    }
    C.dims.h=Math.max(C.dims.h,high+1.5);
  };
}
Object.defineProperty(module.exports,'fitRoofs',{value:fitRoofs});
