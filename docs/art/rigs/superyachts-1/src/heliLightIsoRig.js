/* HELICOPTER, PILOT AND TWO, 7.0 M: the 58 m yacht's own. The sharp one, like her mother: a small cabin cut like a stone, every side of it one flat
   plane, a pointed nose of glass in five panes, a back cut off on the slant, and behind it only a thin square boom with two stays, a slanted fin
   and a small two-bladed tail rotor. The pilot sits ahead in the middle, the two guests behind his shoulders. Two blades, thin skids with a pair of
   small wheels to push her by. Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y nose, +z up; origin on the ground under the mast. */
(function (root) {
  'use strict';
  const LEN=7.0, BEAM=1.80, PX=32, W=352, H=288, cx=176, cy=180, FLOOR=0.50;
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], TEAKS=['#4f3a22','#6d5230','#8b6b42','#a88657','#c0a072','#d2b68c','#e3cda8'], BONE=['#645f54','#837d6f','#a29b8b','#bdb6a5','#d5cfbf','#e8e3d5','#f5f2e8'];
  const WEARS={
    'storm-white':{ name:'Storm and White', hull:'#7d8a93', boot:'#2f8f92', line:PEARL, shell:PEARL, accent:'#2b3a46', crown:PEARL, teak:TEAKS, cush:'#dcd9cf', cush2:'#4f7f98', padg:'#54626c', note:'her mother’s own colours: white over storm grey, a sea-green slash, blue seats' },
    'graphite-amber':{ name:'Graphite and Amber', hull:'#343b42', boot:'#d08b32', line:BONE, shell:BONE, accent:'#d08b32', crown:BONE, teak:TEAKS, cush:'#dad3c4', cush2:'#c0843c', padg:'#4c5257', note:'bone over graphite, amber slash and seats' },
    'ice-navy':{ name:'Ice and Navy', hull:'#c9d6dc', boot:'#20385a', line:PEARL, shell:PEARL, accent:'#20385a', crown:PEARL, teak:TEAKS, cush:'#dfe0da', cush2:'#2f527c', padg:'#4a5c6e', note:'white over ice blue, navy slash and seats' },
    'sand-ink':{ name:'Sand and Ink', hull:'#b9a88c', boot:'#2a3440', line:BONE, shell:BONE, accent:'#2a3440', crown:BONE, teak:TEAKS, cush:'#e2dccd', cush2:'#3d4c5c', padg:'#555a5c', note:'bone over sand, ink slash and seats' },
    'moss-bone':{ name:'Moss and Bone', hull:'#5c6b52', boot:'#8a5a34', line:BONE, shell:BONE, accent:'#8a5a34', crown:BONE, teak:TEAKS, cush:'#ded6c4', cush2:'#8a5a34', padg:'#525a50', note:'bone over moss, leather slash and seats' },
  };
  const EXTRA_MATS={ oil:'#d3a035' }, ROCK_={ frames:12, rollA:1.8, pitchA:1.2, heaveA:1.0, period:3.4 };       // the sway of her while she hangs in the air; on the deck she stands still
  const SEAT=0.22;                                                                                 // her seats are low, so that heads stay under the roof
  const HUBZ=2.4525;
  const META={ rig:'heliLightIsoRig', sym:'HeliLightIso', hull:'heli_light', label:'Helicopter, pilot and two, 7.0 m', kind:'aircraft', sole:FLOOR, spawn:[1.45,0.95,0], reach:1.75, rock:ROCK_,
    helm:{ x:0, y:0.98, z:FLOOR+SEAT, label:'Pilot’s seat', prompt:'Take the controls' },
    spec:{ loa:7.0, beam:1.80, bodyBeam:1.36, height:2.50, rotorDiameter:7.8, blades:2, engines:1, seats:3, belongsTo:'superyacht_58' },
    levels:[{ id:'hull', deck:'ground', lv:'hull', sole:0, ceil:null, kind:'open', soleZ:0, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'she stands on the ground or on her pad' } }],
    cuts:[['ground','she stands whole',[]],['cabin','roof, glass and rotor lifted: the seats',['top']]],
    craft:{ rotorR:3.9, tailR:4.7, skidR:1.90, discLow:2.35, hub:[0,0,HUBZ], length:7.0, height:2.50, seats:3, ties:[[-1.50,-1.50],[1.50,-1.50],[1.50,1.50],[-1.50,1.50]] } };
  //@@AIR
  const S2=[-1,1], YB=-0.22, RESTA=65*DEG;                                                                  // YB: the wall behind the seats; RESTA: how the two blades are parked, clear of the windscreen
  // ==== her skin, cut like a stone: corners by name to starboard ('-' before a name: the same corner to port), flat planes between them ====
  // C the edge of the belly, A the fold where she is widest, S the foot of the glass, D the head of it, R the edge of the roof, T the slanted cut at her back
  const V3={ C0:[0.14,2.04,0.60], C1:[0.36,1.62,0.45], C2:[0.46,1.22,0.42], C3:[0.47,0.20,0.42], C4:[0.38,-0.50,0.50], T1:[0.26,-1.10,0.74],
    A0:[0.17,2.30,0.84], A1:[0.49,1.80,0.88], A2:[0.67,1.22,0.91], A3:[0.68,0.20,0.95], A4:[0.57,-0.45,0.98], T2:[0.39,-1.005,1.00],
    N0:[0.16,2.25,0.99], D1:[0.41,0.95,1.61], D2:[0.46,0.62,1.58], D3:[0.48,-0.20,1.58], D4:[0.37,-0.58,1.53], T3:[0.27,-0.86,1.40],
    R0:[0.23,1.15,1.77], R2:[0.25,0.60,1.83], R3:[0.26,-0.22,1.83], R4:[0.20,-0.58,1.75], T4:[0.16,-0.823,1.54] };
  // two corners are set so that the panels behind the doors lie truly flat
  { const flat=(p,q,r,n)=>{ const a=V3[p], w=vx(vs(V3[q],a),vs(V3[r],a)), v=V3[n]; v[0]=a[0]-(w[1]*(v[1]-a[1])+w[2]*(v[2]-a[2]))/w[0]; }; flat('A3','A4','D3','D4'); flat('A4','T2','D4','T3'); }
  const mixV=(n,a,b,t)=>{ V3[n]=[0,1,2].map(j=>lerp(V3[a][j],V3[b][j],t)); }; mixV('K2','C2','A2',0.24); mixV('K3','C3','A3',0.24); mixV('S1','A1','D1',0.13); mixV('S2','A2','D2',0.13); mixV('S3','A3','D3',0.27);
  const P0=(n)=>n[0]==='-'?[-V3[n.slice(1)][0],V3[n.slice(1)][1],V3[n.slice(1)][2]]:V3[n], port=(n)=>n[0]==='-'?n.slice(1):'-'+n;
  // the planes: name, corners, paint, tone. Those that cross the middle name both sides
  const HB=0.9, SB=0.25, NET=[
    ['belly0',['-C0','C0','C1','-C1'],'hull',HB],['belly1',['-C1','C1','C2','-C2'],'hull',HB],['belly2',['-C2','C2','C3','-C3'],'hull',HB],['belly3',['-C3','C3','C4','-C4'],'hull',HB],['belly4',['-C4','C4','T1','-T1'],'hull',HB],
    ['chin',['-A0','A0','C0','-C0'],'hull',HB],['tip',['-A0','A0','N0','-N0'],'iron',0.3],['screen',['-N0','N0','R0','-R0'],'glas',0],
    ['low0',['C0','C1','A1','A0'],'hull',HB],['low1',['C1','C2','A2','A1'],'hull',HB],['sill',['C2','C3','K3','K2'],'hull',HB-1],['doorLow',['K2','K3','A3','A2'],'hull',HB],['low3',['C3','C4','A4','A3'],'hull',HB],['low4',['C4','T1','T2','A4'],'hull',HB],
    ['tipSide',['A0','A1','S1','N0'],'shell',SB],['strip1',['A1','A2','S2','S1'],'shell',SB],['doorStrip',['A2','A3','S3','S2'],'shell',SB],
    ['quarter0',['N0','S1','D1','R0'],'glas',0],['quarter1',['S1','S2','D2','D1'],'glas',0],['doorGlass',['S2','S3','D3','D2'],'glas',0],
    ['bay',['A3','A4','D4','D3'],'shell',SB],['bayAft',['A4','T2','T3','D4'],'shell',SB],
    ['brow',['R0','D1','D2','R2'],'shell',SB],['eave',['R2','D2','D3','R3'],'shell',SB],['eaveAft',['R3','D3','D4','R4'],'shell',SB],['eaveEnd',['R4','D4','T3','T4'],'shell',SB],
    ['roof0',['-R0','R0','R2','-R2'],'shell',SB],['roof1',['-R2','R2','R3','-R3'],'shell',SB],['roof2',['-R3','R3','R4','-R4'],'shell',SB],['roof3',['-R4','R4','T4','-T4'],'shell',SB],
    ['back',['T1','T2','T3','T4','-T4','-T3','-T2','-T1'],'hull',HB] ], NN={}, WAY={};
  const out0=(v)=>{ const m=[0,1,2].map(j=>v.reduce((t,p)=>t+p[j],0)/v.length), n=vn(nrm(v)); return n[0]*m[0]+n[1]*(m[1]-0.4)*0.4+n[2]*(m[2]-1.05)<0?vm(n,-1):n; };
  // a corner pushed out along the ways its planes face (inward if off < 0): a lining, a cloth
  for(const [id,c] of NET){ const both=c.some(n=>n[0]==='-'); for(const s of both?[1]:S2){ const q=s<0?c.map(port):c, n=out0(q.map(P0)); WAY[(s<0?'-':'')+id]=n; for(const k of q) (NN[k]=NN[k]||[]).push(n); } }
  const PT=(n,off)=>{ const p=P0(n); if(!off) return p; const L_=NN[n]||[[0,0,1]]; let u=vn(L_.reduce((a,b)=>va(a,b),[0,0,0])); const k=L_.reduce((t,m)=>t+m[0]*u[0]+m[1]*u[1]+m[2]*u[2],0)/L_.length; return va(p,vm(u,off/Math.max(0.5,k))); };
  const PL=Object.fromEntries(NET.map(r=>[r[0],r])), face=(s,id,off,m,b,db,inw)=>{ const r=PL[id], c=s<0?r[1].map(port):r[1], n=WAY[(s<0?'-':'')+id]||WAY[id]; return fc([],c.map(k=>PT(k,off||0)),m||r[2],b==null?r[3]:b,db||0,inw?vm(n,-1):n); };
  // a place on a plane of four corners: u along its foot, v from foot to head; a patch of such places; a line w broad between two of them
  const on=(s,id,u,v,off)=>{ const c=(s<0?PL[id][1].map(port):PL[id][1]).map(P0), n=WAY[(s<0?'-':'')+id]||WAY[id]; return va([0,1,2].map(j=>lerp(lerp(c[0][j],c[1][j],u),lerp(c[3][j],c[2][j],u),v)),vm(n,off||0)); };
  const wayOf=(s,id)=>WAY[(s<0?'-':'')+id]||WAY[id];
  const patch=(s,id,P,m,b,db,off)=>fc([],P.map(([u,v])=>on(s,id,u,v,off==null?0.006:off)),m,b,db==null?0.02:db,wayOf(s,id));
  const rule=(a,b,n,w,m,t,db,off)=>{ const d=vn(vs(b,a)), k=vm(vn(vx(d,n)),w/2), o=vm(n,off==null?0.006:off); return fc([],[va(va(a,k),o),va(va(b,k),o),va(vs(b,k),o),va(vs(a,k),o)],m,t,db==null?0.02:db,n); };
  const line=(s,id,P,w,m,b,shut)=>{ const f=[], n=wayOf(s,id), L_=shut?P.concat([P[0]]):P; for(let i=0;i+1<L_.length;i++) f.push(...rule(on(s,id,...L_[i]),on(s,id,...L_[i+1]),n,w,m,b)); return f; };
  // a flat pane in its frame, over a whole plane: the frame g broad
  const pane3=(v,n,g,b,fm,fb)=>{ const N=v.length, FM=typeof fm==='function'?fm:()=>[fm||'shell',fb==null?0.45:fb], w=nrm(v), sg=w[0]*n[0]+w[1]*n[1]+w[2]*n[2]<0?-1:1, E=v.map((p,i)=>{ const q=v[(i+1)%N]; return vm(vn(vx(n,vs(q,p))),sg); }), I_=v.map((p,i)=>{ const a=E[(i+N-1)%N], c=E[i], k=1+a[0]*c[0]+a[1]*c[1]+a[2]*c[2]; return va(p,vm(va(a,c),g/k)); }), f=[]; for(let i=0;i<N;i++){ const j=(i+1)%N, q=[v[i],v[j],I_[j],I_[i]]; fc(f,q,...FM(i),0.004,n); fc(f,q.map(p=>vs(p,vm(n,0.03))),'crown',-1.0,0,vm(n,-1)); } return f.concat(glassPane(I_,n,b)); };
  const glaze=(s,id,g,b,fm)=>{ const r=PL[id], c=(s<0?r[1].map(port):r[1]).map(P0); return pane3(c,wayOf(s,id),g,b,fm); };
  // the panes at her sides are painted as the yachts' lit rooms are: dark by day, amber at night while someone is aboard. The nose stays dark, and so does a leaf's inner side
  const UNLIT=[], warm=(l)=>{ const f=l.find(q=>q.mat==='glas'&&q.db>0.01); if(f){ UNLIT.push(Object.assign({},f,{ db:f.db+0.01 })); f.mat='win'; } return l; };
  // a leaf that stands open no longer hangs before the lit room
  const dark=(l)=>l.map(f=>f.mat==='win'?Object.assign({},f,{ mat:'glas' }):f);
  // ==== the shell ====
  const GL=-1.5, TH=0.045;
  at('hull','shell'); for(const [id,c] of NET){ const both=c.some(n=>n[0]==='-'); for(const s of both?[1]:S2) if(/^belly|^low|^chin$|^sill$|^tip|^strip1$|^bay|^eaveAft$|^eaveEnd$|^roof[23]$|^back$/.test(id)) add(face(s,id)); }
  at('top','roof'); add(face(1,'roof1')); for(const s of S2){ add(face(s,'brow')); add(face(s,'eave')); }
  at('top','roof'); add(glaze(1,'screen',0.036,GL,(i)=>['shell',i%2?9:0.45])); add(glaze(1,'roof0',0.045,GL)); for(const s of S2){
    // the two panes of the corner meet glass to glass, with only a pale line between; the posts are at the windscreen's sides and before the door
    const J=(k)=>(i)=>i===k?['glas',0.9]:['shell',i===3&&k===1?9:0.45]; add(glaze(s,'quarter0',0.022,GL,J(1))); add(warm(glaze(s,'quarter1',0.022,GL,J(3)))); for(const [a,b,t] of [['N0','R0',9],['S2','D2',9]]) add(tube(PT(s<0?port(a):a,-0.004),PT(s<0?port(b):b,-0.004),0.018,'shell',t,0.02)); }
  // the inside: a lining, the floor, the wall behind the seats
  at('hull','lining'); for(const s of S2) for(const id of ['low0','low1','sill','low3']) add(face(s,id,-TH,'cush',-1.0,0,true)); for(const s of S2) for(const id of ['tipSide','strip1','bay']) add(face(s,id,-TH,'cush',-0.8,0,true)); add(face(1,'chin',-TH,'cush',-1.0,0,true)); add(face(1,'tip',-TH,'cush',-0.8,0,true));
  at('top','lining'); add(face(1,'roof1',-TH,'crown',-1.0,0,true)); for(const s of S2) for(const id of ['brow','eave']) add(face(s,id,-TH,'crown',-1.0,0,true));
  const along3=(N,y)=>{ const T=N.map(n=>V3[n]).sort((a,b)=>a[1]-b[1]); if(y<=T[0][1]) return T[0]; for(let i=0;i+1<T.length;i++) if(y<=T[i+1][1]) return [0,1,2].map(j=>lerp(T[i][j],T[i+1][j],(y-T[i][1])/(T[i+1][1]-T[i][1]))); return T[T.length-1]; }, ROWC=['T1','C4','C3','C2','C1','C0'], ROWA=['T2','A4','A3','A2','A1','A0'], ROWD=['T3','D4','D3','D2','D1'], ROWR=['T4','R4','R3','R2','R0'];
  const xAt=(y,z)=>{ const c=along3(ROWC,y), a=along3(ROWA,y); return lerp(c[0],a[0],clamp01((z-c[2])/(a[2]-c[2]))); };
  { const Y=[YB,0.2,1.22,1.62,1.86], w=(y)=>xAt(y,FLOOR)-0.02; at('hull','floor'); add(fc([],Y.map(y=>[w(y),y,FLOOR]).concat(Y.slice().reverse().map(y=>[-w(y),y,FLOOR])),'padg',0.4,0,[0,0,1])); }
  { const q=[ROWA,ROWD,ROWR].map(r=>along3(r,YB)), P=[[xAt(YB,FLOOR)-0.03,FLOOR]].concat(q.map((p,i)=>[p[0]-(i<2?0.03:0),p[2]-(i>1?0.02:0)])); at('hull','wall'); add(fc([],P.map(([x,z])=>[x,YB,z]).concat(P.slice().reverse().map(([x,z])=>[-x,YB,z])),'cush',-0.7,0,[0,1,0])); }
  // ==== the doors: one a side, one flat leaf folded along the same line as she is, hinged at its fore edge ====
  for(const s of S2){ const Q=['K2','K3','A3','S3','D3','D2','S2','A2'], nm=(n)=>s<0?port(n):n, id='door'+(s<0?'Port':'Star'), px=s*(V3.A2[0]-0.02), py=V3.A2[1], ang=s*72*DEG;
    // the edge of the opening, and of the leaf: a strip as deep as the skin is thick
    const rim=(a,b,t,m,tone,way)=>{ const v=[PT(nm(a),0),PT(nm(b),0),PT(nm(b),-t),PT(nm(a),-t)], mid=[0,1,2].map(j=>(P0(nm(a))[j]+P0(nm(b))[j])/2), c=[s*0.6,0.62,1.02]; return fc([],v,m,tone,0,vm(vs(mid,c),way)); };
    for(let i=0;i<Q.length;i++){ const a=Q[i], b=Q[(i+1)%Q.length], up=[a,b].some(n=>n[0]==='D'); at(up?'top':'hull','lining'); add(rim(a,b,TH,'shell',-0.9,-1)); }
    const lowL=[...face(s,'doorLow'),...face(s,'doorStrip'),...face(s,'doorLow',-TH,'cush',-0.8,0,true),...face(s,'doorStrip',-TH,'cush',-0.8,0,true),...rim('K2','K3',TH,'hull',-0.6,1),...rim('K3','A3',TH,'hull',-0.6,1),...rim('A3','S3',TH,'shell',-0.6,1),...rim('K2','A2',TH,'hull',-0.6,1)];
    lowL.push(...line(s,'doorLow',[[0.98,0],[0.98,1]],0.036,'hull',HB-1.2),...line(s,'doorLow',[[0.02,0],[0.02,1]],0.036,'hull',HB-1.2),...line(s,'doorStrip',[[0.02,0],[0.02,1]],0.036,'shell',SB-1.2),...line(s,'doorStrip',[[0.985,0],[0.985,1]],0.036,'shell',SB-1.2)); lowL.push(...patch(s,'doorStrip',[[0.74,0.30],[0.90,0.30],[0.90,0.62],[0.74,0.62]],'iron',1.0));
    const topL=[...warm(glaze(s,'doorGlass',0.045,GL)),...rim('S3','D3',TH,'shell',-0.6,1),...rim('D3','D2',TH,'shell',-0.6,1)];
    for(const [L_,g] of [[lowL,0],[topL,1]]) part({ id:id+(g?'Glass':''), group:'doors', lv:g?'top':'hull', ro:'part', pivot:[px,py,0.6], axis:[0,0,1], range:[0,Math.round(ang/DEG)], note:(s<0?'the port door':'the starboard door')+(g?': its glass':': the leaf below its glass'), build:(t)=>t<=0?moved(L_,p=>p):moved(dark(L_),turnZ([px,py],ang*t)) }); }
  // ==== seats and what the pilot holds ====
  at('hull','fit'); add(chair({ id:'helm', x:0, y:0.98, z:FLOOR, w:0.46, d:0.48, h:SEAT, bh:0.54, c:'cush2', post:0 })); for(const [id,x] of [['guest_port',-0.25],['guest_star',0.25]]) add(chair({ id, x, y:0.12, z:FLOOR, w:0.46, d:0.48, h:SEAT, bh:0.54, c:'cush2', post:0 }));
  add(dash({ x0:-0.22, x1:0.22, y:1.74, z:0.74, d:0.24, h:0.26, lean:0.13, n:2, m:'iron' })); add(cbox(-0.07,0.07,1.75,1.86,FLOOR,0.76,0.02,'iron',{ bs:0.4 }));
  add(bar([[0,1.52,FLOOR],[0,1.46,0.72],[0,1.36,0.84]],0.018,'iron',0.6)); add(cbox(-0.035,0.035,1.32,1.38,0.82,0.92,0.015,'iron',{ bs:1, bt:2 })); add(bar([[-0.30,0.94,0.60],[-0.30,1.34,0.78]],0.018,'iron',1)); for(const x of [-0.13,0.13]) add(box(x-0.05,x+0.05,1.68,1.71,FLOOR+0.05,FLOOR+0.19,'steel',{ bs:0 }));
  // what her people leave in her: a headset on the pilot's seat, a soft bag behind it, an oilskin over a guest's
  { const T=FLOOR+SEAT+0.54, y=0.80, B=[0,0.56,FLOOR], X=-0.27; add(bar(bow3([-0.105,y,T+0.07],[0,y,T+0.32],[0.105,y,T+0.07],6),0.022,'iron',1.6)); for(const s of S2) add(cbox(s*0.11-0.035,s*0.11+0.035,y-0.05,y+0.05,T,T+0.12,0.015,'iron',{ bs:1, bt:2 }));
    add(cbox(B[0]-0.21,B[0]+0.21,B[1]-0.10,B[1]+0.10,B[2],B[2]+0.21,0.06,'teak',{ bs:-0.6, bt:0.5 })); for(const s of S2) add(cbox(B[0]+s*0.11-0.025,B[0]+s*0.11+0.025,B[1]-0.108,B[1]+0.108,B[2],B[2]+0.222,0.05,'teak',{ bs:-2.4, bt:-1.6 }));
    add(cbox(X-0.15,X+0.15,-0.135,0.025,T-0.29,T+0.03,0.03,'oil',{ bs:0, bt:0.9 })); add(cbox(X+0.09,X+0.17,0.02,0.065,T-0.42,T-0.02,0.02,'oil',{ bs:-0.9 })); }
  // a warm lamp high on the wall behind the guests
  airLamp('cabin','room',[0,YB+0.04,1.62],{ dir:[0,0.45,-0.89], hx:0.10, hy:0.035, hz:0.04, reach:1.8 }); add(cbox(-0.12,0.12,YB+0.004,YB+0.09,1.66,1.685,0.01,'steel',{ bt:0.6, bot:1 }));
  // ==== the fairing round the mast: four slanted planes on the roof, running aft into the boom ====
  const FA={ Q0:[0.05,0.62,1.82], Q1:[0.20,0.22,1.82], Q2:[0.20,-0.36,1.80], Q3:[0.085,-0.98,1.43], U1:[0.055,0.17,2.10], U2:[0.055,-0.26,2.12], U3:[0.07,-0.98,1.47] }, f3=(s,c,m,b,w)=>fc([],c.map(k=>typeof k==='string'?[k[0]==='-'?-FA[k.slice(1)][0]:s*FA[k][0],...FA[k[0]==='-'?k.slice(1):k].slice(1)]:[s*k[0],k[1],k[2]]),m,b,0,w);
  const cutF=(a,b,y)=>{ const t=(y-FA[a][1])/(FA[b][1]-FA[a][1]); return [0,1,2].map(j=>lerp(FA[a][j],FA[b][j],t)); }, M1=cutF('Q1','Q2',YB), M2=cutF('U1','U2',YB);
  at('top','roof'); add(f3(1,['-Q0','Q0','U1','-U1'],'shell',SB,[0,1,1])); add(f3(1,['U1',[M2[0],M2[1],M2[2]],[-M2[0],M2[1],M2[2]],'-U1'],'shell',SB,[0,0,1])); for(const s of S2){ add(f3(s,['Q0','Q1','U1'],'shell',SB,[s,1,1])); add(f3(s,['Q1',M1,M2,'U1'],'shell',SB,[s,0,0.5])); }
  at('hull','shell'); add(f3(1,['U3','-U3','-U2','U2'],'shell',SB,[0,-1,1])); for(const s of S2){ add(f3(s,[M1,'Q2','U2',M2],'shell',SB,[s,0,0.5])); add(f3(s,['Q2','Q3','U3','U2'],'shell',SB,[s,-0.3,0.5])); }
  add(fc([],[[M1[0]-0.02,YB,M1[2]],[M2[0]-0.01,YB,M2[2]-0.03],[0.01-M2[0],YB,M2[2]-0.03],[0.02-M1[0],YB,M1[2]]],'iron',0.2,0,[0,1,0]));
  // ==== the slanted back: a dark grille let into it, three slats, the pipe low to port ====
  const BN=vn([0,-1,0.364]), bk=(x,z,o)=>va([x,-1.10+(z-0.74)*0.364,z],vm(BN,o||0));
  at('hull','trim'); add(fc([],[[0.18,0.815],[0.28,1.00],[0.21,1.26],[-0.21,1.26],[-0.28,1.00],[-0.18,0.815]].map(([x,z])=>bk(x,z,0.006)),'iron',0.4,0.02,BN)); for(const [z,w] of [[0.96,0.235],[1.12,0.235]]) add(rule(bk(-w,z),bk(w,z),BN,0.055,'steel',-0.6,0.03,0.014));
  const EX=[[-0.15,-0.98,0.80],[-0.15,-1.34,0.84]]; at('hull','fit'); add(cyl(EX[0],EX[1],0.07,0.07,5,'iron',1.2,{ caps:0 })); add(fc([],ngon(6,0.052,(a,b)=>[EX[1][0]+a,EX[1][1]-0.004,EX[1][2]+b]),'iron',-2,0.02,[0,-1,0]));
  // ==== her marks: the slash behind the doors, hatches and seams, an intake in the fairing ====
  at('hull','trim'); for(const s of S2){ add(patch(s,'bay',[[0.16,0],[0.38,0],[0.38,1],[0.16,1]],'boot',0.3,0.01)); add(patch(s,'low3',[[0.02,0],[0.24,0],[0.38,1],[0.16,1]],'boot',0.3,0.01));
    add(patch(s,'bay',[[0.52,0.16],[0.96,0.16],[0.96,0.86],[0.52,0.86]],'shell',SB-0.9,0.004)); add(patch(s,'bay',[[0.60,0.64],[0.76,0.64],[0.76,0.77],[0.60,0.77]],'iron',1.0,0.01,0.012)); add(line(s,'low4',[[0.0,0],[0.0,1]],0.036,'hull',HB-1.2)); }
  { const S_=[]; for(const s of S2){ const n=vn([s*0.93,0,0.36]), q=(u,v,o)=>va([s*lerp(lerp(FA.Q1[0],M1[0],u),lerp(FA.U1[0],M2[0],u),v),lerp(lerp(FA.Q1[1],M1[1],u),lerp(FA.U1[1],M2[1],u),v),lerp(lerp(FA.Q1[2],M1[2],u),lerp(FA.U1[2],M2[2],u),v)],vm(n,o)); S_.push(...fc([],[q(0.02,0.20,0.008),q(0.80,0.20,0.008),q(0.98,0.62,0.008),q(0.20,0.62,0.008)],'iron',0.2,0.003,n)); } at('top','trim'); add(S_); }
  // ==== the boom: thin and square, two stays from the foot of the cut, collars where they meet ====
  const B0=[-0.86,1.385,0.085], B1=[-4.36,1.50,0.05], bz=(y)=>lerp(B0[1],B1[1],(y-B0[0])/(B1[0]-B0[0])), bw=(y)=>lerp(B0[2],B1[2],(y-B0[0])/(B1[0]-B0[0]));
  at('hull','shell'); { const f=[], c=(y,i,j)=>[i*bw(y),y,bz(y)+j*bw(y)], a=B0[0], b=B1[0]; for(const s of S2) fc(f,[c(a,s,-1),c(b,s,-1),c(b,s,1),c(a,s,1)],'hull',HB,0,[s,0,0]); fc(f,[c(a,-1,1),c(a,1,1),c(b,1,1),c(b,-1,1)],'shell',SB,0,[0,0,1]); fc(f,[c(a,-1,-1),c(a,1,-1),c(b,1,-1),c(b,-1,-1)],'hull',HB,0,[0,0,-1]); fc(f,[c(b,-1,-1),c(b,1,-1),c(b,1,1),c(b,-1,1)],'hull',HB,0,[0,-1,0]); add(f); }
  at('hull','fit'); for(const s of S2) add(tube([s*0.27,-1.04,0.80],[s*0.05,-2.50,bz(-2.5)-0.05],0.024,'iron',1.5));
  // ==== the tail: a slanted fin above and below, a swept plate across, the small rotor to port ====
  const slab=(P,x,h,m,b,e)=>{ const f=[], c=[0,1].map(j=>P.reduce((t,p)=>t+p[j],0)/P.length); for(const s of S2) fc(f,P.map(([y,z])=>[x+s*h,y,z]),m,b,0.005,[s,0,0]); for(let i=0;i<P.length;i++){ const a=P[i], d=P[(i+1)%P.length], w=[0,-(d[1]-a[1]),d[0]-a[0]], q=((a[0]+d[0])/2-c[0])*w[1]+((a[1]+d[1])/2-c[1])*w[2]<0?-1:1; fc(f,[[x-h,...a],[x+h,...a],[x+h,...d],[x-h,...d]],m,b+(e||0.3),0,vm(w,q)); } return f; };
  at('hull','shell'); add(slab([[-3.86,1.50],[-4.30,1.50],[-4.70,2.16],[-4.46,2.20]],0,0.028,'accent',0.6)); add(slab([[-3.98,1.46],[-4.36,1.46],[-4.56,0.98],[-4.40,0.94]],0,0.028,'accent',0.6));
  { const Z=1.508, f=[]; for(const s of S2){ const q=(x,y,z)=>[s*x,y,Z+z]; for(const w of [1,-1]) fc(f,[q(0.05,-3.10,w*0.018),q(0.58,-3.36,w*0.018),q(0.58,-3.58,w*0.018),q(0.05,-3.46,w*0.018)],'shell',w>0?SB:-0.9,0,[0,0,w]); for(const [a,b,w] of [[[0.05,-3.10],[0.58,-3.36],[0,1,0]],[[0.58,-3.36],[0.58,-3.58],[s,0,0]],[[0.05,-3.46],[0.58,-3.58],[0,-1,0]]]) fc(f,[q(...a,-0.018),q(...b,-0.018),q(...b,0.018),q(...a,0.018)],'shell',0,0,w); } add(f); }
  const TC=[-0.14,-4.22,1.50], TR=0.44; at('hull','fit'); add(cyl([0.05,TC[1],TC[2]],[-0.12,TC[1],TC[2]],0.05,0.04,6,'steel',0));
  // ==== the skids: straight thin tubes, their toes bent up, on two slanted bows; a small wheel each side to push her by ====
  at('hull','fit'); for(const s of S2){ const x=0.80, r=0.030; add(bar([[s*x,-0.98,0.042],[s*x,1.32,0.042],[s*x,1.52,0.11],[s*x,1.66,0.24]],r,'iron',1.4)); add(cyl([s*(x+0.035),-0.10,0.135],[s*(x+0.095),-0.10,0.135],0.131,0.131,8,'iron',0.4,{ caps:2, bc:1.4 })); add(fc([],ngon(6,0.05,(a,b)=>[s*(x+0.10),-0.10+a,0.135+b]),'steel',0,0.01,[s,0,0])); for(const [y,hx,hz,dy] of [[1.18,0.42,0.44,0.10],[-0.42,0.40,0.50,-0.10]]) add(bar([[s*hx,y,hz],[s*(x-0.05),y+dy*0.8,0.16],[s*x,y+dy,0.05]],r,'iron',1.5)); }
  // ==== the rotors ====
  rotor({ c:[0,0,HUBZ], r:3.9, n:2, w:0.20, wt:0.17, root:0.42, droop:0.08, rest:RESTA, mat:'iron', tip:'boot', th:0.045, hub:()=>{ const f=[]; f.push(...cyl([0,0,2.06],[0,0,2.42],0.045,0.045,6,'steel',0)); f.push(...cyl([0,0,2.16],[0,0,2.20],0.11,0.11,8,'iron',1)); f.push(...cyl([0,0,2.42],[0,0,2.50],0.075,0.06,6,'steel',-0.2)); for(const d of S2) f.push(...beam([0,d*0.02,HUBZ],[0,d*0.50,HUBZ],0.17,0.09,'steel',-0.6,{ w2:0.11, h2:0.065 })); return f; } });
  tailRotor({ c:TC, r:TR, n:2, w:0.085, w0:0.07, mat:'steel' });
  // so small a rotor at speed is two bold arcs and its hub, drawn out thin behind: finer rings would break up
  TAILROTOR.fast=(k)=>{ const f=[], [x,y,z]=TC, r=TR, n=9, len=2.5; for(let i=0;i<2;i++){ const a=i*Math.PI+(k%4)*Math.PI/4, P=(u,q)=>[y+Math.cos(u)*q,z+Math.sin(u)*q]; for(let t=0;t<n;t++){ const u=a+len*t/n, v=a+len*(t+1)/n, w0=0.05+0.07*t/n, w1=0.05+0.07*(t+1)/n; for(const d of S2) fc(f,[P(u,r),P(v,r),P(v,r-w1),P(u,r-w0)].map(p=>[x+d*0.012,p[0],p[1]]),'steel',0.4,0.02,[d,0,0]); } } f.push(...cyl([x-0.05,y,z],[x+0.05,y,z],r*0.2,r*0.2,8,'steel',0.2,{ caps:2 })); return f; };
  // ==== her lamps: a bar with two lenses in the blunt tip of the nose; the coloured pair on the tail plate; white aft and on the fin ====
  at('hull','trim'); add(patch(1,'tip',[[0.12,0.28],[0.88,0.28],[0.88,0.92],[0.12,0.92]],'glow',0.8,0.03,0.008)); for(const s of S2){ const id=s<0?'port':'star', p=on(1,'tip',0.5+s*0.2,0.53,0.02); LAMPS.push({ id:'landing_'+id, kind:'flood', x:p[0], y:p[1], z:p[2], dir:[s*0.10,0.80,-0.59], lv:'hull', colour:LAMP_COL.flood, reach:9, part:null });
    airLamp('nav_'+id,id,[s*0.60,-3.47,1.51],{ dir:[s,0.3,0], hx:0.035, hy:0.075, hz:0.035 }); }
  airLamp('nav_tail','stern',[0,-4.53,1.80],{ dir:[0,-1,0], hx:0.035, hy:0.04, hz:0.045 }); airLamp('beacon','mast',[0,-4.55,2.20],{ dir:[0,0,1], hx:0.032, hy:0.06, hz:0.03, reach:1.2 });
  // ==== nobody aboard at night ====
  part({ id:'unlit', lv:'top', ro:'part', pivot:[0,0,0], axis:[0,0,1], note:'0 someone aboard: at night the panes at her sides are lit; 1 nobody aboard: they are dark. Doors shut; by day the two are the same', build:(t)=>t<=0?[]:UNLIT.map(f=>Object.assign({},f)) });
  // ==== tied down for the night: a fitted cloth over glass and engine, cut in the same planes; a bung in the pipe, socks on the blades, straps to four rings ====
  part({ id:'cover', lv:'top', ro:'part', pivot:[0,0,0], axis:[0,0,1], note:'0 nothing; 1 tied down: cloth over glass and engine, the blades strapped to four rings in the deck. Doors shut and rotors still', build:(t)=>{ if(t<=0) return []; const f=[], G=0.055, C='cush2', ids=['tip','bay','bayAft','screen','brow','eave','eaveAft','eaveEnd','roof0','roof1','roof2','roof3'];
      for(const id of ids){ const both=PL[id][1].some(n=>n[0]==='-'); for(const s of both?[1]:S2) f.push(...face(s,id,G,C,0.1,0.03)); }
      for(const s of S2) for(const [c,id] of [[['A0','A1','D1','R0','N0'],'quarter0'],[['A1','A2','D2','D1'],'quarter1'],[['A2','A3','D3','D2'],'doorGlass']]) f.push(...fc([],c.map(n=>PT(s<0?port(n):n,G)),C,0.1,0.03,wayOf(s,id)));
      f.push(...fc([],['T2','T3','T4','-T4','-T3','-T2'].map(n=>PT(n,G)),C,0.1,0.03,BN));
      const w3=(n)=>{ const q=FA[n]; return [q[0]+G,q[1]+(n==='Q0'?0.06:n==='U1'?0.03:0),q[2]+(n[0]==='U'?0.045:0.03)]; }, W3=(s,c,w)=>fc(f,c.map(n=>n[0]==='-'?[-w3(n.slice(1))[0],...w3(n.slice(1)).slice(1)]:[s*w3(n)[0],...w3(n).slice(1)]),C,0.1,0.03,w);
      W3(1,['-Q0','Q0','U1','-U1'],[0,1,1]); W3(1,['U1','U2','-U2','-U1'],[0,0,1]); W3(1,['U3','-U3','-U2','U2'],[0,-1,1]); W3(1,['Q3','-Q3','-U3','U3'],[0,-1,0]); for(const s of S2){ W3(s,['Q0','Q1','U1'],[s,1,1]); W3(s,['Q1','Q2','U2','U1'],[s,0,0.5]); W3(s,['Q2','Q3','U3','U2'],[s,-0.3,0.5]); }
      f.push(...cyl([0,0,2.08],[0,0,2.24],0.14,0.075,8,C,-0.3,{ bc:0.2 })); f.push(...cyl([EX[1][0],EX[1][1]+0.03,EX[1][2]-0.003],[EX[1][0],EX[1][1]-0.05,EX[1][2]+0.005],0.09,0.07,5,C,0.1,{ bc:0.4 }));
      // the hem, a hand below the fold, and the belly straps
      const hem=(n)=>{ const c={ A0:'C0', A1:'C1', A2:'C2', A3:'C3', A4:'C4', T2:'T1' }[n.replace('-','')], a=PT(n,G), q=PT((n[0]==='-'?'-':'')+c,G); return [0,1,2].map(j=>lerp(a[j],q[j],0.16)); };
      for(const s of S2){ const r=['A0','A1','A2','A3','A4','T2'].map(n=>s<0?port(n):n); for(let i=0;i<5;i++) fc(f,[PT(r[i],G),PT(r[i+1],G),hem(r[i+1]),hem(r[i])],C,-0.5,0.004,[s,i===0?0.6:0,-0.2]); for(const [id,u] of [['low1',0.62],['low3',0.45]]) f.push(...rule(on(s,id,u,0),on(s,id,u,0.92),wayOf(s,id),0.05,'iron',0.8,0.02,0.010)); }
      fc(f,[PT('-A0',G),PT('A0',G),hem('A0'),hem('-A0')],C,-0.5,0.004,[0,1,-0.2]); fc(f,[PT('-T2',G),PT('T2',G),hem('T2'),hem('-T2')],C,-0.5,0.004,[0,-1,0]);
      // a sock on each tip, two straps from it down to the rings
      const tip=(k,q)=>{ const a=RESTA+k*Math.PI; return [Math.sin(a)*q,Math.cos(a)*q,HUBZ-0.08*Math.pow(q/3.9,2)]; }, ties=META.craft.ties; for(let k=0;k<2;k++){ f.push(...beam(tip(k,3.42),tip(k,3.925),0.225,0.09,C,0.5,{ w2:0.205, db:0.03 })); const a=tip(k,3.50); for(const j of k?[0,3]:[1,2]) f.push(...tube([a[0],a[1],a[2]-0.04],[ties[j][0],ties[j][1],0.08],0.024,C,-9)); }
      for(const p of ties) for(const a of [-0.05,0.05]) f.push(...tube([p[0]+a,p[1],0.01],[p[0]+a*0.4,p[1],0.09],0.018,'steel',0.4)); return f; } });
  // ==== where one stands to board her, what one can do ====
  for(const s of S2) AREAS.push({ id:'ground_'+(s<0?'port':'star'), cut:'ground', z:0, poly:s<0?rect(-2.05,-0.55,-1.12,1.85):rect(1.12,-0.55,2.05,1.85), note:'the ground beside her door, '+(s<0?'port':'starboard') });
  for(const s of S2) ACTS.push({ id:'board_'+(s<0?'port':'star'), action:'board', label:s<0?'Port door':'Starboard door', prompt:'Climb in', at:[s*0.66,0.70,FLOOR+0.05] });
  EXCL.push({ id:'cabin_floor', of:'area', z:FLOOR, reason:'one sits in her: '+q3(1.78-FLOOR)+' m from floor to roof, too low to stand; the seats are entered from the ground' });
  for(const s of S2) for(const [q,y] of [['fore',1.28],['aft',-0.52]]) CLEATS.push({ id:'skid_'+q+'_'+(s<0?'port':'star'), type:'tie', pos:[s*0.80,y,0.05].map(q3) });
  // people aboard are flat upright pictures, taller on the screen than the room under any roof of hers: so this rule goes with her
  META.anchors={ aboard:{ behind:'top', seenThrough:'doors', cut:'cabin', rule:'While her roof is on, people aboard are drawn behind her roof and glass: they are seen only through a door that stands open, their picture cut to that opening, and with the doors shut not at all. In the cut named here the roof is lifted and they are drawn whole' } };
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
