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
    for(const s of [-1,1]){ for(let y=-L/2+5;y<L*0.36;y+=o.scup||5.4){ const z=dz(y)-0.10; if(z>Z_LINE+0.5){ add(decal(s,y-0.16,y+0.16,z-0.20,z-0.06,0.012,'iron',-0.6,0.03)); if(L<80||Math.round(y*10)%2===0) add(decal(s,y-0.11,y+0.09,Math.max(Z_LINE+0.05,z-1.30),z-0.21,0.008,'hullE',HB,0.015)); } }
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
