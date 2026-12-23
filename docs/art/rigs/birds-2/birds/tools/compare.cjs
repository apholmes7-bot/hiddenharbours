#!/usr/bin/env node
/* Old beside new, the last pass of this folder:  node .../birds/tools/compare.cjs <bird> [out folder] [--grey]
   "Old" is the rig as it stood at the commit BEFORE, read out of git (a shallow clone: git fetch origin <commit> first).
   review/<bird>/<bird>-3-stills.1x.png / .4x.png   states at eight facings (4x: five) on sand, sea and rock, noon, dusk and plain grey, old left, new right
   review/<bird>/<bird>-3-flight.2x.gif             flying clips at game speed at four headings, old above new
   What is shown is in SHOW. */
'use strict';
const fs=require('fs'), path=require('path'), X=require('./picture.cjs'), L=require('../../checks/lib.cjs'); const { P }=X;
const SHOW={
  eagle:{ stills:[['sea','fly',0],['sea','fly',4],['sand','fly',6],['rock','glide',0],['sea','snatch',2],['rock','land',3],['rock','launch',1],['sand','perch',0]], flight:[['fly'],['glide'],['snatch']] },
  heron:{ stills:[['sea','fly',0],['sea','fly',4],['rock','fly',6],['sand','glide',0],['sea','takeoff',2],['sand','land',1],['sand','stand_dry',0],['sea','swallow',0]], flight:[['fly'],['glide'],['swallow']] },
  crow:{ stills:[['rock','stand',0],['sand','walk',2],['grass','peck',0],['sand','perch',0],['rock','alert',0],['sea','fly',4],['sea','glide',0],['sea','carry',3]], flight:[['fly'],['glide'],['carry']] },
  tern:{ stills:[['sea','plunge',0],['sea','plunge',1],['sea','plunge',2],['sea','plunge',3],['rock','stand',0],['sand','stand',0]], flight:[['fly'],['plunge']] },
  eider:{ stills:[['sea','float',0],['rock','stand',0],['sand','walk',2],['sea','float_hen',0],['sea','fly',4],['sea','glide',0]], flight:[['fly'],['glide'],['fly_hen']] },
  blackduck:{ stills:[['sea','float',0],['rock','stand',0],['sand','walk',2],['sand','stand',0],['sea','fly',4],['sea','glide',0]], flight:[['fly'],['glide']] },
  seagull:{ stills:[['sea','float',0],['rock','stand',0],['sand','walk',2],['sand','call',1],['sea','fly',4],['sea','glide',0]], flight:[['fly'],['glide'],['dive']] },
  blackback:{ stills:[['sea','float',0],['rock','stand',0],['sand','walk',2],['sand','call',1],['sea','fly',4],['sea','glide',0]], flight:[['fly'],['glide'],['dive']] },
};
const name=process.argv[2], OUT=path.resolve(process.argv[3]||path.join(__dirname,'..','..','review',name)); fs.mkdirSync(OUT,{recursive:true});
const N=L.load(path.join(L.RIGS2,name+'IsoRig.js')).R, O=L.BEFORE(name).R, T=SHOW[name];
const grey=(im)=>{ const o=P.image(im.w,im.h,'#000000'); for (let i=0;i<im.d.length;i+=4){ const v=Math.round(im.d[i]*0.299+im.d[i+1]*0.587+im.d[i+2]*0.114); o.d[i]=o.d[i+1]=o.d[i+2]=v; o.d[i+3]=255; } return o; };
const dusk=(im)=>X.LT.grade(im,'sunset');
/* the cell cut down to what these pictures use, the same for old and new */
function box(list){ let x0=99,x1=0,y0=199,y1=0; for (const R of [O,N]) for (const [a,f] of list) for (let d=0;d<8;d++){ const p=R.render(d,{anim:a,frame:Math.min(f,R.ANIMS[a].n-1)}); for (let y=0;y<R.H;y++) for (let x=0;x<R.W;x++) if (p[(y*R.W+x)*4+3]){ x0=Math.min(x0,x-R.pivot.x);x1=Math.max(x1,x-R.pivot.x);y0=Math.min(y0,y-R.pivot.y);y1=Math.max(y1,y-R.pivot.y); } } return { x0:x0-3,y0:y0-3,w:x1-x0+7,h:y1-y0+7 }; }
{ const G=T.stills, b=box(G.map(g=>[g[1],g[2]])), cw=Math.max(b.w,26), ch=b.h+8, board=(R,tag)=>{ const im=P.image(cw*8,ch*G.length,'#000000'); G.forEach(([g,a,f],r)=>{ X.rect(im,0,r*ch,im.w,ch,X.GROUND[g]); for (let d=0;d<8;d++) X.put(im,R,d,a,f,d*cw-b.x0+((cw-b.w)>>1),r*ch+8-b.y0); P.text(im,tag+' '+a+' '+f,2,r*ch+2,'#e8e2d2',1); }); return im; };
  const o=board(O,'OLD'), n=board(N,'NEW'), rows=[[o,n],[dusk(o),dusk(n)],[grey(o),grey(n)]], im=P.image(o.w*2+4,(o.h+4)*3-4,'#000000'); rows.forEach((q,r)=>q.forEach((b,i)=>P.blit(im,b,i*(o.w+4),r*(o.h+4)))); P.write(path.join(OUT,name+'-3-stills.1x.png'),im);
  const w5=cw*5, two=P.image(w5*2+4,o.h,'#000000'); [o,n].forEach((q,i)=>P.blit(two,P.crop(q,0,0,w5,q.h),i*(w5+4),0)); P.write(path.join(OUT,name+'-3-stills.4x.png'),P.zoom(two,4)); }   // five headings: the other three are their mirror
if (T.flight){ const list=T.flight, heads=[1,2,3,4], all=[]; for (const [a] of list) for (let f=0;f<N.ANIMS[a].n;f++) all.push([a,f]); const b=box(all), cw=b.w, ch=b.h, w=cw*heads.length*list.length, one=(t,z)=>{ const im=P.image(w,ch*2,X.hex(X.GROUND.air)); [O,N].forEach((R,r)=>list.forEach(([a],i)=>heads.forEach((d,k)=>{ const A=R.ANIMS[a], T0=A.n*A.ms, tt=R.MOTION[a].loop?t%T0:Math.min(T0-1,t%(T0+500)); X.put(im,R,d,a,Math.floor(tt/A.ms),(i*heads.length+k)*cw-b.x0,r*ch-b.y0); }))); P.text(im,'OLD',2,2,'#e8e2d2',1); P.text(im,'NEW',2,ch+2,'#e8e2d2',1); return P.zoom(im,z); };
  const fr=[],dl=[], step=T.step||N.ANIMS[list[0][0]].ms, len=T.len||step*16; for (let t=0;t<len;t+=step){ fr.push(one(t,2)); dl.push(step); } X.gif(path.join(OUT,name+'-3-flight.2x.gif'),fr,dl); }
console.log('old beside new, '+name);
