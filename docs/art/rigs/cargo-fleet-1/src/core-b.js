  // ==== SHIPYARD CORE, part B: fittings ====================================================================
  const R_=0.23, WALL=0.08, BIG=L>80;                      // on the longest ships the smallest trims are left off: nobody sees them at that size
  // a rail along points [x,y,z] (their feet): stanchions, a top rail and a middle rail. skip: stretches left open (a gate)
  function rail(pts,h,m,o){ o=o||{}; m=m||'house'; h=h||1.0; for(let i=0;i<pts.length;i++){ const p=pts[i]; if(!(o.noPost&&o.noPost.includes(i))) add(tube(p,[p[0],p[1],p[2]+h-0.03],0.031,m,-0.2));
      if(i+1<pts.length&&!(o.skip&&o.skip.includes(i))){ const q=pts[i+1]; add(tube([p[0],p[1],p[2]+h],[q[0],q[1],q[2]+h],0.036,m,0.3)); add(tube([p[0],p[1],p[2]+h*0.52],[q[0],q[1],q[2]+h*0.52],0.024,m,0)); } } }
  function railLine(a,b,z,h,m,o){ m=m||'house'; h=h||1.0; const n=Math.max(1,Math.round(Math.hypot(b[0]-a[0],b[1]-a[1])/((o&&o.step)||1.7))); for(let i=0;i<=n;i++){ const x=lerp(a[0],b[0],i/n), y=lerp(a[1],b[1],i/n); add(tube([x,y,z],[x,y,z+h-0.03],0.031,m,-0.2)); } add(tube([a[0],a[1],z+h],[b[0],b[1],z+h],0.036,m,0.3)); add(tube([a[0],a[1],z+h*0.52],[b[0],b[1],z+h*0.52],0.024,m,0)); }
  const GATES=[];                                            // gaps in the ship's side: { id, side, y, w }
  function hullRail(s,y0,y1,step,m,o){ const gs=GATES.filter(g=>g.s===s&&g.y>y0&&g.y<y1).sort((a,b)=>a.y-b.y), P=(y)=>{ const z=sheerAt(y); return [s*(half(y,z)-0.13),y,z+0.05]; }; let a=y0;
    const run=(p,q)=>{ if(q-p<0.4) return; const n=Math.max(1,Math.round((q-p)/step)), v=[]; for(let i=0;i<=n;i++) v.push(P(lerp(p,q,i/n))); rail(v,(o&&o.h)||0.95,m,o); };
    for(const g of gs){ run(a,g.y-g.w/2); a=g.y+g.w/2; } run(a,y1); }
  const chainRun=(A,B,m)=>{ const d=vs(B,A), n=Math.max(2,Math.round(Math.hypot(...d)/(BIG?0.34:0.26))), f=[]; for(let i=0;i<n;i++){ const p=va(A,vm(d,(i+0.12)/n)), q=va(A,vm(d,(i+0.88)/n)); f.push(...beam(p,q,i&1?0.16:0.07,i&1?0.07:0.14,m||'iron',i&1?0.9:0.2,{caps:0})); } add(f); };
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
  function ladderV(x,y,z0,z1,n,m){ const t=[n[1],-n[0],0], o=vm([n[0],n[1],0],0.12); for(const s of [-1,1]) add(tube(va(va([x,y,z0],o),vm(t,s*0.23)),va(va([x,y,z1],o),vm(t,s*0.23)),0.035,m||'steel',0.2)); for(let z=z0+0.26;z<z1-0.06;z+=BIG?0.44:0.34){ const p=va(va([x,y,z],o),vm(t,-0.23)), q=va(va([x,y,z],o),vm(t,0.23)); add(fc([],[p,q,va(q,[0,0,0.07]),va(p,[0,0,0.07])],m||'steel',0.7,0,[n[0],n[1],0.01])); } }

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
  function block(b){ b.lean=b.lean||0; if(BIG&&b.eyebrow==null) b.eyebrow=0; BLOCKS.push(b); const m=b.mat||'house', H=b.z1-b.z0; at(b.lv,'wall'); const Yf=(z)=>b.y1+b.lean*(z-b.z0)/H;
    const wall=(face)=>{ const xw=face==='aft'||face==='fwd', n=DN[face], ds=DOORS.filter(d=>d.blk===b.id&&d.face===face).sort((p,q)=>p.a-q.a), a0=xw?-b.hx:b.y0, a1=xw?b.hx:b.y1, at0=xw?(face==='aft'?b.y0:b.y1):n[0]*b.hx;
      const Q=(s,z,e)=>{ if(face==='fwd') return [s,Yf(z)+e,z]; if(face==='aft') return [s,b.y0-e,z]; return [n[0]*(b.hx+e),s,z]; };
      const quad=(s0,s1,z0,z1,k,mm,e,db)=>{ if(s1-s0<0.01||z1-z0<0.01) return; const end=(s,z)=>(!xw&&s===a1)?Yf(z):s; add(fc([],[Q(end(s0,z0),z0,e||0),Q(end(s1,z0),z0,e||0),Q(end(s1,z1),z1,e||0),Q(end(s0,z1),z1,e||0)],mm||m,k||0,db||0,n)); };
      let s=a0; for(const d of ds){ quad(s,d.a,b.z0,b.z1); quad(d.a,d.b,d.z1,b.z1); quad(d.a,d.b,b.z0,d.z0); s=d.b;
        for(const [p,q,z0,z1] of [[d.a-0.09,d.a,d.z0-0.08,d.z1+0.09],[d.b,d.b+0.09,d.z0-0.08,d.z1+0.09],[d.a,d.b,d.z1,d.z1+0.09],[d.a,d.b,d.z0-0.08,d.z0]]) quad(p,q,z0,z1,-0.2,'steel',0.03,0.03);
        quad(d.a,d.b,d.z0,d.z1,-1.6,'iron',-0.055,0); quad(d.a-0.14,d.b+0.14,d.z1+0.16,d.z1+0.22,0.8,m,0.16,0.03); add(fc([],[Q(d.a-0.14,d.z1+0.22,0.16),Q(d.b+0.14,d.z1+0.22,0.16),Q(d.b+0.14,d.z1+0.27,0),Q(d.a-0.14,d.z1+0.27,0)],m,0.8,0.03,[0,0,1])); }
      quad(s,a1,b.z0,b.z1); const spans=(z0,z1,k,mm,e,db)=>{ let u=a0+0.02; for(const d of ds){ if(z1>d.z0-0.08&&z0<d.z1+0.1){ quad(u,d.a-0.10,z0,z1,k,mm,e,db); u=d.b+0.10; } } quad(u,a1-0.02,z0,z1,k,mm,e,db); };
      if(b.kick!==0) spans(b.z0,b.z0+0.13,-1.4,b.trim||m,0.008,0.01); if(b.shade!==0) spans(b.z1-0.20,b.z1,-1.0,m,0.008,0.01);
      const ws=((b.win||{})[face]||[]).concat(!xw?((b.win||{}).side||[]):[]), taken=ws.map(w=>w[2]==='o'?[w[0]-w[3],w[0]+w[3]]:[w[0],w[1]]).concat(ds.map(d=>[d.a-0.15,d.b+0.15]));
      for(const w of ws){ if(w[2]==='o'){ const [c,z,,r]=w; add(fc([],ngon(8,r+0.09,(p,q)=>Q(c+p,z+q,0.03)),'steel',0.1,0.03,n)); add(fc([],ngon(8,r,(p,q)=>Q(c+p,z+q,0.055)),'glas',0.2,0.05,n)); if(b.eyebrow!==0) quad(c-r-0.06,c+r+0.06,z+r+0.10,z+r+0.16,0.6,m,0.07,0.04); if(ws.indexOf(w)%(BIG?3:2)===0) quad(c-0.07,c+0.08,Math.max(b.z0+0.14,z-r-0.85),z-r-0.10,0,'houseE',0.006,0.012); }
        else { const [c0,c1,z0,z1]=w, k=Math.min(0.12,(c1-c0)*0.2); add(fc([],rrect(c0-0.09,c1+0.09,z0-0.09,z1+0.09,k+0.04).map(([p,q])=>Q(p,q,0.03)),'iron',0.3,0.03,n)); add(fc([],rrect(c0,c1,z0,z1,k).map(([p,q])=>Q(p,q,0.055)),'glas',w[4]||0.2,0.05,n)); if(b.eyebrow!==0) quad(c0-0.1,c1+0.1,z1+0.12,z1+0.18,0.6,m,0.09,0.04); if(!BIG||ws.indexOf(w)%2===0) quad(c0+0.05,c0+0.17,Math.max(b.z0+0.14,z0-0.7),z0-0.10,0,'houseE',0.006,0.012); } }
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
  function crutch(dk,x,y,z0,z1){ add(box(x-0.12,x+0.12,y-0.12,y+0.12,z0,z1-0.25,'gear',{bs:-0.2,bt:0.4})); add(box(x-0.42,x+0.42,y-0.12,y+0.12,z1-0.25,z1-0.10,'gear',{bot:1,bt:0.6})); for(const s of [-1,1]) add(box(x+s*0.36-0.06,x+s*0.36+0.06,y-0.12,y+0.12,z1-0.10,z1+0.30,'gear',{bt:0.6})); if(!BIG||z1-z0>5) for(const s of [-1,1]) add(beam([x,y+s*0.8,z0],[x,y,z0+(z1-z0)*0.6],0.10,0.12,'gear',-0.4)); if(dk) ob(dk,x-0.2,x+0.2,y-0.8,y+0.8); }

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
