'use strict';
/* pictures for judging: grounds, figures, labels, moving pictures. Built-ins only. */
const path=require('path'), fs=require('fs'), RIGS=path.resolve(__dirname,'..','..','..');
const P=require(path.join(RIGS,'coast-11','png11.js')), LT=require(path.join(RIGS,'coast-11','light11.js'));
const GROUND={ rock:[112,108,100], sand:[196,166,112], sea:[52,104,122], air:[52,104,122], grass:[78,108,62] };
const hex=(c)=>'#'+c.map(v=>Math.round(v).toString(16).padStart(2,'0')).join('');
const night=(im)=>LT.grade(im,'night');
const cell=(R,d,a,f)=>P.wrapRgba(R.render(d,{anim:a,frame:f}),R.W,R.H);
const put=(im,R,d,a,f,x,y)=>P.blit(im,cell(R,d,a,f),x-R.pivot.x,y-R.pivot.y);
const rect=(im,x0,y0,w,h,c)=>{ for (let y=Math.max(0,y0);y<Math.min(im.h,y0+h);y++) for (let x=Math.max(0,x0);x<Math.min(im.w,x0+w);x++){ const i=(y*im.w+x)*4; im.d[i]=c[0];im.d[i+1]=c[1];im.d[i+2]=c[2];im.d[i+3]=255; } };
/* a flat person, 1.8 m: 44 px on the screen (1.8 x 32 x cos 40) */
function person(im,x,y,c){ c=c||[62,74,92]; rect(im,x-3,y-44,6,7,c); rect(im,x-5,y-37,10,18,c); rect(im,x-7,y-36,2,15,c); rect(im,x+5,y-36,2,15,c); rect(im,x-5,y-19,4,19,c); rect(im,x+1,y-19,4,19,c); }
let hens=null; function hen(im,x,y,dir,col){ if (!hens){ hens={}; for (const k of ['red','black','white','buff']){ const f=path.resolve(RIGS,'..','island-yards','Hen_'+k+'.png'); hens[k]=P.read(f); } } P.blit(im,hens[col||'red'],x-16,y-23,{sx:0,sy:32*(dir==null?2:dir),w:32,h:32}); }
const shadow=(im,x,y,rw)=>{ for (let dx=-rw;dx<=rw;dx++) for (let dy=-1;dy<=1;dy++){ if (dx*dx/(rw*rw)+dy*dy/2.2>1) continue; const X=x+dx,Y=y+dy; if (X<0||Y<0||X>=im.w||Y>=im.h) continue; const i=(Y*im.w+X)*4; for (let k=0;k<3;k++) im.d[i+k]*=0.74; } };
const black=(R,d,a,f,c)=>{ const q=R.render(d,{anim:a,frame:f}); for (let i=0;i<q.length;i+=4) if (q[i+3]){ q[i]=c[0];q[i+1]=c[1];q[i+2]=c[2];q[i+3]=255; } return P.wrapRgba(q,R.W,R.H); };

/* ---- GIF: one palette of the exact colours used (up to 255, then the nearest), LZW, loops ---- */
function gif(file, frames, delaysMs){ const w=frames[0].w,h=frames[0].h, pal=new Map(), list=[]; const count=new Map();
  for (const f of frames) for (let i=0;i<f.d.length;i+=4){ const k=f.d[i]<<16|f.d[i+1]<<8|f.d[i+2]; count.set(k,(count.get(k)||0)+1); }
  for (const [k] of [...count].sort((a,b)=>b[1]-a[1]||a[0]-b[0]).slice(0,256)){ pal.set(k,list.length); list.push(k); }
  const near=(k)=>{ if (pal.has(k)) return pal.get(k); let b=0,bd=1e9; const r=k>>16,g=k>>8&255,c=k&255; list.forEach((q,i)=>{ const e=(r-(q>>16))**2+(g-(q>>8&255))**2+(c-(q&255))**2; if (e<bd){ bd=e; b=i; } }); pal.set(k,b); return b; };
  const out=[Buffer.from('GIF89a')], u16=(v)=>Buffer.from([v&255,v>>8]); out.push(u16(w),u16(h),Buffer.from([0xF7,0,0])); const pb=Buffer.alloc(768); list.forEach((k,i)=>{ pb[i*3]=k>>16;pb[i*3+1]=k>>8&255;pb[i*3+2]=k&255; }); out.push(pb, Buffer.from([0x21,0xFF,11]),Buffer.from('NETSCAPE2.0'),Buffer.from([3,1,0,0,0]));
  let carry=0; frames.forEach((f,n)=>{ const want=delaysMs[n]/10+carry, dl=Math.max(2,Math.round(want)); carry=want-dl; out.push(Buffer.from([0x21,0xF9,4,4]),u16(dl),Buffer.from([0,0,0x2C,0,0,0,0]),u16(w),u16(h),Buffer.from([0,8]));
    const px=new Uint8Array(w*h); for (let i=0;i<px.length;i++) px[i]=near(f.d[i*4]<<16|f.d[i*4+1]<<8|f.d[i*4+2]); out.push(lzw(px)); }); out.push(Buffer.from([0x3B])); fs.writeFileSync(file,Buffer.concat(out)); }
function lzw(px){ const bytes=[]; let acc=0,nb=0,size=9,next=258; let dict=new Map(); const emit=(c)=>{ acc|=c<<nb; nb+=size; while (nb>=8){ bytes.push(acc&255); acc>>>=8; nb-=8; } }; emit(256); let cur=px[0];
  for (let i=1;i<px.length;i++){ const k=cur*256+px[i], v=dict.get(k); if (v!==undefined){ cur=v; continue; } emit(cur); if (next<4096){ dict.set(k,next++); if (next-1===(1<<size)&&size<12) size++; } else { emit(256); dict=new Map(); next=258; size=9; } cur=px[i]; }
  emit(cur); emit(257); if (nb>0) bytes.push(acc&255); const o=[]; for (let i=0;i<bytes.length;i+=255){ const c=bytes.slice(i,i+255); o.push(Buffer.from([c.length]),Buffer.from(c)); } o.push(Buffer.from([0])); return Buffer.concat(o); }
module.exports={ P, LT, GROUND, hex, night, cell, put, rect, person, hen, shadow, black, gif, RIGS };
