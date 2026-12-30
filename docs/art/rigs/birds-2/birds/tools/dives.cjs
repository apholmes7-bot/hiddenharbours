#!/usr/bin/env node
/* How fast should they fall?  node .../birds/tools/dives.cjs   ->   review/dives.2x.gif
   Herring gull, tern: 6 m down at 2.5 (as it was, frozen), 2.5, 4 and 6 metres a second, side by side at game speed and true size.
   The numbers in the rigs are 2.5; this picture is for choosing, it changes nothing. */
'use strict';
const path=require('path'), X=require('./picture.cjs'), L=require('../../checks/lib.cjs'), { P }=X;
const M=32*Math.cos(40*Math.PI/180), TOP=6, STEP=50, WAIT=700, cw=62, head=18, water=head+34+Math.round(TOP*M), h=water+26;
const birds=[['seagull','glide','dive','splash'],['tern','hover','plunge','dip']], lanes=[[2.5,1],[2.5,0],[4,0],[6,0]], w=birds.length*lanes.length*cw+34, len=WAIT+TOP/2.5*1000+900;
/* which picture: the clip once, then the hold frames in turn (the old drawing holds its last one) */
const at=(R,a,t)=>{ const n=R.ANIMS[a].n, f=Math.floor(t/R.ANIMS[a].ms), m=R.MOTION[a]; if (f<n) return f; return m.hold_frames?m.hold_frames[Math.floor((t-n*R.ANIMS[a].ms)/m.hold_ms)%m.hold_frames.length]:n-1; };
const fr=[], dl=[]; for (let t=0;t<len;t+=STEP){ const im=P.image(w,h,X.hex(X.GROUND.sea)); let i=0;
  for (const [b,wait,dive,hit] of birds) for (const [v,old] of lanes){ const R=(old?L.BEFORE(b):L.load(path.join(L.RIGS2,b+'IsoRig.js'))).R, x=i++*cw+cw/2, s=t-WAIT, T=TOP/v*1000; P.text(im,old?'OLD 2.5':v+' M/S',x-22,3,'#e8e2d2',1); X.shadow(im,x,water,4);
    if (s<0) X.put(im,R,2,wait,Math.floor(t/R.ANIMS[wait].ms)%R.ANIMS[wait].n,x,water-Math.round(TOP*M)); else if (s<T) X.put(im,R,2,dive,at(R,dive,s),x,water-Math.round((TOP-v*s/1000)*M)); else { const f=Math.floor((s-T)/R.ANIMS[hit].ms); if (f<R.ANIMS[hit].n) X.put(im,R,2,hit,f,x,water); else if (b==='seagull') X.put(im,R,2,'float',0,x,water); } }
  X.person(im,w-16,water); fr.push(P.zoom(im,2)); dl.push(STEP); }
X.gif(path.join(L.RIGS2,'review','dives.2x.gif'),fr,dl); console.log('dives: '+fr.length+' pictures, '+w*2+' x '+h*2);
if (process.argv[2]) P.write(process.argv[2],fr[Math.round((WAIT+900)/STEP)]);
