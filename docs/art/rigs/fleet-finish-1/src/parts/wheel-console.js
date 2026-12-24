  const WHEEL_GEO = { rad:0.175, rimIn:0.146, rake:-12, knobs:8, spokes:8, seg:14, hubR:0.052 };
  const WHEEL_LOCK = 1.5;                                        // turns each way, matching wheelRig
  function wheelFaces(deg){
    const G=WHEEL_GEO, r=G.rake*DEG, out=[];
    const P0=[WHEEL_HUB.x, WHEEL_HUB.y, WHEEL_HUB.z];
    const n=[0,-Math.cos(r),Math.sin(r)];                        // axis: aft and a touch up
    const e1=[1,0,0], e2=[0,Math.sin(r),Math.cos(r)];            // in-plane basis
    const at=(rho,th,off)=>[ P0[0]+rho*(Math.cos(th)*e1[0]+Math.sin(th)*e2[0])+n[0]*off,
                             P0[1]+rho*(Math.cos(th)*e1[1]+Math.sin(th)*e2[1])+n[1]*off,
                             P0[2]+rho*(Math.cos(th)*e1[2]+Math.sin(th)*e2[2])+n[2]*off ];
    const push=(v,mat,b,db)=>out.push({v,mat,b:b||0,db:db==null?0.30:db,tag:1});
    const th0=(deg||0)*DEG + Math.PI/2;   // 0 deg = king spoke straight up
    // rim: front annulus + outer edge, segment by segment
    for(let k=0;k<G.seg;k++){
      const a0=th0+2*Math.PI*k/G.seg, a1=th0+2*Math.PI*(k+1)/G.seg;
      push([at(G.rimIn,a0,0.016),at(G.rad,a0,0.016),at(G.rad,a1,0.016),at(G.rimIn,a1,0.016)],'blk',0.55);
      push([at(G.rad,a0,0.016),at(G.rad,a0,-0.012),at(G.rad,a1,-0.012),at(G.rad,a1,0.016)],'blk',-0.35);
    }
    // spokes, king spoke in cove gold so the angle reads at 11 px
    for(let k=0;k<G.spokes;k++){
      const a=th0+2*Math.PI*k/G.spokes, w=0.019;
      const ta=a+Math.PI/2, wx=w*(Math.cos(ta)*e1[0]+Math.sin(ta)*e2[0]),
            wy=w*(Math.cos(ta)*e1[1]+Math.sin(ta)*e2[1]), wz=w*(Math.cos(ta)*e1[2]+Math.sin(ta)*e2[2]);
      const A=at(G.hubR*0.8,a,0.012), B=at(G.rimIn+0.004,a,0.012);
      const off=(p,s)=>[p[0]+wx*s,p[1]+wy*s,p[2]+wz*s];
      push([off(A,1),off(B,1),off(B,-1),off(A,-1)], k===0?'gold':'moto', k===0?0.7:0.45);
      // turned knob on the rim
      const K=at(G.rad+0.030,a,0.006), kw=0.024;
      push([off(K,1),[K[0]+n[0]*0.026+wx,K[1]+n[1]*0.026+wy,K[2]+n[2]*0.026+wz],
            [K[0]+n[0]*0.026-wx,K[1]+n[1]*0.026-wy,K[2]+n[2]*0.026-wz],off(K,-1)], k===0?'gold':'blk', 0.1);
      void kw;
    }
    // hub boss
    for(let k=0;k<8;k++){
      const a0=th0+2*Math.PI*k/8, a1=th0+2*Math.PI*(k+1)/8;
      push([P0,at(G.hubR,a0,0.020),at(G.hubR,a1,0.020),P0],'moto',0.8);
    }
    return out;
  }
  function wheelDeg(o){
    o=o||{};
    if(o.deg!=null) return o.deg;
    const turns=o.turns==null?WHEEL_LOCK:o.turns;
    return Math.max(-1,Math.min(1,o.steer||0))*turns*360;
  }
