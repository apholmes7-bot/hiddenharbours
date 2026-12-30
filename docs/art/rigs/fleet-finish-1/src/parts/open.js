  // ==== WHAT THE OPEN SKIFFS SHARE (src/parts/open.js): lamps on their brackets, dirt on the sole, marks on the side, a moving layer ====
  const RED = ['#4a100e','#7c1a15','#a8241b','#cf3626','#e2573c'], LIT = { port:'#ff6a52', star:'#57f0a0', white:'#fff2c8' };
  const flatM = (ramp, off) => ({ ramp, off: off || 0, dith: 0 });
  // a thin line laid on a level: a seam, a gap round a lid
  const seamOf = (pen) => (x0,y0,x1,y1,z,w,mat,b,db,z1) => { const dx=x1-x0, dy=y1-y0, m=Math.hypot(dx,dy)||1, a=-dy/m*w/2, c=dx/m*w/2, zb=z1==null?z:z1; pen.face([[x0-a,y0-c,z],[x0+a,y0+c,z],[x1+a,y1+c,zb],[x1-a,y1-c,zb]],mat,b,db==null?0.008:db,[0,0,1]); };
  // a lid let into a floor: the gap round it, the lid, two hinges and a ring
  function lidOf(pen, seam, x0,x1,y0,y1,z,mat,b,gap,iron){ pen.face([[x0,y0,z+0.004],[x1,y0,z+0.004],[x1,y1,z+0.004],[x0,y1,z+0.004]],mat,b,0.010,[0,0,1]);
    for(const [a,c,d,e] of [[x0,y0,x1,y0],[x1,y0,x1,y1],[x1,y1,x0,y1],[x0,y1,x0,y0]]) seam(a,c,d,e,z+0.006,0.034,mat,gap,0.014);
    pen.block([(x0+x1)/2,y0+0.09,z+0.012],[0.045,0.022,0.010],iron,0.8,0.02); }
  // a sidelight: a bracket off the rail, a dark hood round three sides of the glass
  function sidelight(pen, LAMPS, side, p, zr, base, hood, on){ const nm=side<0?'port':'star', x=p[0]; LAMPS.push({ id:nm, kind:'sidelight', pos:p, on });
    pen.span(x-side*0.05,x+side*0.055,p[1]-0.075,p[1]+0.075,zr-0.045,zr+0.012,base,0.3,0.02);
    pen.block([x-side*0.045,p[1],p[2]+0.012],[0.014,0.07,0.05],hood,-1.2,0.03); pen.block([x,p[1]-0.06,p[2]+0.012],[0.045,0.014,0.05],hood,-1.2,0.03); pen.block([x,p[1],p[2]+0.062],[0.055,0.07,0.012],hood,-0.6,0.03);
    pen.block(p,[0.035,0.048,0.046],side<0?'red':'grn',1.2,0.04,{ lit:LIT[nm], lamp:nm }); }
  // the all-round white: a pole from z0 up to its lantern at p
  function lantern(pen, LAMPS, p, z0, pole, hood, glass, on){ LAMPS.push({ id:'mast', kind:'masthead', pos:p, on });
    pen.span(p[0]-0.05,p[0]+0.05,p[1]-0.05,p[1]+0.05,z0,z0+0.035,hood,-0.5,0.02); pen.bar([p[0],p[1],z0+0.02],[p[0],p[1],p[2]-0.07],0.022,pole,0.6,0.03);
    pen.block([p[0],p[1],p[2]-0.06],[0.045,0.045,0.018],hood,-1.2,0.03); pen.block(p,[0.038,0.038,0.045],glass,9,0.04,{ lit:LIT.white, lamp:'mast' }); pen.block([p[0],p[1],p[2]+0.058],[0.045,0.045,0.015],hood,-1.2,0.03); }
  // dirt trodden into a level floor, in strips along her; half(y) is how far out it may lie
  function dirtOf(WF, half){ let seed=1; return (mat,x0,x1,ya,yb,w,z,b,db)=>{ for(const [p,q,a,c,heart] of stainStrips(x0,x1,ya,yb,w,seed++)){ const m=Math.min(half(a),half(c)); if(Math.abs((p+q)/2)+0.02>m) continue; const X=(x)=>Math.max(-m,Math.min(m,x));
      WF.push({ v:facing([[X(p),a,z],[X(q),a,z],[X(q),c,z],[X(p),c,z]],[0,0,1]), mat, b:b-(heart?0.75:0), db:db+(heart?0.002:0), lv:LV.main_deck, ro:RO.floor, it:false }); } }; }
  // scum and rubs along one strake: skin(side,u,f), the strake from f0 to f1, painted at tone b
  function markOf(WF, skin, NS){ return (side,mat,ua,ub,f0,f1,b,db,at,n)=>{ const out=[side,0.1,-0.1], C=alongCuts(ua,ub,n||14,NS);
    for(let j=0;j+1<C.length;j++){ const a=C[j], c=C[j+1], qa=at((a-ua)/(ub-ua)), qb=at((c-ua)/(ub-ua)); if(!qa||!qb) continue; const i=Math.min(NS-1,Math.floor((a+c)/2*NS)), u0=i/NS, u1=(i+1)/NS;
      const raw=[skin(side,u0,f0),skin(side,u1,f0),skin(side,u1,f1),skin(side,u0,f1)], v=facing(raw,out), rev=v!==raw, sa=clamp01((a-u0)*NS), sb=clamp01((c-u0)*NS);
      WF.push(Object.assign(wMark({ v, b, db },[[sa,qa[0]],[sb,qb[0]],[sb,qb[1]],[sa,qa[1]]].map(([p,t])=>[p,rev?1-t:t]),mat,out),{ lv:LV.hull, ro:RO.shell, it:false })); } }; }
  // a moving part drawn in the hull's own cell: she hides it where she is nearer the eye, and only its own pixels are kept
  function layerOf(P, W, H, base, layer, o, T){ const z0=new Float32Array(W*H), z1=new Float32Array(W*H); P.paint(base,Object.assign({},o,{ zbuf:z0 }),T); const out=P.paint(base.concat(layer),Object.assign({},o,{ zbuf:z1 }),T);
    for(let i=0;i<W*H;i++) if(!(z1[i]<z0[i])) out[i]=null; return P.toRGBA(out); }
  // the walker's room on a sole between raking sides: boots 0.15 m either side of the centre stay on it; the shoulders pass over the rail
  const STANCE = 0.15, solePoly = (half, ys) => { const r=ys.map((y)=>[q3(Math.max(0.02,Math.floor((half(y)-STANCE)*1000)/1000)),y]); return r.concat(r.slice().reverse().map((p)=>[-p[0],p[1]])); };
  const stripPoly = (side, ys, inner, half) => { const r=ys.map((y)=>[q3(side*inner),y]), s=ys.slice().reverse().map((y)=>[q3(side*Math.floor((half(y)-STANCE)*1000)/1000),y]), p=side>0?s.reverse().concat(r.reverse()):r.reverse().concat(s.reverse()); let a=0; p.forEach((q,i)=>{ const n=p[(i+1)%p.length]; a+=q[0]*n[1]-n[0]*q[1]; }); return a<0?p.reverse():p; };