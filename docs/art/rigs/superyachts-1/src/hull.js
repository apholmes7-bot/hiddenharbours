  // ==== YARD CORE, part 2: the hull =================================================================================
  // ---- the hull. TAB: [u, half breadth of the flat bottom, at the water, at the knuckle, at ZT, keel z]; the sheer only cuts this surface -----
  const _c=[1,2,3,4,5].map(c=>curve(TAB.map(r=>[r[0],r[c]]))), _zk=curve(KNUCK), _st=new Map();
  function station(u){ u=clamp01(u); let s=_st.get(u); if(!s){ s={ u, wb:_c[0](u), ww:_c[1](u), wk:_c[2](u), wt:_c[3](u), kz:_c[4](u), zk:_zk(u), y:-L/2+u*UL }; _st.set(u,s); } return s; }
  function xAt(u,z){ const s=station(u); if(z<=DWL){ const t=clamp01((z-s.kz)/Math.max(0.01,DWL-s.kz)); return s.wb+(s.ww-s.wb)*(1-Math.pow(1-t,3)); }
    if(z<=s.zk) return lerp(s.ww,s.wk,Math.pow((z-DWL)/(s.zk-DWL),HULL.p0||1.15)); return s.wk+(s.wt-s.wk)*Math.pow(clamp01((z-s.zk)/(ZT-s.zk)),HULL.p1||1.3); }
  // the stem: how far forward of u=1 the bow stands at a height; the stern's own lean is HULL.stern(z)
  const yAtU=(u,z)=>station(u).y+HULL.stem(z)*sm(HULL.stemFrom||0.62,1,u)+(HULL.stern?HULL.stern(z)*(1-sm(0,0.08,u)):0);
  const uAt=(y,z)=>{ if(yAtU(1,z)<=y) return 1; if(yAtU(0,z)>=y) return 0; let a=0,b=1; for(let i=0;i<34;i++){ const m=(a+b)/2; if(yAtU(m,z)<y) a=m; else b=m; } return (a+b)/2; };
  const half=(y,z)=>xAt(uAt(y,z),z);
  const hp=(s,u,z,off)=>[s*(xAt(u,z)+(off||0)),yAtU(u,z),z];
  // the point of the skin at y, z, pushed `off` out along the skin's own level normal
  const skin=(s,y,z,off)=>{ const x=half(y,z); if(!off) return [s*x,y,z]; const d=(half(y+0.05,z)-half(y-0.05,z))/0.1, k=Math.hypot(1,d); return [s*(x+off/k),y-off*d/k,z]; };
  const TH=HULL.th||0.16, Z_BOOT=DWL+(HULL.boot||0.20), Z_LINE=Z_BOOT+(HULL.line||0.13);
  const HDB=HULL.hdb==null?1:HULL.hdb;                                                          // how hard a mark is pushed out over the flats of a big hull; a small craft wants almost none
  // a mark laid on the skin, bent with it: corners by (y, z), z may slope
  function onSkin(s,y0,y1,z0,z1,off,m,b,db,o){ o=o||{}; const n=Math.max(1,Math.ceil(Math.abs(y1-y0)/(o.step||1.6))), f=[], a=(t)=>typeof z0==='function'?z0(lerp(y0,y1,t)):z0, c=(t)=>typeof z1==='function'?z1(lerp(y0,y1,t)):z1, sl=o.slant||0;
    for(let i=0;i<n;i++){ const t0=i/n, t1=(i+1)/n, Y0=lerp(y0,y1,t0), Y1=lerp(y0,y1,t1); fc(f,[skin(s,Y0,a(t0),off),skin(s,Y1,a(t1),off),skin(s,Y1+sl,c(t1),off),skin(s,Y0+sl,c(t0),off)],m,b,(db==null?0.03:db)+0.14*HDB,[s,0,0]); } return f; }
  // a pane let into the side, its corners cut
  function port(s,y0,y1,z0,z1,m,b,o){ o=o||{}; const k=Math.min(o.k==null?0.14:o.k,(z1-z0)*0.45,(y1-y0)*0.45), f=[], fr=(g,off,mm,bb,d)=>{ const n=Math.max(1,Math.ceil((y1-y0-2*k)/1.6)), ys=[y0-g]; for(let i=0;i<=n;i++) ys.push(lerp(y0+k-g*0.4,y1-k+g*0.4,i/n)); ys.push(y1+g); for(let i=0;i+1<ys.length;i++){ const e0=i===0?k:0, e1=i+2===ys.length?k:0; fc(f,[skin(s,ys[i],z0-g+e0,off),skin(s,ys[i+1],z0-g+e1,off),skin(s,ys[i+1],z1+g-e1,off),skin(s,ys[i],z1+g-e0,off)],mm,bb,d,[s,0,0]); } };
    if(o.frame!==0) fr(o.g||0.07,0.012,o.fm||'hull',o.fb==null?-1.1:o.fb,0.03+0.17*HDB); fr(0,0.024,m||'glas',b||0,0.05+0.19*HDB); return f; }
  // ---- the shell: columns by u, rows by level lines; doors in the side are cut out of it and given to their parts ----
  const COLS=(()=>{ const a=[0,0.004,0.010,0.018,0.030,0.046,0.066,0.090]; for(let u=0.115;u<0.60;u+=(HULL.col||2.2)/L) a.push(u); const n=HULL.bow||15, q=HULL.bowP||1.45; for(let i=0;i<=n;i++) a.push(0.60+0.40*(1-Math.pow(1-i/n,q))); return a; })();
  const HOLES=[];                                                                              // [side, y0, y1, z0, z1, id]
  const HB=HULL.b==null?0.55:HULL.b;
  function shellFaces(want){ const out=[]; const us=COLS.slice(); for(const h of HOLES) for(const y of [h[1],h[2]]) us.push(uAt(y,(h[3]+h[4])/2)); const U=us.sort((a,b)=>a-b).filter((u,i,a)=>!i||u-a[i-1]>0.0006);
    const sheer=(u)=>{ let z=ZT; for(let i=0;i<8;i++) z=SHEER(yAtU(u,z)); return z; };
    for(const s of [-1,1]) for(let i=0;i+1<U.length;i++){ const a=U[i], b=U[i+1], sa=sheer(a), sb=sheer(b), lo=Math.min(sa,sb), ym=(yAtU(a,DWL)+yAtU(b,DWL))/2, H_=HOLES.filter(h=>h[0]===s&&ym>h[1]&&ym<h[2]), zka=station(a).zk, zkb=station(b).zk;
      const A=station(a), B=station(b), rows=[[A.kz,B.kz],[lerp(A.kz,DWL,0.4),lerp(B.kz,DWL,0.4)],[Z_BOOT,Z_BOOT],[Z_LINE,Z_LINE]]; const mid=[]; if(Math.min(zka,zkb)>Z_LINE+0.15&&Math.max(zka,zkb)<lo-0.1) mid.push([zka,zkb]); for(const f of HULL.rows||[]) if(f>Z_LINE+0.1&&f<lo-0.1) mid.push([f,f]);
      for(const h of H_) for(const z of [h[3],h[4]]) if(z<lo-0.04) mid.push([z,z]); mid.sort((p,q)=>p[0]-q[0]); for(const m of mid){ const l=rows[rows.length-1]; if(m[0]-l[0]>0.03&&m[1]-l[1]>0.03) rows.push(m); } rows.push([sa,sb]);
      for(let k=0;k+1<rows.length;k++){ const r=rows[k], q=rows[k+1], zm=(r[0]+r[1]+q[0]+q[1])/4, hole=H_.find(h=>zm>h[3]&&zm<h[4]), id=hole?hole[5]:null; if(want!==id) continue;
        const m=k<2?['boot',k?0:-0.4]:k===2?['line',0.2]:['hull',HB+(HULL.up&&zm>(zka+zkb)/2?HULL.up:0)]; fc(out,[hp(s,a,r[0]),hp(s,b,r[1]),hp(s,b,q[1]),hp(s,a,q[0])],m[0],m[1],0,[s,0,0.001]); } }
    return out; }
  const sheerU=(u)=>{ let z=ZT; for(let i=0;i<8;i++) z=SHEER(yAtU(u,z)); return z; };
  // the columns of the rail on one side, less its gates
  const capCols=(s,want)=>{ const G_=HOLES.filter(h=>h[0]===s&&h[4]>50), U=COLS.concat(G_.flatMap(h=>[uAt(h[1],h[3]),uAt(h[2],h[3])])).sort((a,b)=>a-b).filter((u,i,a)=>!i||u-a[i-1]>0.0004), o=[]; for(let i=0;i+1<U.length;i++){ const y=(yAtU(U[i],DWL)+yAtU(U[i+1],DWL))/2, g=G_.find(h=>y>h[1]&&y<h[2]); if((want||null)===(g?g[5]:null)) o.push([U[i],U[i+1]]); } return o; };
  // the rest of the hull: bottom, stern cap, the bulwark's inside and its cap, the stem bar, seams
  const LINES=[];                                                                               // a seam that runs across a door in her side goes with the door
  let _floorAt=null;                                                                            // the height of the open deck inside her rail, for whoever lines her
  function buildHull(o){ o=o||{}; _floorAt=o.floor; at('hull','shell'); add(shellFaces(null));
    for(let i=0;i+1<COLS.length;i++){ const a=COLS[i], b=COLS[i+1], A=station(a), B=station(b); add(fc([],[hp(-1,a,A.kz),hp(1,a,A.kz),hp(1,b,B.kz),hp(-1,b,B.kz)],'boot',-1.0,0,[0,0,-1])); }
    { const zs=[station(0).kz,lerp(station(0).kz,DWL,0.4),Z_BOOT,Z_LINE,o.sternTop], mt=[['boot',-0.3],['boot',0],['line',0.2],['hull',HB]]; for(let k=0;k<4;k++) add(fc([],[hp(-1,0,zs[k]),hp(1,0,zs[k]),hp(1,0,zs[k+1]),hp(-1,0,zs[k+1])],mt[k][0],mt[k][1],0,[0,-1,0])); }
    const cap=o.cap||'hull', cw=o.capW||0.26, cb=o.capB==null?1.0:o.capB;
    for(const s of [-1,1]) for(const [a,b] of capCols(s)){ const sa=sheerU(a), sb=sheerU(b), ya=yAtU(a,sa), yb=yAtU(b,sb), m=(ya+yb)/2, z=o.floor(m); if(o.noCap&&o.noCap(m)) continue;
      const I=(u,zz,w)=>{ const p=hp(s,u,zz); return [s*Math.max(0,Math.abs(p[0])-w),p[1],zz]; };
      if(Math.max(sa,sb)-z>0.06){ at('hull','lining'); add(fc([],[I(a,Math.min(sa,z-0.02),cw),I(b,Math.min(sb,z-0.02),cw),I(b,sb,cw),I(a,sa,cw)],o.inMat||'shell',o.inB==null?-0.7:o.inB,0,[-s,0,0])); }
      at('hull','trim'); const O=(u,zz)=>{ const p=hp(s,u,zz,0.03); return [p[0],p[1],zz+0.05]; }, N=(u,zz)=>{ const p=I(u,zz,cw+0.03); return [p[0],p[1],zz+0.05]; };
      add(fc([],[O(a,sa),O(b,sb),N(b,sb),N(a,sa)],cap,cb,0.02,[0,0,1])); add(fc([],[O(a,sa),O(b,sb),hp(s,b,sb-0.05,0.03),hp(s,a,sa-0.05,0.03)],cap,cb-0.8,0.02,[s,0,0])); }
    at('hull','trim'); { const zt=sheerU(1), n=7; for(let i=0;i<n;i++){ const z0=lerp(DWL-0.4,zt,i/n), z1=lerp(DWL-0.4,zt,(i+1)/n), w=0.10; const p=(s,z)=>[s*(xAt(1,z)+0.02),yAtU(1,z),z], q=(z)=>[0,yAtU(1,z)+w,z]; for(const s of [-1,1]) add(fc([],[p(s,z0),q(z0),q(z1),p(s,z1)],z1<Z_BOOT?'boot':'hull',HB+0.5,0,[s,1,0])); }
      if(!o.noCap||!o.noCap(yAtU(1,zt)-0.3)){ const w=xAt(1,zt), zf=o.floor(yAtU(1,zt)); at('hull','lining'); if(zt-zf>0.06) add(fc([],[[-w,yAtU(1,zf)-0.04,zf-0.02],[w,yAtU(1,zf)-0.04,zf-0.02],[w,yAtU(1,zt)-0.04,zt],[-w,yAtU(1,zt)-0.04,zt]],o.inMat||'shell',o.inB==null?-0.7:o.inB,0.02,[0,-1,0])); at('hull','trim'); }
      add(fc([],[[xAt(1,zt)+0.03,yAtU(1,zt)-0.02,zt+0.05],[0,yAtU(1,zt)+0.12,zt+0.05],[-xAt(1,zt)-0.03,yAtU(1,zt)-0.02,zt+0.05]],cap,cb,0.02,[0,0,1])); }
    // seams: a level line or two and staggered butts, so a long smooth side is never empty
    for(const s of [-1,1]){ for(const [z,y0,y1,b] of o.lines||[]){ const fn=typeof z==='function'; let R=[[y0,y1]]; if(!fn) for(const h of HOLES) if(h[0]===s&&z>h[3]&&z<h[4]){ R=R.flatMap(([a,c])=>[[a,Math.min(c,h[1])],[Math.max(a,h[2]),c]]).filter(([a,c])=>c-a>0.05); LINES.push([s,z,Math.max(y0,h[1]),Math.min(y1,h[2]),HB+(b==null?-1:b),h[5]]); } for(const [a,c] of R) add(onSkin(s,a,c,fn?(y)=>z(y)-0.02:z-0.02,fn?(y)=>z(y)+0.02:z+0.02,0.010,'hull',HB+(b==null?-1:b),0.02)); }
      for(const [y,z0,z1] of o.butts||[]) add(fc([],[skin(s,y-0.02,z0,0.01),skin(s,y+0.02,z0,0.01),skin(s,y+0.02,z1,0.01),skin(s,y-0.02,z1,0.01)],'hull',HB-1,0.02,[s,0,0])); } }
