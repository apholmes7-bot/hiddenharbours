// Harbour deck scow. Standalone fleet rig derived from harbourTugIsoRig.js.
// The tug's metric primitives, paint ramps, tagging and rasterizer are retained.
(function (root) {
  const PX = 32, S = 32;
  const W=688, H=512, cx=344, cy=292;
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                          // ADR 0031: the fleet draws no keyline
  const ID=(p)=>p;
  const ROCK={frames:8, rollA:1.8, pitchA:0.85, heaveA:1, period:3.8};
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }

  // ---- fixed ramps: the fleet's (sideDraggerIsoRig.js, value for value) and the master palette's ----
  const BOOT  = ['#0e1114','#16191e','#20242a','#2b3338','#3a4450'];                       // near-black boot / bottom, the rubbing strake, the tyres
  const DECKF = ['#3a3630','#46443a','#5a5248','#645c52','#7e756a','#8a8175','#9c937f'];  // taupe non-skid deck
  const GLAS  = ['#131c21','#213039','#33434e','#48657a','#6b91a1'];                       // window glass (sea-grey)
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2'];                       // bare steel: rails, drums, fittings
  const IRON  = ['#0e1114','#171b21','#232a32','#333c46'];                                 // dark fittings
  const SAFE  = ['#7a2a14','#a63a18','#cf5320','#e8722e','#f39a52'];                       // signal orange: the liferings, the fire monitor, the port light
  const ROPE  = ['#241a14','#5a4632','#8a6f4e','#b49a74','#d8c39a'];                       // the tow line, the bow pudding, the lanyards: the master palette's wood / rope ramp
  const KEY   = '#140f0c';
  // ---- the fleet's OKLCH ramp mixer (cruiserIsoRig.js, verbatim) -------------------------------------
  // ---- paint mixer (OKLCH) â€” the fleet's shared envelope, value for value -------------------------
  const clamp01=(v)=>v<0?0:v>1?1:v;
  const s2l=(c)=>c<=0.04045?c/12.92:Math.pow((c+0.055)/1.055,2.4);
  const l2s=(c)=>c<=0.0031308?c*12.92:1.055*Math.pow(c,1/2.4)-0.055;
  function hex2oklch(hex){
    const R=s2l(parseInt(hex.slice(1,3),16)/255), G=s2l(parseInt(hex.slice(3,5),16)/255), B=s2l(parseInt(hex.slice(5,7),16)/255);
    const l=Math.cbrt(0.4122214708*R+0.5363325363*G+0.0514459929*B);
    const m=Math.cbrt(0.2119034982*R+0.6806995451*G+0.1073969566*B);
    const s=Math.cbrt(0.0883024619*R+0.2817188376*G+0.6299787005*B);
    const Lo=0.2104542553*l+0.7936177850*m-0.0040720468*s;
    const A=1.9779984951*l-2.4285922050*m+0.4505937099*s;
    const Bb=0.0259040371*l+0.7827717662*m-0.8086757660*s;
    return { L:Lo, C:Math.hypot(A,Bb), h:(Math.atan2(Bb,A)*180/Math.PI+360)%360 };
  }
  function _lin(L2,C,h){
    const a=C*Math.cos(h*DEG), b=C*Math.sin(h*DEG);
    const l_=L2+0.3963377774*a+0.2158037573*b, m_=L2-0.1055613458*a-0.0638541728*b, s_=L2-0.0894841775*a-1.2914855480*b;
    const l=l_*l_*l_, m=m_*m_*m_, s=s_*s_*s_;
    return [ 4.0767416621*l-3.3077115913*m+0.2309699292*s,
            -1.2684380046*l+2.6097574011*m-0.3413193965*s,
            -0.0041960863*l-0.7034186147*m+1.7076147010*s ];
  }
  function oklch2hex(L2,C,h){
    let c=C;
    for(let i=0;i<14;i++){ const v=_lin(L2,c,h); if(v.every(x=>x>=-0.002&&x<=1.002)) break; c*=0.9; }
    const v=_lin(L2,c,h).map(x=>('0'+Math.round(clamp01(l2s(x))*255).toString(16)).slice(-2));
    return '#'+v.join('');
  }
  const HUE_WARM=92, HUE_COOL=258;
  const C_CAP=0.115;
  function rotToward(h,t,amt){ const d=((t-h+540)%360)-180; return (h+d*amt+360)%360; }
  function rampFrom(hex, n, o){
    o=o||{};
    const anchor=o.anchor!=null?o.anchor:0.78, g=o.gamma||0.88, b=hex2oklch(hex);
    const C0=Math.min(b.C, o.cap!=null?o.cap:C_CAP);
    const Ldk=Math.max(0.24, b.L*(o.floor!=null?o.floor:0.60));
    const Lhi=Math.min(0.985, b.L+(1-b.L)*(o.ceil!=null?o.ceil:0.38));
    const out=[];
    for(let i=0;i<n;i++){
      const t=i/(n-1), k=t-anchor;
      let Lv = t<anchor ? Ldk+(b.L-Ldk)*Math.pow(t/anchor,g) : b.L+(Lhi-b.L)*((t-anchor)/(1-anchor));
      const C = Math.max(0.003, C0*(k<0 ? 1+0.10*(-k) : 1-0.55*k));
      const h = rotToward(b.h, k<0?HUE_COOL:HUE_WARM, Math.min(0.14, Math.abs(k)*0.20));
      let hx = oklch2hex(Lv,C,h);
      for(let s=0; s<6 && out.length && hx===out[out.length-1]; s++){ Lv=Math.min(0.99,Lv+0.022); hx=oklch2hex(Lv,C,h); }
      out.push(hx);
    }
    return out;
  }

  // Fleet paint slots. The house and band slots colour fittings and coamings.


  const SCHEMES = {
    'wharf-green': { name:'Wharf Green', hull:'#36716b', house:'#dcd8cc', band:'#8a3a2b', gear:'#c9a03a', bottom:'#2b3338',
      ramps:{bottom:BOOT}, note:'Sea green plates with an oxide coaming and buff bitts' }
  };
  const DEFAULT_SCHEME='wharf-green';
  const SLOTS = ['hull','house','band','gear','bottom'];
  const _pal={};
  function palette(o){
    o=o||{};
    const id=o.paint ? 'custom' : (SCHEMES[o.scheme] ? o.scheme : DEFAULT_SCHEME), DF=SCHEMES[DEFAULT_SCHEME];
    const base=o.paint || SCHEMES[id], fixed=base.ramps || {};
    const hex=(k)=>base[k] || DF[k];
    const key=SLOTS.map(hex).join('|')+(base.ramps?'|'+Object.keys(base.ramps).join(','):'');
    if(_pal[key]) return _pal[key];
    const houseR=fixed.house || rampFrom(hex('house'),6,{anchor:0.70});
    const hullR=fixed.hull || (hex('hull')===hex('house') ? houseR : rampFrom(hex('hull'),7));
    const bandR=fixed.band || (hex('band')===hex('house') ? houseR : rampFrom(hex('band'),6,{anchor:0.70}));
    const gearR=fixed.gear || (hex('gear')===hex('band') ? bandR : rampFrom(hex('gear'),6,{anchor:0.62}));
    const botR=fixed.bottom || rampFrom(hex('bottom'),7,{anchor:0.86, floor:0.50});
    // every paint is flat: dith 0 (no dither, no speckle); BAYER is still exported, as the contract asks
    const mats = { hull:{ramp:hullR,off:0,dith:0},     boot:{ramp:botR,off:0,dith:0},
                   cream:{ramp:houseR,off:0,dith:0},   cove:{ramp:bandR,off:0,dith:0},
                   deck:{ramp:DECKF,off:0,dith:0},     rope:{ramp:ROPE,off:0,dith:0},
                   glas:{ramp:GLAS,off:0,dith:0},      buff:{ramp:gearR,off:0,dith:0},
                   steel:{ramp:STEEL,off:0,dith:0},    iron:{ramp:IRON,off:0,dith:0},
                   blk:{ramp:BOOT,off:-1,dith:0},      dark:{ramp:BOOT,off:-2,dith:0},
                   safe:{ramp:SAFE,off:0,dith:0},      tyre:{ramp:STEEL,off:-1,dith:0} };
    const rindex={};
    [hullR,botR,houseR,bandR,DECKF,ROPE,GLAS,gearR,STEEL,IRON,BOOT,SAFE].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id, name:base.name||'Custom', base:{ hull:hex('hull'), house:hex('house'), band:hex('band'), gear:hex('gear'), bottom:hex('bottom') },
                note:base.note||'', ramps:{ hull:hullR, house:houseR, band:bandR, gear:gearR, bottom:botR }, mats, rindex };
    _pal[key]=out;
    return out;
  }

  const GAIN = 3.0, BIAS = 2.7;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));
  const v_sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]], v_add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]];
  const v_mul=(a,s)=>[a[0]*s,a[1]*s,a[2]*s], v_norm=(a)=>{const m=Math.hypot(a[0],a[1],a[2])||1;return [a[0]/m,a[1]/m,a[2]/m];};
  const v_cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
  function box(c,h,mat,b,db,xf){
    xf=xf||ID;
    const P=(sx,sy,sz)=>xf([c[0]+sx*h[0], c[1]+sy*h[1], c[2]+sz*h[2]]);
    const f=(v)=>({v,mat,b:b||0,db:db||0});
    return [
      f([P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1)]),
      f([P(-1,1,-1),P(1,1,-1),P(1,-1,-1),P(-1,-1,-1)]),
      f([P(-1,1,1),P(1,1,1),P(1,1,-1),P(-1,1,-1)]),
      f([P(1,-1,1),P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1)]),
      f([P(1,1,1),P(1,-1,1),P(1,-1,-1),P(1,1,-1)]),
      f([P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1)]),
    ];
  }
  function tube(A,B2,rad,mat,b,xf){
    xf=xf||ID;
    const P0=xf(A), P1=xf(B2);
    const ax=v_norm(v_sub(P1,P0)); let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
    const r=v_norm(v_cross(ax,up)), u=v_cross(r,ax);
    const ring=(P)=>[ v_add(v_add(P,v_mul(r,rad)),v_mul(u,rad)), v_add(v_add(P,v_mul(r,-rad)),v_mul(u,rad)),
                      v_add(v_add(P,v_mul(r,-rad)),v_mul(u,-rad)), v_add(v_add(P,v_mul(r,rad)),v_mul(u,-rad)) ];
    const r0=ring(P0), r1=ring(P1), out=[];
    for(let k=0;k<4;k++){ const k2=(k+1)%4; out.push({v:[r0[k],r0[k2],r1[k2],r1[k]],mat,b:b||0,db:-0.15}); }
    return out;
  }
  function prism(c,rad,h,n,mat,b,db){
    const top=[], bot=[], out=[];
    for(let k=0;k<n;k++){ const a=2*Math.PI*k/n+Math.PI/n;
      top.push([c[0]+rad*Math.cos(a), c[1]+rad*Math.sin(a), c[2]+h]);
      bot.push([c[0]+rad*Math.cos(a), c[1]+rad*Math.sin(a), c[2]]); }
    out.push({v:top,mat,b:b||0,db:db||0});
    for(let k=0;k<n;k++){ const k2=(k+1)%n; out.push({v:[top[k],top[k2],bot[k2],bot[k]],mat,b:b||0,db:db||0}); }
    return out;
  }
  function nrm(v){ let nx=0,ny=0,nz=0;
    for(let i=0;i<v.length;i++){ const a=v[i], b=v[(i+1)%v.length];
      nx+=(a[1]-b[1])*(a[2]+b[2]); ny+=(a[2]-b[2])*(a[0]+b[0]); nz+=(a[0]-b[0])*(a[1]+b[1]); }
    return [nx,ny,nz]; }
  function faceO(out, v, mat, b, db, want){
    const n=nrm(v); if(n[0]*want[0]+n[1]*want[1]+n[2]*want[2]<0) v=v.slice().reverse();
    out.push({v, mat, b:b||0, db:db||0});
  }
  function cyl(A,B,rad,n,mat,b,db,caps,rad2,capB,rot){
    const ax=v_norm(v_sub(B,A)); let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
    const r=v_norm(v_cross(ax,up)), u=v_cross(r,ax), out=[], r0=[], r1=[], R2=rad2==null?rad:rad2;
    const dirAt=(a)=>[r[0]*Math.cos(a)+u[0]*Math.sin(a), r[1]*Math.cos(a)+u[1]*Math.sin(a), r[2]*Math.cos(a)+u[2]*Math.sin(a)];
    for(let k=0;k<n;k++){ const d=dirAt(2*Math.PI*(k+0.5)/n+(rot||0)); r0.push(v_add(A,v_mul(d,rad))); r1.push(v_add(B,v_mul(d,R2))); }
    for(let k=0;k<n;k++){ const k2=(k+1)%n; faceO(out,[r0[k],r0[k2],r1[k2],r1[k]],mat,b,db,dirAt(2*Math.PI*(k+1)/n+(rot||0))); }
    if(caps){ faceO(out,r1,mat,capB==null?b:capB,db,ax); if(caps>1) faceO(out,r0,mat,capB==null?b:capB,db,[-ax[0],-ax[1],-ax[2]]); }
    return out;
  }
  const F = [];
  const fo=(v,mat,b,db,want)=>faceO(F,v,mat,b,db,want);
  const boxF=(c,h,mat,b,db,xf)=>{ F.push.apply(F, box(c,h,mat,b,db,xf)); };
  const tubeF=(A,B2,rad,mat,b)=>{ F.push.apply(F, tube(A,B2,rad,mat,b)); };
  const cylF=(A,B,rad,n,mat,b,db,caps,rad2,capB)=>{ F.push.apply(F, cyl(A,B,rad,n,mat,b,db,caps,rad2,capB)); };
  // axis-aligned panels, turned to face `side` / `dir` / up
  const pX=(out,side,x,y0,y1,z0,z1,mat,b,db)=>faceO(out,[[x,y0,z0],[x,y1,z0],[x,y1,z1],[x,y0,z1]],mat,b,db,[side,0,0]);
  const pY=(out,dir,y,x0,x1,z0,z1,mat,b,db)=>faceO(out,[[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1]],mat,b,db,[0,dir,0]);
  const pZ=(out,dir,z,x0,x1,y0,y1,mat,b,db)=>faceO(out,[[x0,y0,z],[x1,y0,z],[x1,y1,z],[x0,y1,z]],mat,b,db,[0,0,dir]);
  // ---- level and role tags (the fleet's, verbatim) ---------------------------------------------------
  const LV = { hull:0, main_deck:1, house:2, bridge:3, below:4, rigging:5, foredeck:6, top:7 };
  const RO = { shell:0, wall:1, roof:2, lining:3, part:4, floor:5, fit:6, tall:7, trim:8, rig:9 };
  const GHOST_ROLES = ['shell','wall','roof','lining','part','tall','trim'];
  function stampTags(arr, from, to, lv, ro, byMat, it){
    for(let i=from;i<to;i++){
      const f=arr[i], m=(byMat&&byMat[f.mat])||ro, k=m.indexOf('/');
      const l=k<0?lv:m.slice(0,k), r=k<0?m:m.slice(k+1);
      if(!(l in LV) || !(r in RO)) throw new Error('stampTags: unknown tag '+l+'/'+r);
      f.lv=LV[l]; f.ro=RO[r]; f.it=!!it;
    }
    return arr;
  }
  let _tagAt=0, _tagCur=null;
  function TAG(lv, ro, byMat){
    if(_tagCur) stampTags(F, _tagAt, F.length, _tagCur[0], _tagCur[1], _tagCur[2], false);
    _tagAt=F.length; _tagCur=lv ? [lv, ro, byMat] : null;
  }
    const bollard=(x,y,z,h)=>{ boxF([x,y,z+0.04],[0.20,0.44,0.04],'iron',0.2,-0.02);
      for(const s of [-1,1]){ cylF([x,y+s*0.25,z+0.06],[x,y+s*0.25,z+h],0.12,8,'buff',0.2,0,0);
        cylF([x,y+s*0.25,z+h],[x,y+s*0.25,z+h+0.07],0.16,8,'iron',0.6,0,1); } };
  // ---- no single pixels (the art rules): a painted pixel none of whose eight neighbours has its colour takes the
  //      colour most of its four neighbours share (left, right, up, down; the first wins a tie); one with no painted
  //      neighbour is dropped. Repeated until none is left (four passes at most). opts.tidy === false paints raw.
  function tidy(out){
    for(let pass=0; pass<12; pass++){
      const src=out; let n=0;   // in place: two lone neighbours must not trade colours for ever
      for(let y=0;y<H;y++) for(let x=0;x<W;x++){
        const i=y*W+x, c=src[i]; if(!c) continue;
        let alone=true;
        for(let dy=-1; dy<=1 && alone; dy++) for(let dx=-1; dx<=1; dx++){ if(!dx && !dy) continue;
          const xx=x+dx, yy=y+dy; if(xx<0||yy<0||xx>=W||yy>=H) continue; if(src[yy*W+xx]===c){ alone=false; break; } }
        if(!alone) continue;
        const nb=[]; if(x>0) nb.push(src[i-1]); if(x<W-1) nb.push(src[i+1]); if(y>0) nb.push(src[i-W]); if(y<H-1) nb.push(src[i+W]);
        let best=null, bn=0; for(const k of nb){ if(!k) continue; let m=0; for(const q of nb) if(q===k) m++; if(m>bn){ bn=m; best=k; } }
        out[i]=best; n++;
      }
      if(!n) break;
    }
    return out;
  }
  // ---- rasterizer (fleet recipe; yaw in the basis as on the RHIB) ----------------------------------
  function normal(a,b,c){
    const ux=b.xr-a.xr,uy=b.yr-a.yr,uz=b.zr-a.zr, vx=c.xr-a.xr,vy=c.yr-a.yr,vz=c.zr-a.zr;
    let nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
    const m=Math.hypot(nx,ny,nz)||1; return [nx/m,ny/m,nz/m];
  }
  function shadeOf(n, se, ce){ return n[0]*LN[0] + (n[1]*se+n[2]*ce)*LN[1] + (-n[1]*ce+n[2]*se)*LN[2]; }
  function camBasis(opts){
    const dir=opts.dir||0, th=dir*Math.PI/4;
    const e=(opts.elev!=null?opts.elev:DEFAULT_ELEV)*DEG;
    const roll=(opts.roll||0)*DEG, pitch=(opts.pitch||0)*DEG, yaw=(opts.yaw||0)*DEG;
    return { ct:Math.cos(th), stt:Math.sin(th), se:Math.sin(e), ce:Math.cos(e),
      cr:Math.cos(roll), sr:Math.sin(roll), cq:Math.cos(pitch), sq:Math.sin(pitch),
      cw:Math.cos(yaw), sw:Math.sin(yaw), heave:(opts.heave||0) };
  }
  function projVert(x,y,z,B){
    const xw=x*B.cw - y*B.sw, yw=x*B.sw + y*B.cw;
    const x1=xw*B.cr+z*B.sr, z1=-xw*B.sr+z*B.cr;
    const y2=yw*B.cq - z1*B.sq, z2=yw*B.sq + z1*B.cq;
    const xr=x1*B.ct - y2*B.stt, yr=x1*B.stt + y2*B.ct, zr=z2;
    return { xr,yr,zr, sx:cx+xr*S, sy:cy-(yr*B.se+zr*B.ce)*S - B.heave, d:(yr*B.ce-zr*B.se) };
  }
  function _tris(rv, fn){
    for(let t=1;t+1<rv.length;t++){
      const a=rv[0], b=rv[t], c=rv[t+1];
      const minX=Math.max(0,Math.floor(Math.min(a.sx,b.sx,c.sx))), maxX=Math.min(W-1,Math.ceil(Math.max(a.sx,b.sx,c.sx)));
      const minY=Math.max(0,Math.floor(Math.min(a.sy,b.sy,c.sy))), maxY=Math.min(H-1,Math.ceil(Math.max(a.sy,b.sy,c.sy)));
      const area=(b.sx-a.sx)*(c.sy-a.sy)-(c.sx-a.sx)*(b.sy-a.sy);
      if(Math.abs(area)<1e-6) continue;
      for(let y=minY;y<=maxY;y++) for(let x=minX;x<=maxX;x++){
        const px=x+0.5, py=y+0.5;
        const w0=((b.sx-px)*(c.sy-py)-(c.sx-px)*(b.sy-py))/area;
        const w1=((c.sx-px)*(a.sy-py)-(a.sx-px)*(c.sy-py))/area;
        const w2=1-w0-w1;
        if(w0<-0.001||w1<-0.001||w2<-0.001) continue;
        fn(x, y, w0*a.d+w1*b.d+w2*c.d);
      }
    }
  }
  function _paint(faces, opts, doEdge, shadows){
    const B=camBasis(opts), N=W*H;
    const pal=palette(opts), MATS=opts.mats||pal.mats, RINDEX=opts.mats ? nlRindex(opts.mats, pal.rindex) : pal.rindex;
    const zbuf=new Float32Array(N).fill(Infinity), col=new Array(N).fill(null), dep=new Float32Array(N), tag=new Int8Array(N);
    for(const f of faces){
      const rv=f.v.map(p=>projVert(p[0],p[1],p[2],B));
      const n=normal(rv[0],rv[1],rv[2]);
      let sh=shadeOf(n,B.se,B.ce); if(sh<0 && ((f.b||0)<=-1)) sh=shadeOf([-n[0],-n[1],-n[2]],B.se,B.ce)*0.9;
      const fidx=sh*GAIN+BIAS+(f.b||0), M=MATS[f.mat]||MATS.deck;
      const base=Math.floor(fidx), frac=Math.max(0,Math.min(1,fidx-base)), dith=M.dith==null?1:M.dith;
      const db=f.db||0, ft=f.tag||0, ramp=M.ramp, rl=ramp.length-1, off=M.off;
      _tris(rv, (x,y,d)=>{
        const deff=d-db, i=y*W+x;
        if(deff<zbuf[i]){
          zbuf[i]=deff; dep[i]=d; tag[i]=ft;
          const thr = dith<=0 ? 0.5 : 0.5+(BAYER[x&3][y&3]-0.5)*dith;
          const idx=base+(frac>=thr?1:0)+off;
          col[i]=ramp[idx<0?0:idx>rl?rl:idx];
        }
      });
    }
    const out=col.slice();
    if(opts.onlyTag){ for(let i=0;i<N;i++) if(tag[i]!==opts.onlyTag){ out[i]=null; col[i]=null; } }
    if(doEdge){
      for(let y=0;y<H;y++) for(let x=0;x<W;x++){
        const i=y*W+x; if(!col[i]) continue;
        for(const [dx,dy] of [[1,0],[0,1]]){
          const nx=x+dx, ny=y+dy; if(nx>=W||ny>=H) continue;
          const j=ny*W+nx; if(!col[j]) continue;
          if(Math.abs(dep[i]-dep[j])>0.30){
            const far=dep[i]>dep[j]?i:j, e=RINDEX[col[far]];
            if(e && e.i>0) out[far]=e.r[Math.max(0,e.i-2)];
          }
        }
      }
    }
    // cast shade: the caster outline is dropped along the key onto its receiving plane (heading-aware,
    // poses ignored), clipped to a plan box; it darkens what lies at that plane or up to `near` above it
    const Lr=[LN[0], B.se*LN[1]-B.ce*LN[2], B.ce*LN[1]+B.se*LN[2]], kx=-Lr[0]/Lr[2], ky=-Lr[1]/Lr[2];
    for(const sq of (opts.onlyTag ? [] : (shadows||[]))){
      const cl=sq.clip, near=sq.near||0.06, steps=sq.steps||1;
      const rv=sq.v.map(p=>{ const h=p[2]-sq.z0, oxr=h*kx, oyr=h*ky;
        let x=p[0]+oxr*B.ct+oyr*B.stt, y=p[1]-oxr*B.stt+oyr*B.ct;
        if(cl){ x=Math.max(cl[0],Math.min(cl[1],x)); y=Math.max(cl[2],Math.min(cl[3],y)); }
        return projVert(x,y,sq.z0,B); });
      const hit=new Uint8Array(N);
      _tris(rv, (x,y,sd)=>{
        const i=y*W+x; if(hit[i] || !out[i] || tag[i]) return;
        if(dep[i] < sd-near || dep[i] > sd+0.45) return;
        hit[i]=1; const e=RINDEX[out[i]]; if(e && e.i>0) out[i]=e.r[Math.max(0,e.i-steps)];
      });
    }
    if(opts.outline===true || (opts.outline==null && KEYLINE_DEFAULT)){
      for(let y=0;y<H;y++) for(let x=0;x<W;x++){
        const i=y*W+x; if(out[i]) continue;
        for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){
          const nx=x+dx, ny=y+dy;
          if(nx>=0&&nx<W&&ny>=0&&ny<H&&col[ny*W+nx]){ out[i]=KEY; break; }
        }
      }
    }
    return opts.tidy===false ? out : tidy(out);
  }
  function _toRGBA(out){
    const rgba=new Uint8ClampedArray(W*H*4);
    for(let i=0;i<W*H;i++){
      const c=out[i]; if(!c){ rgba[i*4+3]=0; continue; }
      rgba[i*4]=parseInt(c.slice(1,3),16); rgba[i*4+1]=parseInt(c.slice(3,5),16);
      rgba[i*4+2]=parseInt(c.slice(5,7),16); rgba[i*4+3]=255;
    }
    return rgba;
  }
  const norm=(opts)=>(typeof opts==='number') ? {elev:opts} : (opts||{});
  // ---- screen anchors (cell pixels at a heading; pass the hull's rock pose in opts) --------------------------
  const NL_FRAME = 'metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  // the walker: radius = the largest collider of character rig 10.3's cast (deckboss, 0.23 m), so every
  // area fits every build; stepTol = v3's
  const NL_WALK = { radius:0.23, stepTol:0.34 };
  const NL_RULE = 'A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. '+
    'Ramps interpolate z along their axis (x or y) between a0 and a1, and hold z0 / z1 beyond them. cut = the cutaway key while standing there; '+
    'cutHi / cutLo replace it above / below zMid (stairs and ladders). Polygons are player-centre: already inset by radius, so the reader never insets them again.';
  const q3=(v)=>Math.round(v*1000)/1000;
  const nlRect=(x0,y0,x1,y1)=>[[q3(x0),q3(y0)],[q3(x1),q3(y0)],[q3(x1),q3(y1)],[q3(x0),q3(y1)]];
  // and M (name -> {ramp: index into ramps, off, dith}). roomMats names the room's materials.
  function nlMatsTable(scheme, MATS, roomMats){
    const ramps=[], at={}, M={};
    for(const k of Object.keys(MATS)){ const r=MATS[k].ramp, kk=r.join(',');
      if(at[kk]==null){ at[kk]=ramps.length; ramps.push(r.slice()); }
      M[k]={ ramp:at[kk], off:MATS[k].off||0 }; if(MATS[k].dith) M[k].dith=MATS[k].dith; }
    return { scheme, MATS, ramps, M, roomMats:(roomMats||[]).slice() };
  }
  // a colour -> { r, i } index over a mats table, the palette's own first (the painter's edge and shade steps read it)
  function nlRindex(mats, base){ const rx=Object.assign({}, base);
    for(const k of Object.keys(mats)) mats[k].ramp.forEach((c,i)=>{ if(!rx[c]) rx[c]={ r:mats[k].ramp, i }; });
    return rx; }

  const LOA=18, BEAM=6, DWL=0.8, DECK=1.68, X=BEAM/2, Y=LOA/2;
  const RIG_FILE='deckBargeIsoRig.js', EXPORT_SYMBOL='DeckBargeIso', HULL_ID='deck_barge';
  const HULL_LABEL='Harbour deck barge';
  const tow={ bowBridle:{x:0,y:8.72,z:2}, sternEye:{x:0,y:-8.72,z:2} };
  const NAV={port:{x:-X,y:6.25,z:1.96},star:{x:X,y:6.25,z:1.96},stern:{x:0,y:-8.9,z:2.36}};
  const cleats=[], tyres=[];
  // Chine, boot topping and plate. The bow rake runs further back than the stern.
  const section=z=>{ const r=Math.max(0,1-z/1.48), a=-Y+r*1.3, b=Y-r*2;
    return [[-X+.48,a,z],[X-.48,a,z],[X,a+.48,z],[X,b-.48,z],
            [X-.48,b,z],[-X+.48,b,z],[-X,b-.48,z],[-X,a+.48,z]]; };
  TAG('hull','shell');
  fo(section(0),'boot',0,0,[0,0,-1]);
  for(const [lo,hi,mat] of [[0,DWL+.08,'boot'],[DWL+.08,1.48,'hull'],[1.48,DECK,'cove']]){
    const a=section(lo), b=section(hi);
    for(let i=0;i<a.length;i++){
      const j=(i+1)%a.length;
      fo([a[i],a[j],b[j],b[i]],mat,0,0,[a[j][1]-a[i][1],a[i][0]-a[j][0],0]);
    }
  }
  TAG('main_deck','floor');
  fo(section(DECK-.012),'iron',0,0,[0,0,1]);
  // Replaceable oak wearing strips, staggered butt joints and a perimeter of steel.
  for(let i=0;i<16;i++){
    const x=(i-7.5)*.32, split=-4+(i*3%7);
    for(const [a,b] of [[-7.8,split],[split,split+5],[split+5,7.8]]){
      // Closed seams. Subpixel gaps alias into rows of pinholes on the diagonal.
      const tone=[-.15,-.85,.3,-1.25,-.55][(i*7+Math.round(a)+10)%5];
      pZ(F,1,DECK,x-.16,x+.16,a,b,'deck',tone,0);
      pZ(F,1,DECK+.005,x-.16,x+.16,a,a+.046,'deck',tone-1.6,0);
      if((i+Math.round(a))%3===0){
        const start=a+.18;
        pZ(F,1,DECK+.006,x-.09,x-.04,start,start+.65,'deck',tone-1,0);
        pZ(F,1,DECK+.006,x+.03,x+.09,start+.2,start+.82,'deck',tone+.95,0);
      }
    }
  }
  TAG('main_deck','fit');
  for(const s of [-1,1]){
    boxF([0,s*8.38,DECK-.02],[2.54,.58,.02],'hull',-.5);
    boxF([s*2.76,0,DECK-.02],[.24,8.52,.02],'hull',-.6);
    boxF([s*2.94,0,DECK+.07],[.06,8.5,.07],'cove',.3);
    boxF([s*3,0,1.47],[.095,8.44,.095],'iron',.4);
    boxF([0,s*Y,1.47],[2.52,.09,.095],'iron',.4);
    // A chipped sheer, drain streaks and pairs of recessed lash plates.
    for(const y of [-7,-4,-1,2,5,7]){
      boxF([s*2.72,y,DECK+.012],[.11,.18,.012],'iron',0);
      tubeF([s*2.72,y-.10,DECK+.05],[s*2.72,y+.10,DECK+.05],.035,'steel');
      pX(F,s,s*3.005,y-.07,y+.03,1.02+(y+7)%4*.06,1.43,'cove',-.5,0);
      boxF([s*2.94,y+.15,DECK+.143],[.05,.13,.004],'steel',-.7);
    }
    for(const end of [-1,1]){
      const x=s*2.17, y=end*7.9, id=(end>0?'bow':'quarter')+(s>0?'_star':'_port');
      bollard(x,y,DECK,.45);
      cleats.push({id,type:'bollard',pos:[x,y,q3(DECK+.45)]});
      const cx=s*2.68, cy=end*7.85;
      boxF([cx,cy,DECK+.1],[.07,.105,.1],'iron');
      tubeF([cx,cy-.31,DECK+.2],[cx,cy+.31,DECK+.2],.07,'steel');
      cleats.push({id:id+'_cleat',type:'cleat',pos:[cx,cy,q3(DECK+.2)]});
    }
    // Tyres hung on twin lashings. Outer tread stays visible end-on.
    for(const y of [-7.5,-3.75,0,3.75,7.5]){
      const z=1.23, x=s*3.29;
      tyres.push([x,y,z]);
      const P=(r,k,d=0)=>[x-s*d,y+r*Math.cos(k*Math.PI/6),z+r*Math.sin(k*Math.PI/6)];
      for(let k=0;k<12;k++){
        fo([P(.21,k),P(.44,k),P(.44,k+1),P(.21,k+1)],'tyre',k<6?.4:-.7,0,[s,0,0]);
        fo([P(.44,k),P(.44,k,.18),P(.44,k+1,.18),P(.44,k+1)],'iron',0,0,[0,Math.cos((k+.5)*Math.PI/6),Math.sin((k+.5)*Math.PI/6)]);
      }
      for(const dy of [-.15,.15]) tubeF([x,y+dy,z+.31],[s*2.92,y+dy,DECK+.14],.035,'rope',.4);
    }
    // Flush inspection lids outside the load bay. Inset dogs on either side.
    for(const side of [-1,1]){
      const x=side*1.26, y=s*7;
      boxF([x,y,DECK+.012],[.47,.43,.012],'iron');
      boxF([x,y,DECK+.026],[.41,.38,.012],'hull',-.8);
      for(const k of [-1,1]) boxF([x+k*.33,y,DECK+.05],[.042,.11,.012],'steel',-.6);
    }
    // Forged towing eyes on doubler plates, one at each end.
    const p=s>0?tow.bowBridle:tow.sternEye;
    boxF([0,p.y,DECK+.045],[.47,.22,.045],'buff');
    for(const k of [-1,1]) boxF([k*.21,p.y,1.9],[.075,.105,.18],'iron',.4);
    cylF([-.34,p.y,p.z],[.34,p.y,p.z],.075,8,'steel',.2,0,1);
    // Side screens attached directly to the coaming.
    const light=s<0?NAV.port:NAV.star;
    boxF([s*2.91,light.y,1.87],[.09,.25,.19],'iron',.3);
    boxF([s*2.98,light.y,light.z],[.025,.135,.065],s<0?'safe':'hull',1);
  }
  const stern=NAV.stern;
  boxF([0,stern.y,2],[.08,.08,.34],'steel');
  boxF([0,stern.y,stern.z],[.15,.1,.12],'iron');
  boxF([0,stern.y-.1,stern.z],[.11,.02,.06],'cream',.5);
  TAG();

  function render(dir,opts){return _toRGBA(_paint(F,Object.assign({},norm(opts),{dir}),true));}
  function navMounts(dir,opts){
    const B=camBasis(Object.assign({},norm(opts),{dir})), out={};
    for(const id of Object.keys(NAV)){
      const p=NAV[id], v=projVert(p.x,p.y,p.z,B);
      out[id]={x:v.sx,y:v.sy};
    }
    return out;
  }
  function matsFor(id){
    const p=palette(typeof id==='object'?id:{scheme:id});
    return nlMatsTable(p.id,p.mats,[]);
  }
  const names={rig:RIG_FILE,exportSymbol:EXPORT_SYMBOL,hull:HULL_ID,units:'metres',frame:NL_FRAME};
  function geometry(){
    return {...names,schema:'hidden-harbours/hull-geometry@1',ids:LV,roles:RO,ghostRoles:GHOST_ROLES,dwlZ:DWL,
      levels:[{id:'main_deck',deck:'deck',sole:DECK,ceil:null,kind:'open',soleZ:DECK,ceilingZ:null,ceiling:{kind:'open',lid:null}}],
      cutaway:{gate:{deck:[]},ghost:{deck:[]},shows:{deck:null}},states:{},parts:[]};
  }
  function fitCheck(){return {tol:.01,faces:0,outside:0,worst:0,note:'Open cargo deck without rooms'};}
  const cell={W,H,pivot:{x:cx,y:cy},PX,defaultElev:DEFAULT_ELEV};
  function walk(){
    const stations={bow:{x:0,y:7.1,z:DECK},stern:{x:0,y:-7.1,z:DECK},watch:{x:2.22,y:0,z:DECK}};
    const cargo={poly:nlRect(-1.8,-6,1.8,6),z:DECK};
    const R=NL_WALK.radius, half=q3(X-.32-R);
    return {...names,schema:'hidden-harbours/hull-walk@1',label:HULL_LABEL,kind:'open',
      loa_m:LOA,loh_m:LOA,beam_m:BEAM,DWL,cockpitZ:DECK,
      cell:{W,H,pivot:cell.pivot,pxPerM:PX,defaultElev:DEFAULT_ELEV,order:['N','NE','E','SE','S','SW','W','NW']},
      tags:{lv:LV,ro:RO,ghostRoles:GHOST_ROLES},
      walk:{...NL_WALK,rule:NL_RULE,spawn:{x:stations.watch.x,y:0,area:'cargo_deck'},
        areas:[{id:'cargo_deck',cut:'deck',z:DECK,poly:nlRect(-half,-7.2,half,7.2),holes:[]}]},
      house:null,anchors:{tow,nav:NAV,stations,cargo,berths:[],fenders:{tyres}},
      footprint:{collision:section(DECK).map(p=>p.slice(0,2)),berth:nlRect(-3.29,-9.09,3.29,9.09)},
      interact:Object.entries(tow).map(([id,at])=>({id,action:'tow',label:id==='bowBridle'?'Bow bridle':'Stern eye',
        prompt:'Make fast',at,reach:at.y>0?stations.bow:stations.stern,area:'cargo_deck'})),
      cleats,washboards:[],_excluded:[
        {id:'washboards',of:'washboards',reason:'No raised side decks. Both ways round the load are on the deck plane.'},
        {id:'helm',of:'station',reason:'Towed only. No helm, oars or machinery.'},
        {id:'deck_edge',of:'climb',kind:'ladder',z:DECK,waitsOn:['ladderOn'],reason:'No fixed swim ladder.'}],
      rock:ROCK,qa:{fitCheck:fitCheck()}};
  }
  const barge={walk,DIRS:8,...cell,cell,id:HULL_ID,label:HULL_LABEL,kind:'open',faceList:()=>F,partFaces:()=>[],
    interiorFaces:()=>[],doorFaces:()=>[],geometry,matsFor,fitCheck,render,renderCut:(dir,key,o)=>render(dir,o),
    GAIN,BIAS,LN,BAYER,KEY,schemeIds:Object.keys(SCHEMES),defaultScheme:DEFAULT_SCHEME,DWL,cockpitZ:DECK,loa:LOA,navMounts};
  const HULLS={[HULL_ID]:barge};
  root.DeckBargeIso={...barge,KEYLINE_DEFAULT,ROCK,rockMotion,F,MATS:palette().mats,
    palette,SCHEMES,SLOTS,LV,RO,GHOST_ROLES,HULLS,hullIds:[HULL_ID],defaultHull:HULL_ID,byId:id=>HULLS[id]||null};
})(typeof window !== 'undefined' ? window : globalThis);
