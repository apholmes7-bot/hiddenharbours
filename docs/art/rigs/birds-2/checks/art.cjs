'use strict';
/* the picture checks. Every one takes a rig (old or new) and gives a list of faults; an empty list is a pass. */
const L=require('./lib.cjs'); const { fs, path, mask, xorOver, sha }=L;
const LIMIT={ footPx:1.0, twin:0.045, snapRatio:2.6, snapFloor:0.52, joinMax:0.80, apart:0.15, spanM:0.10, clear:2, darkDay:12, darkNight:7 };
const frames=(R,a)=>Array.from({length:R.ANIMS[a].n},(_,i)=>i), D8=[0,1,2,3,4,5,6,7];
const rgbOf=(h)=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16));

/* dots.cjs' own two counts, on the whole sheet, eye pixels listed apart (an eye is one pixel at this size) */
function dots(G){ const R=G.R,{W,H}=R; let iso=0,chk=0,eye=0; const eyes=new Set((R.MATS.eye?R.MATS.eye.ramp:[]).map(h=>rgbOf(h).join())), where=[];
  for (const a of R.AORDER) for (const f of frames(R,a)) for (const d of D8){ const p=G.cell(a,f,d), op=(x,y)=>x>=0&&y>=0&&x<W&&y<H&&p[(y*W+x)*4+3]>=128, eq=(i,j)=>p[i]===p[j]&&p[i+1]===p[j+1]&&p[i+2]===p[j+2];
    for (let y=0;y<H;y++) for (let x=0;x<W;x++){ if (!op(x,y)) continue; const i=(y*W+x)*4; let alone=true,any=false;
      for (let dy=-1;dy<=1&&alone;dy++) for (let dx=-1;dx<=1;dx++){ if (!dx&&!dy||!op(x+dx,y+dy)) continue; any=true; if (eq(i,((y+dy)*W+x+dx)*4)){ alone=false; break; } }
      if (alone&&any){ if (eyes.has([p[i],p[i+1],p[i+2]].join())) eye++; else { iso++; if (where.length<6) where.push(a+f+' d'+d+' '+x+','+y+' rgb '+[p[i],p[i+1],p[i+2]]); } }
      if (op(x+1,y)&&op(x,y+1)&&op(x+1,y+1)){ const b=i+4,c=i+W*4,e=c+4; if (eq(i,e)&&eq(b,c)&&!eq(i,b)) { chk++; if (where.length<6) where.push('checker '+a+f+' d'+d+' '+x+','+y); } } } }
  return { iso,chk,eye,faults: iso||chk ? ['lone pixels '+iso+', checker cells '+chk+'  e.g. '+where.join(' | ')] : [] }; }

/* a closed surface must never show its inside: draw the one-sided faces with a depth buffer and count samples whose nearest
   face looks away from the camera */
function faces(G){ const R=G.R, out=[]; const list=R.AORDER.map(a=>[a,0]); let bad=0, all=0; const {W,H}=R;
  for (const [a,f] of list) for (const d of D8){ const B=R.camBasis({dir:d}), F=G.raw(a,f,d).F, z=new Float32Array(W*H*4).fill(Infinity), b=new Uint8Array(W*H*4); const w=W*2,h=H*2;
    for (const q of F){ if (q.ds) continue; const v=q.v.map(p=>R.projVert(p[0],p[1],p[2],B)); const e1=[v[1].xr-v[0].xr,v[1].yr-v[0].yr,v[1].zr-v[0].zr],e2=[v[2].xr-v[0].xr,v[2].yr-v[0].yr,v[2].zr-v[0].zr], ny=e1[2]*e2[0]-e1[0]*e2[2], nz=e1[0]*e2[1]-e1[1]*e2[0], back=(ny*B.ce-nz*B.se)>1e-9;
      for (let t=1;t+1<v.length;t++){ const [p,r,s]=[v[0],v[t],v[t+1]], ar=(r.sx-p.sx)*(s.sy-p.sy)-(s.sx-p.sx)*(r.sy-p.sy); if (Math.abs(ar)<1e-6) continue;
        for (let y=Math.max(0,Math.floor(Math.min(p.sy,r.sy,s.sy)*2));y<=Math.min(h-1,Math.ceil(Math.max(p.sy,r.sy,s.sy)*2));y++) for (let x=Math.max(0,Math.floor(Math.min(p.sx,r.sx,s.sx)*2));x<=Math.min(w-1,Math.ceil(Math.max(p.sx,r.sx,s.sx)*2));x++){ const X=(x+0.5)/2,Y=(y+0.5)/2, w0=((r.sx-X)*(s.sy-Y)-(s.sx-X)*(r.sy-Y))/ar,w1=((s.sx-X)*(p.sy-Y)-(p.sx-X)*(s.sy-Y))/ar,w2=1-w0-w1; if (w0<0||w1<0||w2<0) continue; const dd=w0*p.d+w1*r.d+w2*s.d,i=y*w+x; if (dd<z[i]){ z[i]=dd; b[i]=back?1:0; } } } }
    for (let i=0;i<z.length;i++) if (z[i]<Infinity){ all++; bad+=b[i]; } }
  const pct=bad/all*100; if (pct>1.5) out.push('inside of the bird shows on '+pct.toFixed(1)+' % of its closed surface (limit 1.5 %: the open root of a bill may show a sample)'); return { pct, faults:out }; }

/* standing foot: carried forward at the stated speed, a sole on the ground must stay where it is */
function feet(G){ const R=G.R, out=[]; for (const a of R.AORDER){ const m=R.MOTION[a]; if (!/^(walk|stalk|walk_dry|waddle)$/.test(a)||!(m.v>0)) continue; const n=R.ANIMS[a].n, step=m.v*R.ANIMS[a].ms/1000, P=frames(R,a).map(f=>G.raw(a,f,2).anchors); let worst=0;
    const low=P.reduce((q,p)=>Math.min(q,p.footL[2],p.footR[2]),9);
    for (let s=0;s<n;s++){ // every stance: follow a foot as long as it is down
      for (const k of ['footL','footR']){ let i=s,run=0; if (P[s][k][2]>low+0.004) continue; const x0=P[s][k][1]; for (let g=1;g<n;g++){ i=(s+g)%n; if (P[i][k][2]>low+0.004) break; const o=k==='footL'?'footR':'footL'; run=Math.abs(P[i][k][1]+step*g-x0)*32; if (P[i][o][2]<=low+0.004&&P[(s+g-1)%n][o][2]<=low+0.004&&P[i][k][1]>P[(s+g-1)%n][k][1]) break; worst=Math.max(worst,run); } } }
    if (worst>LIMIT.footPx+0.001) out.push(a+': a standing foot slides '+worst.toFixed(1)+' px'); }
  return { faults:out }; }

/* a mark is there in every frame of a clip or in none, as long as the head keeps its heading */
function marks(G){ const R=G.R, out=[]; const mats=['eye','gular','cap','stripe','bill'].filter(m=>R.MATS[m]&&!(m==='stripe')).concat(R.MARKMATS||[]);
  for (const a of R.AORDER){ const n=R.ANIMS[a].n; if (n<2) continue; const hy=frames(R,a).map(f=>(R.POSE[a][f].hy||0)), hp=frames(R,a).map(f=>(R.POSE[a][f].hp||0)); if (Math.max(...hy)-Math.min(...hy)>0.12||(R.HEADFREE||[]).includes(a)||/^(dive|surface|gulp|swallow|strike|tipup|plunge|rise)$/.test(a)||Math.max(...hp)-Math.min(...hp)>0.20) continue;
    for (const d of D8) for (const m of mats){ if ((R.MARKMATS||[]).includes(m)&&!R.MOTION[a].loop) continue;   /* a wing patch goes out of sight when a wing opens or folds: held in the loops */
      const set=new Set(R.MATS[m].ramp.map(h=>rgbOf(h).join())); const c=frames(R,a).map(f=>{ const p=G.cell(a,f,d); let k=0; for (let i=0;i<p.length;i+=4) if (p[i+3]===255&&set.has([p[i],p[i+1],p[i+2]].join())) k++; return k; });
      const on=c.filter(k=>k>0).length; if (on>0&&on<n) out.push(a+' d'+d+': '+m+' '+c.join(' ')); } }
  return { faults:out }; }

/* pictures of one clip against each other, lined up on the body so that a climb is not counted as a change of shape */
const zOf=(G,a,f)=>Math.round((G.R.POSE[a][f].z||0)*32*0.766);
function diff(G,a,f,b,g,align){ let s=0; for (const d of D8) s+=xorOver(mask(G,a,f,d),mask(G,b,g,d),0,align?zOf(G,a,f)-zOf(G,b,g):0); return s/8; }
const colourDiff=(G,a,f,g)=>{ let x=0,u=0; for (const d of D8){ const p=G.cell(a,f,d),q=G.cell(a,g,d); for (let i=0;i<p.length;i+=4){ if (!p[i+3]&&!q[i+3]) continue; u++; if (Math.abs(p[i]-q[i])+Math.abs(p[i+1]-q[i+1])+Math.abs(p[i+2]-q[i+2])+Math.abs(p[i+3]-q[i+3])>24) x++; } } return x/u; };
function twins(G){ const R=G.R, out=[]; for (const a of R.AORDER){ const m=R.MOTION[a],n=R.ANIMS[a].n; if (n<3||(!(m.v>0)&&!m.next)) continue; if (/float|swim/.test(a)) continue;
    for (let i=0;i<n;i++) for (let j=i+1;j<n;j++){ const s=diff(G,a,i,a,j,false), c=colourDiff(G,a,i,j), foot=/walk|stalk/.test(a); if (foot? c<0.02 : (c<0.12||s<LIMIT.twin)) out.push(a+' f'+i+' and f'+j+' are one picture ('+(s*100).toFixed(1)+' % outline, '+(c*100).toFixed(1)+' % colour)'); } }
  return { faults:out }; }
function snaps(G,report){ const R=G.R, out=[]; for (const a of R.AORDER){ const n=R.ANIMS[a].n, st=[]; const loop=R.MOTION[a].loop||(G.clipLoop&&G.clipLoop(a)); for (let i=0;i+1<n+(loop&&n>2?1:0);i++) st.push([i,(i+1)%n,diff(G,a,i,a,(i+1)%n,true)]);
    if (st.length>1){ const s=st.map(q=>q[2]).sort((p,q)=>p-q), med=s[s.length>>1]; for (const [i,j,v] of st) if (v>LIMIT.snapFloor&&v>med*(loop?1.8:1.35)||v>LIMIT.snapRatio*med&&v>0.35) out.push(a+' f'+i+'>f'+j+' jumps '+(v*100).toFixed(0)+' % (the clip\'s middle step is '+(med*100).toFixed(0)+' %)'); if (report) report.push(a+': '+st.map(q=>(q[2]*100).toFixed(0)).join(' ')); }
    const nx=R.MOTION[a].next; if (nx&&R.POSE[nx]&&!(a==='dive')&&!(R.HIDDEN_JOIN||[]).includes(a)){ const v=diff(G,a,n-1,nx,0,true), med=st.length?st.map(q=>q[2]).sort((p,q)=>p-q)[st.length>>1]:v; if (report) report.push('   '+a+'>'+nx+' '+(v*100).toFixed(0)); if (v>LIMIT.joinMax||(v>0.40&&v>med*1.35)) out.push('join '+a+' > '+nx+' jumps '+(v*100).toFixed(0)+' % (middle step '+(med*100).toFixed(0)+' %)'); } }
  return { faults:out }; }

/* the game's reader (SeagullSidecarReader.cs), rule by rule */
function sidecar(json, rigBytes){ const out=[], g=typeof json==='string'?JSON.parse(json):json;
  if (g.schema!=='hidden-harbours/creature-gameplay@1') out.push('schema'); if (rigBytes){ if (rigBytes.includes(13)) out.push('CR in the rig'); if (g.derivedFromRigSha256!==sha(rigBytes)) out.push('stale: derivedFromRigSha256'); }
  const f=g.frame||{}; if (!(f.cell&&f.cell.length>1&&f.pivot&&f.pivot.length>1&&f.dirs>0&&f.scale_px_per_m>0)) out.push('frame'); if (!(g.creature&&g.creature.wingspan_m>0)) out.push('creature.wingspan_m');
  const S=g.STATES||{}; if (!Object.keys(S).length) out.push('no STATES'); for (const [k,s] of Object.entries(S)) if (!((s.frames|0)>0&&(s.ms|0)>0)) out.push(k+': frames or ms not above 0');
  if (!(g.TRANSITIONS||[]).length) out.push('no TRANSITIONS'); for (const t of g.TRANSITIONS||[]){ if (!S[t[0]]) out.push('transition from '+t[0]+', not a state'); if (!S[t[1]]) out.push('transition to '+t[1]+', not a state'); }
  for (const [k,s] of Object.entries(S)) if (s.next&&!(g.TRANSITIONS||[]).some(t=>t[0]===k&&t[1]===s.next)) out.push(k+'.next '+s.next+' has no transition'); else if (s.next&&!S[s.next]) out.push(k+'.next '+s.next+', not a state');
  if (!(g.FLOCK&&g.FLOCK.flee_radius_m>0)) out.push('FLOCK.flee_radius_m missing: the only place where the game looks'); return { faults:out }; }

function size(G){ const R=G.R, out=[], {W,H}=R; const a=R.anchors(0,{anim:'glide',frame:0}), span=Math.abs(a.wingR.dx-a.wingL.dx)/32; if (Math.abs(span-R.BODY.wingspan_m)>LIMIT.spanM+1e-9) out.push('span '+span.toFixed(2)+' m, stated '+R.BODY.wingspan_m);
  if (R.sheetOrder().length*W>4096||H*8>4096) out.push('page '+R.sheetOrder().length*W+' x '+H*8); let near=99, at=''; for (const s of R.AORDER) for (const f of frames(R,s)) for (const d of D8){ const p=G.cell(s,f,d); for (let y=0;y<H;y++) for (let x=0;x<W;x++) if (p[(y*W+x)*4+3]){ const c=Math.min(x,W-1-x); if (c<near){ near=c; at=s+f+' d'+d; } if (y===0||y===H-1) out.push(s+f+' d'+d+' touches top or bottom'); } }
  if (near<LIMIT.clear) out.push('only '+near+' px clear at the side, '+at); return { span,near,faults:[...new Set(out)].slice(0,8) }; }

/* black shapes, pivot on pivot, then slid up to 2 px to the best fit: the kindest case for a mix-up */
function apart(A,B,sa,sb){ let sum=0,worst=1; for (const d of D8){ const p=mask(A,sa,0,d),q=mask(B,sb,0,d); let best=1; for (let dx=-2;dx<=2;dx++) for (let dy=-2;dy<=2;dy++) best=Math.min(best,xorOver(p,q,dx,dy)); sum+=best; worst=Math.min(worst,best); } return { mean:sum/8, worst }; }

const NIGHT=[.42,.50,.72], SEA=[52,104,122], ROCK=[112,108,100];
/* CIE Lab, so that colour counts as well as lightness; a difference of 10 is plain to see, 5 can just be made out */
const lab=(c)=>{ const l=c.map(v=>{ v/=255; return v<=0.04045?v/12.92:Math.pow((v+0.055)/1.055,2.4); }), f=(t)=>t>0.008856?Math.cbrt(t):7.787*t+16/116, x=f((0.4124*l[0]+0.3576*l[1]+0.1805*l[2])/0.95047), y=f(0.2126*l[0]+0.7152*l[1]+0.0722*l[2]), z=f((0.0193*l[0]+0.1192*l[1]+0.9505*l[2])/1.08883); return [116*y-16,500*(x-y),200*(y-z)]; };
function dark(G,states){ const R=G.R,{W,H}=R,out=[]; let min={}; for (const [bg,B] of [['sea',SEA],['rock',ROCK]]) for (const night of [0,1]){ const N=(c)=>night?c.map((v,i)=>v*NIGHT[i]):c, bl=lab(N(B)), lim=night?LIMIT.darkNight:LIMIT.darkDay; let m=99,bad=0,n=0,where='';
    for (const a of states) for (const f of frames(R,a)) for (const d of D8){ const p=G.cell(a,f,d); for (let y=0;y<H;y++) for (let x=0;x<W;x++){ const i=(y*W+x)*4; if (p[i+3]!==255) continue; let e=false; for (const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const X=x+dx,Y=y+dy; if (X<0||Y<0||X>=W||Y>=H||!p[(Y*W+X)*4+3]) e=true; } if (!e) continue; n++; const v=Math.hypot(...lab(N([p[i],p[i+1],p[i+2]])).map((q,k)=>q-bl[k])); if (v<m) m=v; if (v<lim){ bad++; where=where||a+f+' d'+d+' '+x+','+y+' '+[p[i],p[i+1],p[i+2]]; } } }
    min[bg+(night?' night':' day')]=+m.toFixed(1); if (bad/n>0.03) out.push(bg+(night?' by night':' by day')+': '+(bad/n*100).toFixed(1)+' % of the edge within '+lim+' of the ground\'s colour ('+where+')'); }
  return { min,faults:out }; }
module.exports={ LIMIT, dots, faces, feet, marks, twins, snaps, sidecar, size, apart, dark, diff, frames };

/* ---- third pass ---- */
const layered=(G,a,f,d)=>{ const px=G.R.render(d,{anim:a,frame:f}); return A3({ px },G.R.layers()); }, A3=Object.assign;
/* a wing seen from the side: from the body out it must get narrower (feathers counted, gaps not), and show three tones or more.
   Only a wing that stands at least 20 px long on the screen is measured; a shorter one is foreshortened. */
const WING={ taper:0.72, tones:3, share:0.06, long:20 };
function wing(G,states){ const R=G.R,{W,H}=R,out=[]; let worst=0,least=9,n=0;
  for (const a of states) for (const f of frames(R,a)) for (const d of [2,6]){ const q=layered(G,a,f,d);
    for (const s of ['wing-1','wing1']){ const id=q.parts.indexOf(s), rows=[], col=new Map(); let all=0;
      for (let y=0;y<H;y++){ let k=0; for (let x=0;x<W;x++){ const i=y*W+x; if (q.prt[i]!==id||!q.px[i*4+3]) continue; k++; all++; const c=[q.px[i*4],q.px[i*4+1],q.px[i*4+2]].join(); col.set(c,(col.get(c)||0)+1); } if (k) rows.push([y,k]); }
      if (rows.length<WING.long) continue; n++; if (Math.abs(rows[0][0]-R.pivot.y)<Math.abs(rows[rows.length-1][0]-R.pivot.y)) rows.reverse();   // rows[0] is the tip
      const m=(p,q2)=>{ const l=rows.slice(Math.floor(p*rows.length),Math.ceil(q2*rows.length)); return l.reduce((t,r)=>t+r[1],0)/l.length; }, ratio=m(0,0.25)/m(0.4,0.8), tones=[...col.values()].filter(v=>v/all>=WING.share).length;
      worst=Math.max(worst,ratio); least=Math.min(least,tones); const at=a+' f'+f+' d'+d;
      if (ratio>WING.taper) out.push(at+': the outer quarter of the wing is '+(ratio*100).toFixed(0)+' % as wide as its middle (limit '+WING.taper*100+' %)'); if (tones<WING.tones) out.push(at+': the wing shows '+tones+' tones, '+WING.tones+' wanted'); } }
  if (!n) out.push('no wing long enough to measure'); return { faults:out, note:n+' wings, tip at most '+(worst*100).toFixed(0)+' % of the middle, at least '+least+' tones' }; }
/* a sitting bird seen from the front: under the head there must be a breast, and the two must differ. Under = the trunk and neck
   pixels below the head's lowest pixel, column by column (at least two rows); differ = their middle colours, in Lab */
const FRONT={ rows:2, apart:7 };
function front(G,states){ const R=G.R,{W,H}=R,out=[]; let fewest=99,least=99; const med=(l)=>l.sort((a,b)=>a-b)[l.length>>1];
  for (const a of states) for (const f of frames(R,a)){ if (Math.abs(R.POSE[a][f].hy||0)>0.12) continue; const q=layered(G,a,f,4), hd=q.parts.indexOf('head'), body=['trunk','neck'].map(p=>q.parts.indexOf(p)), rows=[], h=[], b=[]; const at=(i)=>lab([q.px[i*4],q.px[i*4+1],q.px[i*4+2]]);
    for (let x=0;x<W;x++){ let low=-1; for (let y=0;y<H;y++) if (q.prt[y*W+x]===hd){ low=y; h.push(at(y*W+x)); } if (low<0) continue; let k=0; for (let y=low+1;y<H;y++) if (body.includes(q.prt[y*W+x])&&q.px[(y*W+x)*4+3]){ k++; b.push(at(y*W+x)); } rows.push(k); }
    const n=rows.length?med(rows):0, d=b.length&&h.length?Math.hypot(...[0,1,2].map(i=>med(h.map(c=>c[i]))-med(b.map(c=>c[i])))):0; fewest=Math.min(fewest,n); least=Math.min(least,d);
    if (n<FRONT.rows) out.push(a+' f'+f+': from the front '+n+' rows of breast under the head, '+FRONT.rows+' wanted'); else if (d<FRONT.apart) out.push(a+' f'+f+': from the front head and breast are one tone ('+d.toFixed(1)+', '+FRONT.apart+' wanted)'); }
  return { faults:out, note:'at least '+fewest+' rows of breast under the head, '+least.toFixed(0)+' apart in Lab' }; }
/* a yellow bill on sand: colour sets them apart on a palette card but not at 1x, lightness does. In every heading but the two end-on
   ones a quarter of the bill's pixels that touch the ground must stand at least 15 L from every sand tone of coast-11 and of the judging sheets. A bill of which only one or two pixels touch the ground (turned at us or away) is not measured */
const SANDS=['#c4a670','#b4976d','#c9ab80','#d3b78d','#dfc69f'], BILL={ L:15, share:0.25 };
function bill(G,states){ const R=G.R,{W,H}=R,out=[], sand=SANDS.map(h=>lab(rgbOf(h))[0]), set=new Map(R.MATS.bill.ramp.map(h=>[rgbOf(h).join(),lab(rgbOf(h))[0]])); let least=1;
  for (const a of states) for (const f of frames(R,a)) for (const d of [1,2,3,5,6,7]){ const p=G.cell(a,f,d); let n=0,k=0; for (let i=0;i<W*H*4;i+=4){ if (p[i+3]!==255) continue; const l=set.get([p[i],p[i+1],p[i+2]].join()); if (l===undefined||p[i-1]&&p[i+7]&&p[i+3-W*4]&&p[i+3+W*4]) continue; n++; if (sand.every(s=>Math.abs(s-l)>=BILL.L)) k++; }
    if (n<3) continue; least=Math.min(least,k/n); if (k/n<BILL.share) out.push(a+' f'+f+' d'+d+': only '+k+' of '+n+' bill pixels stand off the sand'); }
  return { faults:out, note:'at least '+(least*100).toFixed(0)+' % of the bill stands off every sand' }; }
/* a dark bird needs a light side and an eye: three steps or more over at least 12 L, each on 6 % of the bird, in every heading, and
   the eye in every heading from which the face shows */
const SIDE={ steps:3, L:12, share:0.06 };
function lightSide(G,states){ const R=G.R,out=[]; let least=99,fewest=99; for (const a of states) for (const d of D8){ const p=G.cell(a,0,d), c=new Map(); let all=0; for (let i=0;i<p.length;i+=4) if (p[i+3]===255){ all++; const k=[p[i],p[i+1],p[i+2]].join(); c.set(k,(c.get(k)||0)+1); }
    const l=[...c].filter(([,n])=>n/all>=SIDE.share).map(([k])=>lab(k.split(',').map(Number))[0]), w=l.length?Math.max(...l)-Math.min(...l):0; least=Math.min(least,w); fewest=Math.min(fewest,l.length); if (l.length<SIDE.steps||w<SIDE.L) out.push(a+' d'+d+': '+l.length+' tones over '+w.toFixed(0)+' L ('+SIDE.steps+' over '+SIDE.L+' wanted)');
    if (d>1&&d<7&&!(R.marksOf(d,{anim:a,frame:0}).eye||[]).length) out.push(a+' d'+d+': no eye'); }
  return { faults:out, note:'at least '+fewest+' tones over '+least.toFixed(0)+' L, an eye in every heading that shows the face' }; }
/* a fall that lasts longer than its clip must not freeze: from the clip's own height at its own speed, no picture stands over 0.5 s */
const FALL={ still:0.5 };
function falls(G,a){ const c=G.sidecar().STATES[a], T=Math.max(...c.alt)/-c.vz, clip=c.frames*c.ms/1000, hold=c.hold_frames?c.hold_ms/1000:T-clip+c.ms/1000, longest=Math.max(c.ms/1000,Math.min(hold,T)), n=c.hold_frames?new Set(c.hold_frames).size:1, note=a+': '+T.toFixed(1)+' s from '+Math.max(...c.alt)+' m, one picture stands at most '+longest.toFixed(2)+' s';
  return { note, faults: longest>FALL.still?[note+' ('+FALL.still+' allowed)']:c.hold_frames&&(n<2||c.hold_frames.some(f=>f>=c.frames))?[a+': hold_frames are not two pictures of the clip']:[] }; }
Object.assign(module.exports,{ wing, front, bill, lightSide, falls, layered });
