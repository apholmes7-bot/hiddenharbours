/* coastalPacketIsoRig.js: Hidden Harbours COASTAL PACKET, 60 x 10.4 m, redrawn in the hull layout
   (docs/art/hull-layout-spec.md; ADR 0048 section 8). Procedural, no dependencies.

   The same ship as before: a low blue hull with a lime line, one long hold forward under mint covers, the white
   house aft with its bridge wings, a white foremast with a derrick, a blue crane at the house front. New: a fuller,
   rounded stern the house stands inside, side decks you can walk past the house, a funnel, a hold that opens (seven
   covers pulled forward and tipped on edge), a crane and a derrick that between them reach all of it, moorings,
   anchors, a lifeboat in davits, two masthead lights, level colour bands, rooms and ten bunks.

   Frame: +x starboard, +y bow, +z up, metres; origin amidships at the keel bottom on the centreline.
   Built by checks/build.mjs from src/: the shipyard core below is the same text in every rig of this kit. */
(function (root) {
  const L = 60;
  const PX = 32, W = 2240, H = 2016, cx = 1120, cy = 1184;
  const UL = 60, BEAM = 10.4, DECK = 5.0, DWL = 1.90, BOWZ = 7.75, RAKE = 1.6, SRAKE = 0.55, FLARE = 1.1, LINE_H = 0.34, COLW = 2.9, BOWN = 15;
  const ROCK_ = { frames: 8, rollA: 1.3, pitchA: 0.65, heaveA: 1.2, period: 6.0 };
  // [u, half breadth at the rail, at the waterline, flat bottom, rail z, keel z]
  const TAB = [[0,4.00,3.30,0.6,5.98,1.50],[0.012,4.52,3.80,0.7,5.98,1.40],[0.035,4.86,4.20,0.9,5.98,1.15],[0.075,4.99,4.60,1.6,5.96,0.70],[0.12,5.05,4.85,2.8,5.92,0.30],[0.17,5.07,5.00,4.0,5.12,0.06],[0.30,5.07,5.07,4.8,5.10,0],
    [0.62,5.07,5.07,4.8,5.10,0],[0.70,5.05,4.95,4.4,5.12,0],[0.76,5.04,4.80,3.8,5.20,0],[0.825,4.94,4.30,2.8,7.16,0.02],[0.90,3.95,2.55,1.2,7.36,0.06],[0.96,2.35,1.05,0.4,7.58,0.20],[1,0.16,0.08,0.05,7.75,0.50]];
  const WEARS = { schemes: ['gulf-blue','moss-green','coal-black','ice-white','slate-ochre'], tired: { id: 'gulf-blue-tired', of: 'gulf-blue', patch: '#5d6f86' } };
  // >>>> shipyard core
  // ==== SHIPYARD CORE, part A: the same text in every rig of this kit (checks/build.mjs copies it in) ====
  const DEG = Math.PI/180, DEFAULT_ELEV = 40;
  const lerp=(a,b,t)=>a+(b-a)*t, clamp01=(v)=>v<0?0:v>1?1:v, sm=(a,b,x)=>{ const t=clamp01((x-a)/(b-a)); return t*t*(3-2*t); };
  const q3=(v)=>{ const r=Math.round(v*1000)/1000; return r===0?0:r; };
  const GAIN = 3.0, BIAS = 2.7;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));   // carried for the readers: every paint here has dith 0
  const LV = { hull:0, main_deck:1, house:2, bridge:3, below:4, rigging:5, foredeck:6, top:7 };
  const RO = { shell:0, wall:1, roof:2, lining:3, part:4, floor:5, fit:6, tall:7, trim:8, rig:9 };
  const GHOST_ROLES = ['shell','wall','roof','lining','part','tall','trim'];

  // ---- vectors and solids -------------------------------------------------------------------------------
  const vs=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]], va=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]], vm=(a,s)=>[a[0]*s,a[1]*s,a[2]*s];
  const vn=(a)=>{ const m=Math.hypot(a[0],a[1],a[2])||1; return [a[0]/m,a[1]/m,a[2]/m]; };
  const vx=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
  function nrm(v){ let x=0,y=0,z=0; for(let i=0;i<v.length;i++){ const a=v[i], b=v[(i+1)%v.length]; x+=(a[1]-b[1])*(a[2]+b[2]); y+=(a[2]-b[2])*(a[0]+b[0]); z+=(a[0]-b[0])*(a[1]+b[1]); } return [x,y,z]; }
  function fc(out,v,mat,b,db,want){ const n=nrm(v); if(n[0]*want[0]+n[1]*want[1]+n[2]*want[2]<0) v=v.slice().reverse(); out.push({ v, mat, b:b||0, db:db||0 }); return out; }
  const pX=(o,s,x,y0,y1,z0,z1,m,b,db)=>fc(o,[[x,y0,z0],[x,y1,z0],[x,y1,z1],[x,y0,z1]],m,b,db,[s,0,0]);
  const pY=(o,s,y,x0,x1,z0,z1,m,b,db)=>fc(o,[[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1]],m,b,db,[0,s,0]);
  const pZ=(o,s,z,x0,x1,y0,y1,m,b,db)=>fc(o,[[x0,y0,z],[x1,y0,z],[x1,y1,z],[x0,y1,z]],m,b,db,[0,0,s]);
  // a block: no underside unless bot (it would lie back to back with what the block stands on). bt / bs: the top's and sides' tone
  function box(x0,x1,y0,y1,z0,z1,m,o){ o=o||{}; const s=o.bs||0, t=o.bt==null?s:o.bt, d=o.db||0, f=[];
    pZ(f,1,z1,x0,x1,y0,y1,o.mt||m,t,d); if(o.bot) pZ(f,-1,z0,x0,x1,y0,y1,m,s,d);
    pX(f,-1,x0,y0,y1,z0,z1,m,s,d); pX(f,1,x1,y0,y1,z0,z1,m,s,d); pY(f,-1,y0,x0,x1,z0,z1,m,s,d); pY(f,1,y1,x0,x1,z0,z1,m,s,d); return f; }
  const cbox=(c,h,m,o)=>box(c[0]-h[0],c[0]+h[0],c[1]-h[1],c[1]+h[1],c[2]-h[2],c[2]+h[2],m,o);
  function frame(A,B){ const ax=vn(vs(B,A)); const up=Math.abs(ax[2])>0.9?[0,1,0]:[0,0,1]; const r=vn(vx(ax,up)); return { ax, r, u:vx(r,ax) }; }
  // a bar of rectangular section w x h from A to B (w2, h2 at B); caps closes the ends
  function beam(A,B,w,h,m,b,o){ o=o||{}; const F=frame(A,B), w2=o.w2==null?w:o.w2, h2=o.h2==null?h:o.h2, f=[];
    const ring=(P,a,c)=>[[-1,-1],[1,-1],[1,1],[-1,1]].map(([i,j])=>va(va(P,vm(F.r,i*a/2)),vm(F.u,j*c/2)));
    const p=ring(A,w,h), q=ring(B,w2,h2), nn=[vm(F.u,-1),F.r,F.u,vm(F.r,-1)];
    for(let k=0;k<4;k++){ const j=(k+1)%4; fc(f,[p[k],p[j],q[j],q[k]],m,b,o.db,nn[k]); }
    if(o.caps!==0){ fc(f,p,m,b,o.db,vm(F.ax,-1)); fc(f,q,m,b,o.db,F.ax); } return f; }
  function cyl(A,B,r0,r1,n,m,b,o){ o=o||{}; { const R=Math.max(r0,r1); n=R<0.13?Math.min(n,5):R<0.30?Math.min(n,6):R<0.60?Math.min(n,8):n; } const F=frame(A,B), f=[], d=(a)=>va(vm(F.r,Math.cos(a)),vm(F.u,Math.sin(a))), p=[], q=[];
    for(let k=0;k<n;k++){ const e=d(2*Math.PI*(k+0.5)/n); p.push(va(A,vm(e,r0))); q.push(va(B,vm(e,r1))); }
    for(let k=0;k<n;k++){ const j=(k+1)%n; fc(f,[p[k],p[j],q[j],q[k]],m,b,o.db,d(2*Math.PI*(k+1)/n)); }
    const c=o.caps==null?1:o.caps; if(c) fc(f,q,o.mc||m,o.bc==null?b:o.bc,o.db,F.ax); if(c>1) fc(f,p,o.mc||m,o.bc==null?b:o.bc,o.db,vm(F.ax,-1)); return f; }
  // a thin bar is three-sided with a flat top; a thick one square
  const tube=(A,B,r,m,b)=>{ if(r>0.065) return beam(A,B,r*2,r*2,m,b,{caps:0}); const K=frame(A,B), f=[], d=[Math.PI/2+1.047,Math.PI/2-1.047,-Math.PI/2].map(a=>va(vm(K.r,Math.cos(a)*r*1.3),vm(K.u,Math.sin(a)*r*1.3))); for(let k=0;k<3;k++){ const j=(k+1)%3; fc(f,[va(A,d[k]),va(A,d[j]),va(B,d[j]),va(B,d[k])],m,b,0,va(d[k],d[j])); } return f; };
  const ngon=(n,r,map)=>{ const p=[]; for(let k=0;k<n;k++){ const a=2*Math.PI*(k+0.5)/n; p.push(map(r*Math.cos(a),r*Math.sin(a))); } return p; };
  const rrect=(a,b,c,d,k)=>[[a+k,c],[b-k,c],[b,c+k],[b,d-k],[b-k,d],[a+k,d],[a,d-k],[a,c+k]];
  const moved=(fs,fn)=>fs.map(f=>Object.assign({},f,{ v:f.v.map(fn) }));

  // ---- the outside list, stamped with level and role as it is built -----------------------------------------
  const F=[]; let cLV='hull', cRO='shell';
  const at=(lv,ro)=>{ if(!(lv in LV)||!(ro in RO)) throw new Error('tag '+lv+'/'+ro); cLV=lv; cRO=ro; };
  const stamp=(fs,lv,ro,it,tag)=>{ for(const f of fs){ f.lv=LV[lv]; f.ro=RO[ro]; f.it=!!it; if(tag) f.tag=tag; } return fs; };
  const add=(fs)=>{ stamp(fs,cLV,cRO,false); for(const f of fs) F.push(f); return fs; };
  // the parts that move: build(t) at t 0 (rest) .. 1; each has its own tag number and its own state key
  const PARTS=[]; let _tag=1;
  function part(o){ o.tag=++_tag; o.state=o.state||o.id; PARTS.push(o); return o; }
  // what stands in the walker's way, per deck: raw footprints, grown by the walker's radius when the walk is written
  const OB={ main:[], fore:[], poop:[], boat:[], bridge:[], mid:[] };
  const ob=(dk,x0,x1,y0,y1)=>{ OB[dk].push([Math.min(x0,x1),Math.max(x0,x1),Math.min(y0,y1),Math.max(y0,y1)]); };

  // ---- the hull: a table of stations [u, half breadth at the rail, at the waterline, of the flat bottom, rail z, keel z],
  // faired by a monotone cubic; the sections are full below the waterline and flare above it ----------------------
  const _cols=[1,2,3,4,5].map(c=>{ const x=TAB.map(r=>r[0]), y=TAB.map(r=>r[c]), n=x.length, h=[], d=[], m=[];
    for(let i=0;i<n-1;i++){ h[i]=x[i+1]-x[i]; d[i]=(y[i+1]-y[i])/h[i]; }
    m[0]=d[0]; m[n-1]=d[n-2]; for(let i=1;i<n-1;i++) m[i]=d[i-1]*d[i]<=0?0:3*(h[i-1]+h[i])/((2*h[i]+h[i-1])/d[i-1]+(h[i]+2*h[i-1])/d[i]);
    return (u)=>{ let i=0; while(i<n-2&&u>x[i+1]) i++; const t=clamp01((u-x[i])/h[i]), t2=t*t, t3=t2*t;
      return y[i]*(2*t3-3*t2+1)+h[i]*m[i]*(t3-2*t2+t)+y[i+1]*(-2*t3+3*t2)+h[i]*m[i+1]*(t3-t2); }; });
  const _st=new Map();
  function station(u){ u=clamp01(u); let s=_st.get(u); if(!s){ s={ u, ws:_cols[0](u), ww:_cols[1](u), wb:_cols[2](u), sh:_cols[3](u), kz:_cols[4](u), y:-L/2+u*UL }; s.dep=s.sh-s.kz; _st.set(u,s); } return s; }
  const flare=(u)=>1+FLARE*sm(0.60,1,u);
  function xAt(u,z){ const s=station(u); if(z<=DWL){ const t=clamp01((z-s.kz)/(DWL-s.kz)); return s.wb+(s.ww-s.wb)*(1-Math.pow(1-t,3)); }
    return s.ww+(s.ws-s.ww)*Math.pow(clamp01((z-DWL)/(s.sh-DWL)),flare(u)); }
  // the stem rakes forward with height; the transom leans aft with height
  const yAtU=(u,z)=>{ const s=station(u); return s.y+RAKE*sm(0.64,1,u)*(0.25+0.75*clamp01((z-0.3)/(BOWZ-0.3)))+SRAKE*(1-sm(0,0.10,u))*(1-clamp01((z-s.kz)/s.dep)); };
  const uAt=(y,z)=>{ if(yAtU(1,z)<=y) return 1; if(yAtU(0,z)>=y) return 0; let a=0,b=1; for(let i=0;i<34;i++){ const m=(a+b)/2; if(yAtU(m,z)<y) a=m; else b=m; } return (a+b)/2; };
  const half=(y,z)=>xAt(uAt(y,z),z);
  const sheerAt=(y)=>{ let z=DECK; for(let i=0;i<6;i++) z=station(uAt(y,z)).sh; return z; };
  const hp=(s,u,z,off)=>[s*(xAt(u,z)+(off||0)),yAtU(u,z),z];
  const TH=0.10, Z_BOOT=DWL+0.14, Z_LINE=DWL+0.14+LINE_H;       // the boot's top and the line's top: level, above the water, bow to stern
  const COLS=(()=>{ const a=[0,0.004,0.010,0.018,0.030,0.045,0.065,0.090], n=Math.round(UL*0.55/COLW); for(let i=0;i<=n;i++) a.push(0.12+(0.64-0.12)*i/n);
    for(let i=1;i<=BOWN;i++) a.push(0.64+0.36*i/BOWN); return a; })();
  // a plate or a mark laid on the skin, `off` proud of it
  const decal=(s,y0,y1,z0,z1,off,m,b,db)=>fc([],[[s*(half(y0,z0)+off),y0,z0],[s*(half(y1,z0)+off),y1,z0],[s*(half(y1,z1)+off),y1,z1],[s*(half(y0,z1)+off),y0,z1]],m,b,db==null?0.02:db,[s,0,0]);
  function buildHull(o){
    // rows of the shell at a station: bottom, bilge, boot, line, then plate strakes to the rail with their seams between
    const S=o.seams, w=0.045, HB=o.hullB==null?0.85:o.hullB, PL=(i)=>HB+((i&1)?-0.30:0.0);
    const rows=(u)=>{ const s=station(u), k=s.kz, r=[k,lerp(k,DWL,0.36),Z_BOOT,Z_LINE]; for(const f of S){ const z=Z_LINE+f*(s.sh-Z_LINE); r.push(z-w,z+w); } r.push(s.sh-0.16,s.sh); return r; };
    const paint=[['boot',-0.3],['boot',0],['line',0]]; S.forEach((f,i)=>{ paint.push(['hull',PL(i)],['hull',HB-1.0]); }); paint.push(['hull',PL(S.length)],['hullE',HB+0.55]);
    for(const s of [-1,1]) for(let i=0;i+1<COLS.length;i++){ const a=COLS[i], b=COLS[i+1], ra=rows(a), rb=rows(b); at('hull','shell');
      for(let k=0;k<paint.length;k++) add(fc([],[hp(s,a,ra[k]),hp(s,b,rb[k]),hp(s,b,rb[k+1]),hp(s,a,ra[k+1])],paint[k][0],paint[k][1],0,[s,0,0.001])); }
    at('hull','shell');
    for(let i=0;i+1<COLS.length;i++){ const a=COLS[i], b=COLS[i+1], A=station(a), B=station(b); add(fc([],[hp(-1,a,A.kz),hp(1,a,A.kz),hp(1,b,B.kz),hp(-1,b,B.kz)],'boot',-1.0,0,[0,0,-1])); }
    { const r=rows(0), e=rows(1); for(let k=0;k<paint.length;k++){ add(fc([],[hp(-1,0,r[k]),hp(1,0,r[k]),hp(1,0,r[k+1]),hp(-1,0,r[k+1])],paint[k][0],paint[k][1],0,[0,-1,0]));
      add(fc([],[hp(-1,1,e[k]),hp(1,1,e[k]),hp(1,1,e[k+1]),hp(-1,1,e[k+1])],paint[k][0],paint[k][1]+0.3,0,[0,1,0])); } }
    // butts: the upright seams between plates, staggered strake by strake
    at('hull','trim');
    for(const s of [-1,1]) for(let k=0;k<=S.length;k++) for(let y=-L/2+4+(k%3)*1.7;y<L*0.30;y+=o.butt||6.2){ const u=uAt(y,DECK), sh=station(u).sh, f0=k?S[k-1]:0, f1=k<S.length?S[k]:1, z0=Z_LINE+f0*(sh-Z_LINE)+w, z1=k<S.length?Z_LINE+f1*(sh-Z_LINE)-w:sh-0.17;
      if(z1-z0>0.3) add(decal(s,y-0.04,y+0.04,z0,z1,0.004,'hull',HB-1.0,0.01)); }
    // rubbing strakes: half-round bars standing off the side
    for(const [f,y0,y1,m] of o.belts||[]) for(const s of [-1,1]){ const us=COLS.filter(u=>{ const y=yAtU(u,DECK); return y>=y0&&y<=y1; }); at('hull','trim');
      for(let i=0;i+1<us.length;i++){ const zz=(u)=>typeof f==='function'?f(u):f, P=(u,o2,dz)=>hp(s,u,zz(u)+dz,o2), a=us[i], b=us[i+1];
        add(fc([],[P(a,0,0.13),P(b,0,0.13),P(b,0.13,0.05),P(a,0.13,0.05)],m||'hull',1.0,0,[s,0,1])); add(fc([],[P(a,0.13,0.05),P(b,0.13,0.05),P(b,0.13,-0.09),P(a,0.13,-0.09)],m||'hull',0.2,0,[s,0,0])); add(fc([],[P(a,0.13,-0.09),P(b,0.13,-0.09),P(b,0,-0.15),P(a,0,-0.15)],m||'hull',-1.2,0,[s,0,-1])); }
      for(const u of [us[0],us[us.length-1]]){ const zz=typeof f==='function'?f(u):f; add(fc([],[hp(s,u,zz+0.13),hp(s,u,zz+0.05,0.13),hp(s,u,zz-0.09,0.13),hp(s,u,zz-0.15)],m||'hull',-0.5,0,[0,u===us[0]?-1:1,0])); } }
    // the bulwark's inside, its rail cap and knees; elsewhere only a low coaming under the open rails
    const dz=o.deckZ, inB=(y)=>o.bulwarks.some(([a,b])=>y>=a&&y<=b);
    for(const s of [-1,1]){ let acc=0;
      for(let i=0;i+1<COLS.length;i++){ const a=COLS[i], b=COLS[i+1], A=station(a), B=station(b), ya=yAtU(a,A.sh), yb=yAtU(b,B.sh), mid=(ya+yb)/2, za=dz(ya), zb=dz(yb);
        const I=(u,z)=>hp(s,u,z,-TH);
        at('hull','lining'); if(A.sh-dz(mid)>0.04) add(fc([],[I(a,Math.min(A.sh,dz(mid)-0.02)),I(b,Math.min(B.sh,dz(mid)-0.02)),I(b,B.sh),I(a,A.sh)],'deck',-1.4,0,[-s,0,0]));
        at('hull','trim'); const wide=inB(mid)?0.16:0.06, cm=o.cap||'hull', T=(u,x,z)=>{ const p=hp(s,u,station(u).sh); return [p[0]+s*x,p[1],p[2]+z]; };
        add(fc([],[T(a,0.04,0.06),T(b,0.04,0.06),T(b,-TH-wide,0.06),T(a,-TH-wide,0.06)],cm,o.capB==null?0.4:o.capB,0.02,[0,0,1]));
        add(fc([],[T(a,0.04,0.06),T(b,0.04,0.06),T(b,0.04,-0.03),T(a,0.04,-0.03)],cm,-0.2,0.02,[s,0,0])); add(fc([],[T(a,-TH-wide,0.06),T(b,-TH-wide,0.06),T(b,-TH-wide,-0.03),T(a,-TH-wide,-0.03)],cm,-0.9,0.02,[-s,0,0]));
        acc+=yb-ya; if(inB(mid)&&A.sh-za>0.5&&acc>(o.knee||1.5)&&yb-ya>0.4){ acc=0; const x=xAt(a,za)-TH, x1=xAt(a,A.sh)-TH, y=ya; at('hull','lining');
          for(const e of [-0.03,0.03]) add(fc([],[[s*x1,y+e,A.sh-0.05],[s*(x1-0.12),y+e,A.sh-0.05],[s*(x-0.34),y+e,za],[s*x,y+e,za]],'deck',-0.6,0,[0,e,0]));
          add(fc([],[[s*(x1-0.12),y-0.03,A.sh-0.05],[s*(x1-0.12),y+0.03,A.sh-0.05],[s*(x-0.34),y+0.03,za],[s*(x-0.34),y-0.03,za]],'deck',0.2,0,[-s,0,0.2])); } } }
    { const S0=station(0), y=yAtU(0,S0.sh), z=dz(y); at('hull','lining'); add(pY([],1,y+TH,-(S0.ws-TH),S0.ws-TH,z-0.02,S0.sh,'deck',-1.0)); at('hull','trim');
      add(box(-S0.ws,S0.ws,y-0.04,y+TH+0.16,S0.sh-0.03,S0.sh+0.06,o.cap||'hull',{bt:o.capB==null?0.4:o.capB,bs:-0.3,db:0.03})); }
    at('hull','trim'); add(box(-0.16,0.16,yAtU(1,BOWZ)-0.10,yAtU(1,BOWZ)+0.10,station(1).sh-0.6,station(1).sh+0.10,o.cap||'hull',{bs:-0.2,bt:0.4,db:0.03}));
    // scuppers and freeing ports; the streaks below the scuppers are the edge paint, so they only show on a tired ship
    for(const s of [-1,1]){ for(let y=-L/2+5;y<L*0.36;y+=o.scup||5.4){ const z=dz(y)-0.10; if(z>Z_LINE+0.5){ add(decal(s,y-0.16,y+0.16,z-0.20,z-0.06,0.012,'iron',-0.6,0.03)); add(decal(s,y-0.11,y+0.09,Math.max(Z_LINE+0.05,z-1.30),z-0.21,0.008,'hullE',HB,0.015)); } }
      for(let y=-L/2+2.6;y<L*0.46;y+=2.7){ const z=dz(y), sh=sheerAt(y); if(inB(y)&&sh-z>0.7){ add(decal(s,y-0.36,y+0.36,z+0.10,z+0.34,0.010,'iron',-0.8,0.03));
          const x=(zz)=>s*(half(y,zz)-TH-0.012); add(fc([],[[x(z+0.1),y-0.36,z+0.10],[x(z+0.1),y+0.36,z+0.10],[x(z+0.34),y+0.36,z+0.34],[x(z+0.34),y-0.36,z+0.34]],'iron',-0.6,0.03,[-s,0,0])); } } }
    // two or three mended plates a side (their own paint, the hull's in every scheme but the tired one)
    for(const [s,y0,y1,k] of o.patches||[]){ const u=uAt((y0+y1)/2,DECK), sh=station(u).sh, f0=k?S[k-1]:0, f1=k<S.length?S[k]:1; add(decal(s,y0,y1,Z_LINE+f0*(sh-Z_LINE)+w,Math.min(sh-0.17,Z_LINE+f1*(sh-Z_LINE)-w),0.006,'hullP',PL(k),0.012)); }
    // draught marks: ticks, no digits
    for(const s of [-1,1]) for(const y of o.ticks||[]) for(let k=0;k<6;k++){ const z=Z_LINE+0.12+k*0.30; add(decal(s,y,y+(k&1?0.16:0.34),z,z+0.09,0.012,'house',0.2,0.03)); }
    // name boards: raised, blank
    for(const s of [-1,1]){ const [y0,y1,z0]=o.board; add(decal(s,y0,y1,z0,z0+0.46,0.03,'iron',0.2,0.03)); add(decal(s,y0+0.07,y1-0.07,z0+0.07,z0+0.39,0.05,'house',0.1,0.05)); }
    { const z=o.sternBoard||DECK+0.1, y=yAtU(0,z)-0.03, w2=o.sternW||1.6; add(pY([],-1,y,-w2,w2,z,z+0.46,'iron',0.4,0.03)); add(pY([],-1,y-0.02,-w2+0.07,w2-0.07,z+0.07,z+0.39,'house',0.6,0.05)); }
    // below the water: rudder, propeller and shaft boss, bilge keels, the bulb
    at('hull','part'); const yk=yAtU(0,0.4*DWL), R=DWL*0.40, zc=Math.max(R+0.06,DWL*0.46), ys=yk+(o.screwY||0.045*L);
    add(cyl([0,ys+1.2,zc],[0,ys-0.12,zc],R*0.34,R*0.24,8,'boot',0)); for(let k=0;k<4;k++){ const a=k*Math.PI/2+0.4, c=Math.cos(a), n=Math.sin(a); add(fc([],[[c*R*0.2,ys-0.05,zc+n*R*0.2],[c*R*0.9-n*R*0.3,ys+0.05,zc+n*R*0.9+c*R*0.3],[c*R*0.95+n*R*0.25,ys-0.15,zc+n*R*0.95-c*R*0.25]],'steel',0.3,0,[0,-1,0])); add(fc([],[[c*R*0.2,ys-0.04,zc+n*R*0.2],[c*R*0.9-n*R*0.3,ys+0.06,zc+n*R*0.9+c*R*0.3],[c*R*0.95+n*R*0.25,ys-0.14,zc+n*R*0.95-c*R*0.25]],'steel',-0.3,0,[0,1,0])); }
    add(box(-0.09,0.09,ys-1.0,ys-0.35,0.10,DWL-0.02,'boot',{bs:0.2})); 
    for(const s of [-1,1]) for(let i=0;i<8;i++){ const y0=-L*0.20+i*L*0.05, y1=y0+L*0.05, z=0.35*DWL; add(fc([],[[s*half(y0,z),y0,z],[s*half(y1,z),y1,z],[s*(half(y1,z)+0.28),y1,z-0.22],[s*(half(y0,z)+0.28),y0,z-0.22]],'boot',-0.6,0,[s,0,1])); }
    if(o.bulb){ const [r,len,m]=o.bulb, y0=yAtU(0.985,r), N=8, ring=[[0,1],[0.55,0.92],[0.85,0.62],[1,0.12]].map(([t,k])=>ngon(N,1,(a,b)=>[a*r*0.72*k,y0+len*t,r+b*r*k])); for(let i=0;i<3;i++) for(let k=0;k<N;k++){ const j=(k+1)%N, v=[ring[i][k],ring[i][j],ring[i+1][j],ring[i+1][k]], c=[0,1,2].map(q=>(v[0][q]+v[2][q])/2); add(fc([],v,m,0,0,[c[0],0.2,c[2]-r])); } add(fc([],ring[3],m,0.4,0,[0,1,0])); }
  }
  // a deck plate: strips across the ship between y0 and y1, cut round `holes` [x0,x1,y0,y1]; seams every `sy` and at the xs of `sx`
  function deckPlate(y0,y1,z,o){ o=o||{}; const zf=typeof z==='function'?z:()=>z, H=o.holes||[], ys=new Set([y0,y1]); for(let y=y0;y<y1;y+=o.dy||2.2) ys.add(y); for(const h of H) for(const y of [h[2],h[3]]) if(y>y0&&y<y1) ys.add(y);
    if(o.fine) for(const u of COLS){ const y=yAtU(u,zf(y1)); if(y>y0&&y<y1) ys.add(y); }
    const Y=Array.from(ys).sort((a,b)=>a-b).filter((y,i,a)=>!i||y-a[i-1]>0.01), hw=o.half||((y)=>half(y,zf(y))-TH*0.45), m=o.mat||'deck', B=o.b==null?-0.35:o.b;
    for(let i=0;i+1<Y.length;i++){ const a=Y[i], b=Y[i+1], c=(a+b)/2, wa=hw(a), wb=hw(b), za=zf(a), zb=zf(b), cuts=H.filter(h=>c>h[2]&&c<h[3]).sort((p,q)=>p[0]-q[0]); let x=null;
      const quad=(L0,L1,R0,R1)=>add(fc([],[[L0,a,za],[R0,a,za],[R1,b,zb],[L1,b,zb]],m,B,0,[0,0,1])); let l0=-wa,l1=-wb; for(const h of cuts){ if(h[0]>l0) quad(l0,l1,h[0],h[0]); l0=l1=h[1]; } if(l0<wa) quad(l0,l1,wa,wb); }
    if(o.seams!==0){ const inH=(x,y)=>H.some(h=>x>h[0]-0.05&&x<h[1]+0.05&&y>h[2]-0.05&&y<h[3]+0.05), sy=o.sy||3.4;
      for(let y=y0+sy*0.6;y<y1-0.3;y+=sy){ const w=hw(y)-0.12; let x=-w; for(const h of H.filter(h=>y>h[2]&&y<h[3]).sort((p,q)=>p[0]-q[0])){ if(h[0]>x+0.1) add(pZ([],1,zf(y)+0.006,x,h[0]-0.05,y-0.035,y+0.035,m,B-1.0,0.01)); x=Math.max(x,h[1]+0.05); } if(w>x+0.1) add(pZ([],1,zf(y)+0.006,x,w,y-0.035,y+0.035,m,B-1.0,0.01)); }
      for(const x of o.sx||[]) for(const s of [-1,1]){ let run=null; const N=Math.max(2,Math.round((y1-y0)/0.8)); for(let i=0;i<=N;i++){ const y=lerp(y0+0.1,y1-0.1,i/N), ok=hw(y)>x+0.15&&!inH(s*x,y)&&i<N; if(ok&&run==null) run=y; if(!ok&&run!=null){ if(y-run>0.5){ const q=hw(y)>x+0.15?y:y-(y1-y0)/N; const A=[[s*x-0.03,run,zf(run)+0.006],[s*x+0.03,run,zf(run)+0.006],[s*x+0.03,q,zf(q)+0.006],[s*x-0.03,q,zf(q)+0.006]]; if(q-run>0.4) add(fc([],A,m,B-1.0,0.01,[0,0,1])); } run=null; } } } }
  }
  // ==== SHIPYARD CORE, part B: fittings ====================================================================
  const R_=0.23, WALL=0.08;
  // a rail along points [x,y,z] (their feet): stanchions, a top rail and a middle rail. skip: stretches left open (a gate)
  function rail(pts,h,m,o){ o=o||{}; m=m||'house'; h=h||1.0; for(let i=0;i<pts.length;i++){ const p=pts[i]; if(!(o.noPost&&o.noPost.includes(i))) add(tube(p,[p[0],p[1],p[2]+h-0.03],0.031,m,-0.2));
      if(i+1<pts.length&&!(o.skip&&o.skip.includes(i))){ const q=pts[i+1]; add(tube([p[0],p[1],p[2]+h],[q[0],q[1],q[2]+h],0.036,m,0.3)); add(tube([p[0],p[1],p[2]+h*0.52],[q[0],q[1],q[2]+h*0.52],0.024,m,0)); } } }
  function railLine(a,b,z,h,m,o){ m=m||'house'; h=h||1.0; const n=Math.max(1,Math.round(Math.hypot(b[0]-a[0],b[1]-a[1])/((o&&o.step)||1.7))); for(let i=0;i<=n;i++){ const x=lerp(a[0],b[0],i/n), y=lerp(a[1],b[1],i/n); add(tube([x,y,z],[x,y,z+h-0.03],0.031,m,-0.2)); } add(tube([a[0],a[1],z+h],[b[0],b[1],z+h],0.036,m,0.3)); add(tube([a[0],a[1],z+h*0.52],[b[0],b[1],z+h*0.52],0.024,m,0)); }
  const GATES=[];                                            // gaps in the ship's side: { id, side, y, w }
  function hullRail(s,y0,y1,step,m,o){ const gs=GATES.filter(g=>g.s===s&&g.y>y0&&g.y<y1).sort((a,b)=>a.y-b.y), P=(y)=>{ const z=sheerAt(y); return [s*(half(y,z)-0.13),y,z+0.05]; }; let a=y0;
    const run=(p,q)=>{ if(q-p<0.4) return; const n=Math.max(1,Math.round((q-p)/step)), v=[]; for(let i=0;i<=n;i++) v.push(P(lerp(p,q,i/n))); rail(v,(o&&o.h)||0.95,m,o); };
    for(const g of gs){ run(a,g.y-g.w/2); a=g.y+g.w/2; } run(a,y1); }
  const chainRun=(A,B,m)=>{ const d=vs(B,A), n=Math.max(2,Math.round(Math.hypot(...d)/0.26)), f=[]; for(let i=0;i<n;i++){ const p=va(A,vm(d,(i+0.12)/n)), q=va(A,vm(d,(i+0.88)/n)); f.push(...beam(p,q,i&1?0.16:0.07,i&1?0.07:0.14,m||'iron',i&1?0.9:0.2,{caps:0})); } add(f); };
  function bitts(dk,x,y,z,ax){ add(box(x-(ax?0.16:0.42),x+(ax?0.16:0.42),y-(ax?0.42:0.16),y+(ax?0.42:0.16),z,z+0.07,'iron',{bt:0.4}));
    for(const e of [-0.26,0.26]){ const px=x+(ax?0:e), py=y+(ax?e:0); add(cyl([px,py,z+0.07],[px,py,z+0.55],0.115,0.115,8,'iron',0.6,{caps:0})); add(cyl([px,py,z+0.50],[px,py,z+0.62],0.135,0.17,8,'iron',1.0)); }
    ob(dk,x-(ax?0.17:0.43),x+(ax?0.17:0.43),y-(ax?0.43:0.17),y+(ax?0.43:0.17)); MOOR.push({ type:'bollard', pos:[x,y,z+0.62], dk }); }
  const MOOR=[];
  // a closed fairlead in the bulwark or on the deck edge, with rollers
  function fairlead(s,y,z){ const x=half(y,z)-TH-0.10; add(box(s*x-0.13,s*x+0.13,y-0.40,y+0.40,z,z+0.10,'iron',{bt:0.4})); for(const e of [-0.28,0.28]) add(cyl([s*x,y+e,z+0.10],[s*x,y+e,z+0.42],0.09,0.09,6,'steel',0.2)); add(box(s*x-0.06,s*x+0.06,y-0.40,y+0.40,z+0.42,z+0.49,'iron',{bt:0.8})); }
  function chock(s,y){ const sh=sheerAt(y), z=sh+0.06, x=half(y,sh)-0.10; add(box(s*x-0.12,s*x+0.12,y-0.34,y-0.20,z,z+0.24,'iron',{bt:0.9})); add(box(s*x-0.12,s*x+0.12,y+0.20,y+0.34,z,z+0.24,'iron',{bt:0.9})); }
  function rollerGuide(dk,x,y,z){ add(cyl([x,y,z],[x,y,z+0.30],0.20,0.14,8,'iron',0.4)); add(cyl([x,y,z+0.30],[x,y,z+0.46],0.13,0.17,8,'steel',0.4)); ob(dk,x-0.2,x+0.2,y-0.2,y+0.2); }
  // a drum winch, its drum across the ship, wound with rope
  function winch(dk,x,y,z,o){ o=o||{}; const w=o.w||0.62, r=o.r||0.34, zc=z+r+0.22; add(box(x-w-0.32,x+w+0.62,y-0.55,y+0.55,z,z+0.12,'iron',{bt:0.5}));
    for(const e of [-1,1]) add(cyl([x+e*w-0.05*e,y,zc],[x+e*(w+0.03),y,zc],r+0.13,r+0.13,10,'gear',0.1,{caps:2})); add(cyl([x-w+0.05,y,zc],[x+w-0.05,y,zc],r,r,10,'house',-1.0,{caps:0}));
    for(const e of [-0.5,0,0.5]) add(cyl([x+e*w-0.05,y,zc],[x+e*w+0.05,y,zc],r+0.02,r+0.02,10,'house',-1.9,{caps:0}));
    add(box(x+w+0.08,x+w+0.58,y-0.40,y+0.36,z+0.12,z+0.80,'gear',{bt:0.5})); add(cyl([x-w-0.04,y,zc],[x-w-0.36,y,zc],0.17,0.21,8,'steel',0.2)); for(const e of [-1,1]) add(beam([x+e*(w+0.05),y-0.40,z+0.12],[x+e*(w+0.05),y,zc],0.10,0.16,'iron',0.4));
    add(tube([x+w+0.33,y+0.42,z+0.7],[x+w+0.33,y+0.56,z+1.1],0.025,'steel',0.4)); ob(dk,x-w-0.40,x+w+0.64,y-0.6,y+0.6); }
  // the windlass: two chain wheels and two warping heads on one shaft; the chains run to the hawse pipes
  function windlass(dk,y,z,o){ o=o||{}; const w=o.w||1.1, zc=z+0.62; add(box(-w-0.5,w+0.5,y-0.50,y+0.50,z,z+0.10,'iron',{bt:0.5})); add(box(-0.42,0.42,y-0.42,y+0.46,z+0.10,z+1.02,'gear',{bt:0.5})); add(cyl([-w-0.50,y,zc],[w+0.50,y,zc],0.09,0.09,6,'steel',0,{caps:2}));
    for(const s of [-1,1]){ add(cyl([s*(w*0.62-0.14),y,zc],[s*(w*0.62+0.14),y,zc],0.40,0.40,10,'iron',0.8,{caps:2,bc:0.2})); add(cyl([s*(w*0.62-0.05),y,zc],[s*(w*0.62+0.05),y,zc],0.46,0.46,10,'steel',-0.4,{caps:2})); add(beam([s*(w+0.04),y-0.4,z+0.1],[s*(w+0.04),y,zc+0.05],0.12,0.30,'gear',0)); add(cyl([s*(w+0.16),y,zc],[s*(w+0.55),y,zc],0.18,0.24,8,'steel',0.3));
      const hx=o.hx||w*0.62, hy=y+(o.run||2.6); chainRun([s*w*0.62,y+0.40,z+0.55],[s*hx,hy-0.2,z+(o.rise||0)+0.12]); add(cyl([s*hx,hy,z+(o.rise||0)],[s*hx,hy,z+(o.rise||0)+0.14],0.30,0.26,8,'iron',0.6,{mc:'iron',bc:-1.0}));
      add(box(s*w*0.62-0.18,s*w*0.62+0.18,y+1.15,y+1.45,z+(o.rise||0)*0.45,z+0.30+(o.rise||0)*0.45,'gear',{bt:0.6})); ob(dk,s*hx-0.32,s*hx+0.32,y+0.4,hy+0.3); }
    ob(dk,-w-0.6,w+0.6,y-0.55,y+0.55); }
  // a stockless anchor housed in its hawse pipe, on the bow's own plating
  function anchor(s,y,z,k){ k=k||1; const X=(a,b)=>half(y+a,z+b), Q=(a,b,e)=>[s*(X(a,b)+e),y+a,z+b], up=[s,0,0]; const plate=(ab,e,m,b)=>{ add(fc([],ab.map(([a,c])=>Q(a*k,c*k,e)),m,b,0.03,up)); for(let i=0;i<ab.length;i++){ const p=ab[i], q=ab[(i+1)%ab.length]; const mx=(p[0]+q[0])/2, mz=(p[1]+q[1])/2; add(fc([],[Q(p[0]*k,p[1]*k,0.0),Q(q[0]*k,q[1]*k,0.0),Q(q[0]*k,q[1]*k,e),Q(p[0]*k,p[1]*k,e)],m,b-0.8,0.03,[0,mx,mz])); } };
    add(fc([],ngon(10,0.44*k,(a,b)=>Q(a,b+0.62*k,0.02)),'hullE',0.9,0.02,up)); add(fc([],ngon(10,0.32*k,(a,b)=>Q(a,b+0.62*k,0.035)),'iron',-1.2,0.03,up));
    plate([[-0.09,-0.55],[0.09,-0.55],[0.07,0.62],[-0.07,0.62]],0.17,'iron',1.0); plate([[-0.52,-0.62],[0.52,-0.62],[0.44,-0.40],[-0.44,-0.40]],0.24,'iron',1.2);
    for(const e of [-1,1]) plate([[e*0.30,-0.44],[e*0.56,-0.44],[e*0.62,0.02],[e*0.46,0.16]],0.20,'iron',1.1); add(decal(s,y-0.20*k,y+0.12*k,z-1.9*k,z-0.66*k,0.008,'hullE',0,0.015)); }
  function vent(dk,x,y,z,k,m){ k=k||1; m=m||'house'; add(cyl([x,y,z],[x,y,z+0.75*k],0.15*k,0.15*k,8,m,-0.3,{caps:0})); add(cyl([x,y,z+0.75*k],[x,y,z+0.98*k],0.30*k,0.26*k,8,m,0.3)); add(cyl([x,y,z],[x,y,z+0.10],0.22*k,0.22*k,8,'iron',0.4)); ob(dk,x-0.3*k,x+0.3*k,y-0.3*k,y+0.3*k); }
  function gooseneck(dk,x,y,z,m){ add(tube([x,y,z],[x,y,z+0.62],0.07,m||'steel',0)); add(tube([x,y-0.05,z+0.62],[x,y+0.28,z+0.62],0.07,m||'steel',0.3)); add(tube([x,y+0.26,z+0.66],[x,y+0.26,z+0.36],0.07,m||'steel',-0.2)); if(dk) ob(dk,x-0.1,x+0.1,y-0.1,y+0.34); }
  // a small booby hatch or manhole with its dogs
  function smallHatch(dk,x,y,z,w,m){ w=w||0.55; add(box(x-w,x+w,y-w,y+w,z,z+0.34,'house',{bs:-0.4,bt:-0.4})); add(box(x-w-0.06,x+w+0.06,y-w-0.06,y+w+0.06,z+0.34,z+0.42,m||'hatch',{bt:0.3,bs:-0.4})); add(cyl([x,y,z+0.42],[x,y,z+0.50],0.16,0.16,8,'steel',0.4)); for(const [a,b] of [[-1,-1],[1,-1],[1,1],[-1,1]]) add(box(x+a*w-0.07,x+a*w+0.07,y+b*w-0.07,y+b*w+0.07,z+0.42,z+0.48,'iron',{bt:0.8})); ob(dk,x-w-0.06,x+w+0.06,y-w-0.06,y+w+0.06); }
  function locker(dk,x0,x1,y0,y1,z,h,m,o){ o=o||{}; add(box(x0,x1,y0,y1,z,z+h,m||'house',{bt:0.4})); add(box(x0-0.05,x1+0.05,y0-0.05,y1+0.05,z+h,z+h+0.06,o.lid||'hatch',{bt:0.4,bs:-0.4})); const c=(x0+x1)/2; for(const s of [-1,1]) add(pY([],-1,y0-0.012,c+s*(x1-x0)*0.25-0.05,c+s*(x1-x0)*0.25+0.05,z+h*0.5,z+h*0.62,'iron',0.6,0.02)); ob(dk,x0,x1,y0,y1); }
  const ringF=(c,n,r,rt,m,b)=>{ const Fm=frame(c,va(c,n)), f=[]; for(let k=0;k<8;k++){ const a=k*Math.PI/4+Math.PI/8, e=a+Math.PI/4, P=(q,rr,z)=>va(va(c,vm(va(vm(Fm.r,Math.cos(q)),vm(Fm.u,Math.sin(q))),rr)),vm(n,z)); fc(f,[P(a,r-rt,0.05),P(a,r+rt,0.05),P(e,r+rt,0.05),P(e,r-rt,0.05)],(k&1)?m:'house',b,0.04,n); } return f; };
  const buoy=(c,n)=>add(ringF(c,n,0.27,0.09,'safe',0.6));
  function raft(dk,x,y,z,ax){ const d=ax==='y'?[0,1,0]:[1,0,0], A=va([x,y,z+0.46],vm(d,-0.62)), B=va([x,y,z+0.46],vm(d,0.62)); add(box(x-(ax==='y'?0.26:0.5),x+(ax==='y'?0.26:0.5),y-(ax==='y'?0.5:0.26),y+(ax==='y'?0.5:0.26),z,z+0.16,'iron',{bt:0.4})); add(cyl(A,B,0.31,0.31,8,'house',0.4,{caps:2})); for(const t of [0.22,0.5,0.78]){ const p=va(A,vm(vs(B,A),t)); add(cyl(va(p,vm(d,-0.045)),va(p,vm(d,0.045)),0.33,0.33,8,t===0.5?'safe':'iron',0.6,{caps:0})); } if(dk) ob(dk,x-(ax==='y'?0.33:0.64),x+(ax==='y'?0.33:0.64),y-(ax==='y'?0.64:0.33),y+(ax==='y'?0.64:0.33)); }
  function ladderV(x,y,z0,z1,n,m){ const t=[n[1],-n[0],0], o=vm([n[0],n[1],0],0.12); for(const s of [-1,1]) add(tube(va(va([x,y,z0],o),vm(t,s*0.23)),va(va([x,y,z1],o),vm(t,s*0.23)),0.035,m||'steel',0.2)); for(let z=z0+0.26;z<z1-0.06;z+=0.34){ const p=va(va([x,y,z],o),vm(t,-0.23)), q=va(va([x,y,z],o),vm(t,0.23)); add(fc([],[p,q,va(q,[0,0,0.07]),va(p,[0,0,0.07])],m||'steel',0.7,0,[n[0],n[1],0.01])); } }

  // ---- lamps: every light is a drawn lamp on something ----------------------------------------------------
  const LAMPS=[];
  function lamp(id,kind,p,dir,o){ o=o||{}; const d=vn(dir), k=o.k||1; LAMPS.push({ id, kind, x:p[0], y:p[1], z:p[2], dir:d }); const c=va(p,vm(d,-0.10*k));
    if(kind==='side'){ const s=p[0]<0?-1:1, x=p[0], y=p[1], z=p[2], i=x-s*0.32, X0=Math.min(x,i), X1=Math.max(x,i); add(box(X0,X1,y-0.62,y-0.18,z-0.22,z+0.17,'iron',{bot:1,bt:0.6})); add(box(X0,X1,y-0.62,y+0.02,z+0.17,z+0.25,'iron',{bot:1,bt:0.9})); const m=s<0?'safe':'glas'; add(pY([],1,y-0.02,X0+0.03,X1-0.03,z-0.16,z+0.17,m,2.2)); add(pX([],s,x-s*0.02,y-0.18,y-0.02,z-0.16,z+0.17,m,1.6)); return; }
    if(Math.abs(d[2])>0.9){ add(cyl(va(p,[0,0,-0.24*k]),va(p,[0,0,-0.12*k]),0.15*k,0.15*k,8,'iron',0.4)); add(cyl(va(p,[0,0,-0.12*k]),va(p,[0,0,0.10*k]),0.11*k,0.11*k,8,'glas',2.4,{caps:0})); add(cyl(va(p,[0,0,0.10*k]),va(p,[0,0,0.18*k]),0.16*k,0.10*k,8,'iron',0.6)); return; }
    add(beam(va(p,vm(d,-0.30*k)),va(p,vm(d,-0.02)),0.30*k,0.24*k,'iron',0.6,{w2:0.40*k,h2:0.32*k})); const Fm=frame(p,va(p,d)); add(fc([],[[-1,-1],[1,-1],[1,1],[-1,1]].map(([a,b])=>va(va(p,vm(Fm.r,a*0.16*k)),vm(Fm.u,b*0.12*k))),'glas',2.4,0.03,d)); }

  // ---- openings: outside doors with a leaf that swings; windows --------------------------------------------
  const DOORS=[], BLOCKS=[];
  const DN={ aft:[0,-1,0], fwd:[0,1,0], port:[-1,0,0], star:[1,0,0] };
  function door(d){ d.kind='hinge'; d.maxDeg=d.maxDeg||105; d.sill=d.z; d.z0=d.z+0.10; d.z1=d.z+(d.h||2.02); d.w=d.b-d.a; d.name=d.name||'Door'; DOORS.push(d); return d; }
  const D3=(d,s,z,e)=>d.face==='aft'||d.face==='fwd'?[s,d.at+DN[d.face][1]*e,z]:[d.at+DN[d.face][0]*e,s,z];
  function leafOf(d,t){ const out=[], A=t*d.maxDeg*DEG, lo=d.hinge!=='hi', h=lo?d.a:d.b, sg=lo?1:-1, n=DN[d.face], ax=d.face==='aft'||d.face==='fwd'?[1,0,0]:[0,1,0], c=Math.cos(A), sn=Math.sin(A), w=d.w, H=D3(d,h,0,0.045);
    const P=(s,z,e)=>{ const q=va(H,va(vm(ax,sg*s*c),vm(n,s*sn))); const m=va(vm(n,c),vm(ax,-sg*sn)); return [q[0]+m[0]*e,q[1]+m[1]*e,z]; }, N=va(vm(n,c),vm(ax,-sg*sn)), z0=d.z0, z1=d.z1;
    const face=(a,b,zc,zd,e,m,k)=>fc(out,[P(a,zc,e),P(b,zc,e),P(b,zd,e),P(a,zd,e)],m,k,0.05,N); face(0,w,z0,z1,0,'house',0.3); face(0.09,w-0.09,z0+0.12,z1-0.12,0.02,'gear',-0.2);
    fc(out,[P(0,z0,-0.035),P(w,z0,-0.035),P(w,z1,-0.035),P(0,z1,-0.035)],'house',-0.6,0.02,vm(N,-1)); fc(out,[P(w,z0,0),P(w,z0,-0.035),P(w,z1,-0.035),P(w,z1,0)],'house',-0.8,0.03,vm(va(vm(ax,sg*c),vm(n,sn)),1)); fc(out,[P(0,z1,0),P(w,z1,0),P(w,z1,-0.035),P(0,z1,-0.035)],'house',0.4,0.03,[0,0,1]);
    if(d.port!==0){ fc(out,ngon(8,0.19,(a,b)=>P(w/2+a,z1-0.52+b,0.035)),'steel',0.2,0.06,N); fc(out,ngon(8,0.13,(a,b)=>P(w/2+a,z1-0.52+b,0.05)),'glas',0.6,0.07,N); }
    out.push(...tube(P(w-0.14,z0+0.80,0.07),P(w-0.14,z0+1.14,0.07),0.03,'steel',0.6)); for(const z of [z0+0.30,z1-0.30]) out.push(...tube(P(0.0,z,0.03),P(0.20,z,0.03),0.035,'iron',0.4)); return stamp(out,d.lv,'wall',false); }
  // a storey: four walls with real openings for its doors, a kick strip, a shade line under the deck above, plate seams,
  // windows in frames. hx half breadth, lean: the front's head leans out over its foot. win: { side, port, star, fwd, aft }
  function block(b){ b.lean=b.lean||0; BLOCKS.push(b); const m=b.mat||'house', H=b.z1-b.z0; at(b.lv,'wall'); const Yf=(z)=>b.y1+b.lean*(z-b.z0)/H;
    const wall=(face)=>{ const xw=face==='aft'||face==='fwd', n=DN[face], ds=DOORS.filter(d=>d.blk===b.id&&d.face===face).sort((p,q)=>p.a-q.a), a0=xw?-b.hx:b.y0, a1=xw?b.hx:b.y1, at0=xw?(face==='aft'?b.y0:b.y1):n[0]*b.hx;
      const Q=(s,z,e)=>{ if(face==='fwd') return [s,Yf(z)+e,z]; if(face==='aft') return [s,b.y0-e,z]; return [n[0]*(b.hx+e),s,z]; };
      const quad=(s0,s1,z0,z1,k,mm,e,db)=>{ if(s1-s0<0.01||z1-z0<0.01) return; const end=(s,z)=>(!xw&&s===a1)?Yf(z):s; add(fc([],[Q(end(s0,z0),z0,e||0),Q(end(s1,z0),z0,e||0),Q(end(s1,z1),z1,e||0),Q(end(s0,z1),z1,e||0)],mm||m,k||0,db||0,n)); };
      let s=a0; for(const d of ds){ quad(s,d.a,b.z0,b.z1); quad(d.a,d.b,d.z1,b.z1); quad(d.a,d.b,b.z0,d.z0); s=d.b;
        for(const [p,q,z0,z1] of [[d.a-0.09,d.a,d.z0-0.08,d.z1+0.09],[d.b,d.b+0.09,d.z0-0.08,d.z1+0.09],[d.a,d.b,d.z1,d.z1+0.09],[d.a,d.b,d.z0-0.08,d.z0]]) quad(p,q,z0,z1,-0.2,'steel',0.03,0.03);
        quad(d.a,d.b,d.z0,d.z1,-1.6,'iron',-0.055,0); quad(d.a-0.14,d.b+0.14,d.z1+0.16,d.z1+0.22,0.8,m,0.16,0.03); add(fc([],[Q(d.a-0.14,d.z1+0.22,0.16),Q(d.b+0.14,d.z1+0.22,0.16),Q(d.b+0.14,d.z1+0.27,0),Q(d.a-0.14,d.z1+0.27,0)],m,0.8,0.03,[0,0,1])); }
      quad(s,a1,b.z0,b.z1); const spans=(z0,z1,k,mm,e,db)=>{ let u=a0+0.02; for(const d of ds){ if(z1>d.z0-0.08&&z0<d.z1+0.1){ quad(u,d.a-0.10,z0,z1,k,mm,e,db); u=d.b+0.10; } } quad(u,a1-0.02,z0,z1,k,mm,e,db); };
      if(b.kick!==0) spans(b.z0,b.z0+0.13,-1.4,b.trim||m,0.008,0.01); if(b.shade!==0) spans(b.z1-0.20,b.z1,-1.0,m,0.008,0.01);
      const ws=((b.win||{})[face]||[]).concat(!xw?((b.win||{}).side||[]):[]), taken=ws.map(w=>w[2]==='o'?[w[0]-w[3],w[0]+w[3]]:[w[0],w[1]]).concat(ds.map(d=>[d.a-0.15,d.b+0.15]));
      for(const w of ws){ if(w[2]==='o'){ const [c,z,,r]=w; add(fc([],ngon(8,r+0.09,(p,q)=>Q(c+p,z+q,0.03)),'steel',0.1,0.03,n)); add(fc([],ngon(8,r,(p,q)=>Q(c+p,z+q,0.055)),'glas',0.2,0.05,n)); if(b.eyebrow!==0) quad(c-r-0.06,c+r+0.06,z+r+0.10,z+r+0.16,0.6,m,0.07,0.04); if((ws.indexOf(w)&1)===0) quad(c-0.07,c+0.08,Math.max(b.z0+0.14,z-r-0.85),z-r-0.10,0,'houseE',0.006,0.012); }
        else { const [c0,c1,z0,z1]=w, k=Math.min(0.12,(c1-c0)*0.2); add(fc([],rrect(c0-0.09,c1+0.09,z0-0.09,z1+0.09,k+0.04).map(([p,q])=>Q(p,q,0.03)),'iron',0.3,0.03,n)); add(fc([],rrect(c0,c1,z0,z1,k).map(([p,q])=>Q(p,q,0.055)),'glas',w[4]||0.2,0.05,n)); if(b.eyebrow!==0) quad(c0-0.1,c1+0.1,z1+0.12,z1+0.18,0.6,m,0.09,0.04); quad(c0+0.05,c0+0.17,Math.max(b.z0+0.14,z0-0.7),z0-0.10,0,'houseE',0.006,0.012); } }
      const L0=a0+0.4, n0=Math.max(1,Math.round((a1-a0)/2.6)); if(b.seams!==0) for(let i=1;i<n0;i++){ const c=lerp(a0,a1,i/n0); if(c>L0&&!taken.some(([p,q])=>c>p-0.16&&c<q+0.16)) quad(c-0.03,c+0.03,b.z0+0.13,b.z1-0.20,-1.0,m,0.006,0.01); }
      if(H>2&&b.seams!==0){ let u=null; const z=b.z0+(b.belt||0.55); for(let c=a0+0.05;c<=a1;c+=0.25){ const ok=!ds.some(d=>c>d.a-0.35&&c<d.b+0.35)&&!ws.some(w=>{ const lo=w[2]==='o'?w[1]-w[3]:w[2], hi=w[2]==='o'?w[1]+w[3]:w[3], q0=w[2]==='o'?w[0]-w[3]:w[0], q1=w[2]==='o'?w[0]+w[3]:w[1]; return z>lo-0.12&&z<hi+0.12&&c>q0-0.3&&c<q1+0.3; }); if(ok&&u==null) u=c; if((!ok||c+0.25>a1)&&u!=null){ if(c-u>0.8) quad(u,Math.min(c,a1-0.05)-0.02,z,z+0.055,-1.0,m,0.006,0.01); u=null; } } } };
    for(const f of b.faces||['aft','fwd','port','star']) wall(f); }
  // the deck over a storey: a lip in the house's paint, walkway paint inside it. holes: openings [x0,x1,y0,y1]
  function roof(lv,hx,y0,y1,z,o){ o=o||{}; const t=o.t||0.14, m=o.mat||'house'; at(lv,o.ro||'roof'); add(pX([],-1,-hx,y0,y1,z-t,z,m,-0.1)); add(pX([],1,hx,y0,y1,z-t,z,m,-0.1)); add(pY([],-1,y0,-hx,hx,z-t,z,m,-0.1)); add(pY([],1,y1,-hx,hx,z-t,z,m,-0.1)); add(pZ([],1,z,-hx,hx,y0,y1,m,0.5));
    const e=o.edge||0.22; at(lv,o.ro||'roof'); add(pZ([],1,z+0.008,-hx+e,hx-e,y0+e,y1-e,o.top||'deck',0.1,0.01)); for(let y=y0+2.1;y<y1-0.8;y+=2.3) add(pZ([],1,z+0.014,-hx+e,hx-e,y-0.035,y+0.035,o.top||'deck',-0.9,0.02)); for(const x of [-hx*0.45,hx*0.45]) add(pZ([],1,z+0.014,x-0.035,x+0.035,y0+e,y1-e,o.top||'deck',-0.9,0.02)); }
  // an outside stair along y from (ya, za) to (yb, zb); its climb goes to the walk
  const CLIMBS=[];
  function stairY(id,x0,x1,ya,za,yb,zb,o){ o=o||{}; const n=Math.max(3,Math.round(Math.abs(zb-za)/0.23)), d=Math.sign(yb-ya), m=o.mat||'steel'; for(const x of [x0+0.04,x1-0.04]) add(beam([x,ya,za+0.10],[x,yb,zb-0.02],0.07,0.24,m,-0.3));
    for(let i=1;i<=n;i++){ const y=lerp(ya,yb,(i-0.5)/n), z=lerp(za,zb,i/n)-0.03; add(pZ([],1,z,x0+0.08,x1-0.08,y-0.13,y+0.13,m,0.6)); add(pY([],-d,y-d*0.13,x0+0.08,x1-0.08,z-0.07,z,m,-0.6)); }
    if(o.rails!==0) for(const x of (o.rails||[x0+0.04,x1-0.04])){ add(tube([x,ya,za],[x,ya,za+1.0],0.03,'house',0)); add(tube([x,yb,zb],[x,yb,zb+1.0],0.03,'house',0)); add(tube([x,ya,za+1.0],[x,yb,zb+1.0],0.035,'house',0.3)); add(tube([x,ya,za+0.55],[x,yb,zb+0.55],0.026,'house',0)); }
    if(o.dk) ob(o.dk,x0,x1,Math.min(ya,yb),Math.max(ya,yb)); CLIMBS.push({ id, x0, x1, ya, za, yb, zb, cut:'deck', cutHi:'deck', cutLo:'deck', note:o.note||'an outside stair, '+n+' treads' }); }

  // ---- masts, radar, funnel ---------------------------------------------------------------------------------
  const mastTube=(x,y,z0,z1,r0,r1,m)=>add(cyl([x,y,z0],[x,y,z1],r0,r1,8,m||'house',0));
  function radar(x,y,z,w){ add(cyl([x,y,z],[x,y,z+0.26],0.16,0.12,8,'steel',0)); add(box(x-w/2,x+w/2,y-0.10,y+0.10,z+0.26,z+0.48,'house',{bt:0.5})); add(pY([],1,y+0.112,x-w/2+0.08,x+w/2-0.08,z+0.31,z+0.43,'iron',0.6,0.02)); }
  const whip=(x,y,z,h)=>add(tube([x,y,z],[x+0.04,y-0.05,z+h],0.03,'steel',0.4));
  function dome(x,y,z,r){ add(cyl([x,y,z],[x,y,z+r*0.7],r*0.4,r*0.5,8,'steel',0,{caps:0})); add(cyl([x,y,z+r*0.7],[x,y,z+r*1.5],r,r,10,'house',0.1,{caps:0})); add(cyl([x,y,z+r*1.5],[x,y,z+r*2.0],r,r*0.55,10,'house',0.5)); }
  function funnel(dk,x,y,z0,z1,w,l,o){ o=o||{}; const rk=o.rake==null?-0.8:o.rake, c=0.32, P=(z,k)=>{ const t=(z-z0)/(z1-z0), e=1-0.14*t; return rrect(-w*e-(k||0),w*e+(k||0),-l*e-(k||0),l*e+(k||0),c).map(([a,b])=>[x+a,y+b+rk*t,z]); };
    const band=(a,b,m,bi,k)=>{ const p=P(a,k), q=P(b,k); for(let i=0;i<8;i++){ const j=(i+1)%8, mid=[(p[i][0]+p[j][0])/2-x,(p[i][1]+p[j][1])/2-(y+rk*((a-z0)/(z1-z0))),0]; add(fc([],[p[i],p[j],q[j],q[i]],m,bi,0,mid)); } };
    const H=z1-z0, cuts=o.bands||[0.52,0.70]; band(z0,z0+H*cuts[0],'funnel',0); band(z0+H*cuts[0],z0+H*cuts[1],'band',0); band(z0+H*cuts[1],z0+H*0.86,'funnel',0); band(z0+H*0.86,z1,'iron',0.6); add(fc([],P(z1),'iron',-0.6,0,[0,0,1]));
    { const p=P(z1,0.07), q=P(z1-0.12,0.07); for(let i=0;i<8;i++){ const j=(i+1)%8; add(fc([],[q[i],q[j],p[j],p[i]],'iron',1.0,0.02,[(p[i][0]+p[j][0])/2-x,(p[i][1]+p[j][1])/2-y-rk,0])); } }
    for(const [a,b,r] of o.pipes||[[-0.35,0.3,0.17],[0.35,0.3,0.17],[0,-0.4,0.13]]) add(cyl([x+a*w,y+rk+b*l,z1-0.1],[x+a*w,y+rk+b*l-0.12,z1+0.55],r,r,8,'iron',0.9,{bc:-1.2}));
    for(const s of [-1,1]) for(let k=0;k<3;k++){ const zz=z0+H*0.14+k*0.24, t=(zz-z0)/H, xx=x+s*(w*(1-0.14*t)+0.02); add(fc([],[[xx,y-l*0.5+rk*t,zz],[xx,y+l*0.5+rk*t,zz],[xx-s*0.01,y+l*0.5+rk*t,zz+0.13],[xx-s*0.01,y-l*0.5+rk*t,zz+0.13]],'iron',-0.2,0.03,[s,0,0])); }
    add(box(x-w-0.14,x+w+0.14,y-l-0.14,y+l+0.14,z0,z0+0.16,'house',{bt:0.4})); if(dk) ob(dk,x-w-0.15,x+w+0.15,y-l-0.15,y+l+0.15); }

  // ---- moving gear ------------------------------------------------------------------------------------------
  // a crane, derrick or hose boom. slew: degrees from the bow towards starboard; luff: degrees over the horizon.
  // pose(t): 0 stowed; lift, then swing, then lower to the working place at 1
  function gear(o){ const g=Object.assign({ w:0.42, lift:o.stow[1], hook:3.0, heel:0.35 },o); const [s0,l0]=g.stow, [s1,l1]=g.work;
    g.pose=(t)=>{ const a=sm(0,0.32,t), b=sm(0.28,0.80,t), c=sm(0.74,1,t); return { slew:lerp(s0,s1,b), luff:lerp(lerp(l0,Math.max(g.lift,l0),a),l1,c), drop:lerp(g.stowDrop==null?0.5:g.stowDrop,g.hook,c) }; };
    g.tip=(sl,lu,k)=>{ const a=sl*DEG, e=lu*DEG, r=g.heel+g.len*(k==null?1:k)*Math.cos(e); return [g.x+r*Math.sin(a),g.y+r*Math.cos(a),g.z+g.len*(k==null?1:k)*Math.sin(e)]; };
    g.build=(t)=>{ const p=g.pose(t), f=[], put=(q)=>{ for(const x of q) f.push(x); }, a=p.slew*DEG, e=p.luff*DEG, cs=Math.cos(a), sn=Math.sin(a), T=(v)=>[g.x+v[0]*cs+v[1]*sn,g.y-v[0]*sn+v[1]*cs,v[2]];
      const Lq=(r,z)=>[0,r,z], H=Lq(g.heel,g.z), E=Lq(g.heel+g.len*Math.cos(e),g.z+g.len*Math.sin(e)), At=(k,dn)=>{ const q=va(H,vm(vs(E,H),k)); return [q[0],q[1]-Math.sin(e)*(-(dn||0)),q[2]-(dn||0)*Math.cos(e)]; }, w=g.w, loc=[];
      const L2=(q)=>{ for(const x of q) loc.push(x); };
      if(g.style==='derrick'){ L2(cyl(H,At(0.5),w*0.36,w*0.5,8,'gear',0.2,{caps:2})); L2(cyl(At(0.5),E,w*0.5,w*0.32,8,'gear',0.2)); for(const k of [0.12,0.88]) L2(cyl(At(k-0.012),At(k+0.012),w*0.62,w*0.62,8,'iron',0.6,{caps:2})); L2(cbox([0,g.heel*0.6,g.z],[w*0.5,g.heel*0.5,w*0.4],'iron',{bs:0.5,bt:0.8,bot:1})); }
      else { L2(box(-g.cab[0],g.cab[0],-g.cab[1]-0.3,g.cab[1],g.z-g.cab[2]+0.03,g.z+g.cab[2]*0.55,'gear',{bt:0.6,bot:1})); L2(box(-g.cab[0]-0.04,g.cab[0]+0.04,-g.cab[1]-0.34,-g.cab[1]+0.3,g.z-g.cab[2]*0.6,g.z+g.cab[2]*0.2,'iron',{bt:0.6,bot:1}));
        if(g.window!==0){ L2(pX([],1,g.cab[0]+0.02,0,g.cab[1]-0.12,g.z-g.cab[2]*0.1,g.z+g.cab[2]*0.42,'glas',0.6,0.03)); L2(pY([],1,g.cab[1]+0.02,w*0.6,g.cab[0]-0.08,g.z-g.cab[2]*0.3,g.z+g.cab[2]*0.42,'glas',0.6,0.03)); }
        L2(beam(H,At(0.55),w*0.8,w,'gear',0.2,{w2:w,h2:w*1.15,caps:0})); L2(beam(At(0.55),E,w,w*1.15,'gear',0.2,{w2:w*0.5,h2:w*0.55})); for(const k of [0.18,0.36,0.72,0.90]) for(const s of [-1,1]){ const c=At(k), d=vm(vn(vs(E,H)),0.10); L2(fc([],[[s*w*0.52,c[1]-d[1],c[2]-d[2]-w*0.35],[s*w*0.52,c[1]+d[1],c[2]+d[2]-w*0.35],[s*w*0.52,c[1]+d[1],c[2]+d[2]+w*0.35],[s*w*0.52,c[1]-d[1],c[2]-d[2]+w*0.35]],'gear',-1.0,0.03,[s,0,0])); }
        const foot=Lq(g.cab[1]*0.75,g.z-g.cab[2]*0.8), rm=At(0.30,w*0.45); L2(cyl(foot,va(foot,vm(vs(rm,foot),0.55)),w*0.26,w*0.26,6,'iron',0.6)); L2(cyl(va(foot,vm(vs(rm,foot),0.5)),rm,w*0.15,w*0.15,6,'steel',0.8)); }
      L2(cbox([0,E[1],E[2]],[w*0.22,w*0.42,w*0.42],'iron',{bs:0.6,bt:1.0,bot:1})); const hk=[0,E[1],E[2]-p.drop]; if(p.drop>0.1){ for(const s of g.style==='hose'?[0]:[-0.07,0.07]) L2(tube([s,E[1],E[2]-w*0.3],[s,hk[1],hk[2]],g.style==='hose'?0.085:0.03,g.style==='hose'?'iron':'steel',0.2)); L2(cbox([hk[0],hk[1],hk[2]-0.16],[0.12,0.12,0.20],g.style==='hose'?'steel':'safe',{bs:0.2,bt:0.8,bot:1})); L2(tube([0,hk[1],hk[2]-0.34],[0,hk[1]+0.13,hk[2]-0.56],0.05,'iron',0.8)); }
      put(moved(loc,T));
      if(g.top){ const tp=T(E); for(const q of g.top) put(tube(tp,q,0.03,'steel',0.4)); if(g.guys) for(const q of g.guys) put(tube(T(At(0.92)),q,0.024,'steel',0)); }
      return stamp(f,'rigging','part',false,g.tag); };
    g.pivot=[g.x,g.y,g.z]; g.axis=[0,0,1]; return part(g); }
  function pedestal(dk,x,y,z0,z1,r,m){ add(cyl([x,y,z0],[x,y,z0+0.16],r+0.24,r+0.24,10,'iron',0.4)); add(cyl([x,y,z0+0.16],[x,y,z1],r,r*0.92,10,m||'house',0,{caps:0})); add(cyl([x,y,z1-0.24],[x,y,z1],r+0.10,r+0.10,10,'iron',0.6)); ladderV(x-r*0.9,y,z0+0.1,z1-0.3,[-1,0],'steel'); ob(dk,x-r-0.26,x+r+0.26,y-r-0.26,y+r+0.26); }
  // where a boom rests: a post with a fork
  function crutch(dk,x,y,z0,z1){ add(box(x-0.12,x+0.12,y-0.12,y+0.12,z0,z1-0.25,'gear',{bs:-0.2,bt:0.4})); add(box(x-0.42,x+0.42,y-0.12,y+0.12,z1-0.25,z1-0.10,'gear',{bot:1,bt:0.6})); for(const s of [-1,1]) add(box(x+s*0.36-0.06,x+s*0.36+0.06,y-0.12,y+0.12,z1-0.10,z1+0.30,'gear',{bt:0.6})); for(const s of [-1,1]) add(beam([x,y+s*0.8,z0],[x,y,z0+(z1-z0)*0.6],0.10,0.12,'gear',-0.4)); if(dk) ob(dk,x-0.2,x+0.2,y-0.8,y+0.8); }

  // a hold: a real opening in the deck, a coaming, a well with a floor; its covers are pulled to one end and tipped on edge there
  const HOLDS=[], HATCH_HOLES=[];
  function hold(h){ HOLDS.push(h); const { hx,y0,y1,zf,zc,dz }=h, W=0.20, X=hx, mc=h.cm||'house'; h.stow=h.stow||'fwd'; const sl=h.slot||0.44, sp=h.n*sl+0.35; const pd=h.pad||W; h.o0=h.stow==='aft'?y0+sp:y0+pd; h.o1=h.stow==='fwd'?y1-sp:y1-pd; const o0=h.o0, o1=h.o1, dk=h.dk||'main';
    ob(dk,-X,X,y0,y1); at('main_deck','fit');
    for(const s of [-1,1]){ add(pX([],s,s*X,y0,y1,dz,zc,mc,-0.1)); add(pX([],-s,s*(X-W),o0,o1,dz-0.10,zc,mc,-1.0)); add(pZ([],1,zc,s>0?X-W:-X,s>0?X:-X+W,y0,y1,mc,0.3)); add(box(s>0?X:-X-0.14,s>0?X+0.14:-X,y0,y1,zc-0.16,zc-0.04,mc,{bs:-0.2,bt:0.4,bot:1}));
      const n=Math.round((y1-y0)/(L>80?2.4:1.5)); for(let i=0;i<=n;i++){ const y=lerp(y0+0.15,y1-0.15,i/n); for(const e of [-0.03,0.03]) add(fc([],[[s*X,y+e,dz],[s*(X+0.34),y+e,dz],[s*(X+0.12),y+e,zc-0.16],[s*X,y+e,zc-0.16]],mc,-0.7,0,[0,e,0])); add(fc([],[[s*(X+0.34),y-0.03,dz],[s*(X+0.34),y+0.03,dz],[s*(X+0.12),y+0.03,zc-0.16],[s*(X+0.12),y-0.03,zc-0.16]],mc,0.2,0,[s,0,0.3])); }
      ob(dk,s*X,s*(X+0.30),y0,y1); }
    add(pY([],-1,y0,-X,X,dz,zc,mc,-0.1)); add(pY([],1,y1,-X,X,dz,zc,mc,-0.1)); add(pY([],1,o0,-X+W,X-W,dz-0.10,zc,mc,-1.0)); add(pY([],-1,o1,-X+W,X-W,dz-0.10,zc,mc,-1.0)); add(pZ([],1,zc,-X+W,X-W,y0,o0,mc,0.2)); add(pZ([],1,zc,-X+W,X-W,o1,y1,mc,0.2));
    for(let k=0;k<h.n;k++){ const y=h.stow==='fwd'?o1+0.2+sl*k:o0-0.2-sl*k; if(k%2===0) for(const s of [-1,1]) add(box(s*(X-0.5)-0.10,s*(X-0.5)+0.10,y-0.05,y+0.05,zc,zc+0.10,'iron',{bt:0.6})); }
    // the well: walls with frames, a ceiling of planks, a ladder down
    const wx=X-W-0.01, zt=dz-0.10; const wallR=(s)=>{ add(pX([],-s,s*wx,o0,o1,zf,zt,'steel',-1.3)); const n=Math.round((o1-o0)/1.9); for(let i=1;i<n;i++){ const y=lerp(o0,o1,i/n); add(box(s>0?wx-0.12:-wx,s>0?wx:-wx+0.12,y-0.06,y+0.06,zf,zt,'steel',{bs:-1.0})); } add(box(s>0?wx-0.16:-wx,s>0?wx:-wx+0.16,o0,o1,zf+(zt-zf)*0.52,zf+(zt-zf)*0.52+0.12,'steel',{bs:-0.6,bt:0.2})); };
    wallR(-1); wallR(1); add(pY([],1,o0+0.001,-wx,wx,zf,zt,'steel',-1.3)); add(pY([],-1,o1-0.001,-wx,wx,zf,zt,'steel',-1.3)); add(pZ([],1,zf,-wx,wx,o0,o1,'deck',-1.0)); for(let y=o0+1.2;y<o1;y+=1.9) add(pZ([],1,zf+0.006,-wx+0.13,wx-0.13,y-0.04,y+0.04,'deck',-2.0,0.01));
    ladderV(wx-0.55,o0+0.001,zf,zc-0.1,[0,1],'steel');
    // the covers
    const Lp=(o1-o0)/h.n, T=h.thick||0.34, cx=X+0.10; h.covers=[]; for(let i=0;i<h.n;i++){ const f=h.stow==='fwd', ya=o0+i*Lp+0.03, yb=o0+(i+1)*Lp-0.03, home=f?yb:ya, k=f?h.n-1-i:i, slot=f?o1+0.18+sl*(h.n-1-k):o0-0.18-sl*(h.n-1-k), dir=f?-1:1;
      const id=h.id+'_cover_'+(i+1), len=yb-ya; const mk=(t)=>{ const g=[], u=sm(0,0.85,t), A=sm(0.45,1,t)*89*DEG, py=lerp(home,slot,u), z0=zc+0.05, V=(p)=>{ const z=p[2]; return [p[0],py+dir*(p[1]*Math.cos(A)-z*Math.sin(A)),z0+p[1]*Math.sin(A)+z*Math.cos(A)]; };
          const B=(x0,x1,a,b,z,c,m,o)=>{ for(const q of box(x0,x1,a,b,z,c,m,Object.assign({bot:0},o))) g.push(q); };
          B(-cx,cx,0,len,0,T,'hatch',{bot:1,bt:(i&1)?0.15:-0.15,bs:-0.5}); const nr=Math.max(2,Math.round(len/1.25)); for(let r=1;r<nr;r++) B(-cx+0.10,cx-0.10,len*r/nr-0.05,len*r/nr+0.05,T,T+0.07,'hatch',{bt:0.5,bs:-0.9}); for(const x of [-cx+0.02,-cx*0.33,cx*0.33,cx-0.12]) B(x,x+0.10,0.02,len-0.02,T,T+0.075,'hatch',{bt:0.6,bs:-0.9});
          for(const s of [-1,1]) for(const y of [0.35]) g.push(...cyl([s*cx,y,0.02],[s*(cx+0.12),y,0.02],0.13,0.13,6,'iron',0.6));
          for(const x of [-cx*0.66,cx*0.66]) g.push(...cyl([x,len*0.5,T],[x,len*0.5,T+0.10],0.14,0.14,8,'steel',0.4)); const w=moved(g,V); if(dir<0) for(const q of w) q.v.reverse(); return stamp(w,'main_deck','fit',false,P.tag); };
      const P=part({ id, group:h.id, build:mk, lv:'main_deck', ro:'fit', pivot:[0,home,zc+0.05], pivotOpen:[0,slot,zc+0.05], axis:[f?-1:1,0,0], range:[0,89], note:'one cover: runs to the '+(f?'forward':'after')+' end of the hatch on its wheels and tips up on edge there' }); h.covers.push(id); } }

  // a lifeboat in its davits: davit 0 stowed on the boat deck, 1 swung out over the side
  function lifeboat(id,s,x,y,z,len,reach){ const w=len*0.17, h=len*0.17, X0=s*x, zb=z+0.62; const mk=(t)=>{ const f=[], A=sm(0,1,t), dx=s*lerp(0,reach,A), dz=lerp(0,0.55,Math.sin(A*Math.PI)*1.0), P=(u,a,zz)=>[X0+dx+a*w,y+u*len/2,zb+dz+zz];
      const S=[[-1,0.35,0.30],[-0.72,0.85,0.06],[-0.2,1,0],[0.35,0.96,0.02],[0.78,0.62,0.14],[1,0.10,0.42]];
      for(let i=0;i+1<S.length;i++){ const [a,wa,ka]=S[i], [b,wb,kb]=S[i+1]; for(const q of [-1,1]){ fc(f,[P(a,q*wa*0.45,ka*h),P(b,q*wb*0.45,kb*h),P(b,q*wb,h*0.75),P(a,q*wa,h*0.75)],'safe',-0.5,0,[q,0,-0.4]); fc(f,[P(a,q*wa,h*0.75),P(b,q*wb,h*0.75),P(b,q*wb*1.04,h*0.92),P(a,q*wa*1.04,h*0.92)],'house',0.2,0,[q,0,0]); fc(f,[P(a,q*wa,h*0.92),P(b,q*wb,h*0.92),P(b,q*wb*0.62,h*1.55),P(a,q*wa*0.62,h*(i?1.55:1.15))],'safe',0.4,0,[q,0,0.6]); } fc(f,[P(a,-wa*0.62,h*(i?1.55:1.15)),P(a,wa*0.62,h*(i?1.55:1.15)),P(b,wb*0.62,h*1.55),P(b,-wb*0.62,h*1.55)],'safe',0.7,0,[0,0,1]); }
      f.push(...cbox([X0+dx,y-len*0.16,zb+dz+h*1.75],[w*0.42,len*0.10,h*0.22],'safe',{bt:0.8,bs:0.3})); for(const q of [-1,1]) fc(f,[P(-0.36,q*0.27,0),P(-0.28,q*0.27,0),P(-0.28,q*0.27,0),P(-0.36,q*0.27,0)].slice(0,3).map((v,i)=>[X0+dx+q*w*0.44,y-len*(0.24-0.08*i),zb+dz+h*(1.62+(i===1?0.24:0))]),'glas',0.4,0.02,[q,0,0]);
      for(const e of [-0.33,0.33]){ const foot=[X0-s*(w+0.28),y+e*len,z], knee=[foot[0]+dx*0.45-s*0.02,foot[1],z+1.5+0.35*Math.sin(A*Math.PI)], head=[X0+dx,foot[1],zb+dz+h*2.35]; f.push(...beam(foot,knee,0.16,0.20,'house',0)); f.push(...beam(knee,head,0.16,0.18,'house',0.2)); f.push(...tube(head,[X0+dx,foot[1],zb+dz+h*1.5],0.03,'steel',0)); f.push(...cbox(head,[0.12,0.12,0.10],'iron',{bs:0.4,bt:0.8,bot:1})); }
      return stamp(f,'bridge','tall',false,P2.tag); };
    const P2=part({ id, group:'davits', build:mk, lv:'bridge', ro:'tall', pivot:[X0-s*(w+0.28),y,z], axis:[0,s,0], range:[0,1], unit:'swing 0..1, '+reach+' m outboard', note:'the lifeboat and its two davit arms: swung out over the ship’s side at 1' }); for(const e of [-0.33,0.33]) add(cbox([X0-s*(w+0.28),y+e*len,z+0.05],[0.22,0.26,0.05],'iron',{bt:0.6})); return P2; }
  // the gangway: stowed along the rail, swung out and down to the quay
  function gangway(id,s,y,z,len){ const xg=()=>half(y,z)+0.62; const x=s*xg(); const mk=(t)=>{ const f=[], A=sm(0,0.7,t)*90*DEG, dn=sm(0.6,1,t)*(-14)*DEG, cs=Math.cos(A), sn=Math.sin(A), T=(v)=>{ const r=v[1]*Math.cos(dn)-v[2]*Math.sin(dn), zz=v[1]*Math.sin(dn)+v[2]*Math.cos(dn); return [x+s*(r*sn+v[0]*cs),y+(r*cs-s*v[0]*sn),z+1.15+zz]; }, loc=[];
      loc.push(...box(-0.40,0.40,0,len,-0.07,0,'steel',{bt:0.4,bot:1})); for(let k=1;k<len/0.55;k++) loc.push(...pZ([],1,0.012,-0.32,0.32,k*0.55-0.05,k*0.55+0.05,'iron',0.6,0.01)); for(const q of [-0.40,0.40]){ for(let k=0;k<=3;k++) loc.push(...tube([q,0.1+k*(len-0.2)/3,0],[q,0.1+k*(len-0.2)/3,0.92],0.028,'house',0)); loc.push(...tube([q,0.1,0.92],[q,len-0.1,0.92],0.032,'house',0.3)); }
      loc.push(...cyl([-0.36,len,-0.06],[0.36,len,-0.06],0.10,0.10,6,'iron',0.4,{caps:2})); f.push(...moved(loc,T)); return stamp(f,'main_deck','part',false,P3.tag); };
    const P3=part({ id, state:'gangway', build:mk, lv:'main_deck', ro:'part', pivot:[x,y,z+1.15], axis:[0,0,-s], range:[0,90], len, note:'stowed fore and aft on brackets outside the rail; at 1 it stands out over the side and its foot is lowered to the quay' }); at('main_deck','fit'); for(const q of [y,y+len*0.42,y+len*0.86]){ const xi=s*(half(q,z)-0.05); add(beam([xi,q,z-0.35],[x+s*0.25,q,z+0.98],0.10,0.12,'gear',0)); add(beam([xi,q,z+0.98],[x+s*0.45,q,z+0.98],0.10,0.10,'gear',0.4)); } return P3; }
  // the boarding ladder on the ship's side, from a gate in the rail to below the resting water
  const BOARD=[];
  function boarding(id,s,y,zd,dk,toe){ const z0=DWL-0.55, x=(z)=>half(y,z); at('hull','fit'); for(const e of [-0.24,0.24]) for(let k=0;k<4;k++){ const a=lerp(z0,zd+0.05,k/4), b=lerp(z0,zd+0.05,(k+1)/4); add(tube([s*(x(Math.max(a,0.2))+0.11),y+e,a],[s*(x(b)+0.11),y+e,b],0.04,'steel',0.6)); }
    for(let z=z0+0.15;z<zd;z+=0.33){ const X=s*(x(z)+0.12); add(pX([],s,X,y-0.24,y+0.24,z,z+0.08,'steel',1.2)); } for(const e of [-0.36,0.36]){ const sh=sheerAt(y), xr=s*(half(y,sh)-0.13); add(tube([xr,y+e,zd],[xr,y+e,sh+1.05],0.045,'safe',0.3)); }
    BOARD.push({ id, side:s<0?'port':'starboard', s, y, x:s*(x(DWL)+0.11), z0, z1:zd, dk, toe:toe||[s*(half(y,zd)-0.75),y] }); }
  // black tyres and plain wooden fender bars on the side, where a tug can push
  const PUSH=[];
  function pushPad(s,y0,y1){ const a=Z_LINE+0.15, b=Math.min(sheerAt((y0+y1)/2),DECK)-0.45; at('hull','trim'); for(let i=0;i<4;i++){ const y=lerp(y0,y1,(i+0.5)/4); add(decal(s,y-0.14,y+0.14,a,b,0.10,'iron',0.6,0.03)); add(fc([],[[s*(half(y-0.14,b)),y-0.14,b],[s*(half(y+0.14,b)),y+0.14,b],[s*(half(y+0.14,b)+0.10),y+0.14,b],[s*(half(y-0.14,b)+0.10),y-0.14,b]],'iron',1.2,0.03,[0,0,1])); } PUSH.push({ side:s<0?'port':'starboard', y0:q3(y0), y1:q3(y1), z0:q3(a), z1:q3(b) }); }
  // ==== SHIPYARD CORE, part C: rooms, paint, pictures, layout, walk ==========================================
  // ---- rooms: rectangles that tile a level, open doorways between them, fittings along their walls ----------
  const LEVELS={}, RF=[]; let _wheel=[];
  const NOW=()=>LEVELS[_cur]; let _cur=null;
  function level(lv,o){ LEVELS[lv]=Object.assign({ lv, rooms:[], gaps:[], fx:[], wells:[], flights:[], low:1.12 },o); _cur=lv; }
  const room=(id,name,x0,x1,y0,y1,o)=>{ const r=Object.assign({ id, name, x0, x1, y0, y1, floor:'rm_lino' },o); NOW().rooms.push(r); return r; };
  const gapY=(id,x0,x1,y)=>NOW().gaps.push({ id, ax:'y', a:x0, b:x1, at:y });    // through a wall that runs across the ship
  const gapX=(id,y0,y1,x)=>NOW().gaps.push({ id, ax:'x', a:y0, b:y1, at:x });    // through a wall that runs fore and aft
  const FX_N={ n:[0,1], s:[0,-1], e:[1,0], w:[-1,0] };                           // the side a fitting is used from
  const fx=(kind,x0,x1,y0,y1,face,o)=>{ const f=Object.assign({ kind, x0, x1, y0, y1, face },o); NOW().fx.push(f); return f; };
  // a flight of stairs inside: lo / hi are the levels it joins; draw: the levels whose picture shows it
  const FL=[]; const flight=(id,x0,x1,ya,za,yb,zb,o)=>{ FL.push(Object.assign({ id, x0, x1, ya, za, yb, zb },o)); };
  const well=(lv,x0,x1,y0,y1)=>LEVELS[lv].wells.push([x0,x1,y0,y1]);
  const LANDS=[];                                                                 // half landings inside closed storeys
  const WHEEL_GEO={ rad:0.19, rimIn:0.158, rake:-20, seg:16, hubR:0.05, spokes:[0,180,270], col:0.10 };   // the fleet's wheel, seated fit 30 of 30
  function wheelFaces(H){ const W_=WHEEL_GEO, r=W_.rake*DEG, u=[1,0,0], v=[0,Math.sin(-r),Math.cos(r)], n=[0,-Math.cos(r),Math.sin(r)], o=[], c=[H.x,H.y,H.z], P=(a,b,d)=>[c[0]+a,c[1]+b*v[1]+d*n[1],c[2]+b*v[2]+d*n[2]];
    for(let k=0;k<W_.seg;k++){ const a=2*Math.PI*k/W_.seg, b=2*Math.PI*(k+1)/W_.seg, Q=(t,rr,d)=>P(Math.cos(t)*rr,Math.sin(t)*rr,d); fc(o,[Q(a,W_.rimIn,0.015),Q(a,W_.rad,0.015),Q(b,W_.rad,0.015),Q(b,W_.rimIn,0.015)],'rm_dark',2,0.02,n); fc(o,[Q(a,W_.rad,0.015),Q(b,W_.rad,0.015),Q(b,W_.rad,-0.015),Q(a,W_.rad,-0.015)],'rm_dark',1,0.02,[Math.cos(a),0,Math.sin(a)]); }
    for(const s of W_.spokes){ const a=s*DEG, C=Math.cos(a), S=Math.sin(a), w=0.018; fc(o,[P(-S*w,C*w,0.012),P(C*W_.rimIn-S*w,S*W_.rimIn+C*w,0.012),P(C*W_.rimIn+S*w,S*W_.rimIn-C*w,0.012),P(S*w,-C*w,0.012)],'rm_metal',0.5,0.03,n); }
    fc(o,ngon(8,W_.hubR,(a,b)=>P(a,b,0.02)),'rm_metal',1,0.04,n); o.push(...tube(P(0,0,0),P(0,0,-0.36),0.03,'rm_metal',-0.2)); return o; }
  // the fittings: how each is drawn. z is the sole. Everything is plain blocks; no words, no numbers, no maker's name
  const FXD={
    bunk:(f,z,B)=>{ const {x0,x1,y0,y1}=f; B(x0,x1,y0,y1,z,z+0.42,'rm_wood',{bt:0.4}); B(x0+0.04,x1-0.04,y0+0.04,y1-0.04,z+0.42,z+0.55,'rm_linen',{bt:0.5}); B(x0+0.10,x0+0.46,y0+0.14,y1-0.14,z+0.55,z+0.65,'rm_linen',{bt:1.0,bs:-0.3}); B(x0+(x1-x0)*0.36,x1-0.05,y0+0.055,y1-0.055,z+0.55,z+0.585,f.q||'rm_blanket',{bt:0.3}); B(x0,x0+0.05,y0,y1,z+0.42,z+0.85,'rm_wood',{bt:0.6}); const yo=f.face==='n'?y1:y0; B(x0+0.5,x1-0.5,yo-0.03,yo+0.0,z+0.42,z+0.68,'rm_wood',{bt:0.8}); },
    locker:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+1.12,'rm_wood',{bt:0.7}); const h=FX_N[f.face]; if(h[0]){ const x=h[0]>0?f.x1:f.x0, m=(f.y0+f.y1)/2; f.o.push(...pX([],h[0],x+h[0]*0.006,m-0.02,m+0.02,z+0.08,z+1.06,'rm_wood',-1.6,0.02)); } else { const y=h[1]>0?f.y1:f.y0, m=(f.x0+f.x1)/2; f.o.push(...pY([],h[1],y+h[1]*0.006,m-0.02,m+0.02,z+0.08,z+1.06,'rm_wood',-1.6,0.02)); } },
    desk:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z+0.70,z+0.75,'rm_wood',{bt:0.8}); B(f.x0,f.x0+0.32,f.y0+0.02,f.y1-0.02,z,z+0.70,'rm_wood',{bs:-0.3}); B(f.x1-0.05,f.x1,f.y0+0.02,f.y1-0.02,z,z+0.70,'rm_wood'); B((f.x0+f.x1)/2,(f.x0+f.x1)/2+0.24,(f.y0+f.y1)/2-0.1,(f.y0+f.y1)/2+0.1,z+0.75,z+0.78,'rm_linen',{bt:1}); },
    chair:(f,z,B)=>{ B(f.x0+0.05,f.x1-0.05,f.y0+0.05,f.y1-0.05,z,z+0.40,'rm_dark',{bs:0.4}); B(f.x0,f.x1,f.y0,f.y1,z+0.40,z+0.47,'rm_seat',{bt:0.5}); },
    table:(f,z,B)=>{ B(f.x0+0.25,f.x1-0.25,(f.y0+f.y1)/2-0.10,(f.y0+f.y1)/2+0.10,z,z+0.70,'rm_wood',{bs:-0.6}); B(f.x0,f.x1,f.y0,f.y1,z+0.70,z+0.76,'rm_wood',{bt:0.9}); const L_=f.x1-f.x0>f.y1-f.y0; for(let k=0;k<(f.seats||4)/2;k++) for(const s of [-1,1]){ const t=(k+0.5)/((f.seats||4)/2), x=L_?lerp(f.x0,f.x1,t):(f.x0+f.x1)/2+s*0.20, y=L_?(f.y0+f.y1)/2+s*0.20:lerp(f.y0,f.y1,t); f.o.push(...cyl([x,y,z+0.76],[x,y,z+0.785],0.10,0.10,8,'rm_linen',1)); } },
    bench:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+0.38,'rm_wood',{bs:-0.2}); B(f.x0,f.x1,f.y0,f.y1,z+0.38,z+0.46,'rm_seat',{bt:0.6}); const h=FX_N[f.face]; if(h[0]){ const x=h[0]>0?f.x0:f.x1-0.08; B(x,x+0.08,f.y0,f.y1,z+0.46,z+0.86,'rm_seat',{bt:0.8}); } else { const y=h[1]>0?f.y0:f.y1-0.08; B(f.x0,f.x1,y,y+0.08,z+0.46,z+0.86,'rm_seat',{bt:0.8}); } },
    counter:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+0.86,'rm_wall',{bs:-0.6}); B(f.x0-0.02,f.x1+0.02,f.y0-0.02,f.y1+0.02,z+0.86,z+0.91,'rm_metal',{bt:0.9}); if(f.sink){ const x=(f.x0+f.x1)/2, y=(f.y0+f.y1)/2; f.o.push(...pZ([],1,z+0.915,x-0.22,x+0.22,y-0.17,y+0.17,'rm_dark',1.4,0.02)); f.o.push(...tube([x,y+0.2,z+0.91],[x,y+0.2,z+1.15],0.025,'rm_metal',0.6)); } if(f.micro){ B(f.x0+0.08,f.x0+0.49,f.y0+0.1,f.y0+0.42,z+0.91,z+1.17,'rm_dark',{bt:2,bs:1.4}); } },
    range:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+0.88,'rm_metal',{bs:-0.6,bt:0.2}); const n=3; for(let i=0;i<n;i++){ const x=lerp(f.x0,f.x1,(i+0.5)/n), y=(f.y0+f.y1)/2; f.o.push(...cyl([x,y,z+0.88],[x,y,z+0.90],0.15,0.15,8,'rm_dark',1)); } f.o.push(...cyl([lerp(f.x0,f.x1,0.17),(f.y0+f.y1)/2,z+0.90],[lerp(f.x0,f.x1,0.17),(f.y0+f.y1)/2,z+1.08],0.13,0.12,8,'rm_red',0.6)); const h=FX_N[f.face], y=h[1]>0?f.y1:f.y0; if(h[1]) f.o.push(...pY([],h[1],y+h[1]*0.008,f.x0+0.1,f.x1-0.1,z+0.22,z+0.66,'rm_dark',1.4,0.02)); },
    fridge:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+1.78,'rm_metal',{bt:0.8}); const h=FX_N[f.face]; if(h[1]){ const y=(h[1]>0?f.y1:f.y0)+h[1]*0.008; f.o.push(...pY([],h[1],y,f.x0+0.02,f.x1-0.02,z+1.10,z+1.14,'rm_dark',1,0.02)); } else { const x=(h[0]>0?f.x1:f.x0)+h[0]*0.008; f.o.push(...pX([],h[0],x,f.y0+0.02,f.y1-0.02,z+1.10,z+1.14,'rm_dark',1,0.02)); } },
    shelf:(f,z,B)=>{ for(const h of [0.12,0.62,1.12]) B(f.x0,f.x1,f.y0,f.y1,z+h,z+h+0.04,'rm_wood',{bt:0.6,bot:0}); const lx=f.x1-f.x0>f.y1-f.y0, n=Math.max(2,Math.round(Math.max(f.x1-f.x0,f.y1-f.y0)/0.36)); for(const h of [0.16,0.66,1.16]) for(let i=0;i<n;i++){ if((i*7+Math.round(h*10))%5===0) continue; const t0=(i+0.12)/n, t1=(i+0.86)/n, H=0.20+((i*3+Math.round(h*7))%3)*0.06, m=['rm_red','rm_linen','rm_seat','rm_engine','rm_wood'][(i+Math.round(h*3))%5]; if(lx) B(lerp(f.x0,f.x1,t0),lerp(f.x0,f.x1,t1),f.y0+0.05,f.y1-0.05,z+h,z+h+H,m,{bt:0.6}); else B(f.x0+0.05,f.x1-0.05,lerp(f.y0,f.y1,t0),lerp(f.y0,f.y1,t1),z+h,z+h+H,m,{bt:0.6}); } },
    wc:(f,z,B)=>{ const h=FX_N[f.face], cx=(f.x0+f.x1)/2, cy=(f.y0+f.y1)/2; const bx=h[0]?(h[0]>0?[f.x0,f.x0+0.2]:[f.x1-0.2,f.x1]):[f.x0+0.06,f.x1-0.06], by=h[1]?(h[1]>0?[f.y0,f.y0+0.2]:[f.y1-0.2,f.y1]):[f.y0+0.06,f.y1-0.06]; B(bx[0],bx[1],by[0],by[1],z,z+0.80,'rm_linen',{bt:0.8}); const c=[cx+h[0]*0.10,cy+h[1]*0.10]; f.o.push(...cyl([c[0],c[1],z],[c[0],c[1],z+0.40],0.15,0.22,8,'rm_linen',0,{bc:0.9})); f.o.push(...cyl([c[0],c[1],z+0.40],[c[0],c[1],z+0.42],0.13,0.13,8,'rm_metal',-0.6)); },
    basin:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z+0.62,z+0.82,'rm_linen',{bt:0.8}); B((f.x0+f.x1)/2-0.07,(f.x0+f.x1)/2+0.07,(f.y0+f.y1)/2-0.07,(f.y0+f.y1)/2+0.07,z,z+0.62,'rm_linen'); f.o.push(...pZ([],1,z+0.826,f.x0+0.08,f.x1-0.08,f.y0+0.08,f.y1-0.08,'rm_metal',-0.6,0.02)); },
    shower:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+0.12,'rm_linen',{bt:0.6}); f.o.push(...pZ([],1,z+0.126,f.x0+0.07,f.x1-0.07,f.y0+0.07,f.y1-0.07,'rm_tile',-0.4,0.02)); const x=f.x0+0.08,y=f.y1-0.08; f.o.push(...tube([x,y,z+0.12],[x,y,z+2.0],0.03,'rm_metal',0.4)); f.o.push(...cyl([x+0.18,y-0.12,z+1.98],[x+0.18,y-0.12,z+1.92],0.10,0.12,8,'rm_metal',0.6,{caps:2})); f.o.push(...tube([x,y,z+2.0],[x+0.2,y-0.13,z+2.0],0.03,'rm_metal',0.6)); },
    washer:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+0.86,'rm_linen',{bt:0.8}); const h=FX_N[f.face], cx=(f.x0+f.x1)/2, cy=(f.y0+f.y1)/2; if(h[1]){ const y=(h[1]>0?f.y1:f.y0)+h[1]*0.01; fc(f.o,ngon(8,0.19,(a,b)=>[cx+a,y,z+0.44+b]),'rm_dark',2,0.03,[0,h[1],0]); } else { const x=(h[0]>0?f.x1:f.x0)+h[0]*0.01; fc(f.o,ngon(8,0.19,(a,b)=>[x,cy+a,z+0.44+b]),'rm_dark',2,0.03,[h[0],0,0]); } },
    engine:(f,z,B)=>{ const {x0,x1,y0,y1}=f, cx=(x0+x1)/2, w=x1-x0; B(x0,x1,y0,y1,z,z+0.34,'rm_dark',{bs:1,bt:1.6}); B(x0+w*0.10,x1-w*0.10,y0+0.14,y1-0.5,z+0.34,z+1.05,'rm_engine',{bt:0.5}); B(x0+w*0.24,x1-w*0.24,y0+0.18,y1-0.56,z+1.05,z+1.40,'rm_engine',{bt:0.8,bs:0.2}); const n=Math.max(4,Math.round((y1-y0-0.8)/0.52)); for(let i=0;i<n;i++){ const y=lerp(y0+0.28,y1-0.66,(i+0.5)/n); B(cx-w*0.17,cx+w*0.17,y-0.16,y+0.16,z+1.40,z+1.60,'rm_metal',{bt:0.8,bs:0}); f.o.push(...tube([x0+w*0.26,y,z+1.22],[x0+w*0.10,y,z+1.22],0.05,'rm_red',0.4)); f.o.push(...cyl([x1-w*0.10,y,z+0.7],[x1-w*0.04,y,z+0.7],0.14,0.14,8,'rm_metal',0.4)); } f.o.push(...tube([x0+w*0.10,y0+0.2,z+1.22],[x0+w*0.10,y1-0.6,z+1.22],0.09,'rm_red',0.4)); f.o.push(...cyl([cx,y1-0.48,z+0.72],[cx,y1-0.28,z+0.72],0.46,0.46,12,'rm_metal',0.3,{caps:2})); f.o.push(...cyl([cx,y0,z+0.55],[cx,y0-(f.shaft||0.6),z+0.55],0.11,0.11,8,'rm_metal',0.6)); f.o.push(...cyl([cx,y1-0.9,z+1.6],[cx,y1-0.9,z+(f.up||2.2)],0.20,0.20,8,'rm_metal',0.2)); },
    genset:(f,z,B)=>{ const {x0,x1,y0,y1}=f, ly=y1-y0; B(x0,x1,y0,y1,z,z+0.18,'rm_dark',{bs:1,bt:1.6}); B(x0+0.08,x1-0.08,y0+0.10,y0+ly*0.60,z+0.18,z+0.96,'rm_engine',{bt:0.7}); f.o.push(...cyl([(x0+x1)/2,y0+ly*0.62,z+0.56],[(x0+x1)/2,y1-0.10,z+0.56],0.34,0.34,10,'rm_metal',0.2,{caps:2})); for(let i=0;i<3;i++) B((x0+x1)/2-0.12,(x0+x1)/2+0.12,y0+0.2+i*ly*0.16,y0+0.4+i*ly*0.16,z+0.96,z+1.08,'rm_metal',{bt:0.8}); },
    board:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+1.60,'rm_metal',{bs:-0.4,bt:0.6}); const h=FX_N[f.face], n=Math.max(2,Math.round(Math.max(f.x1-f.x0,f.y1-f.y0)/0.62)); for(let i=0;i<n;i++) for(const [zz,m,b] of [[0.98,'rm_dark',1.4],[1.26,'glas',1.2]]){ if(h[1]){ const y=(h[1]>0?f.y1:f.y0)+h[1]*0.01, a=lerp(f.x0,f.x1,(i+0.2)/n), c=lerp(f.x0,f.x1,(i+0.8)/n); f.o.push(...pY([],h[1],y,a,c,z+zz,z+zz+0.2,m,b,0.02)); } else { const x=(h[0]>0?f.x1:f.x0)+h[0]*0.01, a=lerp(f.y0,f.y1,(i+0.2)/n), c=lerp(f.y0,f.y1,(i+0.8)/n); f.o.push(...pX([],h[0],x,a,c,z+zz,z+zz+0.2,m,b,0.02)); } } },
    workbench:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z+0.82,z+0.90,'rm_wood',{bt:0.7}); B(f.x0+0.04,f.x1-0.04,f.y0+0.04,f.y1-0.04,z,z+0.5,'rm_red',{bs:-0.4}); B(f.x0,f.x0+0.08,f.y0,f.y1,z+0.5,z+0.82,'rm_metal'); B(f.x1-0.08,f.x1,f.y0,f.y1,z+0.5,z+0.82,'rm_metal'); B(f.x0+0.2,f.x0+0.42,f.y0+0.08,f.y0+0.32,z+0.90,z+1.08,'rm_metal',{bt:0.8}); },
    pump:(f,z,B)=>{ const cx=(f.x0+f.x1)/2, {y0,y1}=f; B(f.x0,f.x1,y0,y1,z,z+0.14,'rm_dark',{bs:1,bt:1.5}); f.o.push(...cyl([cx,y0+0.10,z+0.46],[cx,y0+(y1-y0)*0.5,z+0.46],0.26,0.26,10,'rm_engine',0.4,{caps:2})); f.o.push(...cyl([cx,y0+(y1-y0)*0.56,z+0.46],[cx,y1-0.08,z+0.46],0.34,0.34,10,'rm_red',0.4,{caps:2})); f.o.push(...cyl([cx,y0+(y1-y0)*0.78,z+0.7],[cx,y0+(y1-y0)*0.78,z+1.7],0.12,0.12,8,'rm_metal',0.4)); },
    tank:(f,z,B)=>{ const cx=(f.x0+f.x1)/2, cy=(f.y0+f.y1)/2, r=Math.min(f.x1-f.x0,f.y1-f.y0)/2; f.o.push(...cyl([cx,cy,z],[cx,cy,z+1.55],r,r,10,f.m||'rm_metal',-0.1,{bc:0.6})); f.o.push(...cyl([cx,cy,z+0.7],[cx,cy,z+0.76],r+0.02,r+0.02,10,'rm_dark',1,{caps:0})); },
    console:(f,z,B)=>{ const {x0,x1,y0,y1}=f; B(x0,x1,y0,y1,z,z+0.72,'rm_wood',{bs:-0.5,bt:0.2}); const n=Math.max(1,Math.round((x1-x0)/0.52)); fc(f.o,[[x0,y0,z+0.72],[x1,y0,z+0.72],[x1,y1-0.12,z+1.02],[x0,y1-0.12,z+1.02]],'rm_dark',1.4,0,[0,-1,1]); f.o.push(...pZ([],1,z+1.02,x0,x1,y1-0.12,y1,'rm_dark',1.4)); f.o.push(...pY([],1,y1,x0,x1,z+0.72,z+1.02,'rm_wood',-0.4)); for(const [x,s] of [[x0,-1],[x1,1]]) fc(f.o,[[x,y0,z+0.72],[x,y1,z+0.72],[x,y1,z+1.02],[x,y1-0.12,z+1.02]],'rm_wood',-0.4,0,[s,0,0]);
      for(let i=0;i<n;i++){ const a=lerp(x0,x1,(i+0.14)/n), b=lerp(x0,x1,(i+0.86)/n), Q=(t,e)=>[y0+(y1-0.12-y0)*t-e*0.5,z+0.72+0.30*t+e]; if((i+(f.k||0))%3===2){ for(let j=0;j<3;j++){ const [y,zz]=Q(0.45,0.012); fc(f.o,ngon(8,0.055,(p,q)=>[lerp(a,b,(j+0.5)/3)+p,y+q*0.8,zz+q*0.6]),'rm_linen',0.8,0.03,[0,-1,1]); } } else { const [ya,za]=Q(0.14,0.01), [yb,zb]=Q(0.88,0.01); fc(f.o,[[a,ya,za],[b,ya,za],[b,yb,zb],[a,yb,zb]],'glas',i%2?1.4:0.6,0.03,[0,-1,1]); } } },
    chart:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+0.90,'rm_wood',{bs:-0.4,bt:0.7}); const mx=(f.x1-f.x0)*0.12, my=(f.y1-f.y0)*0.12; f.o.push(...pZ([],1,z+0.906,f.x0+mx,f.x1-mx,f.y0+my,f.y1-my,'rm_linen',0.8,0.02)); const cx=(f.x0+f.x1)/2, cy=(f.y0+f.y1)/2; fc(f.o,[[cx-0.3,cy-0.16,z+0.912],[cx+0.05,cy-0.2,z+0.912],[cx+0.2,cy+0.1,z+0.912],[cx-0.2,cy+0.14,z+0.912]],'rm_engine',2,0.03,[0,0,1]); for(let i=0;i<3;i++){ const h=FX_N[f.face]; const zz=z+0.2+i*0.22; if(h[1]) f.o.push(...pY([],h[1],(h[1]>0?f.y1:f.y0)+h[1]*0.006,f.x0+0.08,f.x1-0.08,zz,zz+0.03,'rm_wood',-1.8,0.02)); else f.o.push(...pX([],h[0],(h[0]>0?f.x1:f.x0)+h[0]*0.006,f.y0+0.08,f.y1-0.08,zz,zz+0.03,'rm_wood',-1.8,0.02)); } },
    helmchair:(f,z,B)=>{ const x=(f.x0+f.x1)/2, y=f.sy; f.o.push(...cyl([x,y,z],[x,y,z+0.06],0.24,0.22,8,'rm_dark',1.2)); f.o.push(...cyl([x,y,z+0.06],[x,y,z+0.40],0.06,0.06,8,'rm_metal',0,{caps:0})); B(x-0.24,x+0.24,y-0.22,y+0.22,z+0.40,z+0.50,'rm_seat',{bt:0.8,bot:1}); B(x-0.23,x+0.23,y-0.30,y-0.22,z+0.48,z+1.06,'rm_seat',{bt:0.8,bot:1}); for(const s of [-1,1]) B(x+s*0.27-0.03,x+s*0.27+0.03,y-0.22,y+0.12,z+0.62,z+0.68,'rm_dark',{bt:1.6,bot:1}); },
    rods:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+0.12,'rm_wood',{bt:0.6}); const lx=f.x1-f.x0>f.y1-f.y0; for(let i=0;i<4;i++){ const t=(i+0.5)/4, x=lx?lerp(f.x0,f.x1,t):(f.x0+f.x1)/2, y=lx?(f.y0+f.y1)/2:lerp(f.y0,f.y1,t); f.o.push(...tube([x,y,z+0.12],[x,y,z+0.62],0.026,'rm_wood',1.2)); f.o.push(...tube([x,y,z+0.62],[x,y,z+1.98],0.018,i&1?'rm_red':'rm_dark',1.4)); f.o.push(...cyl([x-0.05,y,z+0.52],[x+0.05,y,z+0.52],0.06,0.06,6,'rm_metal',0.8,{caps:2})); } B(f.x0,f.x1,f.y0,f.y1,z+0.96,z+1.02,'rm_wood',{bt:0.8,bot:1}); },
    sofa:(f,z,B)=>FXD.bench(f,z,B),
    crate:(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+(f.h||0.7),f.m||'rm_wood',{bt:0.6}); const x=(f.x0+f.x1)/2; f.o.push(...pZ([],1,z+(f.h||0.7)+0.006,x-0.05,x+0.05,f.y0,f.y1,f.m||'rm_wood',-0.8,0.02)); },
    curtain:(f,z,B)=>{ const lx=f.x1-f.x0>f.y1-f.y0, n=Math.round(Math.max(f.x1-f.x0,f.y1-f.y0)/0.22); for(let i=0;i<n;i++){ const a=(i+0.08)/n, b=(i+0.92)/n; if(lx) B(lerp(f.x0,f.x1,a),lerp(f.x0,f.x1,b),f.y0,f.y1,z+1.05,z+2.05,'rm_frost',{bs:(i&1)?0.6:0,bot:1}); else B(f.x0,f.x1,lerp(f.y0,f.y1,a),lerp(f.y0,f.y1,b),z+1.05,z+2.05,'rm_frost',{bs:(i&1)?0.6:0,bot:1}); } },
    carcass:(f,z,B)=>{ for(let k=0;k<(f.rows||2);k++) for(let i=0;i<(f.n||3);i++){ const x=lerp(f.x0,f.x1,(i+0.5)/(f.n||3)), w=(f.x1-f.x0)/(f.n||3)*0.42; B(x-w,x+w,f.y0,f.y1,z+0.05+k*0.42,z+0.42+k*0.42,(i+k)&1?'rm_frost':'rm_linen',{bt:0.7}); } },
  };
  const TALL=new Set(['fridge','board','rods','curtain','tank']);
  function rectMinus(x0,x1,y0,y1,holes){ const ys=[y0,y1], out=[]; for(const h of holes) for(const y of [h[2],h[3]]) if(y>y0&&y<y1) ys.push(y); ys.sort((a,b)=>a-b);
    for(let i=0;i+1<ys.length;i++){ const a=ys[i], b=ys[i+1]; if(b-a<1e-6) continue; const c=(a+b)/2; let x=x0; for(const h of holes.filter(h=>c>h[2]&&c<h[3]&&h[1]>x0&&h[0]<x1).sort((p,q)=>p[0]-q[0])){ if(h[0]>x) out.push([x,h[0],a,b]); x=Math.max(x,h[1]); } if(x<x1) out.push([x,x1,a,b]); } return out; }
  function buildRooms(){ if(RF.length) return RF; const put=(fs,lv,ro)=>{ stamp(fs,lv,ro,true); for(const f of fs) RF.push(f); };
    for(const lv of Object.keys(LEVELS)){ const V=LEVELS[lv], z=V.z0, zt=V.zt; const blk=BLOCKS.find(b=>b.room===lv);
      for(const r of V.rooms){ const fl=[], wl=[]; for(const c of rectMinus(r.x0-0.05,r.x1+0.05,r.y0-0.05,r.y1+0.05,V.wells)) pZ(fl,1,z,c[0],c[1],c[2],c[3],r.floor,0);
        const long=r.floor==='rm_steel'?0.9:1.2; for(let y=r.y0+long/2;y<r.y1;y+=long) for(const c of rectMinus(r.x0,r.x1,y-0.012,y+0.012,V.wells)) pZ(fl,1,z+0.004,c[0],c[1],c[2],c[3],r.floor,-1.1,0.01); put(fl,lv,'floor');
        for(const [f,ax,atv,a0,a1,n] of [['aft','y',r.y0,r.x0,r.x1,1],['fwd','y',r.y1,r.x0,r.x1,-1],['port','x',r.x0,r.y0,r.y1,1],['star','x',r.x1,r.y0,r.y1,-1]]){
          const inner=V.rooms.some(q=>q!==r&&(ax==='y'?Math.abs((n>0?q.y1:q.y0)-atv)<0.25&&Math.min(q.x1,a1)-Math.max(q.x0,a0)>0.5:Math.abs((n>0?q.x1:q.x0)-atv)<0.25&&Math.min(q.y1,a1)-Math.max(q.y0,a0)>0.5)), top=inner?z+V.low:zt;
          const cuts=V.gaps.filter(g=>g.ax===ax&&Math.abs(g.at-atv)<0.16&&g.a>a0-0.05&&g.b<a1+0.05).map(g=>[g.a,g.b,zt]).concat(inner?[]:DOORS.filter(d=>d.room===lv&&d.face===f&&d.a>a0-0.05&&d.b<a1+0.05).map(d=>[d.a,d.b,d.z1])).sort((p,q)=>p[0]-q[0]); let u=a0;
          const w=(p,q,za,zb)=>{ if(q-p<0.01||zb-za<0.01) return; const m=(zz0,zz1,mt,b)=>ax==='y'?pY(wl,n,atv,p,q,zz0,zz1,mt,b):pX(wl,n,atv,p,q,zz0,zz1,mt,b); const zd=z+(r.dado||0.95); if(za<zd) m(za,Math.min(zd,zb),r.wain||'rm_wain',0); if(zb>zd) m(Math.max(za,zd),zb,'rm_wall',0); if(inner){ const o2=[p,q,n>0?atv-0.05:atv,n>0?atv:atv+0.05]; if(ax==='y') pZ(wl,1,zb,o2[0],o2[1],o2[2],o2[3],'rm_cap',0.6); else pZ(wl,1,zb,o2[2],o2[3],o2[0],o2[1],'rm_cap',0.6); } };
          for(const c of cuts){ w(u,c[0],z,top); if(!inner) w(c[0],c[1],c[2],top); u=c[1]; } w(u,a1,z,top);
          // the windows, from inside
          if(!inner&&blk){ const ws=((blk.win||{})[f]||[]).concat(ax==='x'?((blk.win||{}).side||[]):[]); for(const q of ws){ const rd=q[2]==='o', c0=rd?q[0]-q[3]:q[0], c1=rd?q[0]+q[3]:q[1], z0=rd?q[1]-q[3]:q[2], z1=rd?q[1]+q[3]:q[3]; if(c0<a0+0.05||c1>a1-0.05||z1>zt) continue; const e=n*0.012, k=rd?(c1-c0)*0.29:0.10, mk=(g,h)=>rrect(c0-g,c1+g,z0-g,z1+g,k).map(([s,zz])=>ax==='y'?[s,atv+h,zz]:[atv+h,s,zz]), nn=ax==='y'?[0,n,0]:[n,0,0]; fc(wl,mk(0.06,e),'rm_metal',0,0.01,nn); fc(wl,mk(0,e*2),'glas',1.6,0.02,nn); } } }
        put(wl,lv,'lining'); }
      for(const f of V.fx){ f.o=[]; const B=(a,b,c,d,e,g,m,o)=>{ for(const q of box(a,b,c,d,e,g,m,o)) f.o.push(q); }; if(!FXD[f.kind]) throw new Error('no fitting '+f.kind); FXD[f.kind](f,z+(f.dz||0),B); put(f.o,lv,TALL.has(f.kind)?'tall':'fit'); f.o=null; }
      const rl=[]; for(const w of V.wells) for(const s of [w[0]-0.03,w[1]+0.03]){ const inside=V.rooms.some(r=>s>r.x0+0.1&&s<r.x1-0.1&&w[2]>r.y0-0.1&&w[3]<r.y1+0.1); if(!inside) continue; for(const y of [w[2],(w[2]+w[3])/2,w[3]]) rl.push(...tube([s,y,z],[s,y,z+0.92],0.025,'rm_metal',0)); rl.push(...tube([s,w[2],z+0.92],[s,w[3],z+0.92],0.03,'rm_metal',0.6)); } if(rl.length) put(rl,lv,'fit');
      for(const s of FL) if(s.draw.includes(lv)){ const o=[], n=Math.max(4,Math.round(Math.abs(s.zb-s.za)/0.23)); for(const x of [s.x0+0.03,s.x1-0.03]) o.push(...beam([x,s.ya,s.za+0.06],[x,s.yb,s.zb-0.04],0.05,0.22,'rm_metal',-0.6)); for(let i=1;i<=n;i++){ const y=lerp(s.ya,s.yb,(i-0.5)/n), zz=lerp(s.za,s.zb,i/n)-0.02; const dd=Math.sign(s.yb-s.ya)*Math.sign(s.zb-s.za); pZ(o,1,zz,s.x0+0.06,s.x1-0.06,y-0.13,y+0.13,'rm_metal',0.6); pY(o,-dd,y-dd*0.13,s.x0+0.06,s.x1-0.06,zz-0.07,zz,'rm_metal',-0.8); } put(o,lv,'fit'); }
      for(const d of LANDS) if(d.draw.includes(lv)) put(box(d.x0,d.x1,d.y0,d.y1,d.z-0.08,d.z,'rm_metal',{bt:0.4}),lv,'floor');
      const own=RF.filter(f=>f.lv===LV[lv]), keep=new Set(dropPressed(own)); for(let i=RF.length-1;i>=0;i--) if(RF[i].lv===LV[lv]&&!keep.has(RF[i])) RF.splice(i,1); if(V.wheel){ _wheel=wheelFaces(V.wheel); stamp(_wheel,lv,'fit',true,1); for(const f of _wheel) RF.push(f); } }
    return RF; }

  // a face pressed flat against a bigger one that looks the other way can never be seen, and the pair would shimmer: drop it
  function areaOver(P,Q,n){ const i=Math.abs(n[0])>0.7?1:0, j=Math.abs(n[2])>0.7?1:2; let p=P.map(v=>[v[i],v[j]]), c=Q.map(v=>[v[i],v[j]]); const ar=(l)=>{ let s=0; for(let k=0;k<l.length;k++){ const a=l[k], b=l[(k+1)%l.length]; s+=a[0]*b[1]-b[0]*a[1]; } return s/2; }; if(ar(c)<0) c.reverse();
    for(let k=0;k<c.length&&p.length;k++){ const a=c[k], b=c[(k+1)%c.length], sd=(v)=>(b[0]-a[0])*(v[1]-a[1])-(b[1]-a[1])*(v[0]-a[0]), o=[]; for(let q=0;q<p.length;q++){ const u=p[q], w=p[(q+1)%p.length], su=sd(u), sw=sd(w); if(su>=0) o.push(u); if(su*sw<0){ const t=su/(su-sw); o.push([u[0]+(w[0]-u[0])*t,u[1]+(w[1]-u[1])*t]); } } p=o; } return p.length>2?Math.abs(ar(p)):0; }
  function dropPressed(fs){ const B=new Map(), N=[], kill=new Set(), cover=new Float64Array(fs.length), seen=new Set(); fs.forEach((f,i)=>{ const v=nrm(f.v), m=Math.hypot(v[0],v[1],v[2])||1, g=v[0]+v[1]*1.0007+v[2]*1.00013<0?-1:1, a=[v[0]/m*g,v[1]/m*g,v[2]/m*g], d=a[0]*f.v[0][0]+a[1]*f.v[0][1]+a[2]*f.v[0][2], k0=a.map(q=>Math.round(q*200)).join(); N[i]={ g, d, a, ar:m/2*Math.max(Math.abs(a[0]),Math.abs(a[2]),Math.abs(a[1])) }; for(const e of [0,1]){ const k=k0+'|'+(Math.floor(d/0.01+e*0.5)*2+e); let l=B.get(k); if(!l) B.set(k,l=[]); l.push(i); } });
    for(const l of B.values()) for(let x=0;x<l.length;x++) for(let y=x+1;y<l.length;y++){ const i=l[x], j=l[y], P=N[i], Q=N[j]; if(P.g===Q.g||Math.abs(P.d-Q.d)>0.0035) continue; const o=areaOver(fs[i].v,fs[j].v,P.a); if(o<1e-5) continue; const id=i<j?i*1e6+j:j*1e6+i; if(seen.has(id)) continue; seen.add(id); cover[i]+=o; cover[j]+=o; }
    for(let i=0;i<fs.length;i++) if(cover[i]>0.93*N[i].ar&&cover[i]>0) kill.add(i);
    return kill.size?fs.filter((f,i)=>!kill.has(i)):fs; }

  // ---- paint ------------------------------------------------------------------------------------------------
  const s2l=(c)=>c<=0.04045?c/12.92:Math.pow((c+0.055)/1.055,2.4), l2s=(c)=>c<=0.0031308?c*12.92:1.055*Math.pow(c,1/2.4)-0.055;
  function hex2lch(h){ const [r,g,b]=[1,3,5].map(i=>s2l(parseInt(h.slice(i,i+2),16)/255)), l=Math.cbrt(0.4122214708*r+0.5363325363*g+0.0514459929*b), m=Math.cbrt(0.2119034982*r+0.6806995451*g+0.1073969566*b), s=Math.cbrt(0.0883024619*r+0.2817188376*g+0.6299787005*b);
    const A=1.9779984951*l-2.4285922050*m+0.4505937099*s, B=0.0259040371*l+0.7827717662*m-0.8086757660*s; return [0.2104542553*l+0.7936177850*m-0.0040720468*s,Math.hypot(A,B),(Math.atan2(B,A)/DEG+360)%360]; }
  function lch2hex(L_,C,h){ const lin=(c)=>{ const a=c*Math.cos(h*DEG), b=c*Math.sin(h*DEG), l=Math.pow(L_+0.3963377774*a+0.2158037573*b,3), m=Math.pow(L_-0.1055613458*a-0.0638541728*b,3), s=Math.pow(L_-0.0894841775*a-1.2914855480*b,3); return [4.0767416621*l-3.3077115913*m+0.2309699292*s,-1.2684380046*l+2.6097574011*m-0.3413193965*s,-0.0041960863*l-0.7034186147*m+1.7076147010*s]; };
    let c=C; for(let i=0;i<14&&!lin(c).every(x=>x>=-0.002&&x<=1.002);i++) c*=0.9; return '#'+lin(c).map(x=>('0'+Math.round(clamp01(l2s(clamp01(x)))*255).toString(16)).slice(-2)).join(''); }
  // a ramp of n steps dark to light round one paint: the shadows cooler, the lights warmer, as the fleet's mixer has it
  function mix(hex,n,o){ n=n||7; o=o||{}; const [l,c0,h]=hex2lch(hex), an=o.an==null?0.62:o.an, c=Math.min(c0,o.cap||0.15), lo=Math.max(0.17,l*(o.lo||0.52)), hi=Math.min(0.985,l+(1-l)*(o.hi||0.42)), out=[]; for(let i=0;i<n;i++){ const t=i/(n-1), k=t-an, L_=k<0?lerp(lo,l,Math.pow(t/an,0.9)):lerp(l,hi,k/(1-an)), d=((((k<0?258:92)-h+540)%360)-180)*Math.min(0.12,Math.abs(k)*0.18); out.push(lch2hex(L_,Math.max(0.003,c*(k<0?Math.pow(L_/l,0.75):1-0.5*k)),(h+d+360)%360)); } return out; }
  const GLAS=['#131c21','#213039','#33434e','#48657a','#6b91a1','#9cc0c8','#e8e4c0'], STEEL=['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2'], IRON=['#0e1114','#171b21','#232a32','#333c46','#4a555f'], SAFE=['#833c14','#ad541c','#d4732b','#ee9a4a'];
  const WHITE=['#6f7673','#878b85','#a2a7a0','#bcc2ba','#cfd4cc','#dfe3dc','#eff2ec'];
  const DECKG=['#1f2a24','#2b372f','#3c4a3f','#4c5c4e','#5f705f','#748574','#8a9a86'];
  // the six fleet colours: full sets a shipping line could wear. Plain ids; no company, no flag
  const FLEET={
    'gulf-blue':{ name:'Gulf Blue', hull:['#0e1626','#152547','#1c356a','#25478e','#3159ae','#4b77c6','#7095d6'], boot:['#23100b','#341811','#482017','#5c2b1c','#713a24'], line:['#3f6b28','#5c8f35','#7fb24a'], house:WHITE, deck:DECKG, hatch:['#48685c','#5f8272','#7a9d88','#96b8a0','#b0ceb6','#c6dfca'], gear:['#0e1626','#152547','#1c356a','#25478e','#3159ae','#4b77c6','#7095d6'], funnel:['#0e1626','#152547','#1c356a','#25478e','#3159ae','#4b77c6','#7095d6'], band:['#48685c','#5f8272','#7a9d88','#96b8a0','#b0ceb6','#c6dfca'], note:'royal blue, a lime line over a red-brown boot, white house, mint covers' },
    'signal-orange':{ name:'Signal Orange', hull:['#4a1005','#6e1e07','#93300b','#b64312','#d5581d','#ec7635','#f99a5c'], boot:['#5e2013','#7d301c','#9c4327','#b85835','#d07048'], line:WHITE.slice(1), house:WHITE, deck:['#27312c','#333f37','#414e43','#505e50','#616f60','#748172'], hatch:['#454e53','#59646a','#707c82','#8a969b','#a5b1b4','#bfc9cb'], gear:['#7d5a10','#a67a18','#cf9d24','#efbe3a'], funnel:['#0e1526','#172644','#223764','#2f4c88','#4166ac'], band:WHITE.slice(1), note:'signal orange, a white line over a salmon boot, white house, a navy funnel, yellow gear' },
    'moss-green':{ name:'Moss Green', hull:'#2f6149', boot:'#6d3227', line:'#d8cda6', house:'#ddd5bb', deck:'#6b5a4c', hatch:'#b59a62', gear:'#c08a3c', funnel:'#c99a55', band:'#2f6149', note:'spruce green, a cream line and house, a buff funnel, buff gear and covers, a red oxide boot' },
    'coal-black':{ name:'Coal Black', hull:'#3a3f44', boot:'#8c2f24', line:'#d9dbd3', house:'#d9d3c1', deck:'#5b4038', hatch:'#7d4436', gear:'#b8a06a', funnel:'#a8362a', band:'#2b2f33', note:'black, a white line over a red boot, a red funnel with a black band, oxide covers' },
    'ice-white':{ name:'Ice White', hull:'#cfd6d2', boot:'#2f5d5a', line:'#2f8074', house:'#dadfd8', deck:'#6f7f78', hatch:'#9fb8ad', gear:'#4f8f86', funnel:'#2f8074', band:'#dfe6e0', note:'white, a sea-green line and funnel, pale green covers' },
    'slate-ochre':{ name:'Slate and Ochre', hull:'#66757f', boot:'#33302f', line:'#c98a2e', house:'#d6d6cc', deck:'#4a5257', hatch:'#8d9490', gear:'#c98a2e', funnel:'#c98a2e', band:'#3f4a52', note:'slate grey with an ochre line, funnel and gear, a dark boot' },
  };
  // one ship's own table: the ids she wears in order, and one tired version of one of them
  const R7=(v)=>Array.isArray(v)?v:mix(v), _pal={};
  function tired(p,o){ const w=(r,l,c)=>R7(r).map(h=>{ const [L_,C,H_]=hex2lch(h); return lch2hex(clamp01(L_*(1-l)+0.66*l),C*c,H_); }), q=Object.assign({},p); for(const k of ['hull','boot','line','funnel','band','gear']) q[k]=w(p[k],k==='hull'?(o.l||0.30):0.18,0.62); q.house=w(p.house,0.10,1.2).map(h=>{ const [L_,C]=hex2lch(h); return lch2hex(L_*0.95,Math.max(C,0.022),88); }); q.deck=mix('#75604f'); q.hatch=w(p.hatch,0.2,0.6); q.hullE=mix('#8a4a2c'); q.hullP=mix(o.patch||'#7f5a4a'); q.houseE=mix('#9a6642'); return q; }
  const SCHEMES={}; for(const id of WEARS.schemes){ if(!FLEET[id]&&!(WEARS.own||{})[id]) throw new Error('scheme '+id); SCHEMES[id]=Object.assign({ id },(WEARS.own||{})[id]||FLEET[id]); }
  SCHEMES[WEARS.tired.id]=Object.assign({ id:WEARS.tired.id, worn:WEARS.tired.of }, tired(SCHEMES[WEARS.tired.of],WEARS.tired),{ name:SCHEMES[WEARS.tired.of].name+', tired', note:SCHEMES[WEARS.tired.of].name+' after hard years: chalked, browned at the edges, the deck worn through, mended plates of another shade' });
  const schemeIds=Object.keys(SCHEMES), defaultScheme=schemeIds[0];
  const ROOM_MATS={ rm_lino:mix('#7d8a86'), rm_tile:mix('#9fb3b4'), rm_carpet:mix('#5c6b7c'), rm_steel:mix('#6b7378'), rm_wall:mix('#d5d3c4'), rm_wain:mix('#a98f6c'), rm_cap:mix('#efece0'), rm_wood:mix('#8f6a45'), rm_linen:mix('#d9d6ca'), rm_blanket:mix('#4d6f8f'), rm_seat:mix('#8c4a3c'), rm_metal:mix('#97a1a5'), rm_dark:IRON, rm_engine:mix('#5b8a6f'), rm_red:mix('#b5492f'), rm_frost:mix('#bcd6de') };
  function paintOf(id){ id=SCHEMES[id]?id:defaultScheme; if(_pal[id]) return _pal[id]; const s=SCHEMES[id], M={}, put=(k,r)=>{ M[k]={ ramp:R7(r), off:0, dith:0 }; };
    put('hull',s.hull); put('hullE',s.hullE||s.hull); put('hullP',s.hullP||s.hull); put('boot',s.boot); put('line',s.line); put('house',s.house); put('houseE',s.houseE||s.house); put('deck',s.deck); put('hatch',s.hatch); put('gear',s.gear); put('funnel',s.funnel); put('band',s.band); put('glas',GLAS); put('steel',STEEL); put('iron',IRON); put('safe',SAFE);
    for(const k of Object.keys(ROOM_MATS)) put(k,ROOM_MATS[k]); return _pal[id]=M; }
  function matsFor(o){ const id=o&&typeof o==='object'?o.scheme:o, k=SCHEMES[id]?id:defaultScheme, MATS=paintOf(k), ramps=[], at_={}, M={}; for(const n of Object.keys(MATS)){ const r=MATS[n].ramp, q=r.join(','); if(at_[q]==null){ at_[q]=ramps.length; ramps.push(r.slice()); } M[n]={ ramp:at_[q], off:0 }; } return { scheme:k, MATS, ramps, M, roomMats:Object.keys(ROOM_MATS) }; }

  // ---- states and the outside list ----------------------------------------------------------------------------
  const tOf=(p,s)=>clamp01(+(s[p.id]!=null?s[p.id]:s[p.state]!=null?s[p.state]:p.group&&s[p.group]!=null?s[p.group]:0)||0);
  const _asm=new Map();
  function faceList(state){ const s=state&&typeof state==='object'?state:{}, k=PARTS.map(p=>q3(tOf(p,s))).join('|'); if(_asm.has(k)) return _asm.get(k); const out=F.slice(); for(const p of PARTS) for(const f of p.build(tOf(p,s))) out.push(f); _asm.set(k,out); if(_asm.size>6) _asm.delete(_asm.keys().next().value); return out; }
  function doorFaces(t){ if(t&&typeof t==='object') t=t.doorOpen!=null?t.doorOpen:t.door; const o=[]; for(const d of DOORS) o.push(...leafOf(d,clamp01(+t||0))); return o; }
  const interiorFaces=()=>buildRooms();
  function partFaces(id,state){ if(id==='door'||id==='doors') return doorFaces(state); if(id==='wheel'){ buildRooms(); return _wheel; } const s=typeof state==='number'?{ [id]:state }:(state||{}); const o=[]; for(const p of PARTS) if(p.id===id||p.group===id) o.push(...p.build(tOf(p,s))); return o; }

  // ---- the pictures, for review: flat tones, nothing the faces do not carry ----------------------------------
  const ROCK=ROCK_, rock=(i,n)=>{ n=n||ROCK.frames; const a=2*Math.PI*(((i%n)+n)%n)/n; return { roll:ROCK.rollA*Math.sin(a), pitch:ROCK.pitchA*Math.sin(a+Math.PI/2), heave:ROCK.heaveA*Math.sin(a) }; };
  function camera(o){ const th=(o.dir||0)*Math.PI/4, e=(o.elev==null?DEFAULT_ELEV:o.elev)*DEG, r=(o.roll||0)*DEG, p=(o.pitch||0)*DEG; return { ct:Math.cos(th), st:Math.sin(th), se:Math.sin(e), ce:Math.cos(e), cr:Math.cos(r), sr:Math.sin(r), cq:Math.cos(p), sq:Math.sin(p), hv:o.heave||0 }; }
  function project(p,B){ const x=p[0]*B.cr+p[2]*B.sr, z=-p[0]*B.sr+p[2]*B.cr, y2=p[1]*B.cq-z*B.sq, z2=p[1]*B.sq+z*B.cq, xr=x*B.ct-y2*B.st, yr=x*B.st+y2*B.ct; return [cx+xr*PX,cy-(yr*B.se+z2*B.ce)*PX-B.hv,yr*B.ce-z2*B.se,xr,yr,z2]; }
  function paint(lists,o){ const B=camera(o), M=paintOf(o.scheme), rgba=new Uint8ClampedArray(W*H*4), C=new Uint32Array(rgba.buffer), Z=new Float32Array(W*H).fill(Infinity), hex={};
    for(const [faces,push,front] of lists) for(const f of faces){ const v=f.v.map(p=>project(p,B)), a=v[0], b=v[1], c=v[2], ux=b[3]-a[3],uy=b[4]-a[4],uz=b[5]-a[5],wx=c[3]-a[3],wy=c[4]-a[4],wz=c[5]-a[5]; let nx=uy*wz-uz*wy, ny=uz*wx-ux*wz, nz=ux*wy-uy*wx; const l=Math.hypot(nx,ny,nz)||1; nx/=l;ny/=l;nz/=l;
      if(front&&-ny*B.ce+nz*B.se<=1e-6) continue; const lit=(s)=>s*(nx*LN[0]+(ny*B.se+nz*B.ce)*LN[1]+(-ny*B.ce+nz*B.se)*LN[2]); let sh=lit(1); if(sh<0&&(f.b||0)<=-1) sh=lit(-1)*0.9; const t=sh*GAIN+BIAS+(f.b||0), m=M[f.mat], i=Math.max(0,Math.min(m.ramp.length-1,Math.floor(t)+(t-Math.floor(t)>=0.5?1:0)+m.off)), h=m.ramp[i], col=hex[h]!=null?hex[h]:(hex[h]=(0xff000000|parseInt(h.slice(5,7),16)<<16|parseInt(h.slice(3,5),16)<<8|parseInt(h.slice(1,3),16))>>>0), db=(f.db||0)+push;
      for(let k=1;k+1<v.length;k++){ const p=v[0],q=v[k],r=v[k+1], ar=(q[0]-p[0])*(r[1]-p[1])-(r[0]-p[0])*(q[1]-p[1]); if(Math.abs(ar)<1e-6) continue; const x0=Math.max(0,Math.floor(Math.min(p[0],q[0],r[0]))), x1=Math.min(W-1,Math.ceil(Math.max(p[0],q[0],r[0]))), y0=Math.max(0,Math.floor(Math.min(p[1],q[1],r[1]))), y1=Math.min(H-1,Math.ceil(Math.max(p[1],q[1],r[1])));
        for(let y=y0;y<=y1;y++){ const py=y+0.5; for(let x=x0;x<=x1;x++){ const px=x+0.5, w0=((q[0]-px)*(r[1]-py)-(r[0]-px)*(q[1]-py))/ar; if(w0<-0.001) continue; const w1=((r[0]-px)*(p[1]-py)-(p[0]-px)*(r[1]-py))/ar; if(w1<-0.001) continue; const w2=1-w0-w1; if(w2<-0.001) continue; const d=w0*p[2]+w1*q[2]+w2*r[2]-db, j=y*W+x; if(d<Z[j]){ Z[j]=d; C[j]=col; } } } } }
    return rgba; }
  const optsOf=(o)=>typeof o==='number'?{ elev:o }:(o||{});
  function render(dir,o){ o=Object.assign({},optsOf(o),{ dir }); return paint([[faceList(o),0],[doorFaces(o),0]],o); }
  function renderCut(dir,key,o){ o=Object.assign({},optsOf(o),{ dir }); const C=geometry().cutaway; if(!C.gate[key]) throw new Error('renderCut: no cut key '+key); const whole=new Set(), roles={}; for(const e of C.gate[key]){ const [l,r]=e.split(':'); if(r) (roles[LV[l]]=roles[LV[l]]||new Set()).add(RO[r]); else whole.add(LV[l]); }
    const keep=(f)=>!whole.has(f.lv)&&!(roles[f.lv]&&roles[f.lv].has(f.ro)), sh=C.shows[key]; return paint([[faceList(o).filter(keep),0],[doorFaces(o).filter(keep),0],[sh?interiorFaces().filter(f=>f.lv===LV[sh]):[],Math.hypot(L,BEAM,40),true]],o); }

  // ---- the room against the shell -------------------------------------------------------------------------------
  function excess(p){ const x=Math.abs(p[0]), y=p[1], z=p[2]; let e=Infinity; const u=uAt(y,z), s=station(u); if(z<=deckZ(y)+0.001) e=Math.max(x-(xAt(u,z)-TH),s.kz-z,-L/2-y); for(const b of BLOCKS) if(b.solid!==false) e=Math.min(e,Math.max(x-b.hx,b.y0-y,y-b.y1,b.z0-0.20-z,z-b.z1-0.02)); return Math.max(0,e); }
  function fitCheck(tol){ tol=tol==null?0.01:tol; let worst=0,at_=null,outside=0,nv=0; const fs=interiorFaces(); for(const f of fs) for(const p of f.v){ nv++; const e=excess(p); if(e>tol) outside++; if(e>worst){ worst=e; at_=p.map(q3); } } return { tol, faces:fs.length, vertices:nv, outside, worst:q3(worst), worstAt:at_ }; }
  // ==== SHIPYARD CORE, part D: geometry(), walk(), the global ==================================================
  const FRAME='metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  const RULE='A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. Ramps interpolate z along their axis (x or y) between a0 and a1, and hold z0 / z1 beyond them. cut = the cutaway key while standing there; cutHi / cutLo replace it above / below zMid (stairs and ladders). Polygons are player-centre: already inset by radius, so the reader never insets them again.';
  const STEP=0.34, rect=(x0,y0,x1,y1)=>[[q3(x0),q3(y0)],[q3(x1),q3(y0)],[q3(x1),q3(y1)],[q3(x0),q3(y1)]], P3_=(p)=>({ x:q3(p[0]), y:q3(p[1]), z:q3(p[2]) });
  const pip=(x,y,poly)=>{ let c=false; for(let i=0,j=poly.length-1;i<poly.length;j=i++){ const a=poly[i], b=poly[j]; if((a[1]>y)!==(b[1]>y)&&x<(b[0]-a[0])*(y-a[1])/(b[1]-a[1])+a[0]) c=!c; } return c; };
  const areaZ=(a,x,y)=>{ if(a.z!=null) return a.z; const r=a.ramp, t=clamp01(((r.axis==='x'?x:y)-r.a0)/(r.a1-r.a0)); return r.z0+(r.z1-r.z0)*t; };
  const DECKS=[];                                                                  // the outdoor floors the ship names
  const deckArea=(id,dk,y0,y1,z,hw,o)=>DECKS.push(Object.assign({ id, dk, y0, y1, z, hw },o));
  const EXCL=[], ACTS=[];                                                          // the ship's own exclusions and working points
  const SIDE_AX=(d)=>d.face==='port'||d.face==='star';
  function doorSpec(d){ const w=d.w, sw=w+0.04, clearAt=q3(Math.acos(Math.max(-1,Math.min(1,(w-2*R_)/sw)))/DEG/d.maxDeg), n=DN[d.face], ax=SIDE_AX(d)?[0,1]:[1,0], lo=d.hinge!=='hi', h=lo?d.a:d.b, sg=lo?1:-1, H=D3(d,h,0,0.045), keep=[[q3(H[0]),q3(H[1])]];
    for(let k=0;k<=8;k++){ const a=k/8*d.maxDeg*DEG; keep.push([q3(H[0]+sw*(ax[0]*sg*Math.cos(a)+n[0]*Math.sin(a))),q3(H[1]+sw*(ax[1]*sg*Math.cos(a)+n[1]*Math.sin(a)))]); }
    return Object.assign({ id:d.id, name:d.name, kind:'hinge', face:d.face==='star'?'starboard':d.face }, SIDE_AX(d)?{ y:q3((d.a+d.b)/2), x0:q3(Math.min(d.at,d.at+n[0]*0.045)), x1:q3(Math.max(d.at,d.at+n[0]*0.045)), x:q3(d.at), y0:q3(d.a), y1:q3(d.b) }:{ y:q3(d.at), x0:q3(d.a), x1:q3(d.b) }, { z0:q3(d.z0), z1:q3(d.z1), sillZ:q3(d.sill), hinge:{ x:q3(H[0]), y:q3(H[1]), z0:q3(d.z0), z1:q3(d.z1), side:lo?'low':'high' }, maxDeg:d.maxDeg, swings:'out', opensTo:d.face, clearAt, keepClear:keep, leaf:'doorFaces(t)', lv:d.lv, ro:'wall', room:d.room, clear:{ width:q3(w), height:q3(d.z1-d.sill) }, note:'weather-tight steel, shut until opened; a '+q3(d.z0-d.sill)+' m coaming under it; keepClear is the swept arc' }); }
  function doorSpecs(){ const o=DOORS.map(doorSpec); for(const lv of Object.keys(LEVELS)) for(const g of LEVELS[lv].gaps) o.push(Object.assign({ id:lv+'_'+g.id, kind:'hinge', face:g.ax==='y'?'aft':'port', leaf:null, open:true, lv, ro:'lining' }, g.ax==='y'?{ y:q3(g.at), x0:q3(g.a), x1:q3(g.b) }:{ y:q3((g.a+g.b)/2), x0:q3(g.at-0.05), x1:q3(g.at+0.05), x:q3(g.at), y0:q3(g.a), y1:q3(g.b) }, { z0:q3(LEVELS[lv].z0), z1:q3(LEVELS[lv].z0+2.0), sillZ:q3(LEVELS[lv].z0), clear:{ width:q3(g.b-g.a), height:2 }, reason:'an inside doorway between two rooms of one level: the cutaway draws the partitions cut low, so a leaf would only stand in the way' })); return o; }
  let _geo=null;
  function geometry(){ if(_geo) return _geo; const ids=Object.assign({},LV), have=(l)=>!!LEVELS[l], names={ house:'the house', bridge:'the bridge', below:'the deck below', top:'the top' };
    const levels=[{ id:'main_deck', deck:'deck', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:META.deckNote||'the main deck: sky' } }], LIDS={ house:['bridge','top'], bridge:['top'], below:['house','bridge','top'], top:[] };
    for(const l of ['house','bridge','below','top']) if(have(l)){ const V=LEVELS[l]; levels.push({ id:l, deck:l, sole:q3(V.z0), ceil:q3(V.zt), kind:'hard', soleZ:q3(V.z0), ceilingZ:q3(V.zt), ceiling:{ kind:'hard', lid:LIDS[l].join(', '), z:q3(V.zt), of:V.of||(names[l]+': '+q3(V.zt-V.z0)+' m clear') } }); }
    if(META.fore) levels.push({ id:'foredeck', deck:'focsle_head', sole:q3(META.fore.z), ceil:null, kind:'open', soleZ:q3(META.fore.z), ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'the forecastle head: sky' } });
    if(!have('top')) levels.push({ id:'top', deck:'wheelhouse_top', sole:q3(META.topZ), ceil:null, kind:'open', soleZ:q3(META.topZ), ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'the wheelhouse top: masts, radar, aerials. Not a standing surface' } });
    const gate={ deck:[] }, shows={ deck:null }; for(const l of ['house','bridge','below','top']) if(have(l)){ gate[l]=LIDS[l].slice(); shows[l]=l; } const specs=doorSpecs(), r=WHEEL_GEO.rake*DEG, H=LEVELS.bridge.wheel;
    const states={}; for(const p of PARTS){ const k=p.group||p.state; states[k]='0..1 ('+(p.group?'all of '+p.group+' together; each part also answers to its own id':p.note||p.id)+')'; } states.doorOpen='0..1 (render option; the leaves are doorFaces(t))';
    return _geo={ schema:'hidden-harbours/hull-geometry@1', rig:META.rig, exportSymbol:META.sym, hull:META.hull, units:'metres', frame:FRAME, ids, roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL, levels,
      cutaway:{ ghost:JSON.parse(JSON.stringify(gate)), gate, shows, note:'gate lists are complete lift sets (whole levels). Closed storeys between two walkable levels are drawn on the level above them, so they lift with it; the stair passes through them whole. Cranes, derricks and masts (level rigging) never lift.' }, door:specs[0], doors:specs,
      parts:[{ id:'wheel', group:'room', tag:1, lv:'bridge', ro:'fit', hub:[H.x,H.y,H.z].map(q3), axis:[0,-Math.cos(r),Math.sin(r)].map(q3), rake_deg:WHEEL_GEO.rake, radius:WHEEL_GEO.rad, note:'the wheel stands in a room: partFaces(\'wheel\') gives its faces' }]
        .concat(PARTS.map(p=>{ const o={ id:p.id, group:'tag', tag:p.tag, state:p.group||p.state, lv:p.lv||'rigging', ro:p.ro||'part', pivot:p.pivot.map(q3), axis:p.axis.map(q3), note:p.note||'' }; if(p.range) o.range=p.range; if(p.pivotOpen) o.pivotOpen=p.pivotOpen.map(q3); if(p.pose){ o.slew={ stowed:p.stow[0], working:p.work[0] }; o.luff={ stowed:p.stow[1], working:p.work[1], lift:p.lift, min:p.lmin||8, max:p.lmax||82 }; o.boom_m=q3(p.len); o.heel_m=p.heel; o.reach_m=[q3(p.heel+p.len*Math.cos((p.lmax||82)*DEG)),q3(p.heel+p.len*Math.cos((p.lmin||8)*DEG))]; o.range=[Math.min(p.stow[0],p.work[0]),Math.max(p.stow[0],p.work[0])]; o.serves=p.serves||[]; } return o; }))
        .concat([{ id:'door', group:'doorFaces', lv:'house', ro:'wall', kind:'hinge', maxDeg:DOORS[0].maxDeg, note:'doorFaces(t): every outside door’s leaf ('+DOORS.map(d=>d.id).join(', ')+')' }]), states }; }

  // the floor under the low end of a stair (less than 1.9 m clear) is not walked
  const underStair=(V)=>FL.filter(s=>Math.abs(Math.min(s.za,s.zb)-V.z0)<0.06).map(s=>{ const f=Math.min(1,1.9/Math.abs(s.zb-s.za)), a=s.za<s.zb?s.ya:s.yb, b=s.za<s.zb?s.yb:s.ya, e=lerp(a,b,f); return [s.x0,s.x1,Math.min(a,e),Math.max(a,e)]; });
  let _walk=null;
  function walk(){ if(_walk) return _walk; const G=geometry(), A=[], R=R_, grow=(b)=>rect(b[0]-R,b[2]-R,b[1]+R,b[3]+R), over=(b,x0,x1,y0,y1)=>b[1]+R>x0&&b[0]-R<x1&&b[3]+R>y0&&b[2]-R<y1;
    const zed=(z)=>typeof z==='number'?{ z:q3(z) }:{ ramp:{ axis:z.axis||'y', a0:q3(z.a0), a1:q3(z.a1), z0:q3(z.z0), z1:q3(z.z1) } };
    for(const d of DECKS){ let poly; if(d.poly) poly=d.poly.map(p=>p.map(q3)); else { const n=Math.max(2,Math.ceil((d.y1-d.y0)/0.9)), Rr=[], Ll=[]; for(let i=0;i<=n;i++){ const y=lerp(d.y0,d.y1,i/n), w=Math.max(0.02,d.hw(y)); Rr.push([q3(w),q3(y)]); Ll.unshift([q3(-w),q3(y)]); } poly=thin(Rr.concat(Ll)); }
      const xs=poly.map(p=>p[0]), ys=poly.map(p=>p[1]), b=[Math.min(...xs),Math.max(...xs),Math.min(...ys),Math.max(...ys)]; A.push(Object.assign({ id:d.id, cut:'deck' },zed(d.z),{ poly, holes:OB[d.dk].concat(d.ob||[]).filter(h=>over(h,...b)).map(grow), note:d.note||'' })); }
    const climb=(s,cutHi,cutLo)=>{ const up=s.yb>s.ya?1:-1; return { id:s.id, cut:s.cut||cutLo, kind:s.kind||'stair', ramp:{ axis:'y', a0:q3(s.ya), a1:q3(s.yb), z0:q3(s.za), z1:q3(s.zb) }, zMid:q3((s.za+s.zb)/2), cutHi, cutLo, poly:rect(s.x0+R+0.02,Math.min(s.ya,s.yb)-0.36,s.x1-R-0.02,Math.max(s.ya,s.yb)+0.36), holes:[], note:s.note||'a stair inside' }; };
    for(const s of CLIMBS) A.push(climb(s,s.cutHi,s.cutLo));
    for(const d of DOORS){ const n=DN[d.face], o=d.at+(SIDE_AX(d)?n[0]:n[1])*(R+0.14), i=d.at-(SIDE_AX(d)?n[0]:n[1])*(WALL+R+0.08), a=d.a+R, b=d.b-R; A.push({ id:d.id+'_doorway', cut:'deck', z:q3(d.sill), poly:SIDE_AX(d)?rect(Math.min(o,i),a,Math.max(o,i),b):rect(a,Math.min(o,i),b,Math.max(o,i)), holes:[], door:d.id, note:'through '+d.name.toLowerCase()+': a wall while the leaf is shut' }); }
    for(const lv of Object.keys(LEVELS)){ const V=LEVELS[lv]; for(const r of V.rooms){ const b=[r.x0+R,r.x1-R,r.y0+R,r.y1-R]; if(b[1]-b[0]<0.02||b[3]-b[2]<0.02) throw new Error('room too narrow to walk: '+r.id);
        A.push({ id:lv+'_'+r.id, cut:lv, z:q3(V.z0), headroom:q3(V.zt-V.z0), poly:rect(b[0],b[2],b[1],b[3]), holes:V.fx.filter(f=>f.hole!==false).map(f=>[f.x0,f.x1,f.y0,f.y1]).concat(V.wells).concat(underStair(V)).filter(h=>over(h,...b)).map(grow), room:r.id, note:r.name }); }
      for(const g of V.gaps){ const e=R+0.12; A.push({ id:lv+'_'+g.id, cut:lv, z:q3(V.z0), headroom:q3(V.zt-V.z0), poly:g.ax==='y'?rect(g.a+R,g.at-e,g.b-R,g.at+e):rect(g.at-e,g.a+R,g.at+e,g.b-R), holes:[], door:lv+'_'+g.id, note:'an open doorway' }); } }
    for(const s of FL) A.push(climb(s,s.hi,s.lo)); for(const d of LANDS) A.push({ id:d.id, cut:d.cut||'house', z:q3(d.z), poly:rect(d.x0+R,d.y0+R,d.x1-R,d.y1-R), holes:[], note:d.note||'a half landing inside the closed storey' });
    const on=(a,x,y)=>pip(x,y,a.poly)&&!a.holes.some(h=>pip(x,y,h)), find=(x,y,z,not)=>A.find(a=>!a.kind&&!a.door&&on(a,x,y)&&Math.abs(areaZ(a,x,y)-z)<0.33);
    const miss=[], act=(id,action,label,prompt,at_,cand,z,more)=>{ for(const [x,y] of cand){ const X=q3(x), Y=q3(y), a=find(X,Y,z); if(a) return Object.assign({ id, action, label, prompt, at:P3_(at_), reach:{ x:X, y:Y, z:q3(areaZ(a,X,Y)) }, area:a.id },more||{}); } miss.push(id); return null; };
    const I=[], push=(i)=>{ if(i) I.push(i); }, B=LEVELS.bridge, berths=[];
    const HL=META.helm; push(act('helm','helm','Helm','Take the wheel',[HL.x,HL.y,HL.z],[[HL.x-0.62,HL.y],[HL.x+0.62,HL.y],[HL.x,HL.y-0.66]],B.z0,{ note:'seated in the helm chair: anchors.helm is the seat, anchors.wheel the hub, anchors.pilot the feet' }));
    for(const [k,d] of DOORS.entries()){ const n=DN[d.face], m=(d.a+d.b)/2, e=R+0.30, spec=G.doors[k]; push(act(d.id,'open_close',d.name,'Open · shut',D3(d,m,(d.z0+d.z1)/2,0),[-1,1].flatMap(s=>[e,e+0.25,e+0.5].map(q=>{ const p=D3(d,m,0,-s*q-(s>0?WALL:0)); return [p[0],p[1]]; })).reverse(),d.sill,{ state:'doorOpen', clearAt:spec.clearAt })); }
    const KIND={ bunk:['sleep','Berth','Turn in'], range:['cook','Galley range','Put the kettle on'], fridge:['store','Cold store','Open'], shelf:['store','Stores','Open'], wc:['use','Toilet','Use'], basin:['use','Basin','Wash'], shower:['use','Shower','Wash'], washer:['use','Washing machine','Wash'], table:['use','Table','Sit in'], chart:['use','Chart table','Read the chart'], rods:['store','Rod rack','Take · stow a rod'], engine:['tend','Main engine','Tend'], genset:['tend','Generator','Tend'], board:['tend','Switchboard','Tend'], workbench:['use','Workbench','Use'], pump:['tend','Cargo pump','Start · stop'], desk:['use','Desk','Sit in'], curtain:['pass','Frost curtain','Step through'], counter:['use','Counter','Use'], carcass:['store','Cold cargo','Look over'] }, count={};
    for(const lv of Object.keys(LEVELS)) for(const f of LEVELS[lv].fx){ const K=KIND[f.kind]; if(!K||f.act===0) continue; const n=FX_N[f.face], k=f.kind==='bunk'?'berth':f.kind; count[k]=(count[k]||0)+1; const id=f.id||k+'_'+count[k], z=LEVELS[lv].z0, cd=[]; for(const e of [R+0.03,R+0.12,R+0.3,R+0.55,R+0.8,R+1.0]) for(const t of [0.5,0.35,0.65,0.2,0.8,0.05,0.95]) cd.push(n[0]?[(n[0]>0?f.x1:f.x0)+n[0]*e,lerp(f.y0,f.y1,t)]:[lerp(f.x0,f.x1,t),(n[1]>0?f.y1:f.y0)+n[1]*e]);
      const tz={ bunk:0.55, table:0.76, desk:0.75, chart:0.9 }[f.kind]||0.9; push(act(id,K[0],f.label||K[1],K[2],[(f.x0+f.x1)/2,(f.y0+f.y1)/2,z+tz],cd,z,K[2]==='Sit in'?{ waitsOn:['sit'] }:null)); if(f.kind==='bunk') berths.push({ id, interact:id, kind:'midberth', level:lv, topZ:q3(z+0.55), head:'port', deckheadZ:q3(LEVELS[lv].zt), poly:rect(f.x0+0.03,f.y0+0.03,f.x1-0.03,f.y1-0.03) }); }
    for(const a of ACTS) push(act(a.id,a.action,a.label,a.prompt,a.at,a.cand,a.z,a.more));
    for(const b of BOARD) push(act(b.id,'board','Boarding ladder','Climb down',[b.x,b.y,b.z1],[b.toe,[b.toe[0]-b.s*0.2,b.toe[1]],[b.toe[0],b.toe[1]+0.4]],b.z1,{ waitsOn:['ladderOn'] }));
    const reg={}, cleats=MOOR.map(m=>{ const k=(m.pos[1]>L*0.26?'bow':m.pos[1]<-L*0.30?'quarter':'spring')+(m.pos[0]<0?'_port':'_star'); reg[k]=(reg[k]||0)+1; return { id:k+(reg[k]>1?'_'+reg[k]:''), type:m.type, pos:m.pos.map(q3) }; });
    const X=[{ id:'wheelhouse_top', of:'area', z:q3(META.topZ), reason:'the wheelhouse top: masts, radar and aerials; a service ladder only, not a standing surface.' },{ id:'washboards', of:'washboards', reason:'none: a ship with a bulwark or rail all round and side decks to walk; nobody walks her rail.' },{ id:'seat_helm', of:'seat', at:P3_([HL.x,HL.y,HL.z]), reason:'the helm chair: taken by the helm interact.' }];
    for(const h of HOLDS) X.push({ id:h.id, of:'room', reason:(h.name||'a cargo hold')+': an outside well '+q3(h.o1-h.o0)+' x '+q3(2*(h.hx-0.21))+' m, floor at '+q3(h.zf)+' m, under '+h.n+' covers; its ladder is on the after wall. Not walked: no room, no area.' });
    for(const b of BOARD) X.push({ id:b.id+'_climb', of:'climb', kind:'ladder', x:q3(b.x), y:q3(b.y), z0:q3(b.z0), z1:q3(b.z1), side:b.side, waitsOn:['ladderOn'], reason:'the boarding ladder from the water to the gate in the rail: rigid rungs on the ship’s side; climbing it waits on a clip.' });
    X.push(...EXCL); const sp=BOARD[0], spA=find(q3(sp.toe[0]),q3(sp.toe[1]),sp.z1); const nav={}; for(const l of LAMPS) if(l.kind!=='flood') nav[l.id]=P3_([l.x,l.y,l.z]);
    return _walk={ schema:'hidden-harbours/hull-walk@1', rig:META.rig, exportSymbol:META.sym, hull:META.hull, label:META.label, kind:'ship', units:'metres', frame:FRAME, loa_m:q3(L), beam_m:BEAM, DWL, cockpitZ:DECK, cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:['N','NE','E','SE','S','SW','W','NW'] }, tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:STEP, rule:RULE, spawn:{ x:q3(sp.toe[0]), y:q3(sp.toe[1]), area:spA?spA.id:null, note:'at the head of the boarding ladder' }, areas:A },
      house:{ door:G.door, doors:G.doors, rooms:Object.keys(LEVELS).flatMap(l=>LEVELS[l].rooms.map(r=>({ level:l, id:r.id, name:r.name, x0:q3(r.x0), x1:q3(r.x1), y0:q3(r.y0), y1:q3(r.y1) }))), levels:G.levels.filter(l=>l.kind==='hard').map(l=>l.id), decks:Object.fromEntries(G.levels.map(l=>[l.id,{ deck:l.deck, kind:l.kind, soleZ:l.sole, ceilZ:l.ceil }])), fitCheck:'qa.fitCheck' },
      anchors:Object.assign({ helm:P3_([HL.x,HL.y,HL.z]), wheel:P3_([B.wheel.x,B.wheel.y,B.wheel.z]), pilot:P3_([HL.x,B.wheel.y+0.02,B.z0]), berths, nav, lamps:LAMPS.map(l=>({ id:l.id, kind:l.kind, x:q3(l.x), y:q3(l.y), z:q3(l.z), dir:l.dir.map(q3) })), ladders:BOARD.map(b=>({ id:b.id, side:b.side, x:q3(b.x), y:q3(b.y), z0:q3(b.z0), z1:q3(b.z1), head:P3_([b.toe[0],b.toe[1],b.z1]) })), tugPush:PUSH, cargo:META.cargo.map(c=>Object.assign({},c,{ x0:q3(c.x0), x1:q3(c.x1), y0:q3(c.y0), y1:q3(c.y1), z:q3(c.z) })) }, META.anchors||{}),
      interact:I, cleats, washboards:[], _excluded:X, rock:{ frames:ROCK.frames, rollA:ROCK.rollA, pitchA:ROCK.pitchA, heaveA:ROCK.heaveA, period:ROCK.period }, qa:{ fitCheck:fitCheck(), unreached:miss } }; }
  function thin(p){ p=p.slice(); let ch=true; while(ch&&p.length>4){ ch=false; for(let i=0;i<p.length&&p.length>4;i++){ const a=p[(i+p.length-1)%p.length], b=p[i], c=p[(i+1)%p.length], dx=c[0]-a[0], dy=c[1]-a[1], l=Math.hypot(dx,dy), d=l<1e-9?Math.hypot(b[0]-a[0],b[1]-a[1]):Math.abs(dx*(b[1]-a[1])-dy*(b[0]-a[0]))/l; if(d<0.004){ p.splice(i,1); ch=true; i--; } } } return p; }

  // screen anchors for the readers of the old rigs: cell pixels at a heading (pass the rock pose in opts)
  const scr=(dir,o,p)=>{ const v=project(p,camera(Object.assign({},optsOf(o),{ dir }))); return { x:v[0], y:v[1] }; };
  function finish(extra){ { const k=dropPressed(F); F.length=0; for(const f of k) F.push(f); } const cell={ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV };
    const hull={ id:META.hull, label:META.label, kind:'ship', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut, GAIN, BIAS, LN, BAYER, PX, W, H, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, cell, schemeIds, defaultScheme, DWL, cockpitZ:DECK, loa:L, DIRS:8, ROCK, rock, station, SPEC:META.spec };
    const nav=Object.fromEntries(LAMPS.filter(l=>l.kind!=='flood').map(l=>[l.id,[l.x,l.y,l.z]])); hull.navMounts=(d,o)=>{ const r={}; for(const k in nav) r[k]=scr(d,o,nav[k]); return r; };
    const HULLS={ [META.hull]:hull }, G=Object.assign({},hull,{ byId:(i)=>HULLS[i]||null, HULLS, hullIds:[META.hull], defaultHull:META.hull, order:['N','NE','E','SE','S','SW','W','NW'], LV, RO, LEVEL_IDS:LV, GHOST_ROLES, KEYLINE_DEFAULT:false, SCHEMES, WHEEL_GEO, WHEEL_HUB:LEVELS.bridge.wheel, faces:()=>F.concat(...PARTS.map(p=>p.build(0))), helmSeat:(d,o)=>scr(d,o,[META.helm.x,META.helm.y,META.helm.z]), HELM:META.helm,
      doorMount:(d,o)=>{ const D=DOORS[0], t=clamp01(+(optsOf(o).doorOpen||0)), s=doorSpec(D), a=t*D.maxDeg*DEG, n=DN[D.face][1], lo=D.hinge!=='hi'; return Object.assign(scr(d,o,[(D.a+D.b)/2,D.at,D.sill]),{ lead:scr(d,o,[(lo?D.a:D.b)+(lo?1:-1)*D.w*Math.cos(a),D.at+n*D.w*Math.sin(a),D.sill]), open:t, clear:t>=s.clearAt }); }, DOOR:DOORS[0],
      loft:{ station, halfAtZ:half, sheerZ:sheerAt, L, TH, DECK, shade:{ GAIN, BIAS, LN, BAYER }, cell:{ W, H, cx, cy, S:PX } },
      // for this kit's own checks: what was built, in the builders' own numbers
      YARD:{ half, sheerAt, station, yAtU, deckZ, Z_BOOT, Z_LINE, BLOCKS, DOORS, LAMPS, HOLDS, PARTS, LEVELS, FL, OB, BOARD, NAMED:META.named||[] } },extra||{});
    root[META.sym]=G; }
  // ==== SHIPYARD CORE, part E: assemblies several ships use ====================================================
  // the forecastle's gear. o: { y windlass, w, run, z(y), bitts:[[x,y]], hatch:[x,y], guides, vents, chocks:[y], leads:[y], anchor:[y,z,k], jack:[y,h] }
  function bowGear(o){ const z=o.z; at('foredeck','fit'); windlass('fore',o.y,z(o.y),{ w:o.w||1.1, run:o.run||2.6, hx:o.hx, rise:z(o.y+(o.run||2.6))-z(o.y) }); if(o.hatch) smallHatch('fore',o.hatch[0],o.hatch[1],z(o.hatch[1]),0.55);
    for(const s of [-1,1]){ for(const [x,y] of o.bitts||[]) bitts('fore',s*x,y,z(y),1); for(const [x,y] of o.guides||[]) rollerGuide('fore',s*x,y,z(y)); for(const [x,y] of o.vents||[]) vent('fore',s*x,y,z(y),1); for(const y of o.chocks||[]) chock(s,y); for(const y of o.leads||[]) fairlead(s,y,z(y)+0.42); if(o.anchor) anchor(s,...o.anchor); }
    for(const [x,y,w] of o.winches||[]) winch('fore',x,y,z(y),{ w:w||0.6 }); for(const [x0,x1,y0,y1] of o.lockers||[]) locker('fore',x0,x1,y0,y1,z(y0),0.75); if(o.jack){ const [y,h]=o.jack; add(tube([0,y,z(y)],[0,y+0.12,z(y)+h],0.045,'house',0.2)); ob('fore',-0.1,0.1,y-0.1,y+0.2); } }
  // the break of a raised deck: a bulkhead across the ship with stiffeners and a lip
  function breakWall(lv,y,z0,z1,face,o){ o=o||{}; at(lv,'wall'); const wl=half(y,z0)-TH-0.02, wh=half(y,z1)-TH-0.02, gaps=(o.doors||[]).slice().sort((a,b)=>a[0]-b[0]), q=(a,b,c,d)=>add(pY([],face,y,a,b,c,d,'house',-0.2)); let x=-Math.min(wl,wh); for(const [a,b,h] of gaps){ q(x,a,z0,z1); q(a,b,h,z1); x=b; } q(x,Math.min(wl,wh),z0,z1); if(wh>wl+0.05) for(const s of [-1,1]) add(fc([],[[s*wl,y,z0],[s*wl,y,z1],[s*wh,y,z1]],'house',-0.2,0,[0,face,0]));
    for(let c=-Math.floor(wl/1.25)*1.25;c<=wl;c+=1.25) if(!gaps.some(([a,b])=>c>a-0.25&&c<b+0.25)&&!(o.skip||[]).some(([a,b])=>c>a&&c<b)) add(box(c-0.05,c+0.05,face>0?y:y-0.12,face>0?y+0.12:y,z0,z1-0.06,'house',{bs:-0.6})); add(box(-wh,wh,y-0.12,y+0.12,z1,z1+0.08,'house',{bt:0.6})); }
  // both bridge wings. o: { hx wheelhouse, xw outer end, y0, y1, z, foot:[x,z] of the struts, open:{port,star} after rail left open for a stair }
  function wings(o){ const { hx,xw,y0,y1,z }=o; for(const s of [-1,1]){ const a=s<0?-xw:hx+0.02, b=s<0?-hx-0.02:xw, X=s*xw; at('bridge','part'); add(box(a,b,y0,y1,z-0.14,z,'house',{bt:0.4,bs:-0.2,bot:1})); at('bridge','floor'); add(pZ([],1,z+0.01,a+0.1,b-0.1,y0+0.1,y1-0.1,'deck',0.1,0.01)); for(let y=y0+1.1;y<y1-0.3;y+=1.2) add(pZ([],1,z+0.016,a+0.1,b-0.1,y-0.035,y+0.035,'deck',-0.9,0.02));
      at('bridge','trim'); const ya=y0+(y1-y0)*0.35, xi=s*(hx+0.35); add(box(Math.min(X,X-s*0.07),Math.max(X,X-s*0.07),ya,y1,z,z+1.05,'house',{bt:0.7})); add(box(Math.min(X,xi),Math.max(X,xi),y1-0.07,y1,z,z+1.05,'house',{bt:0.7})); add(box(Math.min(X,X-s*0.14)-0.02,Math.max(X,X-s*0.14)+0.02,ya,y1+0.02,z+1.05,z+1.11,'band',{bt:0.6}));
      railLine([X-s*0.13,y0+0.06],[X-s*0.13,ya-0.1],z,1.0,'house',{step:1.2}); const op=o.open&&(s<0?o.open.port:o.open.star); if(op){ if(Math.abs(op[0]-hx)>0.7) railLine([s*(hx+0.12),y0+0.06],[s*op[0],y0+0.06],z,1.0,'house',{step:1.2}); railLine([s*op[1],y0+0.06],[X-s*0.13,y0+0.06],z,1.0,'house',{step:1.2}); } else railLine([s*(hx+0.12),y0+0.06],[X-s*0.13,y0+0.06],z,1.0,'house',{step:1.4});
      if(o.foot) for(const y of [y0+0.7,y1-0.6]) add(beam([X-s*0.4,y,z-0.14],[s*o.foot[0],y,o.foot[1]],0.16,0.16,'house',-0.4));
      at('bridge','fit'); const sx=X-s*0.5; add(cyl([sx,y1-0.55,z],[sx,y1-0.55,z+0.96],0.13,0.11,8,'steel',0)); add(cyl([sx,y1-0.55,z+0.96],[sx,y1-0.55,z+1.18],0.19,0.19,8,'gear',0.4,{mc:'glas'})); ob('bridge',sx-0.2,sx+0.2,y1-0.75,y1-0.35); buoy([X+s*0.03,ya+0.5,z+0.55],[s,0,0]); deckArea(s<0?'wing_port':'wing_star','bridge',0,0,z,null,{ poly:s<0?rect(-xw+0.09+R_,y0+0.12+R_,-hx-R_,y1-0.09-R_):rect(hx+R_,y0+0.12+R_,xw-0.09-R_,y1-0.09-R_), note:'the bridge wing' }); }
    lamp('port','side',[-xw-0.32,y1,z+0.73],[0,1,0]); lamp('star','side',[xw+0.32,y1,z+0.73],[0,1,0]); }
  // the wheelhouse top: mast with radar, the after masthead light, aerials, dome, horn, rails
  function topGear(o){ const { x,y,z,h,hx,y0,y1 }=o; at('top','rig'); mastTube(x,y,z,z+h,0.18,0.10); add(beam([x-1.1,y,z+h*0.55],[x+1.1,y,z+h*0.55],0.14,0.16,'house',0.3)); add(beam([x,y,z+h*0.34],[x,y+0.62,z+h*0.34],0.34,0.10,'house',0)); radar(x,y+0.45,z+h*0.34+0.05,o.rw||2.0); if(o.two) { add(beam([x,y,z+h*0.68],[x,y+0.6,z+h*0.68],0.30,0.10,'house',0)); radar(x,y+0.42,z+h*0.68+0.05,1.4); }
    for(const s of [-1,1]){ add(tube([x+s*1.05,y,z+h*0.55],[x+s*0.1,y,z+h*0.86],0.03,'steel',0)); whip(x+s*1.0,y,z+h*0.56,h*0.42); add(tube([x,y,z+h*0.72],[x+s*1.8,y-2.0,z],0.03,'steel',0)); }
    lamp('mast_aft','mast',[x,y+0.32,z+h-0.55],[0,1,0]); lamp('anchor','anchor',[x,y,z+h+0.26],[0,0,1],{k:0.8}); dome(o.dome?o.dome[0]:-hx*0.6,o.dome?o.dome[1]:y1-1.4,z,0.42); const hz=z+0.28, hy=y1-0.9, X=hx*0.55; add(box(X-0.09,X+0.09,hy-0.3,hy-0.1,z,hz,'iron')); add(cyl([X,hy-0.25,hz],[X,hy+0.35,hz],0.09,0.24,8,'gear',0.4)); vent('bridge',hx*0.6,y0+1.0,z,0.8); locker('bridge',-hx*0.75,-hx*0.75+1.1,y0+0.7,y0+1.3,z,0.5);
    railLine([-hx,y0],[hx,y0],z,0.9,'house',{step:1.8}); railLine([-hx,y0],[-hx,y1-1.2],z,0.9,'house',{step:1.8}); railLine([hx,y0],[hx,y1-1.2],z,0.9,'house',{step:1.8}); }
  // moorings amidships: bollards, chocks, sounding pipes and fire boxes at these stations
  function sideGear(o){ at('main_deck','fit'); const z=o.z; for(const s of [-1,1]){ for(const y of o.bitts){ bitts(o.dk||'main',s*(half(y,z)-o.in),y,z,1); chock(s,y); } for(const y of o.pipes||[]) gooseneck(o.dk||'main',s*(half(y,z)-o.in+0.1),y,z); } }
  const boxOn=(x0,x1,y0,y1,z0,z1,m,o)=>add(box(Math.min(x0,x1),Math.max(x0,x1),y0,y1,z0,z1,m,Object.assign({bt:0.6,bot:1},o)));
  // handrail, fire box, drain pipe and vents along a house side
  function sideTrim(hx,y0,y1,z,ds,lv){ at(lv||'house','fit'); for(const s of [-1,1]){ let a=y0+0.5; for(const d of (ds||[]).concat([[y1-0.4,9]])){ const b=d[0]-0.25; if(b-a>1){ add(tube([s*(hx+0.09),a,z+0.95],[s*(hx+0.09),b,z+0.95],0.03,'steel',0.3)); for(const y of [a+0.1,b-0.1]) add(tube([s*hx,y,z+0.95],[s*(hx+0.09),y,z+0.95],0.025,'steel',0)); } a=d[1]+0.25; } boxOn(s*hx,s*(hx+0.20),y0+1.2,y0+1.7,z+1.15,z+1.95,'safe'); add(cyl([s*(hx+0.11),y0+0.3,z],[s*(hx+0.11),y0+0.3,z+2.4],0.07,0.07,6,'house',-0.5,{caps:0})); } }
  // stairs inside, in two columns: n flights from za to zb, the first climbing from yf aft; half landings between
  function trunk(id,xa,xb,w,yf,ya,za,zb,n){ const dz=(zb-za)/n, L0=Math.min(xa,xb)-0.10, L1=Math.max(xa,xb)+w+0.10; for(let i=0;i<n;i++){ const x=i%2?xb:xa, y0=i%2?ya:yf, y1=i%2?yf:ya, z0=za+i*dz, up=i>=n/2; flight(id+'_'+(i+1),x,x+w,y0,z0,y1,z0+dz,{ lo:up&&i>0?(i===n/2?'house':'bridge'):'house', hi:up?'bridge':'house', draw:[up?'bridge':'house'], note:'flight '+(i+1)+' of '+n+' up to the bridge' }); if(i<n-1){ const d=i%2?1:-1, e=y1+d*0.95; LANDS.push({ id:id+'_landing_'+(i+1), x0:L0, x1:L1, y0:Math.min(y1-0.05*d,e), y1:Math.max(y1-0.05*d,e), z:q3(z0+dz), cut:i+1>n/2?'bridge':'house', draw:i+1===n/2?['house','bridge']:[i+1>n/2?'bridge':'house'] }); } } well('bridge',(n%2?xa:xb),(n%2?xa:xb)+w,Math.min(ya,yf),Math.max(ya,yf)); }
  // rooms used again and again
  const cabin1=(id,x0,x1,y0,y1,door,q)=>{ room(id,'a cabin for one',x0,x1,y0,y1,{ floor:'rm_carpet' }); const w=door==='w', dx=w?x0-0.05:x1+0.05; gapX(id+'_way',y1-0.86,y1-0.06,dx); fx('bunk',w?x1-2.24:x0+0.02,w?x1-0.02:x0+2.24,y0+0.02,y0+0.78,'n',q?{ q }:{}); const a=w?x1-0.55:x0+0.02; fx('desk',a,a+0.53,y1-0.88,y1-0.02,w?'w':'e'); fx('locker',w?x0+0.02:x1-0.56,w?x0+0.56:x1-0.02,y0+0.02,y0+0.5,'n',{act:0}); };
  const cabin2=(id,x0,x1,y0,y1,door)=>{ room(id,'a cabin for two',x0,x1,y0,y1,{ floor:'rm_carpet' }); const w=door==='w', m=(y0+y1)/2; gapX(id+'_way',m-0.40,m+0.40,w?x0-0.05:x1+0.05); const a=w?x1-2.24:x0+0.02, b=w?x1-0.02:x0+2.24; fx('bunk',a,b,y0+0.02,y0+0.78,'n'); fx('bunk',a,b,y1-0.78,y1-0.02,'s',{ q:'rm_seat' }); for(const [p,r,f] of [[y0+0.02,y0+0.52,'n'],[y1-0.52,y1-0.02,'s']]) fx('locker',w?x0+0.04:x1-0.58,w?x0+0.58:x1-0.04,p,r,f,{act:0}); };
  // a washroom: shower, toilet, basin along one wall (s 1: the starboard wall)
  const washroom=(id,x0,x1,y0,y1,s,name)=>{ room(id,name||'a washroom',x0,x1,y0,y1,{ floor:'rm_tile' }); const X=(a,b)=>s>0?[x1-b,x1-a]:[x0+a,x0+b], f=s>0?'w':'e'; fx('shower',...X(0.02,0.88),y0+0.02,y0+0.88,f); fx('wc',...X(0.02,0.64),y0+0.98,y0+1.54,f); fx('basin',...X(0.02,0.52),y1-0.56,y1-0.06,f); };
  function wheelRoom(o){ const { hx,y0,y1,z0,zt }=o, x=o.x==null?0.30:o.x, hy=y1-0.62; level('bridge',{ z0, zt, wheel:{ x, y:hy, z:z0+0.79 }, of:'the wheelhouse top' }); room('wheelhouse','the bridge',-hx,hx,y0,y1,{ floor:'rm_carpet' }); fx('helmchair',x-0.25,x+0.25,hy-0.72,hy-0.20,'w',{ sy:hy-0.42, act:0 }); fx('console',o.c0==null?-hx+1.5:o.c0,o.c1==null?hx-1.0:o.c1,hy+0.10,y1-0.02,'s',{act:0}); fx('rods',-hx+0.02,-hx+0.22,y1-1.05,y1-0.25,'e'); return { x, y:hy-0.42, z:z0+0.51 }; }
  FXD.casing=(f,z,B)=>{ B(f.x0,f.x1,f.y0,f.y1,z,z+1.12,'rm_metal',{bs:-0.6,bt:0.2}); for(let y=f.y0+0.8;y<f.y1-0.3;y+=1.1) f.o.push(...pZ([],1,z+1.126,f.x0+0.08,f.x1-0.08,y-0.03,y+0.03,'rm_metal',-0.8,0.02)); };
  // letters and picture signs in blocks: rows of a 3 x 5 grid, laid on the ship's side so they read from either side
  function sideMark(rows,s,yc,zt,c,m,b){ const w=rows[0].length*c, y0=yc-s*w/2; at('hull','trim'); rows.forEach((r,i)=>{ let k=0; while(k<r.length){ if(r[k]!=='1'){ k++; continue; } let e=k; while(e<r.length&&r[e]==='1') e++; const a=y0+s*k*c, d=y0+s*e*c; add(decal(s,Math.min(a,d),Math.max(a,d),zt-(i+1)*c,zt-i*c,0.018,m,b,0.03)); k=e; } }); }
  // no smoking, as a picture: a white board, a ring with a bar, a cigarette with its ember
  function smokeSign(x,y,z,r){ at('house','fit'); const P=(a,b,e)=>[x+a,y+e,z+b], q=(v,m,b,d)=>add(fc([],v,m,b,d,[0,1,0])); q([P(-r*1.2,-r*1.2,0.03),P(r*1.2,-r*1.2,0.03),P(r*1.2,r*1.2,0.03),P(-r*1.2,r*1.2,0.03)],'house',1,0.03); q([P(-r*0.62,-r*0.13,0.05),P(r*0.40,-r*0.13,0.05),P(r*0.40,r*0.10,0.05),P(-r*0.62,r*0.10,0.05)],'iron',0.4,0.05); q([P(r*0.44,-r*0.13,0.05),P(r*0.62,-r*0.13,0.05),P(r*0.62,r*0.10,0.05),P(r*0.44,r*0.10,0.05)],'safe',1,0.05);
    for(let k=0;k<12;k++){ const a=k*Math.PI/6, b=a+Math.PI/6; q([[r*0.80,a],[r*1.05,a],[r*1.05,b],[r*0.80,b]].map(([d,t])=>P(d*Math.cos(t),d*Math.sin(t),0.07)),'safe',-0.6,0.06); } const c=0.7071; q([[-0.86,0.09],[-0.86,-0.09],[0.86,-0.09],[0.86,0.09]].map(([u,v])=>P(r*(u*c-v*c),r*(-u*c-v*c),0.085)),'safe',-0.6,0.08); }
  // <<<< shipyard core
  // ---- the packet ---------------------------------------------------------------------------------------------
  const BRK=19.5, FZ=(y)=>6.30+0.40*clamp01((y-BRK)/11.4), deckZ=(y)=>y<BRK?DECK:FZ(y);
  GATES.push({ s:-1, y:-16.75, w:1.0 },{ s:1, y:-16.75, w:1.0 });
  buildHull({ seams:[0.30,0.62], butt:6.4, belts:[[(u)=>4.62,-29.2,18.5],[3.35,-27.5,14]], bulwarks:[[-30,-21.5],[17.6,32]], deckZ, bulb:[0.80,1.5,'line'],
    patches:[[-1,-11.4,-6.6,1],[1,3.0,8.6,1],[1,-22.4,-18.4,2],[-1,10.0,13.4,2]], ticks:[-27.4,0.6,24.6], board:[22.2,26.0,6.35], sternBoard:5.05, sternW:1.7, cap:'house', capB:-0.1 });
  // the decks
  const HL={ id:'hold_1', name:'the hold', hx:3.55, y0:-15.5, y1:18.5, zf:2.05, zc:6.10, dz:DECK, n:7, stow:'fwd', pad:2.5 };
  at('main_deck','floor'); deckPlate(-29.45,BRK+0.05,DECK,{ holes:[[-3.55,3.55,-15.5,18.5]], sx:[2.0,4.1], sy:3.1, fine:1 });
  at('foredeck','floor'); deckPlate(BRK,31.35,FZ,{ b:-0.2, sx:[1.6,3.0], sy:2.6, fine:1 });
  at('foredeck','wall'); { const w=half(BRK,DECK)-TH-0.02; add(pY([],-1,BRK,-w,w,DECK,6.32,'house',-0.2)); for(const x of [-3.6,-2.4,-1.2,1.2,2.4,3.6]) add(box(x-0.05,x+0.05,BRK-0.12,BRK,DECK,6.24,'house',{bs:-0.6})); add(box(-w,w,BRK-0.10,BRK+0.12,6.30,6.38,'house',{bt:0.6})); }
  hold(HL);
  // the stern deck: two mooring winches, bitts, guides
  at('main_deck','fit'); winch('main',-1.55,-28.2,DECK,{w:0.50}); winch('main',1.25,-28.2,DECK,{w:0.50}); for(const s of [-1,1]){ bitts('main',s*1.65,-29.28,DECK); fairlead(s,-28.2,DECK+0.55); chock(s,-26.9); }
  for(const x of [-0.55,0.55]) rollerGuide('main',x*0.7,-29.3,DECK); gooseneck('main',4.0,-27.2,DECK);
  // amidships: spring bollards, sounding pipes, fire boxes along the coaming
  for(const s of [-1,1]){ bitts('main',s*4.62,-13.0,DECK,1); bitts('main',s*4.62,9.4,DECK,1); chock(s,-13.0); chock(s,9.4); for(const y of [-8,-1.4,5.2,12.6]) gooseneck('main',s*4.70,y,DECK); for(const y of [-10.4,1.8,14.2]) add(box(s>0?3.56:-3.80,s>0?3.80:-3.56,y-0.28,y+0.28,5.28,5.78,'safe',{bot:1,bt:0.6})); }
  locker('main',-3.4,-2.2,-17.55,-16.95,DECK,0.9); vent('main',-2.55,-16.3,DECK,1.0);
  at('main_deck','rig'); hullRail(-1,-21.4,18.0,1.95); hullRail(1,-21.4,18.0,1.95);
  // the forecastle: windlass and chains, hatch, bollards, guides, a jackstaff
  at('foredeck','fit'); windlass('fore',24.6,FZ(24.6),{ w:1.05, run:2.5, hx:1.15, rise:0.09 }); smallHatch('fore',0,21.8,FZ(21.8),0.55); for(const s of [-1,1]){ bitts('fore',s*2.55,22.6,FZ(22.6),1); bitts('fore',s*1.0,28.65,FZ(28.65),1); fairlead(s,24.2,FZ(24.2)+0.42); chock(s,27.2); chock(s,21.4); vent('fore',s*3.3,20.5,FZ(20.5),0.9); rollerGuide('fore',s*1.55,20.75,FZ(20.75)); }
  locker('fore',-0.6,0.6,20.1,20.6,FZ(20.5),0.7); add(tube([0,30.6,FZ(30.6)],[0,30.75,9.4],0.045,'house',0.2)); anchor(-1,25.6,4.95,0.95); anchor(1,25.6,4.95,0.95);
  at('main_deck','fit'); stairY('fore_stair',-4.50,-3.86,17.75,DECK,BRK,6.30,{ dk:'main', note:'six treads from the port side deck to the forecastle' }); railLine([-3.85,BRK+0.16],[4.3,BRK+0.16],6.38,0.95,'house',{step:1.6});
  // ---- the house: three storeys, the middle one closed ----
  const H1={ id:'h1', lv:'house', room:'house', hx:3.75, y0:-26.6, y1:-17.8, z0:DECK, z1:7.60 }, H2={ id:'h2', lv:'bridge', hx:2.90, y0:-25.9, y1:-18.7, z0:7.60, z1:10.0 }, WH={ id:'wh', lv:'bridge', room:'bridge', hx:3.25, y0:-24.9, y1:-19.8, z0:10.0, z1:12.50, lean:0.30 };
  door({ id:'house_door', name:'The house door', blk:'h1', lv:'house', room:'house', face:'fwd', at:-17.8, a:-1.65, b:-0.85, z:DECK, h:1.98, maxDeg:110 });
  door({ id:'stern_door', name:'The stern door', blk:'h1', lv:'house', room:'house', face:'aft', at:-26.6, a:-0.42, b:0.42, z:DECK, hinge:'hi' });
  door({ id:'wing_door_port', name:'The port wing door', blk:'wh', lv:'bridge', room:'bridge', face:'port', at:-3.25, a:-21.95, b:-21.13, z:10.0, h:1.96, maxDeg:95 });
  door({ id:'wing_door_star', name:'The starboard wing door', blk:'wh', lv:'bridge', room:'bridge', face:'star', at:3.25, a:-21.95, b:-21.13, z:10.0, h:1.96, maxDeg:95 });
  H1.win={ side:[-25.6,-24.2,-22.8,-20.2,-18.9].map(y=>[y,6.45,'o',0.24]), aft:[-2.5,2.5,1.4].map(x=>[x,6.45,'o',0.24]), fwd:[[0.2,1.0,6.15,6.85],[1.6,2.4,6.15,6.85],[-3.0,-2.3,6.15,6.85]] }; block(H1);
  H2.win={ side:[-24.9,-23.5,-22.1,-20.7,-19.5].map(y=>[y-0.34,y+0.34,8.45,9.15]), aft:[[-1.9,-1.2,8.45,9.15],[1.2,1.9,8.45,9.15]], fwd:[[-2.3,-1.5,8.45,9.2],[-0.5,0.5,8.45,9.2],[1.5,2.3,8.45,9.2]] }; block(H2);
  WH.win={ side:[[-24.5,-23.6,11.05,11.95],[-23.3,-22.3,11.05,11.95],[-20.9,-20.15,11.05,11.95]], fwd:[-2.44,-1.22,0,1.22,2.44].map(x=>[x-0.52,x+0.52,11.0,12.05,0.5]), aft:[[-2.7,-1.4,11.1,11.9],[1.4,2.7,11.1,11.9]] }; block(WH);
  ob('main',-3.75,3.75,-26.6,-17.8);
  roof('bridge',3.90,-26.75,-17.65,7.62); at('bridge','fit'); roof('bridge',3.05,-26.05,-18.55,10.01); roof('top',3.45,-25.05,-19.25,12.62,{ top:'house' });
  // boat deck: rails, the lifeboat to starboard, rafts, lockers, the stairs
  at('bridge','trim'); const z1=7.62; railLine([-3.8,-17.75],[3.8,-17.75],z1,1.0); railLine([-3.8,-17.75],[-3.8,-26.65],z1,1.0); railLine([-2.8,-26.65],[3.8,-26.65],z1,1.0); railLine([3.8,-17.75],[3.8,-19.4],z1,1.0); railLine([3.8,-24.9],[3.8,-26.65],z1,1.0);
  at('bridge','fit'); raft('boat',-3.40,-18.6,z1,'y'); raft('boat',3.35,-18.4,z1,'y'); ob('boat',-2.9,2.9,-25.9,-18.7); ob('boat',2.9,3.9,-25,-19.3);
  lifeboat('davit',1,3.98,-22.1,z1,5.2,2.9);
  at('main_deck','fit'); stairY('boat_deck_stair',-3.65,-2.95,-28.75,DECK,-26.72,z1,{ dk:'main', note:'eleven treads from the stern deck to the boat deck' });
  at('bridge','fit'); stairY('bridge_stair',-3.72,-3.05,-25.75,z1,-23.35,10.02,{ dk:'boat', note:'ten treads from the boat deck to the port bridge wing' });
  // the bridge wings: full breadth, with a plated front, a repeater stand and a searchable locker
  for(const s of [-1,1]){ const a=s<0?-5.0:3.07, b=s<0?-3.07:5.0; at('bridge','part'); add(box(a,b,-23.3,-19.8,9.88,10.02,'house',{bt:0.4,bs:-0.2,bot:1})); at('bridge','floor'); add(pZ([],1,10.03,a+0.1,b-0.1,-23.2,-19.9,'deck',0.1,0.01)); for(const y of [-22.2,-21.0]) add(pZ([],1,10.036,a+0.1,b-0.1,y-0.035,y+0.035,'deck',-0.9,0.02));
    at('bridge','trim'); const x=s*5.0; add(box(Math.min(x,x-s*0.07),Math.max(x,x-s*0.07),-22.2,-19.8,10.02,11.06,'house',{bt:0.7})); add(box(s<0?-5.0:3.60,s<0?-3.60:5.0,-19.87,-19.8,10.02,11.06,'house',{bt:0.7})); add(box(Math.min(x,x-s*0.12)-0.02,Math.max(x,x-s*0.12)+0.02,-22.2,-19.78,11.06,11.12,'band',{bt:0.6})); railLine([x-s*0.13,-23.25],[x-s*0.13,-22.3],10.02,1.0,'house',{step:1}); if(s>0) railLine([4.95,-23.25],[3.1,-23.25],10.02,1.0);
    else railLine([-4.95,-23.25],[-3.80,-23.25],10.02,1.0,'house',{step:1.2}); add(beam([s*4.7,-20.4,9.88],[s*3.0,-20.4,8.0],0.14,0.14,'house',-0.4)); add(beam([s*4.7,-22.6,9.88],[s*3.0,-22.6,8.0],0.14,0.14,'house',-0.4));
    at('bridge','fit'); add(cyl([s*4.55,-20.35,10.02],[s*4.55,-20.35,10.98],0.13,0.11,8,'steel',0)); add(cyl([s*4.55,-20.35,10.98],[s*4.55,-20.35,11.20],0.19,0.19,8,'gear',0.4,{mc:'glas'})); ob('bridge',s*4.35,s*4.75,-20.55,-20.15); buoy([s*5.03,-21.4,10.55],[s,0,0]); }
  lamp('port','side',[-5.32,-19.80,10.75],[0,1,0]); lamp('star','side',[5.32,-19.80,10.75],[0,1,0]);
  // the funnel: blue with a mint band, behind the wheelhouse
  at('bridge','tall'); funnel(null,0,-25.62,10.02,13.35,0.95,0.52,{ rake:-0.45, pipes:[[-0.4,0.1,0.15],[0.4,0.1,0.15]] }); railLine([-2.95,-25.95],[-1.2,-25.95],10.02,0.95); railLine([1.2,-25.95],[2.95,-25.95],10.02,0.95);
  // the wheelhouse top: radar mast, aerials, horn, the after masthead light
  at('top','rig'); const rz=12.62; mastTube(0,-22.6,rz,17.3,0.16,0.10); add(beam([-0.9,-22.6,15.0],[0.9,-22.6,15.0],0.12,0.14,'house',0.3)); radar(0,-22.25,14.0,1.7); add(beam([0,-22.6,14.0],[0,-22.05,14.0],0.30,0.10,'house',0)); for(const s of [-1,1]){ add(tube([s*0.85,-22.6,15.0],[s*0.1,-22.6,16.4],0.03,'steel',0)); whip(s*0.8,-22.6,15.05,1.8); add(tube([0,-22.6,15.9],[s*1.5,-24.6,rz],0.028,'steel',0)); }
  lamp('mast_aft','mast',[0,-22.30,16.75],[0,1,0]); lamp('anchor','anchor',[0,-22.6,17.55],[0,0,1],{k:0.8}); dome(-2.1,-21.2,rz,0.34); add(cyl([1.9,-20.4,rz+0.25],[1.9,-19.9,rz+0.25],0.08,0.20,8,'gear',0.4)); add(box(1.82,1.98,-20.5,-20.3,rz,rz+0.25,'iron')); railLine([-3.3,-24.95],[3.3,-24.95],rz,0.8,'house',{step:1.6}); railLine([-3.3,-24.95],[-3.3,-20.2],rz,0.8); railLine([3.3,-24.95],[3.3,-20.2],rz,0.8); vent('bridge',2.2,-24.0,rz,0.7);
  // deck floods on the house front and the foremast; one over each outside door
  at('bridge','fit'); for(const s of [-1,1]){ lamp('flood_front_'+(s<0?'port':'star'),'flood',[s*2.4,-18.32,9.72],[s*0.25,1,-0.9]); } lamp('flood_stern','flood',[0,-26.98,7.30],[0,-1,-1]); buoy([-3.0,-17.76,5.95],[0,1,0]); buoy([3.0,-17.76,5.95],[0,1,0]); buoy([-2.6,-26.64,8.1],[0,-1,0]); add(cyl([0,-29.95,5.45],[0,-29.95,5.45],0.01,0.01,3,'iron',0,{caps:0}).slice(0,0));
  at('hull','fit'); lamp('stern','stern',[0,-30.18,6.34],[0,-1,0]); add(box(-0.10,0.10,-29.98,-29.84,6.0,6.40,'iron',{bt:0.5}));
  // the front handrail, pipes and a ladder on the walls
  at('house','fit'); ladderV(-2.75,-17.8,DECK+0.1,z1-0.1,[0,1]); for(const s of [-1,1]){ for(const [a,b] of [[-25.9,-22.0],[-21.6,-18.2]]){ add(tube([s*3.84,a,5.95],[s*3.84,b,5.95],0.03,'steel',0.3)); for(const y of [a+0.1,(a+b)/2,b-0.1]) add(tube([s*3.75,y,5.95],[s*3.84,y,5.95],0.025,'steel',0)); } add(box(s>0?3.75:-3.95,s>0?3.95:-3.75,-21.75,-21.25,6.15,6.95,'safe',{bot:1,bt:0.6})); add(cyl([s*3.86,-26.2,DECK],[s*3.86,-26.2,7.4],0.07,0.07,6,'house',-0.5,{caps:0})); }
  // ---- cargo gear: the blue crane at the house front, the derrick on the foremast ----
  at('rigging','rig'); pedestal('main',1.2,-16.2,DECK,8.45,0.46); 
  gear({ id:'crane', style:'crane', x:1.2, y:-16.2, z:9.15, heel:0.55, len:18.4, w:0.62, cab:[0.75,0.85,0.70], stow:[8.6,-5.0], lift:34, work:[78,46], hook:4.2, stowDrop:0.9, lmin:3, lmax:82, serves:['hold_1'], note:'the blue deck crane: stowed forward along the starboard coaming, working out over the starboard side. She must be lifted before the after covers move under her' });
  crutch(null,3.72,-0.9,DECK,7.38); const MY=19.0; at('rigging','rig'); mastTube(0,MY,DECK,14.6,0.26,0.20); mastTube(0,MY,14.6,19.0,0.18,0.09); ob('main',-0.3,0.3,MY-0.3,MY+0.3); add(beam([-1.9,MY,16.6],[1.9,MY,16.6],0.14,0.18,'house',0.3)); add(box(-0.42,0.42,MY-0.55,MY+0.35,10.1,10.4,'gear',{bt:0.6,bot:1})); add(box(-0.7,0.7,MY-0.1,MY+0.65,13.7,13.82,'house',{bt:0.6,bot:1})); ladderV(0.24,MY,6.6,16.4,[1,0]);
  for(const s of [-1,1]){ add(tube([s*1.8,MY,16.6],[s*4.45,20.6,7.3],0.028,'steel',0.2)); add(tube([s*0.1,MY,17.9],[s*4.2,23.4,7.35],0.028,'steel',0)); add(tube([s*1.8,MY,16.6],[s*0.1,MY,18.5],0.024,'steel',0)); } add(tube([0,MY+0.1,18.5],[0,30.5,7.0],0.03,'steel',0.2));
  at('main_deck','fit'); winch('main',-1.65,18.95,DECK,{ w:0.34, r:0.26 }); locker('main',-3.75,-2.75,18.76,19.32,DECK,0.8); at('rigging','rig');
  gear({ id:'derrick', style:'derrick', x:0, y:MY-0.35, z:10.55, heel:0.45, len:18.3, w:0.42, stow:[191.8,-9.2], lift:34, work:[258,44], hook:4.5, stowDrop:0.4, lmin:4, lmax:80, serves:['hold_1'], top:[[0,MY-0.05,18.3]], note:'the foremast derrick: stowed aft along the port coaming, working out over the port side. The covers stand on edge under its heel when the hold is open' });
  crutch(null,-3.72,1.6,DECK,7.55);
  lamp('mast','mast',[0,MY+0.55,14.15],[0,1,0]); lamp('flood_hold','flood',[0,MY-0.55,13.2],[0,-1,-0.8]); add(beam([0,MY,13.35],[0,MY-0.3,13.3],0.12,0.12,'iron',0)); add(beam([0,MY,14.1],[0,MY+0.3,14.12],0.12,0.12,'iron',0));
  gangway('gangway',1,-15.6,DECK,6.4);
  boarding('boarding_port',-1,-16.75,DECK,'main'); boarding('boarding_star',1,-16.75,DECK,'main'); pushPad(-1,-22,-19); pushPad(1,-22,-19); pushPad(-1,13,16); pushPad(1,13,16);
  // ---- the rooms ----
  level('below',{ z0:2.35, zt:4.80, of:'the deck plate under the house: the crew’s cabins and the engine room' });
  room('passage','the cabin passage',-0.50,0.50,-20.90,-16.10); room('stair_lobby','the stair lobby',-0.50,1.70,-24.20,-21.00); gapY('lobby_way',-0.42,0.42,-20.95);
  [[-20.90+0,-18.55],[-18.45,-16.10]].forEach(([a,b],i)=>{ for(const s of [-1,1]){ const id=(s<0?'cabin_port_':'cabin_star_')+(i+1); room(id,'a cabin for two',s<0?-3.90:0.60,s<0?-0.60:3.90,a,b,{ floor:'rm_carpet' }); gapX(id+'_way',(a+b)/2-0.40,(a+b)/2+0.40,s*0.55); const x0=s<0?-3.88:1.64, x1=s<0?-1.64:3.88; fx('bunk',x0,x1,a+0.02,a+0.78,'n'); fx('bunk',x0,x1,b-0.78,b-0.02,'s',{ q:'rm_seat' }); for(const [p,q,f] of [[a+0.02,a+0.52,'n'],[b-0.52,b-0.02,'s']]) fx('locker',s<0?-1.58:1.04,s<0?-1.04:1.58,p,q,f,{act:0}); } });
  room('cabin_port_3','a cabin for two',-3.90,-0.60,-24.20,-21.00,{ floor:'rm_carpet' }); gapX('cabin_port_3_way',-23.0,-22.2,-0.55); fx('bunk',-3.88,-1.64,-24.18,-23.42,'n'); fx('bunk',-3.88,-1.64,-21.78,-21.02,'s',{ q:'rm_seat' }); fx('desk',-3.88,-3.38,-23.1,-22.1,'e'); fx('locker',-1.58,-1.04,-24.18,-23.68,'n',{act:0}); fx('locker',-1.58,-1.04,-21.52,-21.02,'s',{act:0});
  room('laundry','the laundry',1.80,3.90,-24.20,-21.00,{ floor:'rm_tile' }); gapX('laundry_way',-21.75,-21.05,1.75); fx('washer',2.05,2.65,-24.18,-23.56,'n'); fx('washer',2.70,3.30,-24.18,-23.56,'n'); fx('shelf',3.55,3.88,-23.1,-22.0,'w'); fx('counter',1.82,2.35,-23.3,-22.3,'e',{sink:1});
  room('engine_room','the engine room',-3.70,3.70,-28.00,-24.30,{ floor:'rm_steel' }); gapY('engine_way',-0.40,0.40,-24.25); fx('engine',-0.80,0.80,-27.70,-25.05,'e',{ up:2.4, shaft:0.25 }); fx('genset',2.35,3.35,-27.6,-25.6,'w'); fx('board',-3.68,-3.33,-26.9,-24.9,'e'); fx('workbench',-3.0,-1.7,-27.98,-27.4,'n'); fx('tank',1.75,2.35,-24.95,-24.35,'s',{act:0});
  level('house',{ z0:5.02, zt:7.45, of:'the closed storey over the house' });
  room('hall','the stair hall',-1.75,1.75,-26.52,-21.00); room('entry','the entry from the deck',-1.80,-0.70,-20.90,-17.88); room('office','the cargo office',-3.67,-1.90,-20.90,-17.88,{ floor:'rm_carpet' }); room('mess','the mess',-0.60,3.67,-20.90,-17.88); room('galley','the galley',-3.67,-1.85,-23.95,-21.00,{ floor:'rm_tile' }); room('stores','the cold and dry stores',-3.67,-1.85,-26.52,-24.05,{ floor:'rm_tile' }); room('wash_1','the forward washroom',1.85,3.67,-23.70,-21.00,{ floor:'rm_tile' }); room('wash_2','the after washroom',1.85,3.67,-26.52,-23.80,{ floor:'rm_tile' });
  gapY('entry_way',-1.65,-0.85,-20.95); gapX('office_way',-19.9,-19.1,-1.85); gapX('mess_way',-20.75,-19.95,-0.65); gapX('galley_way',-21.85,-21.05,-1.80); gapX('stores_way',-25.7,-24.9,-1.80); gapX('wash_1_way',-21.85,-21.05,1.80); gapX('wash_2_way',-25.7,-24.9,1.80); gapY('galley_stores',-2.75,-1.97,-24.0);
  fx('table',0.35,3.20,-19.45,-18.65,'s',{ seats:10 }); fx('bench',0.35,3.20,-18.36,-17.90,'s'); fx('bench',0.35,3.20,-20.02,-19.60,'n'); fx('desk',-3.65,-3.05,-19.6,-18.3,'e'); fx('chair',-2.95,-2.55,-19.15,-18.75,'w'); fx('locker',-3.65,-3.05,-20.88,-20.2,'n',{act:0});
  fx('range',-3.65,-2.95,-22.9,-22.0,'e'); fx('counter',-3.65,-3.05,-23.9,-22.95,'e',{sink:1}); fx('counter',-3.65,-3.05,-21.95,-21.02,'e',{micro:1}); fx('fridge',-3.65,-2.95,-26.5,-25.8,'e'); fx('shelf',-3.65,-3.25,-25.6,-24.1,'e');
  for(const [a,b] of [[-23.70,-21.00],[-26.52,-23.80]]){ fx('shower',2.78,3.65,a+0.02,a+0.92,'w'); fx('wc',3.05,3.65,b-1.55,b-0.95,'w'); fx('basin',3.15,3.65,b-0.60,b-0.10,'w'); }
  level('bridge',{ z0:10.03, zt:12.40, wheel:{ x:0.30, y:-20.52, z:10.82 }, of:'the wheelhouse top' });
  room('wheelhouse','the bridge',-3.17,3.17,-24.82,-19.88,{ floor:'rm_carpet' }); fx('helmchair',0.05,0.55,-21.24,-20.72,'w',{ sy:-20.94, act:0 }); fx('console',-1.55,2.15,-20.42,-19.90,'s',{act:0}); fx('chart',1.95,3.15,-23.6,-22.6,'w'); fx('rods',-3.15,-2.95,-20.9,-20.1,'e'); fx('sofa',-3.15,-2.55,-24.75,-23.1,'e'); fx('locker',1.8,3.15,-24.8,-24.35,'n',{act:0}); fx('shelf',2.95,3.15,-20.9,-20.0,'w',{label:'Signal locker'});
  flight('stair_below',0.72,1.62,-24.0,5.02,-21.7,2.35,{ lo:'below', hi:'house', draw:['house','below'], note:'down to the cabins' }); well('house',0.72,1.62,-24.0,-21.7);
  flight('stair_up_1',-1.62,-0.72,-21.7,5.02,-24.0,7.52,{ lo:'house', hi:'house', draw:['house'], note:'up to the half landing in the closed storey' }); LANDS.push({ id:'stair_landing', x0:-1.72, x1:0.42, y0:-24.95, y1:-23.95, z:7.52, draw:['house','bridge'] }); flight('stair_up_2',-0.62,0.28,-24.0,7.52,-21.7,10.03,{ lo:'house', hi:'bridge', draw:['bridge'], note:'from the half landing to the bridge' }); well('bridge',-0.62,0.28,-24.0,-21.7);
  // ---- floors for the walk ----
  const inset=(y,z)=>half(y,z)-TH-R_-(y>-21.5?0.10:0.36); deckArea('main_deck','main',-29.35,BRK-0.12-R_,DECK,(y)=>inset(y,DECK),{ note:'the main deck: the stern deck, the side decks past the house and along the hold' });
  deckArea('focsle_head','fore',BRK+R_+0.02,28.9,{ a0:BRK, a1:30.9, z0:6.30, z1:6.70 },(y)=>half(y,FZ(y))-TH-R_-0.08,{ note:'the forecastle head inside its bulwark' });
  deckArea('boat_deck','boat',-26.65+R_,-25.35,z1,(y)=>3.8-R_-0.05,{ note:'the after end of the boat deck, from the stair to the lifeboat' }); EXCL.push({ id:'boat_deck_sides', of:'area', z:z1, reason:'the boat deck beside and before the closed storey: the bridge stair fills it to port, the lifeboat and its davits to starboard, the liferafts forward.' }); for(const s of [-1,1]) deckArea(s<0?'wing_port':'wing_star','bridge',0,0,10.02,null,{ poly:s<0?rect(-4.93+R_,-23.2+R_,-3.25-R_,-19.87-R_):rect(3.25+R_,-23.2+R_,4.93-R_,-19.87-R_), note:'the bridge wing' });
  ACTS.push({ id:'windlass', action:'anchor', label:'Windlass', prompt:'Let go · weigh', at:[0,24.6,FZ(24.6)+0.6], cand:[[0,23.6],[0.9,23.6]], z:FZ(23.6) },{ id:'hold_1_covers', action:'open_close', label:'Hatch covers', prompt:'Open · shut the hold', at:[0,0,6.4], cand:[[4.2,-14.6],[4.2,-12]], z:DECK, more:{ state:'hold_1' } },{ id:'crane', action:'work', label:'Deck crane', prompt:'Work the crane', at:[1.2,-16.2,8], cand:[[0.1,-16.3],[0.0,-16.6]], z:DECK, more:{ state:'crane' } },{ id:'derrick', action:'work', label:'Derrick winch', prompt:'Work the derrick', at:[-1.65,18.95,5.6], cand:[[0.75,18.94],[1.2,18.94]], z:DECK, more:{ state:'derrick' } },{ id:'gangway', action:'open_close', label:'Gangway', prompt:'Lower · stow', at:[5,-15.6,6], cand:[[4.4,-15.6]], z:DECK, more:{ state:'gangway' } },{ id:'lifeboat', action:'use', label:'Lifeboat', prompt:'Swing out', at:[3.98,-22.1,8.6], cand:[[3.4,-25.7],[3.4,-26.2],[2.5,-26.3]], z:z1, more:{ state:'davit' } });
  const META={ rig:'coastalPacketIsoRig.js', sym:'CoastalPacketIso', hull:'coastal_packet', label:'Coastal packet · 60 m', topZ:12.62, fore:{ z:6.30 }, helm:{ x:0.30, y:-20.94, z:10.54 }, spec:{ gameDraught:5.0, crew:10 },
    cargo:[{ id:'hold_1_aft', kind:'hold', x0:-3.3, x1:3.3, y0:-13.4, y1:0.4, z:2.05, stand:{ x:4.2, y:-7, z:DECK } },{ id:'hold_1_fwd', kind:'hold', x0:-3.3, x1:3.3, y0:0.8, y1:14.6, z:2.05, stand:{ x:4.2, y:7, z:DECK } },{ id:'covers', kind:'deck', x0:-3.3, x1:3.3, y0:-13.2, y1:14.4, z:6.62, stand:{ x:-4.2, y:0, z:DECK } }],
    anchors:{ crane:[{ x:1.2, y:-16.2, z:9.15 }], hold:{ x:0, y:0.5, z:6.62 }, tubs:[{x:-4.25,y:-6,z:DECK},{x:4.25,y:-6,z:DECK},{x:-4.25,y:8,z:DECK},{x:4.25,y:8,z:DECK},{x:-1.5,y:-16.6,z:DECK}], funnel:{ x:0, y:-26.07, z:13.9 } }, named:[{ id:'wing_port', x0:-5.4, x1:-2.9, y0:-23.4, y1:-19 },{ id:'wing_star', x0:2.9, x1:5.4, y0:-23.4, y1:-19 }] };
  const CRANE_=()=>{ const g=PARTS.find(p=>p.id==='crane'); return [{ x:1.2, y:-16.2, z:9.15 },(([x,y,z])=>({ x, y, z }))(g.tip(g.stow[0],g.stow[1]))]; }, pts=(d,o,l)=>l.map(p=>scr(d,o,[p.x,p.y,p.z]));
  finish({ CRANE:CRANE_(), craneMounts:(d,o)=>pts(d,o,CRANE_()), HOLD:META.anchors.hold, hatchMount:(d,o)=>pts(d,o,[META.anchors.hold])[0], TUBS:META.anchors.tubs, tubMounts:(d,o)=>pts(d,o,META.anchors.tubs) });
})(typeof window !== 'undefined' ? window : globalThis);
