#!/usr/bin/env node
/* The judging sheets of one bird, old beside new:  node .../birds/tools/gate.cjs <bird> [out folder]
   <bird>-old-new.1x.png / .4x.png · <bird>-clips.3x.png · <bird>-shore.1x.png (noon and night) · <bird>-motion.4x.gif */
'use strict';
const fs=require('fs'), path=require('path'), X=require('./picture.cjs'), L=require('../../checks/lib.cjs'); const { P }=X;
const name=process.argv[2], OUT=path.resolve(process.argv[3]||path.join(__dirname,'..','..','review',name)); fs.mkdirSync(OUT,{recursive:true});
const N=L.load(path.join(L.RIGS2,name+'IsoRig.js')).R, of=path.join(L.RIGS,name+'IsoRig.js'), O=fs.existsSync(of)?L.load(of).R:null;
const T=JSON.parse(fs.readFileSync(path.join(__dirname,'..',name+'.bird.json'),'utf8')).gate;
const cw=Math.max(N.W,O?O.W:0,56)+4, rowH=Math.max(N.H,O?O.H:0)-(N.H>70?20:4), up=Math.round(rowH*0.76);
/* 1. each line: a pose at eight facings, old above new, by day and by night, with hen and person */
function board(R, tag){ const rows=[]; for (const [g,a,f,alt] of T.facings) rows.push([g,a,f,alt||0]); const w=8*cw+110, im=P.image(w,rows.length*rowH,'#000000');
  rows.forEach(([g,a,f,alt],r)=>{ const y=r*rowH, by=y+up; X.rect(im,0,y,w,rowH,X.GROUND[g]); if (!R.POSE[a]){ P.text(im,tag+' HAS NO '+a,6,y+6,'#e8e2d2',1); return; } if (g!=='sea'){ X.person(im,w-24,by); X.hen(im,w-64,by); } else X.person(im,w-24,by);
    for (let d=0;d<8;d++) X.put(im,R,d,a,f,Math.round((d+0.5)*cw),by-alt); P.text(im,tag+' '+a,3,y+3,'#e8e2d2',1); }); return im; }
const boards=[]; if (O) boards.push(board(O,'OLD')); boards.push(board(N,'NEW')); const all=[...boards,...boards.map(X.night)], W=all[0].w, H=all[0].h, cols=O?2:1;
const sheet=P.image(W*cols+(cols-1)*4,H*2+4,'#000000'); all.forEach((b,i)=>P.blit(sheet,b,(i%cols)*(W+4),Math.floor(i/cols)*(H+4))); P.write(path.join(OUT,name+'-old-new.1x.png'),sheet);
const four=(b,i)=>P.write(path.join(OUT,name+'-'+(i?'new':(O?'old':'new'))+'.4x.png'),P.zoom(b,b.w*4<=4096&&b.h*4<=4096?4:3)); boards.forEach(four);
/* 2. every clip as a strip, one facing each */
{ const A=N.AORDER, most=Math.max(...A.map(a=>N.ANIMS[a].n)), sh=N.H+2, im=P.image(70+most*(N.W+2),A.length*sh,'#000000'); A.forEach((a,r)=>{ const s=(N.CLIPS||[]).find(c=>c.id===a)||{}, g=s.surface==='water'||s.surface==='air'||s.surface==='wading'?'sea':'rock'; X.rect(im,0,r*sh,im.w,sh,X.GROUND[g]); P.text(im,a,2,r*sh+4,'#e8e2d2',1); for (let f=0;f<N.ANIMS[a].n;f++) X.put(im,N,(T.clipDir||{})[a]||2,a,f,70+f*(N.W+2)+N.W/2,r*sh+N.pivot.y); }); P.write(path.join(OUT,name+'-clips.2x.png'),P.zoom(im,im.h*2<=4096?2:1)); }
/* 3. on the shore */
{ const S=require(path.join(L.RIGS,'coast-11','scene11.js')); const day=S.scene('new','noon',{shore:true,villager:true}), nt=S.scene('new','night',{shore:true,villager:true}); const paste=(im,g)=>{ for (const [a,f,d,x,y,alt] of T.shore){ const q=P.wrapRgba(N.render(d,{anim:a,frame:f}),N.W,N.H); if (alt) X.shadow(im,x,y,Math.round(N.BODY.wingspan_m*5)); P.blit(im,g?X.night(q):q,x-N.pivot.x,y-N.pivot.y-(alt||0)); } return im; };
  const im=P.image(768,1028,'#000000'); P.blit(im,paste(day,0),0,0); P.blit(im,paste(nt,1),0,516); P.write(path.join(OUT,name+'-shore.1x.png'),im); }
/* 4. moving, at game speed: clips side by side, old over new where the old has the clip */
{ const M=T.motion, dt=33, len=3600, z=3, cells=[]; for (const [a,d,g] of M){ if (O&&O.POSE[a]) cells.push([O,a,d,g]); cells.push([N,a,d,g]); } const cc=Math.min(8,cells.length), rr=Math.ceil(cells.length/cc), w=Math.max(N.W,O?O.W:0), h=rowH, fr=[],dl=[];
  for (let t=0;t<len;t+=dt){ const im=P.image(cc*w,rr*h,'#000000'); cells.forEach(([R,a,d,g],i)=>{ const x=(i%cc)*w,y=Math.floor(i/cc)*h; X.rect(im,x,y,w-1,h-1,X.GROUND[g]); const A=R.ANIMS[a], m=R.MOTION[a], once=!m.loop, T0=A.n*A.ms, tt=once?t%(T0+500):t%T0, f=Math.min(A.n-1,Math.floor(tt/A.ms)); X.put(im,R,d,a,f,x+w/2,y+up); P.text(im,(R===O?'OLD ':'')+a,x+2,y+2,'#e8e2d2',1); }); fr.push(P.zoom(im,z)); dl.push(dt); } X.gif(path.join(OUT,name+'-motion.3x.gif'),fr,dl); }
console.log('review sheets of '+name+' in '+path.relative(process.cwd(),OUT));
