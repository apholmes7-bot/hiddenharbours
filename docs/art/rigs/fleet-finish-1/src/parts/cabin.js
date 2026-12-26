  // ==== A CABIN WORKBOAT (src/parts/cabin.js): the Cape boat and the eighteen lobster boats are drawn by this one text ====
  // V carries the boat: her offsets and today's numbers, her house, her windows, her gear. Every point the game uses
  // is worked out from the same numbers as before; what is new is how she is planked, fitted and furnished.
  const LIN = 0.05;                                      // the thickness of the house's lining
  const LIT = { port: '#ff6a52', star: '#57f0a0', white: '#fff2c8', cabin: '#ffdc93' };   // a lamp's lens, burning
  const WHEEL_GEO = { rad: 0.19, rimIn: 0.13, rake: -20, seg: 12, hubR: 0.05 };           // the fleet's wheel for a man in his chair
  function cabinBoat(V, painter, tables){
    const { L, TH, DECK, DWL } = V, HALF = L/2, pen = penOf(), F = pen.F, RF = [], WF = [], R = WALK.radius;
    const NSEG = 40, M = V.mat;
    // ---- the hull's shape: today's offsets, faired; the sides rounded at the bilge aft and hollowed at the bow ----
    const T = V.T, wsMax = Math.max.apply(null, T.map((t) => t[0]));
    function fair(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, a=T[Math.max(0,i-1)], b=T[i], c=T[i+1], d=T[Math.min(8,i+2)];
      const cr=(k)=>0.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t);
      return { ws: Math.min(wsMax, cr(0)), wb: Math.min(cr(0)-0.01, cr(1)), dep: cr(2), kz: Math.max(0, cr(3)), y: -HALF+u*L }; }
    const full = (u) => { const t = clamp01((u-0.45)/0.5), s = t*t*(3-2*t); return lerp(0.60, 1.22, s); };
    const fracOf = (st,z) => clamp01((z-st.kz)/st.dep);
    const halfU = (u,z) => { const st=fair(u); return st.wb+(st.ws-st.wb)*Math.pow(fracOf(st,z), full(u)); };
    const skin = (side,u,z,inset) => { const st=fair(u), f=fracOf(st,z); return [ side*Math.max(0, halfU(u,z)-(inset||0)), st.y+V.bowRake(u,f), z ]; };
    const sheerU = (u) => { const st=fair(u); return st.kz+st.dep; };
    // the same by where along her length (y) at a height: the raked bow moves a station
    const uAt = (y,f) => { let u=(y+HALF)/L; for(let k=0;k<6;k++) u=(y-V.bowRake(clamp01(u), f==null?1:f)+HALF)/L; return clamp01(u); };
    const sheer = (y) => sheerU(uAt(y));
    const half = (y,z) => { let u=(y+HALF)/L; for(let k=0;k<6;k++) u=clamp01((y-V.bowRake(u, fracOf(fair(u),z))+HALF)/L); return halfU(u,z); };
    const fdZ = (y) => sheer(y)-V.fdDrop, wbZ = (y) => sheer(y)-0.02;
    const { HYaft, yFront, HX, HXat, HZ1, ROOFZ, win, door } = V;
    let FD0 = V.FYb; for(let k=0;k<20;k++) FD0 = yFront(fdZ(FD0));                  // where the foredeck meets the house front
    const washIn = V.washIn, CEIL = HZ1-0.02, YSTERN = -HALF+TH;
    const yTip = V.yTip, rowsOf = (a,b,n) => { const o=[]; for(let i=0;i<=n;i++) o.push(lerp(a,b,i/n)); return o; };

    // ---- the paint and the planks up her side, by height: [top of the band, material, bias] from the keel up ----
    function bandsAt(u){ const st=fair(u), zs=st.kz+st.dep, zb=Math.max(st.kz+0.02, Math.min(DWL+0.09, zs-0.5)), out=[];
      let z=st.kz; const to=(z1,mat,b)=>{ out.push([z, Math.max(z,z1), mat, b]); z=Math.max(z,z1); };
      to(lerp(st.kz,zb,0.35),'boot',-0.3); to(zb,'boot',-0.1); to(zb+V.lineH, V.lineH>0?M.cove:'hull', 0.2+(V.hullTone||0));
      const c0=zs-V.cove[0], c1=zs-V.cove[1], z0=z, n=V.seams;
      for(let k=1;k<=n;k++){ const q=lerp(z0,c0,k/(n+1)); to(q-0.027,'hull',V.hullTone||0); to(q+0.027,'hull',(V.hullTone||0)-0.98); }
      to(c0,'hull',V.hullTone||0); to(c1,M.cove,0.3); to(zs,'hull',0.2+(V.hullTone||0)); return out; }

    (function hull(){
      for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, A=bandsAt(u0), B=bandsAt(u1);
        for(const side of [-1,1]){ const out=[side,0.15,-0.1];
          pen.at('hull','shell');
          for(let k=0;k<A.length;k++){ if(A[k][1]-A[k][0]<1e-6 && B[k][1]-B[k][0]<1e-6) continue;
            pen.face([skin(side,u0,A[k][0]),skin(side,u1,B[k][0]),skin(side,u1,B[k][1]),skin(side,u0,A[k][1])],A[k][2],A[k][3],0,out); }
          // the rub rail: a bar bolted along the sheer strake
          pen.at('hull','trim');
          const s0=sheerU(u0), s1=sheerU(u1), G=(u,z)=>{ const p=skin(side,u,z); return [p[0]+side*0.045,p[1],p[2]]; };
          pen.face([G(u0,s0-0.10),G(u1,s1-0.10),G(u1,s1),G(u0,s0)],M.rail,V.railTone,0,out);
          pen.face([skin(side,u0,s0-0.10),skin(side,u1,s1-0.10),G(u1,s1-0.10),G(u0,s0-0.10)],M.rail,V.railTone-1.5,0,[0,0,-1]);
          // the covering board and, on it, the toe rail
          const cb=(u,a,z)=>{ const p=skin(side,u,sheerU(u)); return [p[0]+side*a,p[1],p[2]+z]; };
          const w0=Math.min(0.24,halfU(u0,s0)), w1=Math.min(0.24,halfU(u1,s1));
          pen.face([cb(u0,0.045,0),cb(u1,0.045,0),cb(u1,-w1,0),cb(u0,-w0,0)],M.cap,V.capTone,0.012,[0,0,1]);
          const t0=Math.min(0.08,halfU(u0,s0)), t1=Math.min(0.08,halfU(u1,s1)), h=0.055;
          pen.face([cb(u0,0.046,h),cb(u1,0.046,h),cb(u1,-t1+0.02,h),cb(u0,-t0+0.02,h)],M.rail,V.railTone+0.9,0.014,[0,0,1]);
          pen.face([cb(u0,0.046,0),cb(u1,0.046,0),cb(u1,0.046,h),cb(u0,0.046,h)],M.rail,V.railTone+0.3,0.014,out);
          pen.face([cb(u0,-t0+0.02,0),cb(u1,-t1+0.02,0),cb(u1,-t1+0.02,h),cb(u0,-t0+0.02,h)],M.rail,V.railTone-0.6,0.014,[-side,0,0.1]);
          // the washboard inboard of it, with its coaming, and the bulwark's lining under it, the cockpit's length
          const y0=fair(u0).y, y1=fair(u1).y;
          if(y0<FD0){ const ya=y0, yb=Math.min(y1,FD0+0.10), W=(y)=>[side*(y>HYaft-1e-6?Math.min(washIn(y),HX-0.06):washIn(y)),y,wbZ(y)], O=(y)=>[side*(half(y,sheer(y))-0.05),y,wbZ(y)];
            pen.at('hull','floor'); for(const [a,b] of (ya<HYaft&&yb>HYaft?[[ya,HYaft],[HYaft,yb]]:[[ya,yb]])) pen.face([W((a+1e-7)),O(a),O(b),W(b)],M.wash,V.washTone,0,[0,0,1]);
            if(ya<HYaft){ const yc=Math.min(yb,HYaft), lip=(y,d)=>[side*washIn(y),y,wbZ(y)-d];
              pen.at('hull','trim'); pen.face([lip(ya,0),lip(yc,0),lip(yc,0.13),lip(ya,0.13)],'cream',-0.7,0,[-side,0,0.15]); }
            if(ya<HYaft+0.1){ const yc=Math.min(y1,HYaft+0.1), I=(y,z)=>[side*(half(y,z)-TH),Math.max(y,YSTERN),z], zt=(y)=>sheer(y)-0.05, zm=(y)=>lerp(DECK,zt(y),0.5);
              pen.at('hull','lining');
              pen.face([I(ya,DECK),I(yc,DECK),I(yc,zm(yc)),I(ya,zm(ya))],'cream',-1.6,0,[-side,0,0.15]);
              pen.face([I(ya,zm(ya)),I(yc,zm(yc)),I(yc,zt(yc)),I(ya,zt(ya))],'cream',-1.6,0,[-side,0,0.15]); } } }
        pen.at('hull','shell'); pen.face([skin(-1,u0,A[0][0]),skin(-1,u1,B[0][0]),skin(1,u1,B[0][0]),skin(1,u0,A[0][0])],'boot',-1.0,0,[0,0,-1]);
      }
      // the transom, its planks carried across, the taffrail and the inside of it
      pen.at('hull','shell');
      for(const [z0,z1,mat,b] of bandsAt(0)) if(z1-z0>1e-6) pen.face([skin(-1,0,z0),skin(1,0,z0),skin(1,0,z1),skin(-1,0,z1)],mat,b-0.3,0.004,[0,-1,0]);
      { const zs=sheerU(0), w=halfU(0,zs), y=-HALF; pen.at('hull','trim');
        pen.span(-w-0.045,w+0.045,y-0.045,y,zs-0.10,zs,M.rail,V.railTone,0);
        pen.face([[-w,y-0.045,zs],[w,y-0.045,zs],[w,y+0.24,zs],[-w,y+0.24,zs]],M.cap,V.capTone,0.013,[0,0,1]);
        pen.span(-w-0.02,w+0.02,y-0.046,y+0.06,zs,zs+0.055,M.rail,V.railTone+0.7,0.014);
        pen.face([[-w+0.1,y+0.24,zs],[w-0.1,y+0.24,zs],[w-0.1,y+0.24,zs-0.13],[-w+0.1,y+0.24,zs-0.13]],'cream',-0.7,0,[0,1,0.15]);
        pen.at('hull','lining'); const a=halfU(0,DECK)-TH, b=halfU(0,zs-0.05)-TH;
        pen.face([[-a,YSTERN,DECK],[a,YSTERN,DECK],[b,YSTERN,zs-0.05],[-b,YSTERN,zs-0.05]],'cream',-0.9,0,[0,1,0.15]); }
      // the stem
      pen.at('hull','shell');
      for(const [z0,z1,mat,b] of bandsAt(1)) if(z1-z0>1e-6) pen.face([skin(-1,1,z0),skin(1,1,z0),skin(1,1,z1),skin(-1,1,z1)],mat,b,0.004,[0,1,-0.2]);
      pen.at('hull','trim');
      { const zs=sheerU(1), p=skin(1,1,zs), y=p[1]; pen.span(-p[0]-0.045,p[0]+0.045,y-0.10,y+0.03,zs-0.10,zs+0.055,M.rail,V.railTone+0.5,0.014); }
      // freeing ports at the deck's edge
      for(const side of [-1,1]) for(const f of [0.12,0.40,0.68]){ const y=lerp(-HALF,HYaft,f), P=(yy,z)=>{ const p=[side*(half(yy,z)+0.005),yy,z]; return p; };
        pen.face([P(y,DECK+0.02),P(y+0.34,DECK+0.02),P(y+0.34,DECK+0.13),P(y,DECK+0.13)],'iron',-3,0.02,[side,0,0]); }
    })();

    const flat = (y,z) => half(y,z)-TH+0.004;       // a deck's half-width: out to the lining
    (function decks(){
      // the working deck: one level floor, transom to the house (and on under it)
      const ys=rowsOf(YSTERN, V.FYb-0.02, 30);
      pen.at('main_deck','floor');
      for(let i=0;i<30;i++){ const a=flat(ys[i],DECK), b=flat(ys[i+1],DECK); pen.face([[-a,ys[i],DECK],[a,ys[i],DECK],[b,ys[i+1],DECK],[-b,ys[i+1],DECK]],M.margin,V.marginTone,0,[0,0,1]); }
      const line=(x,ya,yb,z,mat,b)=>pen.face([[x-0.016,ya,z],[x+0.016,ya,z],[x+0.016,yb,z],[x-0.016,yb,z]],mat,b,0.012,[0,0,1]);
      const y1=HYaft-0.02;
      if(V.solePlanks){ for(let x=-1.68;x<1.7;x+=0.21){ let a=null,b=null; for(let y=YSTERN+0.02;y<y1;y+=0.05) if(flat(y,DECK)>Math.abs(x)+0.05){ if(a==null) a=y; b=y; } if(a!=null&&b-a>0.4) line(x,a,b,DECK+0.004,M.sole,V.soleTone-1.15); } }
      else { const m=0.20*V.bK, g=rowsOf(YSTERN+0.28*V.lK, HYaft-0.16, 14);
        for(let i=0;i<14;i++){ const a=flat(g[i],DECK)-m, b=flat(g[i+1],DECK)-m; pen.face([[-a,g[i],DECK+0.004],[a,g[i],DECK+0.004],[b,g[i+1],DECK+0.004],[-b,g[i+1],DECK+0.004]],M.sole,V.soleTone,0.01,[0,0,1]); } }
      // hatches: a coaming about each, the lid in it, a ring to lift it by
      for(const h of V.hatches){ pen.at('main_deck','fit'); const {x,y,w,l,z}=h, hh=z||0.035;
        pen.block([x,y,DECK+hh/2],[w,l,hh/2],M.hatch,V.solePlanks?-2.1:-0.5,0); const e=0.06;
        pen.face([[x-w+e,y-l+e,DECK+hh],[x+w-e,y-l+e,DECK+hh],[x+w-e,y+l-e,DECK+hh],[x-w+e,y+l-e,DECK+hh]],M.lid,V.lidTone,0.01,[0,0,1]);
        for(const [a,b,c,d] of [[x-w+e-0.018,x-w+e+0.018,y-l+e,y+l-e],[x+w-e-0.018,x+w-e+0.018,y-l+e,y+l-e],[x-w+e,x+w-e,y-l+e-0.018,y-l+e+0.018],[x-w+e,x+w-e,y+l-e-0.018,y+l-e+0.018]]) pen.face([[a,c,DECK+hh+0.003],[b,c,DECK+hh+0.003],[b,d,DECK+hh+0.003],[a,d,DECK+hh+0.003]],M.hatch,V.solePlanks?-4.6:-2.2,0.014,[0,0,1]);   // the gap round the lid: it holds when the paint has gone
        if(w>0.4){ line(x,y-l+e,y+l-e,DECK+hh+0.003,M.lid,V.lidTone-1.6); }
        pen.block([x+(w>0.4?0.16:0),y-l+0.16,DECK+hh+0.015],[0.07,0.03,0.015],'iron',1.0,0.02); }
      // the foredeck, following the sheer
      const fr=rowsOf(FD0-0.05, yTip, 16), fh=(y)=>Math.max(0.02, half(y,sheer(y))-0.05);
      pen.at('foredeck','floor');
      for(let i=0;i<16;i++){ const a=fh(fr[i]), b=fh(fr[i+1]), za=fdZ(fr[i]), zb=fdZ(fr[i+1]);
        pen.face([[-a,fr[i],za],[a,fr[i],za],[b,fr[i+1],zb],[-b,fr[i+1],zb]],M.fore,V.foreTone,0,[0,0,1]);
        if(M.nonskid && a>0.42 && i>0){ const c=a-0.24, d=Math.max(0.04,b-0.24); pen.face([[-c,fr[i],za+0.003],[c,fr[i],za+0.003],[d,fr[i+1],zb+0.003],[-d,fr[i+1],zb+0.003]],M.nonskid,-0.2,0.01,[0,0,1]); } }
      if(V.solePlanks) for(let x=-1.47;x<1.5;x+=0.21) for(let i=0;i<16;i++){ if(fh(fr[i+1])<Math.abs(x)+0.06) break;
        pen.face([[x-0.016,fr[i],fdZ(fr[i])+0.004],[x+0.016,fr[i],fdZ(fr[i])+0.004],[x+0.016,fr[i+1],fdZ(fr[i+1])+0.004],[x-0.016,fr[i+1],fdZ(fr[i+1])+0.004]],M.fore,V.foreTone-1.15,0.012,[0,0,1]); }
      // the bulkhead under the foredeck's after edge
      pen.at('main_deck','wall'); { const y=FD0-0.06, a=flat(y,DECK), b=flat(y,fdZ(y)); pen.face([[-a,y,DECK],[a,y,DECK],[b,y,fdZ(y)-0.03],[-b,y,fdZ(y)-0.03]],'cream',-1.6,0,[0,-1,0]); }
      // the short bulkheads that close the space beside the house, under the washboards
      for(const side of [-1,1]){ const y=HYaft, z1=wbZ(y)-0.01, i0=Math.min(HX,flat(y,DECK)); pen.face([[side*(i0-0.02),y,DECK],[side*flat(y,DECK),y,DECK],[side*flat(y,z1),y,z1],[side*(HX-0.02),y,z1]],'cream',-1.0,0,[0,-1,0]); }
      // on the foredeck: the post, the hatch to the store, the anchor in its chocks, a mooring coil
      pen.at('foredeck','fit');
      const B=V.P.bow, zp=fdZ(B[1]);
      pen.span(-0.055,0.055,B[1]-0.055,B[1]+0.055,zp,B[2]+0.13,'iron',1.0,0); pen.span(-0.17,0.17,B[1]-0.03,B[1]+0.03,B[2]+0.01,B[2]+0.065,'iron',1.4,0);
      { const ya=FD0+0.32*V.lK+0.10, l=0.24, w=Math.min(0.28,fh(ya+2*l)-0.25), y=ya+l, z=fdZ(ya+2*l)+0.05;
        if(w>0.12){ V.foreHatch=[0,y,z]; pen.span(-w,w,ya,ya+2*l,fdZ(ya)-0.02,z,M.hatch,V.solePlanks?-2.1:-0.4,0); pen.face([[-w+0.05,ya+0.05,z],[w-0.05,ya+0.05,z],[w-0.05,ya+2*l-0.05,z],[-w+0.05,ya+2*l-0.05,z]],M.lid,V.lidTone,0.01,[0,0,1]); }
        const ax=Math.min(0.62,fh(y)-0.2); if(ax>0.3){ const za=fdZ(y+0.3)+0.04; pen.bar([ax,y-0.32,za],[ax,y+0.36,za+0.05],0.04,'iron',1.2,0); pen.bar([ax-0.17,y-0.28,za+0.02],[ax+0.17,y-0.28,za+0.02],0.04,'iron',1.2,0);
          pen.ring([-ax,y,fdZ(y+0.12)+0.045],[1,0,0],[0,0.999,0.03],0.06,0.17,8,'rope',0.4,0.02,[0,0,1]); } }
      // the stern cleats, each on its pad
      pen.at('hull','fit');
      for(const c of V.P.stern){ pen.block([c[0],c[1],c[2]-0.02],[0.035,0.05,0.03],'iron',0.6,0.02); pen.block([c[0],c[1],c[2]+0.025],[0.035,0.13,0.02],'iron',1.6,0.02); }
      // the way up to the washboard: two wooden treads in the port forward corner of the deck
      const yb=HYaft-0.05, ya=yb-0.56, ym=(ya+yb)/2, wi=Math.min(washIn(ya),washIn(HYaft-0.06)), top=wbZ(ym), rise=(top-DECK)/3;
      V.steps={ ya, yb, ym, wi, top, rise };
      pen.at('main_deck','floor');
      pen.span(-wi-0.01,-(wi-0.26),ya,yb,DECK,DECK+2*rise,M.step,V.stepTone,0); pen.span(-(wi-0.26),-(wi-0.52),ya,yb,DECK,DECK+rise,M.step,V.stepTone,0);
      for(const [x,z] of [[-(wi-0.26),DECK+2*rise],[-(wi-0.52),DECK+rise]]) pen.face([[x-0.05,ya,z],[x,ya,z],[x,yb,z],[x-0.05,yb,z]],'iron',0.4,0.003,[0,0,1]);
    })();

    // ---- the house: her sides, the screen, the after wall about a real doorway, the glass, the roof ----
    const frontAt = (x,z,pr) => { const nz=(yFront(z+0.01)-yFront(z))/0.01, m=Math.hypot(1,nz); return [x, yFront(z)+(pr||0)/m, z-(pr||0)*nz/m]; };
    const pane = (P, n, a0,a1,z0,z1) => { const e=0.045;      // a light: the dark trim, the glass in it
      pen.face([P(a0-e,z0-e,0.012),P(a1+e,z0-e,0.012),P(a1+e,z1+e,0.012),P(a0-e,z1+e,0.012)],'iron',0.2,0.01,n);
      pen.face([P(a0,z0,0.018),P(a1,z0,0.018),P(a1,z1,0.018),P(a0,z1,0.018)],'glas',0.7,0.02,n);
    };
    (function house(){
      const lowS=(y)=>wbZ(y)-0.10, zT=HZ1, nY=V.noseY, HXf=V.HXf;
      pen.at('house','wall');
      for(const side of [-1,1]){ const x=side*HX, n=[side,0,0], P=(y,z,pr)=>[side*(HXat(y)+pr),y,z];
        const yn=nY==null?null:nY;
        if(yn==null){ const zb=lowS(HYaft), zf=lowS(FD0); pen.face([[x,HYaft,zb],[x,yFront(zf),zf],[x,yFront(zT),zT],[x,HYaft,zT]],'cream',0,0,n); }
        else { pen.face([[x,HYaft,lowS(HYaft)],[x,yn,lowS(yn)],[x,yn,zT],[x,HYaft,zT]],'cream',0,0,n);
          const zf=lowS(FD0); pen.face([[x,yn,lowS(yn)],[side*HXf,yFront(zf),zf],[side*HXf,yFront(zT),zT],[x,yn,zT]],'cream',0,0,[side,0.2,0]); }
        for(const w of win.side) pane(P,n,w.y0,w.y1,win.sill,win.head);
        const ye=yn==null?yFront(win.sill-0.13):yn;           // the belt moulding under the glass, and the hand rail over it
        pen.face([P(HYaft,win.sill-0.15,0.01),P(ye,win.sill-0.15,0.01),P(ye,win.sill-0.115,0.01),P(HYaft,win.sill-0.115,0.01)],'cream',-1.3,0.01,n);
        const zr=lerp(win.head+0.045,zT,0.55), yr=(yn==null?yFront(zr)-0.2:yn-0.05); pen.at('house','fit');
        pen.bar([side*(HX+0.06),HYaft+0.10,zr],[side*(HX+0.06),yr,zr],0.02,M.hand,V.handTone,0.01); pen.at('house','wall'); }
      const n=[0,1,-0.1], zf=lowS(FD0), fx=V.HXf;
      pen.face([[-fx,yFront(zf),zf],[fx,yFront(zf),zf],[fx,yFront(zT),zT],[-fx,yFront(zT),zT]],'cream',0.1,0,n);
      for(const [a,b] of win.front.panes) pane((x,z,pr)=>frontAt(x,z,pr),n,a,b,win.front.z0,win.front.z1);
      { const z=win.front.z0-0.115, P=(x,q)=>frontAt(x,q,0.01); if(z-0.04>fdZ(FD0)) pen.face([P(-fx,z-0.035),P(fx,z-0.035),P(fx,z),P(-fx,z)],'cream',-1.3,0.01,n); }
      const y=HYaft, na=[0,-1,0], D=door, A=(x,z,pr)=>[x,y-pr,z];
      const wall=(x0,x1,z0,z1)=>pen.face([[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1]],'cream',0,0,na);
      const dk=Math.min(HX,flat(HYaft,DECK));                 // under the washboard the wall stops at the bulwark
      const lowW=(x0,x1)=>pen.face([[x0,y,DECK],[x1,y,DECK],[x1<0?x1:HX,y,lowS(y)],[x1<0?-HX:x1<HX?x1:x0,y,lowS(y)]],'cream',0,0,na);
      pen.face([[-dk,y,DECK],[D.x0,y,DECK],[D.x0,y,lowS(y)],[-HX,y,lowS(y)]],'cream',0,0,na); wall(-HX,D.x0,lowS(y),zT);
      pen.face([[D.x1,y,DECK],[dk,y,DECK],[HX,y,lowS(y)],[D.x1,y,lowS(y)]],'cream',0,0,na); wall(D.x1,HX,lowS(y),zT);
      wall(D.x0,D.x1,D.z1,zT);
      pen.face([[D.x0,y+0.30,DECK],[D.x1,y+0.30,DECK],[D.x1,y+0.30,D.z1],[D.x0,y+0.30,D.z1]],'iron',-3,0,na);   // the dark of the room through the doorway
      pane((x,z,pr)=>A(x,z,pr),na,win.aft.x0,win.aft.x1,win.aft.z0,win.aft.z1);
      pen.at('house','fit');                                  // the door's casing and its sill
      for(const x of [D.x0-0.03,D.x1+0.03]) pen.span(x-0.028,x+0.028,y-0.03,y,DECK,D.z1+0.05,M.casing,V.casingTone,0.01);
      pen.span(D.x0-0.058,D.x1+0.058,y-0.03,y,D.z1,D.z1+0.055,M.casing,V.casingTone,0.01);
      pen.span(D.x0,D.x1,y-0.05,y+0.02,DECK,DECK+0.03,'iron',1.2,0.01);
      // the roof
      const Q=V.roof; pen.at('top','roof');
      if(Q.cove){ pen.span(-Q.hx-0.02,Q.hx+0.02,Q.y0-0.02,Q.y1+0.02,ROOFZ-0.004,ROOFZ+0.064,M.cove,0.3,0); pen.span(-Q.hx+0.03,Q.hx-0.03,Q.y0+0.03,Q.y1-0.03,ROOFZ+0.06,Q.top,'cream',0,0); }
      else pen.span(-Q.hx,Q.hx,Q.y0,Q.y1,Q.bot,Q.top,'cream',0,0);
      const e=0.15, w=0.032, zq=Q.top+0.002, X=Q.hx-e, Y0=Q.y0+e, Y1=Q.y1-e, ln=(a,b,c,d)=>pen.face([[a,b,zq],[c,b,zq],[c,d,zq],[a,d,zq]],'cream',-1.1,0.01,[0,0,1]);   // the moulded edge of the roof
      ln(-X,Y0,X,Y0+w); ln(-X,Y1-w,X,Y1); ln(-X,Y0,-X+w,Y1); ln(X-w,Y0,X,Y1);
      if(V.extAft!=null){ const yr=Q.y0+0.42*V.lK; ln(-X,yr,X,yr+w);        // where the hard top begins, and the grab bar under its lip
        pen.at('top','fit'); pen.bar([-(Q.hx-0.12),Q.y0+0.10*V.lK,ROOFZ-0.06],[(Q.hx-0.12),Q.y0+0.10*V.lK,ROOFZ-0.06],0.03,'steel',0.6,0);
        for(const s of [-1,1]) pen.bar([s*(HX-0.05),HYaft-0.02,ROOFZ-0.42],[s*(HX-0.02),HYaft-0.55*V.lK,ROOFZ-0.03],0.035,'cream',0.6,0); }  // the brackets that carry it
    })();

    // ---- her lamps, every one bolted to something ----
    const LAMPS = [];
    const lens=(id,kind,pos,mount,draw)=>{ LAMPS.push({ id, kind, pos, mount }); draw(pos); };
    (function lamps(){
      const N=V.P.nav, E=0.04;
      for(const side of [-1,1]){ const nm=side<0?'port':'star', mat=side<0?'safe':'grn';
        lens(nm,'sidelight',[side*Math.abs(N.port[0]),N.port[1],N.port[2]],'a dark hood on a wooden chock bolted to the covering board',(p)=>{
          const zc=sheer(p[1]), c=(dx,dy,dz,hx,hy,hz,m,b)=>pen.block([p[0]+side*dx,p[1]+dy,p[2]+dz],[hx,hy,hz],m,b,0.02);
          pen.at('hull','fit'); pen.span(p[0]-0.05,p[0]+0.05,p[1]-0.09,p[1]+0.09,zc-0.02,p[2]-0.045,M.step,0.2,0.02);
          c(-0.055,-0.01,0.015,0.02,0.10,0.065,'iron',0.3); c(-0.01,-0.09,0.015,0.055,0.02,0.065,'iron',0.3); c(0,0,0.075,0.06,0.10,0.016,'iron',1.4);
          pen.block([p[0],p[1],p[2]],[0.045,0.07,0.055],mat,0.9,0.03,{lit:LIT[nm],lamp:nm}); }); }
      lens('stern','stern',N.stern,'a short post stepped on the taffrail',(p)=>{ const zc=sheerU(0); pen.at('hull','fit');
        pen.span(-0.03,0.03,p[1]-0.03,p[1]+0.03,zc,p[2]-0.04,'iron',0.8,0.02); pen.block([0,p[1],p[2]],[0.05,0.05,0.045],'steel',2,0.03,{lit:LIT.white,lamp:'stern'}); pen.block([0,p[1],p[2]+0.06],[0.06,0.06,0.018],'iron',1.4,0.03); });
      lens('mast','masthead',N.mast,V.mastMount,(p)=>{ pen.at('rigging','rig');
        pen.block([p[0],p[1],p[2]-0.065],[0.06,0.06,0.02],'iron',0.8,0.02); pen.block(p,[0.05,0.05,0.05],'steel',2,0.03,{lit:LIT.white,lamp:'mast'}); pen.block([p[0],p[1],p[2]+0.065],[0.06,0.06,0.018],'iron',1.4,0.03); });
      lens('search','searchlight',V.P.search,'a pedestal through the front of the roof',(p)=>{ pen.at('top','fit');
        pen.prism([0,p[1]-0.03,V.roof.top],[0,p[1]-0.03,p[2]-0.05],0.05,6,'iron',0.6,0); pen.prism([0,p[1]-0.14,p[2]+0.03],[0,p[1],p[2]+0.03],0.085,8,'steel',-0.4,0);
        pen.ring([0,p[1]+0.004,p[2]+0.03],[1,0,0],[0,0,1],0,0.07,8,'steel',3,0.02,[0,1,0],{lit:LIT.white,lamp:'search'}); });
      const ds=[0,V.roof.y0+0.11,V.roof.bot-0.075];
      lens('deck','deck',ds,'a flat back against the underside of the roof’s after edge',(p)=>{ pen.at('top','fit');
        pen.block([0,p[1],p[2]+0.045],[0.13,0.075,0.03],'iron',0.6,0); pen.block([0,p[1],p[2]],[0.10,0.055,0.02],'steel',2,0.01,{lit:LIT.white,lamp:'deck'}); });
    })();

    // ---- the working gear at the starboard rail: the hauler on its table ----
    (function hauler(){ const [hx,hy,hz]=V.P.hauler, z=hz-0.14, xo=washIn(hy)+0.10, len=V.potLen, x0=hx-0.15, ya=hy-0.16-len, yb=hy+0.18;
      V.potTable={ x0, x1:xo, ya, yb:hy-0.16, z:z+0.03 };
      pen.at('hull','fit');
      pen.span(x0,xo,ya,yb,z-0.03,z+0.03,'steel',-1.9,0.01);                                        // the table: a plate from the washboard inboard
      pen.span(x0,x0+0.035,ya,hy-0.16,z+0.03,z+0.075,'steel',-0.6,0.012); pen.span(x0,xo,ya,ya+0.035,z+0.03,z+0.075,'steel',-0.6,0.012);   // its lip
      for(const y of [ya+0.10,yb-0.10]) pen.bar([x0+0.06,y,z-0.03],[washIn(y)+0.06,y,z-0.42],0.03,'steel',0.4,0);   // the braces under it
      pen.span(hx+0.02,hx+0.16,hy-0.11,hy+0.11,z+0.03,z+0.25,'iron',0.6,0);                          // the hydraulic motor
      pen.prism([hx-0.05,hy,hz+0.02],[hx+0.03,hy,hz+0.02],0.17,10,'steel',0,0);                     // the two plates the line runs between
      pen.prism([hx-0.07,hy,hz+0.02],[hx-0.05,hy,hz+0.02],0.06,6,'iron',0.6,0);
      if(V.davit){ const px=hx+0.22, py=hy-0.02, up=z+0.92; pen.at('hull','fit'); /* the hauler's own arm stands on the deck table: it stays when the roof and the mast on it lift */
        pen.bar([px,py,z],[px,py,up],0.036,'steel',0.6,0); pen.bar([px,py,up],[px+0.46,py,up+0.10],0.034,'steel',0.6,0); pen.block([px+0.46,py,up-0.02],[0.045,0.06,0.08],'iron',1.0,0); }
    })();
    V.gear(pen, { half, sheer, fdZ, wbZ, HX, washIn });

    // ---- the door's leaf, hinged on the port jamb, swinging aft over the deck ----
    const HINGE_DEG = V.doorDeg;
    function doorFaces(t){ if(t && typeof t==='object') t=t.doorOpen!=null?t.doorOpen:t.door; t=clamp01(+t||0);
      const list=[], back=pen.into(list,false); pen.at('house','wall');
      const D=door, a=t*HINGE_DEG*DEG, w=D.x1-D.x0, d=[Math.cos(a),-Math.sin(a)], n=[-Math.sin(a),-Math.cos(a)], th=0.04, z0=DECK+0.03, z1=D.z1;
      const P=(s,k,z)=>[D.x0+d[0]*w*s+n[0]*k, HYaft+d[1]*w*s+n[1]*k, z], n3=[n[0],n[1],0], d3=[d[0],d[1],0];
      pen.face([P(0,th,z0),P(1,th,z0),P(1,th,z1),P(0,th,z1)],M.leaf,V.leafTone,0,n3); pen.face([P(0,0,z0),P(1,0,z0),P(1,0,z1),P(0,0,z1)],M.leaf,V.leafTone-0.6,0,v_mul(n3,-1));
      pen.face([P(1,0,z0),P(1,th,z0),P(1,th,z1),P(1,0,z1)],M.leaf,V.leafTone-0.4,0,d3); pen.face([P(0,0,z1),P(1,0,z1),P(1,th,z1),P(0,th,z1)],M.leaf,V.leafTone+0.4,0,[0,0,1]);
      const G=(s0,s1,za,zb,mat,b,k)=>{ for(const [kk,nn] of [[th+k,n3],[-k,v_mul(n3,-1)]]) pen.face([P(s0,kk,za),P(s1,kk,za),P(s1,kk,zb),P(s0,kk,zb)],mat,b,0.01+k,nn); };
      const zg0=z0+(z1-z0)*0.60, zg1=z1-0.14; G(0.17,0.83,zg0-0.04,zg1+0.04,'iron',0.2,0.005); G(0.24,0.76,zg0,zg1,'glas',0.7,0.009);
      const pz0=z0+0.14, pz1=zg0-0.16, l=0.05; G(0.17,0.83,pz0,pz0+0.034,M.leaf,V.leafTone-1.3,0.004); G(0.17,0.83,pz1-0.034,pz1,M.leaf,V.leafTone-1.3,0.004); G(0.17,0.17+l,pz0,pz1,M.leaf,V.leafTone-1.3,0.004); G(0.83-l,0.83,pz0,pz1,M.leaf,V.leafTone-1.3,0.004);
      for(const zh of [z0+0.22,z1-0.24]) pen.block([D.x0-0.005,HYaft-0.05,zh],[0.028,0.028,0.055],'iron',1.2,0.02);   // the two hinges on the jamb
      const hz=z0+(z1-z0)*0.5; G(0.86,0.95,hz-0.06,hz+0.06,V.pullMat,1.2,0.012);
      back(); return list; }

    // ---- the room behind the glass ----
    const HXz=(y,z)=>V.noseY==null||y<=V.noseY?HXat(y):Math.min(HXat(y),lerp(HX,V.HXf,clamp01((y-V.noseY)/(yFront(z)-V.noseY))));   // the wall's half width at a height, forward where it draws in
    const inner=(y,z)=>{ const hw=HXz(y,z)-LIN; return z<sheer(y)-0.05 ? Math.min(hw, half(y,z)-TH-0.012) : hw; };
    const yIn=(z)=>yFront(z)-LIN, Y0=HYaft+LIN, ZF=DECK+0.012;
    const U=V.fit(inner);                                         // where the furniture stands
    let CUD=null;
    (function room(){
      const back=pen.into(RF,true);
      const zs=[ZF, DECK+0.40, Math.max(DECK+0.5,sheer(HYaft)-0.20), win.sill-0.06, CEIL], NT=8;
      pen.at('house','floor');
      for(let i=0;i<NT;i++){ const a=lerp(Y0,yIn(ZF),i/NT), b=lerp(Y0,yIn(ZF),(i+1)/NT); pen.face([[-inner(a,ZF),a,ZF],[inner(a,ZF),a,ZF],[inner(b,ZF),b,ZF],[-inner(b,ZF),b,ZF]],'sole',0,0,[0,0,1]); }
      if(V.solePlanks) for(let x=-1.05;x<1.1;x+=0.21){ const ye=yIn(ZF)-0.05; if(inner(ye,ZF)>Math.abs(x)+0.04) pen.face([[x-0.016,Y0,ZF+0.002],[x+0.016,Y0,ZF+0.002],[x+0.016,ye,ZF+0.002],[x-0.016,ye,ZF+0.002]],'sole',-1.2,0.01,[0,0,1]); }
      pen.at('house','lining');
      for(let k=0;k+1<zs.length;k++){ const za=zs[k], zb=zs[k+1];
        for(const side of [-1,1]) for(let i=0;i<NT;i++){ const y=(t,z)=>lerp(Y0,yIn(z),t/NT), P=(t,z)=>[side*inner(y(t,z),z),y(t,z),z];
          pen.face([P(i,za),P(i+1,za),P(i+1,zb),P(i,zb)],'lining',k===2?-1.0:-0.3,0,[-side,0,0]); }
        const O=V.cuddy, f=(x0,x1,z0,z1)=>{ if(z1-z0<1e-6) return; const X=(x,z)=>Math.max(-inner(yIn(z),z),Math.min(inner(yIn(z),z),x)); pen.face([[X(x0,z0),yIn(z0),z0],[X(x1,z0),yIn(z0),z0],[X(x1,z1),yIn(z1),z1],[X(x0,z1),yIn(z1),z1]],'lining',k===2?-1.0:-0.3,0,[0,-1,0]); };
        if(O && za<O.z1){ const zc=Math.min(zb,O.z1); f(-9,O.x0,za,zc); f(O.x1,9,za,zc); f(-9,9,zc,zb); } else f(-9,9,za,zb); }
      for(const side of [-1,1]) for(const w of win.side){ const x=side*(HX-LIN-0.004); pen.face([[x,w.y0,win.sill],[x,w.y1,win.sill],[x,w.y1,win.head],[x,w.y0,win.head]],'glas',2.2,0.01,[-side,0,0]); }
      for(const [a,b] of win.front.panes){ const P=(x,z)=>frontAt(x,z,-LIN-0.004); pen.face([P(a,win.front.z0),P(b,win.front.z0),P(b,win.front.z1),P(a,win.front.z1)],'glas',2.2,0.01,[0,-1,0.1]); }
      { const n=[0,1,0], iw=inner(Y0,ZF), hw=HX-LIN, zk=zs[2], D=door, q=(P)=>pen.face(P.map(([x,z])=>[x,Y0,z]),'lining',-0.3,0,n);
        const im=inner(Y0,zk-0.001);
        q([[-iw,ZF],[D.x0,ZF],[D.x0,zk],[-im,zk]]); q([[-hw,zk],[D.x0,zk],[D.x0,CEIL],[-hw,CEIL]]); q([[D.x1,ZF],[iw,ZF],[im,zk],[D.x1,zk]]); q([[D.x1,zk],[hw,zk],[hw,CEIL],[D.x1,CEIL]]); q([[D.x0,D.z1],[D.x1,D.z1],[D.x1,CEIL],[D.x0,CEIL]]);
        const g=win.aft; pen.face([[g.x0,Y0+0.004,g.z0],[g.x1,Y0+0.004,g.z0],[g.x1,Y0+0.004,g.z1],[g.x0,Y0+0.004,g.z1]],'glas',2.2,0.01,n); }
      pen.at('house','fit');
      const on=(o)=>({ x0:o.x0,x1:o.x1,y0:o.y0,y1:o.y1 }), put=(o,h,mat,b,z0)=>pen.span(o.x0,o.x1,o.y0,o.y1,(z0==null?ZF:z0),DECK+h,mat,b||0,0);
      // the helm: the console across her, the wheel on its after face, the chair
      const c=U.console, hub=V.hub, seat=V.seat, zt=DECK+c.h, w=c.x1-c.x0;
      V.drawConsole(pen, c, hub, zt, DECK);
      { const rk=WHEEL_GEO.rake*DEG, ax=[0,-Math.cos(rk),Math.sin(rk)], e1=[1,0,0], e2=v_cross(ax,e1), t={tag:1};
        pen.ring(hub,e1,e2,WHEEL_GEO.rimIn,WHEEL_GEO.rad,WHEEL_GEO.seg,V.wheelMat,1.6,0.02,ax,t); pen.ring(hub,e1,e2,0,WHEEL_GEO.hubR+0.02,6,'steel',0.4,0.02,ax,t);
        for(const a of [90,210,330]){ const u=[Math.cos(a*DEG),Math.sin(a*DEG)], q=(r,s)=>v_add(hub,v_add(v_mul(e1,r*u[0]-s*u[1]),v_mul(e2,r*u[1]+s*u[0]))); pen.face([q(0.05,-0.017),q(0.14,-0.017),q(0.14,0.017),q(0.05,0.017)],'steel',0.8,0.02,ax,t); }
        if(V.knob){ const k=v_add(hub,v_add(v_mul(e2,0.16),v_mul(ax,0.04))); pen.block(k,[0.03,0.03,0.03],'joinery',1.4,0.02,t); } }
      if(!V.jumpSeat) pen.span(seat[0]-0.05,seat[0]+0.05,seat[1]-0.05,seat[1]+0.05,ZF,seat[2]-0.10,'steel',-0.5,0); else pen.span(U.stove.x1,seat[0]-V.seatHalf+0.02,seat[1]-0.05,seat[1]+0.05,seat[2]-0.14,seat[2]-0.09,'steel',0.5,0); pen.block([seat[0],seat[1],seat[2]-0.05],[V.seatHalf,0.20,0.05],'cushion',0.3,0); pen.block([seat[0],seat[1]-0.23,seat[2]+0.20],[V.seatHalf,0.04,0.25],'cushion',0.3,0);
      // the stove and its counter to port, the prep board at its forward end, the store cupboard under it
      { const s=U.stove; put(s,0.86,'joinery',0); pen.span(s.x0,s.x1,s.y0,s.y1,DECK+0.86,DECK+0.90,'steel',-0.3,0);
        const ym=lerp(s.y0,s.y1,0.34), xm=(s.x0+s.x1)/2; pen.span(xm-0.17,xm+0.17,ym-0.17,ym+0.17,DECK+0.90,DECK+0.93,'console',0.4,0); pen.ring([xm,ym,DECK+0.934],[1,0,0],[0,1,0],0,0.10,8,'safe',0,0.01,[0,0,1]);
        const yp=lerp(s.y0,s.y1,0.80); pen.span(xm-0.16,xm+0.16,yp-0.11,yp+0.11,DECK+0.90,DECK+0.925,'joinery',1.6,0);
        pen.face([[s.x1+0.003,lerp(s.y0,s.y1,0.08),DECK+0.12],[s.x1+0.003,lerp(s.y0,s.y1,0.46),DECK+0.12],[s.x1+0.003,lerp(s.y0,s.y1,0.46),DECK+0.74],[s.x1+0.003,lerp(s.y0,s.y1,0.08),DECK+0.74]],'joinery',1.2,0.01,[1,0,0]); }
      // the locker to starboard, the cooler, the bunk
      if(!U.locker.under){ const k=U.locker, x=k.x0-0.003, y=lerp(k.y0,k.y1,0.5); put(k,k.h,'joinery',0.2); pen.face([[x,y-0.015,DECK+0.08],[x,y+0.015,DECK+0.08],[x,y+0.015,DECK+k.h-0.08],[x,y-0.015,DECK+k.h-0.08]],'joinery',-1.6,0.01,[-1,0,0]); }
      { const k=U.cooler; put(k,0.36,'cushion',0.2); pen.span(k.x0-0.01,k.x1+0.01,k.y0-0.01,k.y1+0.01,DECK+0.36,DECK+0.43,'lining',0.4,0); }
      if(U.bunk){ const k=U.bunk; put(k,0.36,'joinery',0); pen.span(k.x0+0.02,k.x1-0.02,k.y0+0.02,k.y1-0.02,DECK+0.36,DECK+0.46,'cushion',0.4,0); pen.span(k.x0+0.06,k.x1-0.06,k.y0+0.05,k.y0+0.34,DECK+0.46,DECK+0.53,'lining',0.8,0);
        if(k.drawers){ const x=k.x0-0.003, m=(k.y0+U.cooler.y0)/2; for(const [a,b] of [[k.y0+0.05,m-0.03],[m+0.03,U.cooler.y0-0.05]]){ pen.face([[x,a,DECK+0.07],[x,b,DECK+0.07],[x,b,DECK+0.31],[x,a,DECK+0.31]],'joinery',1.2,0.01,[-1,0,0]); pen.face([[x-0.002,(a+b)/2-0.06,DECK+0.18],[x-0.002,(a+b)/2+0.06,DECK+0.18],[x-0.002,(a+b)/2+0.06,DECK+0.21],[x-0.002,(a+b)/2-0.06,DECK+0.21]],'joinery',-1.6,0.014,[-1,0,0]); } } }
      // the second berth, across the house under the windscreen: a box to the hull's sides, a mattress, the pillow to port
      if(U.berth){ const b=U.berth, zt=DECK+b.h, zb=ZF, P=(x,y,z)=>[x,y,z], A=(z)=>inner(b.y0,z), B=(z)=>inner(b.y1,z), zm=(zb+zt)/2;
        for(const [z0,z1] of [[zb,zm],[zm,zt]]) pen.face([P(-A(z0),b.y0,z0),P(A(z0),b.y0,z0),P(A(z1),b.y0,z1),P(-A(z1),b.y0,z1)],'joinery',0,0,[0,-1,0]);
        for(const x of [-0.30,0.30]) pen.face([P(x-0.24,b.y0-0.003,zb+0.10),P(x+0.24,b.y0-0.003,zb+0.10),P(x+0.24,b.y0-0.003,zt-0.08),P(x-0.24,b.y0-0.003,zt-0.08)],'joinery',1.2,0.01,[0,-1,0]);
        const t=zt+0.10, a=Math.min(A(zt),A(t)), c=Math.min(B(zt),B(t)); pen.face([P(-a,b.y0,t),P(a,b.y0,t),P(c,b.y1,t),P(-c,b.y1,t)],'cushion',0.4,0,[0,0,1]); pen.face([P(-a,b.y0,zt),P(a,b.y0,zt),P(a,b.y0,t),P(-a,b.y0,t)],'cushion',0,0,[0,-1,0]);
        pen.span(-c+0.02,-c+0.30,b.y0+0.08,b.y1-0.06,t,t+0.07,'lining',0.8,0); }
      // the cabin lamp on the deckhead
      { const p=V.P.cabin; lens('cabin','cabin',p,'a brass gimbal screwed to a beam under the roof',()=>{ pen.at('top','fit'); /* it hangs from the roof and lifts with it */ pen.span(-0.30,0.30,p[1]-0.035,p[1]+0.035,CEIL-0.06,CEIL-0.005,'joinery',0,0);
          pen.span(-0.02,0.02,p[1]-0.02,p[1]+0.02,p[2]+0.05,CEIL-0.05,'steel',0,0); pen.prism([0,p[1],p[2]-0.05],[0,p[1],p[2]+0.05],0.08,8,'steel',2,0,0.05,{lit:LIT.cabin,lamp:'cabin'}); }); }
      // the cuddy, a step down forward: the Cape boat has a berth a side, the lobster boats one across the bow
      if(V.cuddy){ const O=V.cuddy, zf=O.soleZ, ya=O.y0+0.02, top=(y)=>fdZ(y)-0.06, hw=(y,z)=>half(y,z)-TH-0.012; pen.at('below','floor');
        let ye=ya; while(ye<O.y1 && fair(uAt(ye+0.05,0)).kz+0.05<zf) ye+=0.05; const n=10, yy=rowsOf(ya,ye,n), E=O.y1, ys=rowsOf(ya,E,14), stemAt=(z)=>HALF+V.bowRake(1,fracOf(fair(1),z)), base=(y)=>{ let z=Math.max(zf,fair(uAt(y,0)).kz+0.06); while(z<top(y)-0.3 && stemAt(z)<y+0.14) z+=0.02; return z; };
        for(let i=0;i<n;i++){ const a=hw(yy[i],zf), b=hw(yy[i+1],zf); pen.face([[-a,yy[i],zf],[a,yy[i],zf],[b,yy[i+1],zf],[-b,yy[i+1],zf]],'sole',0,0,[0,0,1]); }
        pen.at('below','lining');
        for(const side of [-1,1]) for(let i=0;i<14;i++) for(let k=0;k<6;k++){ const P=(y,q)=>{ const z=lerp(base(y),top(y),q/6); return [side*Math.max(0.02,hw(y,z)),y,z]; };
          pen.face([P(ys[i],k),P(ys[i+1],k),P(ys[i+1],k+1),P(ys[i],k+1)],'lining',-0.4,0,[-side,0,0.1]); }
        { const a=hw(E,base(E)), b=hw(E,top(E)); pen.face([[-a,E,base(E)],[a,E,base(E)],[b,E,top(E)],[-b,E,top(E)]],'lining',-0.6,0,[0,-1,0]); }
        { const y=ya, w0=hw(y,zf), w1=hw(y,top(y)), zt=Math.min(O.z1,top(y)), n1=[0,1,0], at=(z)=>hw(y,z);      // the after bulkhead about the companionway
          const zs=rowsOf(zf,top(y),8); for(let i=0;i<8;i++){ const a=zs[i], b=zs[i+1], cuts=a<zt&&b>zt?[a,zt,b]:[a,b]; for(let k=0;k+1<cuts.length;k++){ const p=cuts[k], q=cuts[k+1], A=at(p), B=at(q);
            if(p>=zt-1e-9) pen.face([[-A,y,p],[A,y,p],[B,y,q],[-B,y,q]],'lining',-0.6,0,n1);
            else for(const s of [-1,1]){ const e=(w)=>Math.min(w,s<0?-O.x0:O.x1); pen.face([[s*e(A),y,p],[s*A,y,p],[s*B,y,q],[s*e(B),y,q]],'lining',-0.6,0,n1); } } } }
        pen.at('below','fit'); const zb=zf+(O.h||0.45), b0=O.b0, b1=O.b1, inn=(y)=>O.single?0:lerp(0.30,0.05,(y-b0)/(b1-b0)), berths=[];
        for(const side of [-1,1]){ const out=(y,z)=>Math.max(inn(y)+0.05,hw(y,z)-0.01), P=(y,x,z)=>[side*x,y,z], m=6, r=rowsOf(b0,b1,m);
          for(let i=0;i<m;i++){ const a=r[i], b=r[i+1];
            pen.face([P(a,inn(a),zb+0.08),P(a,out(a,zb),zb+0.08),P(b,out(b,zb),zb+0.08),P(b,inn(b),zb+0.08)],'cushion',0.4,0,[0,0,1]);
            if(!O.single) pen.face([P(a,inn(a),zb),P(b,inn(b),zb),P(b,inn(b),zb+0.08),P(a,inn(a),zb+0.08)],'cushion',0,0,[-side,0,0]);
            const za=Math.max(zf,base(a)), zc=Math.max(zf,base(b)); if(zb-za>0.02 && !O.single) pen.face([P(a,inn(a),za),P(b,inn(b),Math.min(zc,zb)),P(b,inn(b),zb),P(a,inn(a),zb)],'joinery',0,0,[-side,0,0]); }
          { const z0=Math.max(zf,base(b0)), zz=rowsOf(z0,zb+0.08,5), X=(z)=>Math.max(inn(b0)+0.005,hw(b0,z)-0.01); for(let i=0;i<5;i++) pen.face([P(b0,inn(b0),zz[i]),P(b0,X(zz[i]),zz[i]),P(b0,X(zz[i+1]),zz[i+1]),P(b0,inn(b0),zz[i+1])],'joinery',0.2,0,[0,-1,0]); }
          const px=(inn(b0)+out(b0,zb))/2; if(!O.single) pen.span(side*px-0.19,side*px+0.19,b0+0.05,b0+0.32,zb+0.08,zb+0.15,'lining',0.9,0); else if(side>0) pen.span(-Math.min(0.24,px),Math.min(0.24,px),b0+0.04,b0+0.24,zb+0.08,zb+0.14,'lining',0.9,0);
          const poly=r.map((y)=>[q3(side*inn(y)),q3(y)]), o2=r.slice().reverse().map((y)=>[q3(side*out(y,zb)),q3(y)]), ring=poly.concat(o2); const ym=(b0+b1)/2-(O.single?0:0.2), xm=(inn(ym)+out(ym,zb))/2; berths.push({ side, poly: side<0?ring:ring.reverse(), corners:(side>0?[[inn(b0),b0],[out(b0,zb),b0],[out(b1,zb),b1],[inn(b1),b1]]:[[-out(b0,zb),b0],[-inn(b0),b0],[-inn(b1),b1],[-out(b1,zb),b1]]).map((p)=>p.map(q3)), at:[O.single?0:side*xm,ym,zb+0.08] }); }
        if(O.single) berths.length=1;
        pen.at('house','fit'); const rz=(DECK-zf)/2;                                       // the companionway's steps: one tread between the soles
        pen.at('below','floor'); { const w=hw(Math.min(ye,ya+0.30),zf)-0.01; pen.span(Math.max(O.x0+0.02,-w),Math.min(O.x1-0.02,w),ya+0.02,Math.min(ye,ya+0.30),zf,zf+rz,'joinery',0.6,0); }
        CUD={ ya, ye, hw, zf, zb:zb+0.08, berths, top:zf+rz, b0, headroom:q3(top(ya)-zf) }; }
      back();
    })();
    for(const p of RF) p.it=true;

    // ---- wear marks (docs/art/boat-wear-and-upkeep.md) ----
    (function wear(){
      const put=(f,lv,ro)=>{ WF.push(Object.assign(f,{lv:LV[lv],ro:RO[ro],it:false})); };
      const dz=V.solePlanks?DECK:DECK+0.004, base=V.solePlanks?0:0.01, sTone=V.solePlanks?V.marginTone:V.soleTone;
      let seed=1; const w0=V.solePlanks?0.21:0.13;
      const dk=(mat,xa,xb,ya,yb)=>{ if(V.solePlanks){ xa=-1.68+0.21*Math.round((xa+1.68)/0.21); xb=xa+0.21*Math.max(2,Math.round((xb-xa)/0.21)); }   // on a planked deck a stain keeps to its boards
        for(const [x0,x1,a,b,heart] of stainStrips(xa,xb,ya,yb,w0,seed++)){ const lim=(y)=>flat(y,DECK)-(V.solePlanks?0.06:0.20*V.bK+0.02), m=Math.min(lim(a),lim(b)); if(Math.abs((x0+x1)/2)+0.03>m) continue; const X=(x)=>Math.max(-m,Math.min(m,x)), yb2=Math.min(b,HYaft-0.05);
          put({ v:facing([[X(x0),a,dz],[X(x1),a,dz],[X(x1),yb2,dz],[X(x0),yb2,dz]],[0,0,1]), mat, b:sTone-(heart?0.75:0), db:base+WEAR_LIFT+(heart?0.002:0) },'main_deck','floor'); } };
      const cy=(f)=>lerp(YSTERN,HYaft,f), k=V.bK, h=V.P.hauler, xm=Math.min(1.25*k,flat(cy(0.3),DECK)-0.24*k-0.05);
      dk('dmuck',0.62*k,xm,h[1]-1.05*V.lK,h[1]+0.35*V.lK); dk('dmuck',-xm,-0.62*k,cy(0.22),cy(0.50));
      dk('dweed',-0.58*k,0.40*k,cy(0.035),cy(0.125)); dk('dweed',0.62*k,xm,cy(0.09),cy(0.27));
      // on her sides: the band between the waterline and the first seam, and between two seams
      const bandIx=(n)=>{ const B=bandsAt(0.5); let c=0; for(let i=0;i<B.length;i++) if(B[i][2]==='hull' && B[i][3]===(V.hullTone||0) && c++===n) return i; };
      const hp=(side,mat,ya,yb,band,at)=>{ const out=[side,0.15,-0.1], ix=bandIx(band), a0=(ya+HALF)/L, b0=(yb+HALF)/L, C=alongCuts(a0,b0,14,NSEG);
        for(let j=0;j+1<C.length;j++){ const a=C[j], b=C[j+1], qa=at((a-a0)/(b0-a0)), qb=at((b-a0)/(b0-a0)); if(!qa||!qb) continue;
          const i=Math.min(NSEG-1,Math.floor((a+b)/2*NSEG)), u0=i/NSEG, u1=(i+1)/NSEG, A=bandsAt(u0)[ix], B=bandsAt(u1)[ix];
          const raw=[skin(side,u0,A[0]),skin(side,u1,B[0]),skin(side,u1,B[1]),skin(side,u0,A[1])], v=facing(raw,out), rev=v!==raw, sa=clamp01((a-u0)/(u1-u0)), sb=clamp01((b-u0)/(u1-u0));
          put(wMark({v,b:V.hullTone||0,db:0},[[sa,qa[0]],[sb,qb[0]],[sb,qb[1]],[sa,qa[1]]].map(([s,t])=>[s,rev?1-t:t]),mat,out),'hull','shell'); } };
      const m=lerp(-HALF,HALF,0.40), rubs=(side,ya,yb)=>{ for(let r=0;r<3;r++) hp(side,'scuff',ya,yb,1,rubAt(r)); };
      hp(1,'hscum',m-0.20*L,m+0.12*L,0,scumAt(0.02,0.62)); hp(-1,'hscum',m-0.24*L,m+0.02*L,0,scumAt(0.02,0.62)); hp(-1,'hscum',m+0.05*L,m+0.17*L,0,scumAt(0.02,0.42));
      rubs(1,h[1]-1.1*V.lK,h[1]+0.35*V.lK); rubs(-1,m-0.18*L,m-0.05*L); rubs(-1,m,m+0.12*L); rubs(1,0.20*L,0.32*L);
    })();

    // ==== the hull layout ====
    const LAMP_BY={}; LAMPS.forEach((l)=>{ LAMP_BY[l.id]=l; });
    function faceList(state){ const w=state && state.wear!=null && state.wear!==false; return w ? F.concat(WF) : F.slice(); }
    const interiorFaces=()=>RF.slice();
    function partFaces(id,state){ if(id==='door') return doorFaces(state); if(id==='wheel') return RF.filter((f)=>f.tag===1);
      if(id==='rigging') return F.filter((f)=>f.lv===LV.rigging); if(id==='lamps') return F.filter((f)=>f.lamp); return []; }
    function fitCheck(tol){ tol=tol==null?0.01:tol; let worst=0, at=null, outside=0, nv=0;
      for(const f of RF) for(const p of f.v){ nv++; const y=p[1], z=p[2], fwd=y>yFront(Math.max(z,DECK))-0.001, zs=sheer(y);
        const e=(f.lv===LV.below) ? Math.max(Math.abs(p[0])-half(y,z), z-(zs-V.fdDrop), fair(uAt(y,0)).kz-z) : Math.max(Math.abs(p[0])-(z<zs?half(y,z):HXat(y)), Math.abs(p[0])-HXz(y,z), HYaft-y, y-yFront(z), DECK-z, z-HZ1);
        if(e>tol) outside++; if(e>worst){ worst=e; at=v3(p); } }
      return { tol, faces:RF.length, vertices:nv, outside, worst:q3(worst), worstAt:at }; }
    const CUTAWAY={ ghost:{ deck:[], house:['top','house','rigging'] }, gate:{ deck:[], house:['top','house','rigging'] }, shows:{ deck:null, house:'house' },
      note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). deck lifts nothing. house lifts the roof, the house and the mast and gear that stand on the roof.' };
    if(V.cuddy){ CUTAWAY.ghost.below=['top','house','foredeck','rigging']; CUTAWAY.gate.below=['top','house','foredeck','rigging']; CUTAWAY.shows.below='below'; CUTAWAY.note+=' below lifts the foredeck too, and shows the cuddy.'; }
    const { render, renderCut }=layoutOf({ painter, CUTAWAY, faceList, doorFaces, interiorFaces, matsFor:tables.matsFor });
    function doorGeo(){ const D=door, w=D.x1-D.x0, z1=D.z1; const clearAt=q3(Math.min(1,Math.acos(Math.max(-1,Math.min(1,(w-2*R)/w)))/DEG/HINGE_DEG));
      const keep=[[q3(D.x0),q3(HYaft)]]; for(let k=0;k<=8;k++){ const a=k/8*HINGE_DEG*DEG; keep.push([q3(D.x0+w*Math.cos(a)),q3(HYaft-w*Math.sin(a))]); }
      return { id:'wheelhouse_door', kind:'hinge', face:'aft', y:q3(HYaft), x0:q3(D.x0), x1:q3(D.x1), z0:q3(DECK), z1:q3(z1), sillZ:q3(DECK),
        hinge:{ x:q3(D.x0), y:q3(HYaft), z0:q3(DECK), z1:q3(z1), side:'port' }, maxDeg:HINGE_DEG, swings:'aft', opensTo:'aft', clearAt, keepClear:keep, leaf:'doorFaces(t)', lv:'house', ro:'wall',
        clear:{ width:q3(w), height:q3(z1-DECK) },
        note:'the wheelhouse door in its after wall: hinged on the port jamb, swinging aft over the deck to stand fore and aft. Shut until opened. keepClear is the swept arc, the leaf’s collider. Before this rig it slid.' }; }
    const zFA=q3(fdZ(FD0)), roofTop=q3(V.roof.top);
    function levels(){ const o=[
      { id:'main_deck', deck:'cockpit', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:V.extAft==null?'the open working deck; the washboards beside the house and the step up to them are its way forward':'the working deck: open, but for the hard top over its forward end (from y '+q3(V.extAft)+' to the house, its underside '+q3(V.roof.bot)+')' } },
      { id:'house', deck:'house_sole', sole:DECK, ceil:q3(CEIL), kind:'hard', soleZ:DECK, ceilingZ:q3(CEIL), ceiling:{ kind:'hard', lid:'top', z:q3(CEIL), of:'the underside of the wheelhouse roof (level top); it lifts under cut key house' } },
      { id:'foredeck', deck:'foredeck', sole:zFA, ceil:null, kind:'open', soleZ:zFA, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'raked: it follows the sheer, '+q3(V.fdDrop)+' m under it, from '+zFA+' at the house to '+q3(fdZ(yTip))+' at the bow' } },
      { id:'top', deck:'wheelhouse_roof', sole:roofTop, ceil:null, kind:'open', soleZ:roofTop, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'not a standing surface (see _excluded wheelhouse_roof)' } } ];
      if(CUD) o.push({ id:'below', deck:'cuddy_sole', sole:q3(CUD.zf), ceil:q3(CUD.zf+CUD.headroom), kind:'hard', soleZ:q3(CUD.zf), ceilingZ:q3(CUD.zf+CUD.headroom), ceiling:{ kind:'raked', lid:'foredeck', z:q3(CUD.zf+CUD.headroom), of:'the foredeck’s underside, rising toward the bow; the figure is at the companionway, the lowest' } });
      return o; }
    const lampRows=()=>LAMPS.map((l)=>({ id:l.id, kind:l.kind, pos:v3(l.pos), on:l.mount }));
    function geometry(){ return { schema:'hidden-harbours/hull-geometry@1', rig:V.rig, exportSymbol:V.sym, hull:V.id, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:levels(), cutaway:JSON.parse(JSON.stringify(CUTAWAY)), door:doorGeo(), lamps:lampRows(),
      parts:[ { id:'wheel', group:'tag', tag:1, lv:'house', ro:'fit', room:true, hub:v3(V.hub), axis:v3([0,-Math.cos(WHEEL_GEO.rake*DEG),Math.sin(WHEEL_GEO.rake*DEG)]), rake_deg:WHEEL_GEO.rake, radius:WHEEL_GEO.rad, note:'the wheel is in the room (interiorFaces, tag 1): it turns about axis through hub' },
        { id:'door', group:'doorFaces', lv:'house', ro:'wall', kind:'hinge', maxDeg:HINGE_DEG, opensTo:'aft', note:'doorFaces(t): see door' } ],
      states:{ doorOpen:'0..1 (render option; the leaf is doorFaces(t))' } }; }

    // ---- the walk: written to her walk file by checks/hull-walk.mjs, never by hand ----
    const mm=(v)=>Math.floor(v*1000)/1000, clear=(x,y)=>x;
    const way=(y)=>mm(Math.min(washIn(y)-R, half(y,DECK)-TH-0.02)), wayS=(y)=>{ const p=V.potTable; return (y>p.ya-R && y<V.P.hauler[1]+0.18+R) ? mm(Math.min(way(y),p.x0-R)) : way(y); };
    function walk(){
      const yA=q3(YSTERN+0.24-0.05+R), yB=q3(HYaft-R), ys=[], st=V.steps, P=V.potTable, brk=[P.ya-R-0.001,P.ya-R+0.001,V.P.hauler[1]+0.18+R-0.001,V.P.hauler[1]+0.18+R+0.001].map(q3);
      for(let y=yA;y<yB-1e-6;y+=0.4) ys.push(q3(y)); ys.push(yB); for(const b of brk) if(b>yA+0.01&&b<yB-0.01) ys.push(b); ys.sort((a,b)=>a-b);
      const holes=V.solids.map((s)=>grow(s[0],s[1],s[2],s[3])), sx=q3(-(st.wi-0.52-R)); holes.push(rect(-(st.wi+0.1),st.ya-R,sx,HYaft));
      const cockpit={ id:'cockpit', cut:'deck', z:DECK, poly:ys.map((y)=>[wayS(y),y]).concat(ys.slice().reverse().map((y)=>[-way(y),y])), holes,
        note:'the working deck from the taffrail to the house, one floor. Its edge is the washboards’ coaming; to starboard the hauler’s table stands in over it.' };
      // up two treads in the port forward corner to the washboard
      const a0=sx, a1=q3(-(st.wi+0.05)), steps={ id:'washboard_steps', kind:'stair', cut:'deck', cutHi:'deck', cutLo:'deck', zMid:q3((DECK+st.top)/2), ramp:{ axis:'x', a0, a1, z0:DECK, z1:q3(st.top) }, poly:rect(q3(a1-0.08),st.ya+0.10,q3(a0+0.02),HYaft-R), holes:[],
        treads:2, rise_m:q3(st.rise), going_m:0.26, note:'two wooden treads against the bulwark: '+q3(st.rise)+' m a rise, deck to washboard' };
      // the washboards, in lengths that follow the sheer, and the foredeck
      const wx=(y)=>{ const o=half(y,sheer(y)), hi=o-0.06-0.11, lo=(y>HYaft-0.02?HXat(y)+R-0.03:washIn(y)+0.05); return hi-lo<0.06 ? [ (y>HYaft-0.02?(HXat(y)+o-0.06)/2:(lo+hi)/2)-0.03, (y>HYaft-0.02?(HXat(y)+o-0.06)/2:(lo+hi)/2)+0.03 ] : [lo,hi]; };
      const fy0=q3(FD0+R), fhalf=(y)=>half(y,sheer(y))-0.08-R; let yE=fy0; while(yE<HALF && fhalf(yE+0.05)>=0.05) yE+=0.05; if(fhalf(V.P.bow[1])<0.45) yE=Math.min(yE,V.P.bow[1]-0.055-R); yE=q3(yE);
      const wyA=q3(YSTERN+0.10), rows=[]; const nW=8; for(let i=0;i<=nW;i++) rows.push(q3(lerp(wyA,FD0,i/nW)));
      const wash=[]; for(const side of [1,-1]) for(let i=0;i<=nW;i++){ const last=i===nW, ya=rows[i], yb=last?fy0:rows[i+1], A=wx(ya), B=last?[Math.max(0,fhalf(fy0)-0.30),fhalf(fy0)]:wx(yb);
        const q=[[A[0],ya],[A[1],ya],[B[1],yb],[B[0],yb]].map((p)=>[q3(side*p[0]),p[1]]), z0=q3(wbZ(ya)), z1=q3(last?fdZ(yb):wbZ(yb));
        wash.push({ id:(side>0?'washboard_starboard_':'washboard_port_')+(i+1), cut:'deck', ramp:{ axis:'y', a0:ya, a1:yb, z0, z1 }, poly:side>0?q:q.slice().reverse(), holes:[], note:'the '+(side>0?'starboard':'port')+' washboard, following the sheer: the way forward past the house' }); }
      const fr=rowsOf(fy0,yE,3).map(q3), fore=[]; const bow=V.P.bow, fhole=(a,b)=>[grow(-0.17,bow[1]-0.055,0.17,bow[1]+0.055)].filter((h)=>h[0][1]<b && h[2][1]>a).map((h)=>[[h[0][0],Math.max(h[0][1],a)],[h[1][0],Math.max(h[1][1],a)],[h[2][0],Math.min(h[2][1],b)],[h[3][0],Math.min(h[3][1],b)]]);
      for(let i=0;i<3;i++){ const a=mm(fhalf(fr[i])), b=mm(fhalf(fr[i+1])); if(fr[i+1]-fr[i]<0.02) continue;
        fore.push({ id:'foredeck'+(i?'_'+(i+1):''), cut:'deck', ramp:{ axis:'y', a0:fr[i], a1:fr[i+1], z0:q3(fdZ(fr[i])), z1:q3(fdZ(fr[i+1])) }, poly:[[-a,fr[i]],[a,fr[i]],[b,fr[i+1]],[-b,fr[i+1]]], holes:fhole(fr[i],fr[i+1]), note:'the foredeck, rising with the sheer; the hatch is walked over, the post is not' }); }
      // the wheelhouse
      const hy0=q3(HYaft+LIN+R), hw=(y)=>mm(Math.min(inner(y,DECK+0.45)-R, half(y,DECK)-TH-0.03)), hyFwd=q3(yIn(DECK+0.3)-R), hyCon=U.console.y1+R,
        hy1=(hyCon<hyFwd && hw(hyCon)<=Math.min(-U.console.x0,U.console.x1)+R)?q3(hyCon-0.05):hyFwd, /* no floor ahead of a console nobody can pass */ hr=rowsOf(hy0,hy1,8).map(q3);
      const D=door, D0=q3(D.x0+R), D1=q3(D.x1-R), lim=hw(hy0), g=(o)=>grow(o.x0,o.y0,o.x1,o.y1), sG=grow(V.seat[0]-0.05,V.seat[1]-0.05,V.seat[0]+0.05,V.seat[1]+0.05), cG=g(U.console), wall=hy1+R, ahead=[];
      // a crack between the chair and the console is no floor: nobody stands in it, and a long step could leave him there
      if(!V.jumpSeat && cG[0][1]>sG[2][1] && cG[0][1]-sG[2][1]<0.10) sG[2][1]=sG[3][1]=q3(cG[0][1]+0.01);
      // nor is what is left before the console, where the way below does not start from there
      if(CUD && V.cuddy.x1-R<=cG[0][0]) ahead.push(rect(cG[0][0],U.console.y1,hw(hy1)+R,wall));
      const house={ id:'house', cut:'house', z:DECK, headroom:q3(CEIL-DECK), poly:hr.map((y)=>[hw(y),y]).concat(hr.slice().reverse().map((y)=>[-hw(y),y])), holes:[g(U.console)].concat(ahead,V.jumpSeat?[]:[sG],[g(U.stove),g(U.locker),g(U.cooler)]).concat(U.bunk?[g(U.bunk)]:[],U.berth?[grow(-HX,U.berth.y0,HX,U.berth.y1)]:[]),
        note:'the wheelhouse sole, '+q3(CEIL-DECK)+' m under the roof. Holes: the console, '+(V.jumpSeat?'(no hole for the chair: it is carried on an arm from the counter and folds up against it)':'the post of the chair (it swings aside as he squeezes past)')+', the stove counter, the locker, the cooler'+(U.bunk?', the bunk'+(U.berth?', the berth across the house.':'.'):'.') };
      // the floor between the jambs; a man of radius R rounds a jamb's corner, so its mouths are cut back to the corner's tangent (0.586 R),
      // no wider than the door's own band, a circle of half its width about the sill, or he slides past the jamb without ever having come in
      const Dr=Math.max(D1,D0+0.04), mouth=(y)=>q3(Math.max(0,Math.min(R*0.586,Math.sqrt(Math.max(0,Math.pow((D.x1-D.x0)/2,2)-(y-HYaft)*(y-HYaft)))-0.015-(Dr-D0)/2))), cA=mouth(yB), cF=mouth(hy0),
        dw=[[D0-cA,yB],[Dr+cA,yB],[Dr,yB+cA],[Dr,hy0-cF],[Dr+cF,hy0],[D0-cF,hy0],[D0,hy0-cF],[D0,yB+cA]].map((p)=>p.map(q3));
      const doorway={ id:'doorway', cut:'deck', z:DECK, door:'wheelhouse_door', poly:dw, holes:[], note:'through the wheelhouse door, open only when the leaf is clear (house.door.clearAt)' };
      const areas=[cockpit,steps].concat(wash,fore,[doorway,house]);
      if(CUD){ const O=V.cuddy, y1=q3(CUD.ya+0.34), hwC=(y)=>mm(Math.min(CUD.hw(y,CUD.zf+0.35)-R, CUD.hw(y,CUD.zf))), yb=q3(CUD.b0-R);
        areas.push({ id:'companionway', kind:'stair', cut:'house', cutHi:'house', cutLo:'below', zMid:q3((DECK+CUD.zf)/2), ramp:{ axis:'y', a0:q3(hy1-0.02), a1:y1, z0:DECK, z1:q3(CUD.zf) }, poly:rect(O.x0+R,hy1-0.02,O.x1-R,y1), holes:[], headroom:q3(O.z1-CUD.zf), treads:1, note:'one step down through the bulkhead to the cuddy, '+q3(O.x1-O.x0)+' m wide: stoop' });
        const cr=[y1,yb].map(q3); areas.push({ id:'cuddy', cut:'below', z:q3(CUD.zf), headroom:CUD.headroom, poly:[[-hwC(cr[0]),cr[0]],[hwC(cr[0]),cr[0]],[hwC(cr[1]),cr[1]],[-hwC(cr[1]),cr[1]]], holes:[], note:'the cuddy’s sole between the companionway and the berths' }); }
      const byId={}; areas.forEach((a)=>{ byId[a.id]=a; });
      const zOf=(a,x,y)=>{ if(a.z!=null) return a.z; const r=a.ramp, v=r.axis==='x'?x:y, t=clamp01((v-r.a0)/(r.a1-r.a0)); return q3(r.z0+(r.z1-r.z0)*t); };
      const ok=(a,x,y)=>wPip([x,y],a.poly) && !a.holes.some((h)=>wPip([x,y],h));
      // the free spot of an area nearest a point (searched on a 2 cm net, always the same way)
      const met=(()=>{ const a=house, seen=new Set(), go=[], add=(i,j)=>{ const k=i+','+j; if(!seen.has(k) && ok(a,i/50,j/50)){ seen.add(k); go.push([i,j]); } }; for(let i=Math.ceil(D0*50);i<=Math.max(D1,D0+0.04)*50;i++) for(let j=0;j<3;j++) add(i,Math.ceil(hy0*50+0.01)+j); while(go.length){ const [i,j]=go.pop(); add(i+1,j); add(i-1,j); add(i,j+1); add(i,j-1); } return seen; })();   // the floor he can come to from the door
      const near=(id,x,y)=>{ const a=byId[id]; let best=null, bd=Infinity; const xs=a.poly.map((p)=>p[0]), yy=a.poly.map((p)=>p[1]);
        for(let i=Math.ceil(Math.min(...xs)*50);i<=Math.max(...xs)*50;i++) for(let j=Math.ceil(Math.min(...yy)*50);j<=Math.max(...yy)*50;j++){ const px=i/50, py=j/50; if(!ok(a,px,py) || (id==='house' && !met.has(i+','+j))) continue; const d=(px-x)*(px-x)+(py-y)*(py-y); if(d<bd-1e-9){ bd=d; best=[px,py]; } }
        if(!best) throw new Error(V.id+': no free spot on '+id); return { x:q3(best[0]), y:q3(best[1]), z:zOf(a,best[0],best[1]) }; };
      const mid=(o,z)=>[(o.x0+o.x1)/2,(o.y0+o.y1)/2,z], H=V.P.hauler, at=(o)=>xyz(o);
      const table=[(P.x0+P.x1)/2,(P.ya+P.yb)/2,P.z], bait=V.P.bait, pots=V.P.pots;
      // cupboard, stove, board and chair are taken from places 0.17 m apart, so the nearest prompt is never in doubt
      const cy=[Math.max(hy0,lerp(U.stove.y0,U.stove.y1,0.2))]; for(const y of [lerp(U.stove.y0,U.stove.y1,0.34),lerp(U.stove.y0,U.stove.y1,0.80),V.seat[1]]) cy.push(Math.max(y,cy[cy.length-1]+0.17));
      const interact=[
        { id:'helm', action:'enter_helm', label:'Helm', prompt:'Take the wheel', at:at(V.hub), reach:near('house',V.P.helm[0],V.P.helm[1]), area:'house', seat:at(V.seat) },
        { id:'wheelhouse_door', action:'open_close', label:'Wheelhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:doorGeo().clearAt, at:at([(D.x0+D.x1)/2,HYaft,DECK+1]), reach:near('cockpit',D.x1,HYaft-0.6), area:'cockpit' },
        { id:'hauler', action:'haul', label:'Hauler', prompt:'Haul the pot', at:at(H), reach:near('cockpit',H[0],H[1]), area:'cockpit' },
        { id:'pot_table', action:'work_pot', label:'Pot table', prompt:'Empty · bait · band', at:at(table), reach:near('cockpit',table[0],table[1]), area:'cockpit' },
        { id:'bait', action:'bait', label:'Bait', prompt:'Take bait', at:at(bait), reach:near('cockpit',bait[0],bait[1]+0.7), area:'cockpit', note:'the bait bin and crates stand here when they are aboard; nothing of them is drawn into the hull' },
        { id:'stowed_pots', action:'stow', label:'Stowed pots', prompt:'Stow · take a pot', at:at(pots), reach:near('cockpit',pots[0]+0.7,pots[1]), area:'cockpit', note:'where the pot stack stands on the deck' },
        { id:'stove', action:'cook', label:'Stove', prompt:'Cook', at:at([(U.stove.x0+U.stove.x1)/2,lerp(U.stove.y0,U.stove.y1,0.34),DECK+0.93]), reach:near('house',U.stove.x1+R,cy[1]), area:'house' },
        { id:'prep', action:'prep', label:'Prep board', prompt:'Prepare food', at:at([(U.stove.x0+U.stove.x1)/2,lerp(U.stove.y0,U.stove.y1,0.80),DECK+0.92]), reach:near('house',U.stove.x1+R,cy[2]), area:'house' },
        { id:'pantry_locker', action:'food_storage', kitchen_storage:'kitchen_storage.pantry_locker', label:'Cupboard', prompt:'Open', at:at([U.stove.x1,lerp(U.stove.y0,U.stove.y1,0.27),DECK+0.45]), reach:near('house',U.stove.x1+R,cy[0]), area:'house' },
        { id:'locker', action:'storage', label:'Locker', prompt:'Open the locker', at:at(mid(U.locker,DECK+(U.locker.under?0.2:1))), reach:near('house',U.locker.x0-R,U.locker.under?U.locker.y1-0.12:(U.locker.y0+U.locker.y1)/2), area:'house' },
        { id:'cooler', action:'food_storage', kitchen_storage:'kitchen_storage.cooler', label:'Cooler', prompt:'Open', at:at(mid(U.cooler,DECK+0.43)), reach:near('house',U.cooler.x0-R,U.berth?Math.min((U.cooler.y0+U.cooler.y1)/2,U.console.y0-R-0.11):(U.cooler.y0+U.cooler.y1)/2), area:'house' },   // with a berth across the house: a step aft of the berth's own place
        { id:'seat', action:'sit', furniture:rect(V.seat[0]-V.seatHalf,V.seat[1]-V.seatHalf,V.seat[0]+V.seatHalf,V.seat[1]+V.seatHalf).map((p)=>p.map(q3)), label:'Chair', prompt:'Sit', at:at(V.seat), reach:near('house',V.seat[0]-0.5,cy[3]), area:'house', waitsOn:['sit'] },
        { id:'anchor', action:'anchor', label:'Anchor', prompt:'Let go · weigh', at:at(bow), reach:near('foredeck',0,bow[1]-0.5), area:'foredeck' } ];
      const _excluded=[
        { id:'wheelhouse_roof', of:'area', z:roofTop, reason:'the wheelhouse roof: the mast, the lamps and the gear stand on it; no way up, not a standing surface.' },
        { id:'toe_rail', of:'area', z:q3(sheer(0)), reason:'the toe rail about her: stepped over to board, '+q3(sheer(0)-DWL)+' m over the water amidships. She has no ladder: a swimmer comes aboard over it (ladderOn).', waitsOn:['ladderOn'] },
        { id:'helm_chair', of:'seat', at:at(V.seat), reason:'the helm chair (interact.helm.seat): the helmsman’s place, sitting.' },
        { id:'fore_store', of:'room', reason:CUD?'forward of the berths the bow closes in: rope and spare warp.':'under the foredeck: a store for rope and spare warp, reached by the foredeck hatch. Too short and too low for a room: none is drawn.' } ];
      const berths=[], BERTH_REACH=0.3;   /* in one small room the shared arm's length would offer sleep at the door and the wheel too */
      if(U.bunk){ const k=U.bunk, c=U.cooler, over=c&&c.x0<k.x1&&c.x1>k.x0&&c.y0<k.y1&&c.y1>k.y0;   // a berth over the cooler is taken from its after end: two prompts, two places
        interact.push({ id:CUD||U.berth?'bunk_bench':'bunk', action:'sleep', label:'Bench berth', prompt:'Sleep', at:at(mid(k,DECK+0.46)), reach:near('house',k.x0-R,k.drawers?HYaft+0.55:over?k.y0-R:(k.y0+k.y1)/2), area:'house', length_m:q3(k.y1-k.y0) }); if(!CUD) interact[interact.length-1].reach_m=k.drawers?0.2:BERTH_REACH;   /* its side runs from the door to the wheel: the shorter reach keeps clear of both */ }
      if(U.berth){ const b=U.berth, z=DECK+b.h+0.10, y=(b.y0+b.y1)/2; interact.push({ id:'bunk', action:'sleep', label:'Berth', prompt:'Sleep', at:at([0,y,z]), reach:near('house',U.stove.x1+R,U.console.y0-R-0.02), reach_m:BERTH_REACH, area:'house', length_m:q3(2*inner(y,z)), note:'across the house under the windscreen; he goes in past the console on its port side' }); }
      if(CUD) CUD.berths.forEach((b)=>{ const id=b.side<0?'bunk':'bunk_starboard'; interact.push(Object.assign({ id, action:'sleep' }, V.cuddy.single?{}:{ mattress:true }, { label:'Berth', prompt:'Sleep', at:at(b.at), reach:near('cuddy',V.cuddy.single?0:b.side*0.3,CUD.b0-R), area:'cuddy' }));
        if(!V.cuddy.single) berths.push({ id:id+'_mattress', interact:id, kind:'bow_berth', at:at(b.at), topZ:q3(b.at[2]), head:'aft', deckheadZ:q3(CUD.zf+CUD.headroom), poly:b.corners }); });
      const cleats=[ { id:'bow_1', type:'samson_post', pos:v3(bow), note:'the post on the foredeck: the bow line and the anchor rode' }, { id:'stern_port', type:'cleat', pos:v3(V.P.stern[0]), note:'on the covering board' }, { id:'stern_star', type:'cleat', pos:v3(V.P.stern[1]), note:'on the covering board' } ];
      const washboard=(side)=>{ const pts=[]; let pinch=Infinity, wide=0; for(let i=0;i<=10;i++){ const y=lerp(-HALF,FD0,i/10), o=half(y,sheer(y)), w=o-0.06-washIn(y); pts.push(v3([side*o,y,sheer(y)])); pinch=Math.min(pinch,w); wide=Math.max(wide,w); }
        return { side:side>0?'starboard':'port', width_m:q3(V.WB), pinch_m:q3(pinch), outer_edge:pts, note:'transom quarter to foredeck, '+q3(pinch)+' to '+q3(wide)+' m clear: the way forward, inside the toe rail' }; };
      const g2=geometry(), decks={}; for(const l of g2.levels){ const d={ deck:l.deck, kind:l.kind, soleZ:l.sole, ceilZ:l.ceil }; if(l.kind==='open') d.open=true; decks[l.id]=d; }
      const lampAt={}; for(const l of LAMPS) lampAt[l.id]=at(l.pos);
      lampAt.searchlight=lampAt.search; lampAt.deckFloods=[lampAt.deck];
      return { schema:'hidden-harbours/hull-walk@1', rig:V.rig, exportSymbol:V.sym, hull:V.id, label:V.label, kind:'cabin', units:'metres', frame:FRAME,
        loa_m:q3(L), beam_m:q3(2*wsMax), draught_m:DWL, DWL, cockpitZ:DECK, cell:{ W:tables.W, H:tables.H, pivot:tables.pivot, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:ORDER.slice() },
        tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
        walk:{ radius:R, stepTol:WALK.stepTol, rule:RULE, spawn:Object.assign(near('cockpit',-0.5,lerp(YSTERN,HYaft,0.55)),{area:'cockpit'}), areas },
        house:{ door:doorGeo(), levels:g2.levels.filter((l)=>l.kind==='hard').map((l)=>l.id), decks },
        anchors:{ helm:at([V.P.helm[0],V.P.helm[1],V.P.helm[2]+0.02]), helmSeat:at(V.seat), helmStand:at(V.P.helm), wheel:at(V.hub), pilot:at(V.P.helm), hauler:at(H), haulerStation:near('cockpit',H[0],H[1]), potTable:at(table), bait:at(bait), stowedPots:at(pots), tubs:V.P.tubs.map((p)=>at(p)), nav:{ port:lampAt.port, star:lampAt.star, stern:lampAt.stern, mast:lampAt.mast }, lamps:lampAt, cabinGlow:at(V.P.glow), painter:at(bow), sternEyes:V.P.stern.map((p)=>at(p)), berths },
        interact, cleats, washboards:[washboard(-1),washboard(1)], _excluded, rock:Object.assign({},V.ROCK), qa:{ fitCheck:fitCheck() } };
    }
    // the house as the window and lamp probes read it: her own walls and glass, in one flat record
    const HOUSE = { kind:'wheelhouse', soleZ:DECK, eaveZ:HZ1, roofZ:V.roof.top, yAft:HYaft, yFwd:V.FYb, hxAt:(y)=>HXat(y), door:{ x0:door.x0, x1:door.x1, z1:door.z1 },
      front:{ yBot:yFront(DECK), yTop:yFront(HZ1), zBot:DECK, glass:{ z0:win.front.z0, z1:win.front.z1, panes:win.front.panes.map((p)=>p.slice()) } },
      sideGlass:{ z0:win.sill, z1:win.head, runs:win.side.map((r)=>[r.y0,r.y1]) }, aftGlass:Object.assign({},win.aft) };
    return { id:V.id, HOUSE, loft:{ L, TH, DECK, station:V.station, sheerZ:sheer, halfAtZ:half }, label:V.label, kind:'cabin', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor:tables.matsFor, walk, fitCheck, render, renderCut, GAIN, BIAS, LN, BAYER, PX, W:tables.W, H:tables.H, pivot:tables.pivot, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, KEY:tables.KEY,
      cell:{ W:tables.W, H:tables.H, pivot:tables.pivot, PX, defaultElev:DEFAULT_ELEV }, schemeIds:tables.schemeIds, defaultScheme:tables.defaultScheme, DWL, cockpitZ:DECK, loa:L, beam:2*wsMax, DIRS:8, order:ORDER.slice(), ROCK:V.ROCK, WHEEL_GEO, WHEEL_HUB:xyz(V.hub), HELM_SEAT:xyz(V.seat), LAMPS:lampRows(), LV, RO, GHOST_ROLES,
      navMounts:(dir,o)=>{ const N=V.P.nav, at=(p)=>painter.at(p,dir,o); return { port:at(N.port), star:at([-N.port[0],N.port[1],N.port[2]]), stern:at(N.stern), mast:at(N.mast) }; },
      WEAR:tables.WEAR, wearFaces:()=>WF.slice(), wearMats:(id,wear)=>tables.matsFor({ scheme:id, wear:wear||{} }), halfAt:half, sheerAt:sheer, V, bandsAt };
  }
