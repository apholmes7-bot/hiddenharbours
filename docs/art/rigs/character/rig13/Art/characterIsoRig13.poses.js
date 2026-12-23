/* Hidden Harbours — characterIsoRig13 POSE LIBRARY (pass 8's clips, retargeted per build). Every clip the game ships, authored from scratch against
   the pass-8 skeleton. A pose is an INTENT: pelvis, four spine angles, ankle targets (world or pelvis frame), palm
   targets (chest frame, or world read through the unrocked chest), a face, a tool attitude, contract pins. The
   solver in characterIsoRig13.js turns it into bone locals; nothing here touches a bone.

   Laws kept from the shipped rigs:
     · frames and ms are rig 6's, to the frame (the ANIMS table lives in the core and is gated).
     · world contracts are world metres and clamp to the figure's reach, reporting what they did.
     · the rod's attitude tables (pitch / bend per frame) are rig 6's, so RodIso's bake and release timing hold.
     · one-shots that hand off are BUILT from the clip they hand to (idle at the dock / deck, astride frame 0),
       never re-typed, so the seams are exact and the goldens assert it.
   New:
     · walk and run plant their stance foot at constant ground speed (0.727 m/s, 2.0 m/s — rig 6's averages), so
       an engine moving the figure at that speed shows no skate.
     · oars_row is a braced standing stroke (two per loop); the legs no longer walk while rowing.
   Pass 9: body-relative targets go through K.bp (a hand point on the Fisher -> the same place on this build) and
   K.ft (a foot placement); strides, lifts and reaches scale by K.k. World contracts are untouched. 
   10.1: boarding bends to a rail below the arm's reach (reachDown); the hauler's grips and the reach clip's bracing hand are held in reach.
   10.3: the sleeper lies centred on the pivot (the pelvis at y = pelvisZ - heightM / 2, was -0.18 m), so the 80 x 104 cell holds the
   lying body at every facing; the saddle mounts turn the swing leg's knee about the leg from the standing pole to the seated pole
   (10.2 flipped it in one frame as the foot crossed beside the hip: up to 179 deg at the hip).
   10.3 arm clearance (2026-11-20): dig, hauler and strike keep the left forearm and palm out of the torso. Only left-arm keys moved
   (elbow poles, the dig's top hand, the strike's last grip); every hand still meets its tool or line, and no other clip changed.
   10.3 dig blade (2026-11-20): the dig's hand keys, lean and yaw are re-authored as a stab, a lever and a lift, with a knee-bend track
   (drop), so the shovel's blade reaches the ground at the low point at every facing; its keys are laid out so each phase owns its
   share of the game's even strike sweep (stab 1 frame, blade in the ground 2, lever 2, lift 3, recovery 1). Only the dig clip changed.
   10.3 idle pass 2 (2026-12-03): three idle fidgets added (idleLook, idlePockets, idleSky) and two re-authored in place (idleShift, idleScratch,
   same ids and timing). Every idle fidget starts and ends on idle frame 0 and keeps both feet on their ground points (the rock in
   idlePockets lifts a heel or a toe about the other end of the sole, which holds). idleHips and every other clip are unchanged.
   */
(function (root) {
  'use strict';
  const C8 = root.CharacterIso13;
  if(!C8){ console.warn('characterIsoRig13.poses.js: load Art/characterIsoRig13.js first'); return; }
  C8.definePoses(function (L) {
    const { DEG, TAU, vadd, vsub, vmul, vlen, vnorm, vlerp, vcross, clamp01, lerp, sm, seg, frac, sn, cs, bez, keys, ftab, hangC, baseIntent, bodyOf, blendIntent, fkp, mV, mTV, mM, Rx, Rz, eul } = L;
    const G=(s)=>s==='L'?-1:1;
    const face=(I,e,b,m)=>{ I.face={ eyes:e||'open', brows:b||'flat', mouth:m||'flat' }; };
    const breath=(I,u,k)=>{ k=k==null?1:k; I.chest.pitch=(I.chest.pitch||0)-1.1*k*sn(u); I.pelvis.p[2]+=0.002*k*sn(u); I.head.pitch=(I.head.pitch||0)+0.6*k*sn(u,0.1); };
    const cp=(o)=>JSON.parse(JSON.stringify(o));
    function copyIntent(I,J){ for(const k of ['pelvis','spine','chest','neck','head','legs','arms','face']) I[k]=cp(J[k]);
      for(const k of ['pelvis','spine','chest','neck','head']) for(const a of ['yaw','pitch','roll']) if(typeof I[k][a]!=='number') I[k][a]=0; }
    /* 13.0: a foot turned out rolls along its own line, so the heel or toe it rolls over stays put on the ground */
    const rollFoot=(p,pitch,h,fk,yaw)=>{ const q=footPivot(p,pitch,h,fk), r=q[1]-p[1], t=yaw*DEG; return [q[0]+r*Math.sin(t), p[1]+r*Math.cos(t), q[2]]; };
    function footPivot(p,pitch,h,fk){ if(!pitch) return p.slice(); fk=fk||1; const t=Math.abs(pitch)*DEG, c=Math.cos(t), s=Math.sin(t);
      if(pitch>0){ const toe=0.178*fk; return [p[0], p[1]+toe-toe*c+h*s, p[2]-h+toe*s+h*c]; }
      const heel=0.083*fk; return [p[0], p[1]-heel+heel*c-h*s, p[2]-h+heel*s+h*c]; }

    /* a palm target held inside the arm's reach, read through the chest as the intent now stands (a hand in transit, or on a free path) */
    /* the chest as the solver will see it: the elder's stoop is added after the pose (intentOf), so a reach worked out here adds it too */
    const stooped=(I,K)=>{ const so=K.stoop||0; return so ? { pelvis:I.pelvis, spine:Object.assign({}, I.spine, { pitch:(I.spine.pitch||0)+so*0.5 }), chest:Object.assign({}, I.chest, { pitch:(I.chest.pitch||0)+so*0.5 }) } : I; };
    function inReach(I,K,s,w,margin){ const D=K.D, sk=K.B.sk, Bf=bodyOf(stooped(I,K),K.B), shw=fkp(Bf.Wc, sk.rest[sk.ix['shoulder_'+s]]), arm=D.upper+D.fore+D.palmLen-(margin==null?0.004:margin), d=vsub(w,shw), dl=vlen(d);
      return dl>arm ? vadd(shw, vmul(d, arm/dl)) : w.slice(); }
    /* the hang-to-target blend the solver would make, done here so the in-between frames stay in reach; at k = 1 the target is exact */
    /* 10.1: a grip below the arm's reach (a low rail for a tall body) is made by bending: the least extra forward lean, then knee bend, that
       brings w into reach, added at weight k. Returns the share of the bend it needed (0 when the grip was already in reach). */
    function reachDown(I,K,s,w,k){ if(!(k>0)) return 0; const D=K.D, sk=K.B.sk, arm=D.upper+D.fore+D.palmLen-0.006;
      const at=(q)=>{ const la=34*Math.min(1,2*q), dr=0.26*K.k.l*Math.max(0,2*q-1);
        return { pelvis:Object.assign({}, I.pelvis, { p:[I.pelvis.p[0],I.pelvis.p[1],I.pelvis.p[2]-dr] }), spine:Object.assign({}, I.spine, { pitch:(I.spine.pitch||0)+0.6*la }), chest:Object.assign({}, I.chest, { pitch:(I.chest.pitch||0)+0.4*la }), la, dr }; };
      const fits=(q)=>{ const J=at(q), Bf=bodyOf(stooped(J,K),K.B); return vlen(vsub(w, fkp(Bf.Wc, sk.rest[sk.ix['shoulder_'+s]])))<=arm; };
      if(fits(0)) return 0; let lo=0, hi=1; if(fits(1)) for(let i=0;i<22;i++){ const m=(lo+hi)/2; if(fits(m)) hi=m; else lo=m; }
      const J=at(hi), kk=clamp01(k); I.pelvis.p=[I.pelvis.p[0],I.pelvis.p[1],I.pelvis.p[2]-J.dr*kk];
      I.spine.pitch=(I.spine.pitch||0)+0.6*J.la*kk; I.chest.pitch=(I.chest.pitch||0)+0.4*J.la*kk; I.head.pitch=(I.head.pitch||0)-0.3*J.la*kk; return hi; }
    function blendArm(I,K,s,c,w,k,el){ if(k<=0){ I.arms[s]={ c:c.slice(), el }; return; } const Bf=bodyOf(stooped(I,K),K.B), p=vlerp(fkp(Bf.Wc,c), w, clamp01(k)); I.arms[s]={ w: k<1 ? inReach(I,K,s,p) : p, el }; }

    /* ================= base ================= */
    const IDLE_BREATH={ dip:0.015, sway:0.009, roll:0.7, chest:1.7, arm:0.007 };
    function idle(u,I,K){ const D=K.D;
      /* 13.0: the breath can be seen. Rig 12's moved the head 2.5 mm, a tenth of a pixel; the knees now give IDLE_BREATH.dip through the
         breath, the chest opens and the arms ride out with it, so the head and shoulders come down one row and up again. Frame 0 is rig 12's
         to the last digit (every clip that starts or ends on idle meets it). */
      const dip=IDLE_BREATH.dip*K.k.l*(cs(u)-1)/2;
      I.pelvis.p=[IDLE_BREATH.sway*K.k.x*sn(u), 0, D.pelvisZ-0.018+0.0025+dip]; I.pelvis.roll=-1.4+IDLE_BREATH.roll*sn(u); I.pelvis.yaw=1.5;
      I.spine.roll=1.6; I.chest.roll=0.4; I.spine.yaw=-1; I.spine.pitch=0;
      I.legs.L={ p:K.ft(-0.100,0.024), yaw:-8 }; I.legs.R={ p:K.ft(0.092,-0.012), yaw:7 };
      for(const s of ['L','R']){ const c=hangC(s,D); c[1]+=0.008*sn(u,G(s)*0.12); c[0]+=G(s)*IDLE_BREATH.arm*(1-cs(u))/2; I.arms[s]={ c }; }
      breath(I,u,IDLE_BREATH.chest); I.head.roll=-0.8; I.neck.pitch=2;
      const X=C8.STANCES[K.B.b.stance]; if(X && K.B.b.stance!=='plain' && !K.plain && !K.cd.carry && C8.STANCE_CLIPS.indexOf(K.cd.name)>=0) stanceOn(I,K,X);
    }
    /* 12.0: the build's stance, laid over the idle pose (STANCES in the rig). The hands of pockets and folded are found in the world and
       handed on as chest-frame points with a pole, so a fidget's arm path starts from them as it starts from a hanging hand. */
    const STANCE_FX={ neck:0.60, head:0.25, hips:[0.040,-0.005,0.045], hipsEl:[0.75,-0.85,-0.45], pocket:[0.050,0.030,-0.075], pocketEl:[0.35,-1,-0.1], foldR:[-0.118,0.112,-0.004], foldL:[0.126,0.128,-0.040], foldEl:[0.95,-0.16,-0.62] };
    function stanceOn(I,K,X){ const D=K.D, k=K.k, sk=K.B.sk, ix=sk.ix;
      if(X.roll0){ I.pelvis.roll=0; I.spine.roll=0; I.chest.roll=0; I.pelvis.yaw=0; I.spine.yaw=0; }
      if(X.shift){ I.pelvis.p[0]+=X.shift*k.x; I.pelvis.roll-=X.hipRoll; I.spine.roll+=X.hipRoll*0.75; I.chest.roll+=X.hipRoll*0.15; }
      if(X.drop) I.pelvis.p[2]-=X.drop*k.l;
      if(X.stoop){ const so=Math.max(-(K.stoop||0), X.stoop); I.spine.pitch=(I.spine.pitch||0)+so*0.5; I.chest.pitch=(I.chest.pitch||0)+so*0.5; I.neck.pitch=(I.neck.pitch||0)-so*STANCE_FX.neck; I.head.pitch=(I.head.pitch||0)-so*STANCE_FX.head; }
      if(X.fwd) I.pelvis.p[1]-=X.fwd*k.l*0.5;
      if(X.pitch){ I.spine.pitch=(I.spine.pitch||0)+X.pitch*0.6; I.chest.pitch=(I.chest.pitch||0)+X.pitch*0.4; I.head.pitch=(I.head.pitch||0)-X.pitch*0.5; }
      if(X.feet) for(const s of ['L','R']){ const g=G(s), L=I.legs[s]; L.p=[L.p[0]*X.feet.w, L.p[1], L.p[2]]; L.yaw+=g*X.feet.yaw; }
      if(X.free){ const L=I.legs.L; L.p=[L.p[0]-X.free.out*k.f, L.p[1]+X.free.fwd*k.l, L.p[2]]; L.yaw+=X.free.yaw; }
      if(X.head){ I.head.pitch=(I.head.pitch||0)+X.head.pitch; I.head.roll=(I.head.roll||0)+X.head.roll; }
      if(X.back) for(const s of ['L','R']) I.arms[s].c[1]-=X.back*k.a;
      if(X.arms==='pockets' || X.arms==='folded' || X.arms==='hips'){ const Bf=bodyOf(stooped(I,K),K.B), F=STANCE_FX, toC=(w)=>mTV(Bf.Wc.R, vsub(w, Bf.Wc.p));
        for(const s of ['L','R']){ const g=G(s);
          if(X.arms==='hips'){ const hip=fkp(Bf.Wp, sk.rest[ix['hip_'+s]]), w=inReach(I,K,s,vadd(hip, [g*F.hips[0]*k.x, F.hips[1], F.hips[2]]));
            I.arms[s]={ c:toC(w), el:[g*F.hipsEl[0],F.hipsEl[1],F.hipsEl[2]] }; }
          else if(X.arms==='pockets'){ const hip=fkp(Bf.Wp, sk.rest[ix['hip_'+s]]), w=inReach(I,K,s,vadd(hip, [g*F.pocket[0]*k.x, F.pocket[1]*k.l, F.pocket[2]*k.l]));
            I.arms[s]={ c:toC(w), el:[g*F.pocketEl[0],F.pocketEl[1],F.pocketEl[2]] }; }
          else { I.meta.folded=true; const f=s==='R' ? F.foldR : F.foldL, out=(D.td/1.08-1)*0.11+D.belly*0.5+D.bust*0.8;
            I.arms[s]={ c:[f[0]*k.x, f[1]*k.a+out, f[2]*k.a], el:[g*F.foldEl[0],F.foldEl[1],F.foldEl[2]] }; } } }
    }
    const idleAt=(K,dz,dx)=>{ const J=baseIntent(K.D); idle(0,J,K); const d=[dx||0,0,dz||0];
      J.pelvis.p=vadd(J.pelvis.p,d); for(const s of ['L','R']) J.legs[s].p=vadd(J.legs[s].p,d); return J; };
    /* the idle fidgets' clock: 0 on frame 0, 1 on the last frame (a one-shot's last frame is u = (n-1)/n) */
    const fidgetT=(u,K)=>{ const n=C8.ANIMS[K.anim].frames; return clamp01(u*n/Math.max(1,n-1)); };
    /* the idle fidgets' sizes, metres and degrees: a pixel or two at 32 px/m */
    /* 10.3 idle pass 2 (2026-12-03): the shift is foot to foot with both feet planted (shiftKeys: -1 the weight on the left foot, +1 on the
       right). The scratch's hand rides up the front of the chest to the jaw with the elbow low and out (not back: in profile a back pole
       stuck it out behind the body), then over the temple to behind the crown, the elbow rising out to the side only over the last
       stretch (armPath: even speed along the path). Before, the pole flipped from down to up past the ear: 80 deg at the shoulder in one
       frame, and the frame before it held the arm out level like a pointing arm. */
    const IDLE_FX={ shiftX:0.072, shiftDrop:0.016, hipRoll:5.5, stepOut:0.045, stepLift:0.034, stepOutT:[0.04,0.24], stepInT:[0.80,0.97], shiftKeys:[[0,0],[0.27,-1],[0.40,-1],[0.64,1],[0.78,1],[1,0]],
      scratchX:-0.040, scratchBack:0.260, scratchUp:0.020, rub:0.018, scratchElLow:[0.6,0,-0.8], scratchElEar:[0.6,0.6,-0.5], scratchEl:[0.9,0.3,-0.2], scratchChest:[-0.04,0.08,0.30], scratchEar:[0.14,0.04,0.04], scratchNod:6, scratchTilt:5,
      hipsOut:0.060, hipsBack:0.020, hipsUp:0.060, hipsEl:[1,-0.5,0.1], leanBack:5, hipsFwd:0.012 };
    /* idleLook: the turn in degrees (+ the figure's right), keyed over the clip: to the left, across to the right, on round over the right shoulder,
       back; split over the body from the hips up (the shares sum to 1), the eyes leading past eyesAt deg */
    const IDLE_LOOK={ keys:[[0,0],[0.14,-55],[0.29,-55],[0.48,50],[0.57,50],[0.69,125],[0.81,125],[1,0]],
      split:{ pelvis:0.08, spine:0.16, chest:0.20, neck:0.24, head:0.32 }, eyesAt:20, outUp:-2, backDown:4 };
    /* idlePockets: hands in, one rock up onto the toes and back onto the heels (rock: +1 the heels up by toe deg, -1 the toes up by heel deg),
       hands out. The palm sits in the front pocket: from the hip joint, out, forward and down (m). */
    const IDLE_POCKETS={ handsIn:[0.03,0.24], handsOut:[0.76,0.97], rock:[[0,0],[0.24,0],[0.36,1],[0.48,0],[0.59,-1],[0.71,0],[1,0]],
      toe:14, heel:11, fwd:0.024, back:0.022, lean:2.5, pocket:[0.035,0.065,-0.055], el:[0.7,-0.8,-0.1], elHang:[0.12,-1,-0.1] };
    /* idleSky: the right hand up to the brow as a visor, the head tipped up, a look along the sky to the left and the right, then down.
       brow: the palm's place from the head centre (m: the figure's right, forward, up); chest (from the hanging hand) and chin (from the brow): the hand's
       path on the way up, with an elbow pole at each (chest frame) */
    const IDLE_SKY={ up:[0.03,0.38], down:[0.68,0.97], pitch:-14, neckShare:0.4, lean:3, scan:[[0,0],[0.38,0],[0.48,-18],[0.60,16],[0.68,16],[0.78,0],[1,0]],
      brow:[0.03,0.075,0.06], chest:[-0.04,0.14,0.26], chin:[0.03,0.06,-0.13], elHang:[0.12,-1,-0.1], elChest:[0.35,-0.6,-0.7], elChin:[0.8,-0.1,-0.6], elBrow:[1,0.05,-0.15], eyesAt:8 };
    const STANCE_MOVE={ lift:0.035, L:[0.04,0.50], R:[0.50,0.96], arm:[0.10,0.90], body:[0.05,0.95], round:0.075 };
    function stanceMove(t,I,K){ const A=idleAt(K,0,0), B=idleAt(Object.assign({}, K, { plain:true }),0,0), X=STANCE_MOVE; copyIntent(I,A);
      blendIntent(I,B,seg(t,X.body[0],X.body[1])); I.plant={ L:true, R:true };
      for(const s of ['L','R']){ const q=seg(t,X[s][0],X[s][1]), a=A.legs[s], b=B.legs[s], moves=vlen(vsub(a.p,b.p))>1e-6 || Math.abs((a.yaw||0)-(b.yaw||0))>1e-6;
        const p=vlerp(a.p,b.p,q); if(moves){ p[2]+=X.lift*K.k.l*Math.sin(Math.PI*clamp01((t-X[s][0])/(X[s][1]-X[s][0]))); if(q>0 && q<1) I.plant[s]=false; }
        I.legs[s]={ p, yaw:lerp(a.yaw||0,b.yaw||0,q) };
        const g=G(s), a0=A.arms[s], b0=B.arms[s], far=vlen(vsub(a0.c,b0.c))>0.12, mid=vadd(vlerp(a0.c,b0.c,0.5), [g*0.02, far ? X.round*K.k.a : 0, 0]), pole=[g*0.12,-1,-0.1];
        const w=seg(t,X.arm[0],X.arm[1]), P=armPath(w, [a0.c, mid, b0.c], [a0.el||pole, vlerp(a0.el||pole, b0.el||pole, 0.5), b0.el||pole]);
        I.arms[s]={ c: w<=0 ? a0.c.slice() : w>=1 ? b0.c.slice() : P.c, el: w<=0 ? a0.el : w>=1 ? b0.el : P.el }; if(!I.arms[s].el) delete I.arms[s].el; }
      face(I, A.face.eyes, A.face.brows, A.face.mouth); }
    /* 12.0: idleStretch: hand, the palm's place from the hip joint (m: out, back, up); idleCap: peak, the palm's place from the head centre on a
       regular head (m: the figure's right, forward, up); idleBounce: rock +1 = the heels up by toe deg */
    const IDLE_STRETCH={ up:[0.04,0.30], down:[0.74,0.97], lean:11, chin:9, fwd:0.030, roll:5, side:[[0,0],[0.38,0],[0.48,-1],[0.60,1],[0.70,0],[1,0]],
      hand:[0.030,-0.110,0.080], el:[0.8,-0.65,-0.65] };
    const IDLE_CAP={ up:[0.03,0.42], down:[0.58,0.98], dip:9, tilt:-3, tug:[[0,0],[0.40,0],[0.48,1],[0.54,0.25],[0.58,0],[1,0]],
      peak:[0.060,0.070,0.110], chest:[-0.04,0.14,0.26], chin:[0.02,0.06,-0.20], elHang:[0.12,-1,-0.1], elChest:[0.35,-0.6,-0.7], elChin:[0.6,0.1,-0.8], elPeak:[0.55,0.45,-0.7] };
    const IDLE_BOUNCE={ toe:44, fwd:0.020, chin:8, chest:3, armOut:0.060, armBack:-0.050, armUp:0.110, dip:0.040, rock:[[0,0],[0.12,0],[0.28,1],[0.44,0],[0.60,1],[0.78,0],[1,0]], dips:[[0,0],[0.12,1],[0.24,0],[0.44,1],[0.56,0],[0.78,0.6],[1,0]] };
    /* a planted foot rocked about its toe (pitch > 0, the heel up) or its heel (pitch < 0, the toe up): the ankle that keeps that ground
       point where it was, the foot's yaw included (the sole lengths are footPivot's) */
    function rockFoot(p,yaw,pitch,fk,h){ if(!pitch) return p.slice(); fk=fk||1; const o=[0, pitch>0 ? 0.178*fk : -0.083*fk, -h], Ry0=Rz(-(yaw||0)*DEG);
      return vadd(p, vsub(mV(Ry0,o), mV(mM(Ry0, Rx(-pitch*DEG)), o))); }
    /* a hand raised along a path of chest-frame points P with elbow poles E, at share q of the path's length: an even speed along the whole
       path (keys() eases every segment, which bunched a lift's travel into one frame), the pole blended by the same measure. q is eased once
       over the whole lift, half smoothstep, so the arm starts and stops softly without a fast middle. */
    function armPath(up,P,E){ const q=lerp(up, sm(up), 0.5), d=[0]; for(let i=1;i<P.length;i++) d.push(d[i-1]+vlen(vsub(P[i],P[i-1])));
      const at=d[d.length-1]*clamp01(q); let i=1; while(i<P.length-1 && at>d[i]) i++;
      const f=clamp01((at-d[i-1])/((d[i]-d[i-1])||1e-9)); return { c:vlerp(P[i-1],P[i],f), el:vlerp(E[i-1],E[i],f) }; }
    /* show the catch: the share of the clip the raise takes (the rest is the lift), the left palm's path on the Fisher (mid, top, peak),
       its elbow pole from the hang to the top, the rod's grip and pitch from the landing's last to the show, and the lean and chin */
    const SHOW_FX={ topAt:8/12, mid:[-0.36,0.18,1.10], top:[-0.42,0.05,1.57], peak:[-0.42,0.05,1.69], el0:[-0.12,-1,-0.1], el1:[-0.6,0.1,-1],
      grip0:[0.15,0.18,0.99], grip1:[0.22,0.10,0.76], pitch0:88.9, pitch1:76, rodYaw:16, leanBack:3, chinUp:4 };
  /* carry the catch: the left palm on the Fisher while he steps round (a bent arm, the fish at his hip, well clear of the deck) and its elbow pole */
    const CARRY_FX={ hand:[-0.31,0.12,0.99], el:[-0.6,-0.7,-0.3] };
  const STOW_FX={ mid:[-0.22,0.16,0.62], front:[-0.07,0.23,0.62], el1:[-0.8,-0.3,-0.5], chinDown:4 };
    /* 13.0 THE WALK. Same eight frames, period, ground speed, stride, heel strike and toe-off as rig 12, so every clip that starts or ends on a
       walk still meets it and the feet stay locked at the same metres a second. What changed is everything between: rig 12 lifted the foot
       straight up in the middle of its swing (`lift` 0.075, a parade step). Now the heel peels up behind, the foot trails with its toe down,
       passes low under the hip and reaches out flat (swing: how high, how early), so the knee stays down. The hips turn and drop toward
       the free leg and the shoulders answer the other way (hipYaw, hipRoll, counter), the head stays level and ahead, and the arms swing from
       the shoulder a little late (armLag), the elbow bending only on the way forward (armBend, foreLag). */
    const WALK={ T:0.88, v:0.727, beta:0.55, lift:0.050, strike:12, toeOff:22, trail:9, width:0.092, toeOut:5, bob:0.015, sway:0.018, hipYaw:9, hipRoll:3.4, counter:2.15, lean:3, arm:0.145, armLen:0.455, armBend:0.07, armLag:0.035, armOut:0.02, drop:0.022 };
    /* a slow walk: eight frames too, its own period (the clip's 150 ms a frame), short soft steps, the arms nearly at rest */
    const WALKSLOW=Object.assign({}, WALK, { T:1.20, v:0.400, beta:0.62, lift:0.036, strike:8, toeOff:16, trail:6, bob:0.009, sway:0.024, hipYaw:5, hipRoll:3.0, counter:1.8, lean:1.5, arm:0.075, armBend:0.04, drop:0.014 });
    /* how a body carries the same walk. Only what does not touch the feet's track on the ground: the hand-offs and the foot lock hold on every body */
    const GAIT_BODY={ m:{ hipYaw:0.9, hipRoll:0.75, counter:1.0, arm:1.05, armOut:0.012 }, f:{ hipYaw:1.15, hipRoll:1.35, counter:0.95, arm:0.92, armOut:0 },
      elder:{ lift:0.62, trail:0.6, hipYaw:0.6, hipRoll:1.15, sway:1.7, bob:0.6, arm:0.55, armBend:1.5, armOut:0.022, counter:0.9 }, child:{ lift:1.12, trail:1.15, hipYaw:1.1, hipRoll:0.9, bob:1.45, arm:1.08, armBend:0.95, armOut:0.026, counter:1.0 } };
    const gaitFor=(K,g)=>{ if(g.run) return g; const b=K.B.b, M=GAIT_BODY[b.age==='child'?'child':b.age==='elder'?'elder':b.sex]||GAIT_BODY.m, o=Object.assign({},g);
      for(const k in M) o[k]= k==='armOut' ? (g.armOut||0)+M[k] : g[k]*M[k]; return o; };
    const RUN ={ T:0.48, v:2.0, beta:0.36, lift:0.15, kick:0.10, strike:6, toeOff:28, width:0.078, toeOut:3, bob:0.020, sway:0.008, hipYaw:7, hipRoll:1.6, lean:10, run:true, drop:0.045 };
    /* stance: the foot runs back at the walk speed exactly — heel strike, flat, toe-off pivoting on the toe */
    function gait(u,I,K,g0){ const g=gaitFor(K,g0), D=K.D, k=K.k, beta=g.beta, v=g.v*k.l, Dst=v*beta*g.T, lift=g.lift*k.l, kick=(g.kick||0)*k.l, width=g.width*k.f;
      for(const s of ['L','R']){ const sg=G(s), phi=frac(u+(s==='L'?0:0.5)); let y, z=D.ankle, pitch, planted;
        if(phi<beta){ const t=phi/beta; planted=true; y=Dst/2-Dst*t; pitch = t<0.2 ? -g.strike*(1-sm(t/0.2)) : t>0.6 ? g.toeOff*sm((t-0.6)/0.4) : 0; }
        else if(g.run){ const t=(phi-beta)/(1-beta); planted=false; y=-Dst/2+Dst*sm(t)-kick*Math.sin(Math.PI*t)*(1-t)*2; z=D.ankle+lift*Math.sin(Math.PI*t);
          pitch = t<0.4 ? g.toeOff*(1-sm(t/0.4))-6*sm(t/0.4) : -6-(g.strike-6)*sm((t-0.4)/0.6); }
        else { const t=(phi-beta)/(1-beta); planted=false; y=-Dst/2+Dst*sm(Math.pow(t,0.86)); z=D.ankle+lift*Math.sin(Math.PI*Math.pow(t,0.46));
          pitch = t<0.16 ? g.toeOff+g.trail*sm(t/0.16) : t<0.62 ? (g.toeOff+g.trail)*(1-sm((t-0.16)/0.46)) : -g.strike*sm((t-0.62)/0.38); }
        I.legs[s]={ p:(g.run?footPivot:rollFoot)([sg*width,y,z],pitch,D.ankle,D.footK,sg*g.toeOut), yaw:sg*g.toeOut, pitch }; I.plant[s]=planted; }
      const c2=Math.cos(TAU*2*(u-beta/2)), c1=Math.cos(TAU*(u-beta/2)), py=g.hipYaw*Math.cos(TAU*u);
      I.pelvis.p=[-g.sway*k.f*c1, 0, D.pelvisZ-g.drop*k.l-(!g.run && D.kl<0.6 ? 0.0045 : 0)+(g.run?-g.bob*c2:g.bob*c2)*k.l]; I.pelvis.yaw=py;
      if(g.run){ I.pelvis.roll=g.hipRoll*c1; I.spine.yaw=-0.8*py; I.chest.yaw=-0.8*py; I.neck.yaw=0.3*py; I.head.yaw=0.3*py;
        I.spine.pitch=g.lean*0.55; I.chest.pitch=g.lean*0.45; I.spine.roll=-0.6*g.hipRoll*c1; I.head.pitch=-g.lean*0.6+1.5*c2;
        for(const s of ['L','R']){ const sg=G(s), sw=(s==='L'?-1:1)*Math.cos(TAU*u); I.arms[s]={ c:[sg*(D.shX+0.035), (0.07+0.15*sw)*k.a, (D.shZ-D.chestZ)+(-0.27+0.05*Math.max(0,sw))*k.a], el:[sg*0.25,-1,-0.25] }; } }
      else { const cn=g.counter, r=g.hipRoll*c1;
        I.pelvis.roll=r; I.spine.yaw=-0.42*cn*py; I.chest.yaw=-0.58*cn*py; I.neck.yaw=0.45*(cn-1)*py; I.head.yaw=0.55*(cn-1)*py;
        I.spine.pitch=g.lean*0.55; I.chest.pitch=g.lean*0.45+0.8*c2; I.spine.roll=-0.75*r; I.chest.roll=-0.55*r; I.neck.roll=0.2*r; I.head.roll=0.1*r; I.head.pitch=-g.lean*0.6-0.4*c2;
        for(const s of ['L','R']){ const sg=G(s), sw=(s==='L'?-1:1)*Math.cos(TAU*(u-g.armLag)), fw=Math.max(0,(s==='L'?-1:1)*Math.cos(TAU*(u-g.armLag-0.04)));
          const A=g.arm*k.a, yy=A*(sw>0?1.08*sw:0.86*sw), Lr=(g.armLen-g.armBend*fw)*k.a; I.arms[s]={ c:[sg*(D.shX+0.02+g.armOut-0.022*fw), yy, (D.shZ-D.chestZ)-Math.sqrt(Math.max(0.04,Lr*Lr-yy*yy))], el:[sg*0.16,-1,-0.1] }; } }
      I.meta.speed=+v.toFixed(3);
    }

    /* ================= fishing — rig 6's rod attitude per frame; the body is new ================= */
    const rodDir=(p,y)=>[Math.cos(p*DEG)*Math.sin(y*DEG), Math.cos(p*DEG)*Math.cos(y*DEG), Math.sin(p*DEG)];
    function angler(I,K,lean,yaw,dy){ const D=K.D; yaw=yaw==null?26:yaw;
      I.legs.L={ p:K.ft(-0.118,0.085), yaw:-10 }; I.legs.R={ p:K.ft(0.108,-0.075), yaw:24 };
      I.pelvis.p=[0.004, dy||0, D.pelvisZ-0.030]; I.pelvis.yaw=yaw*0.55; I.spine.yaw=yaw*0.25; I.chest.yaw=yaw*0.20;
      I.spine.pitch=lean*0.55; I.chest.pitch=lean*0.45; I.neck.yaw=-yaw*0.30; I.head.yaw=-yaw*0.22; I.head.pitch=7; }
    /* right palm on the grip; the left palm on the butt (0.15 m behind the grip along the rod), or given */
    /* 9.2: on a build whose arms cannot make the table's grip (the smallest, broadest children) the rod is held in to the reach, and the
       off hand slides up the rod toward the grip until it reaches; on every other build nothing moves */
    function rodGrip(I,K,grip,pitch,yaw,bend,left){ const d=rodDir(pitch,yaw); grip=inReach(I,K,'R',grip);
      I.arms.R={ w:grip.slice(), el:[1,-0.5,-0.9] };
      if(left==='butt'){ const at=(t)=>vsub(grip,vmul(d,t)), ok=(t)=>{ const q=at(t), r=inReach(I,K,'L',q); return Math.hypot(r[0]-q[0],r[1]-q[1],r[2]-q[2])<1e-9; }; let t=0.15*K.k.a;
        if(!ok(t)){ let lo=0, hi=t; for(let i=0;i<20;i++){ const m=(lo+hi)/2; if(ok(m)) lo=m; else hi=m; } t=lo; } I.arms.L={ w:inReach(I,K,'L',at(t)), el:[-0.8,-0.6,-0.6] }; }
      else if(Array.isArray(left)) I.arms.L={ w:inReach(I,K,'L',left), el:[-0.8,-0.6,-0.6] };
      I.tool={ held:true, kind:'rod', pitch, yaw, bend, len:K.D.rodLen }; }
    const ROD = {
      hold:{ p:[56,58.6,58.6,56,53.4,53.4], b:[.05,.07,.07,.05,.03,.03] },
      cast:{ p:[56,71,101.4,125.2,113,10,14.8,26.2,39.8,51.2], b:[0,.02,.06,.10,.16,.55,.50,.37,.23,.10],
        g:[[0.10,0.22,0.78],[0.12,0.18,0.87],[0.16,0.10,1.01],[0.19,0.04,1.10],[0.18,0.12,1.10],[0.14,0.38,0.95],[0.13,0.36,0.90],[0.12,0.32,0.85],[0.11,0.27,0.81],[0.10,0.24,0.79]],
        lean:[5,2,-2,-4,2,12,11,9,7,6], yaw:[26,28,31,32,26,16,18,21,24,25], dy:[0,-0.01,-0.03,-0.04,-0.01,0.05,0.045,0.03,0.015,0.005] },
      castBack:{ p:[56,61.3,74.7,92,109.3,122.7], b:[0,.01,.03,.05,.07,.09],
        g:[[0.10,0.22,0.78],[0.11,0.20,0.83],[0.13,0.15,0.92],[0.15,0.10,1.01],[0.17,0.06,1.07],[0.19,0.04,1.10]], lean:[5,4,2,0,-2,-4], yaw:[26,27,28,30,31,32], dy:[0,-0.005,-0.015,-0.025,-0.035,-0.04] },
      castRelease:{ p:[128,98.6,10,13.7,22.3,33.3,44.3,52.7], b:[.10,.21,.55,.51,.42,.30,.18,.09],
        g:[[0.19,0.03,1.11],[0.18,0.14,1.09],[0.14,0.38,0.95],[0.13,0.36,0.91],[0.12,0.33,0.86],[0.115,0.29,0.83],[0.105,0.26,0.80],[0.10,0.23,0.785]],
        lean:[-4,3,12,11,9.5,8,7,6], yaw:[32,26,16,18,20,22,24,25], dy:[-0.04,-0.01,0.05,0.045,0.035,0.025,0.012,0.004] },
      bite:{ p:[54,51.9,54,54,51.9,54], b:[.06,.15,.06,.06,.15,.06] },
      strike:{ p:[54,48.9,50.3,87.8,97.7,77.8], b:[.10,.16,.23,.45,.51,.41],
        g:[[0.10,0.23,0.775],[0.10,0.27,0.755],[0.10,0.25,0.76],[0.15,0.10,0.99],[0.16,0.06,1.05],[0.15,0.12,0.98]], lean:[5,8,7,-5,-8,-5], dy:[0,0.015,0.01,-0.03,-0.04,-0.03] },
      reel:{ p:[64,72,77.9,80,77.9,72,64,56,50.1,48,50.1,56], b:[.42,.5,.56,.58,.56,.5,.42,.42,.42,.42,.42,.42] },
      land:{ p:[64,60.1,53.8,58.1,72.2,85.2,97.6,109.6,110.1,103.8,95.8,88.9], b:[.42,.44,.47,.45,.39,.34,.28,.23,.21,.19,.16,.13],
        g:[[0.10,0.22,0.80],[0.10,0.225,0.79],[0.10,0.23,0.775],[0.10,0.22,0.79],[0.13,0.18,0.90],[0.15,0.16,0.99],[0.17,0.14,1.05],[0.18,0.12,1.09],[0.18,0.12,1.10],[0.17,0.14,1.07],[0.16,0.16,1.03],[0.15,0.18,0.99]],
        L:[null,null,null,[0.05,0.28,0.88],[0.02,0.36,1.00],[-0.01,0.42,0.99],[-0.03,0.45,0.97],[-0.05,0.44,0.95],[-0.07,0.38,0.92],[-0.10,0.31,0.90],[-0.12,0.27,0.92],[-0.12,0.25,0.94]] },
      /* the villager's landing beside him: the rod swings up and out to his rod side (ry, the rod's yaw) so the fish hangs under the tip
         outboard of his shoulder, never over his head; the left hand reaches out low, under his chest, to take it there (frames 6 to 7) and
         brings it across to the carry at his left hip (CARRY_FX), for the steps round and the show to raise it from */
      landBeside:{ p:[64,62,60,63,68,72,75,76,76,80,85,88.9], ry:[18,36,51,63,70,75,78,77,68,50,30,16], b:[.42,.44,.47,.45,.39,.34,.28,.23,.21,.19,.16,.13],
        g:[[0.10,0.22,0.80],[0.11,0.22,0.80],[0.12,0.21,0.81],[0.14,0.20,0.85],[0.17,0.18,0.91],[0.20,0.16,0.96],[0.22,0.14,1.00],[0.22,0.14,1.02],[0.21,0.14,1.02],[0.19,0.15,1.01],[0.17,0.17,1.00],[0.15,0.18,0.99]],
        L:[null,null,null,[0.06,0.20,0.85],[0.19,0.18,0.80],[0.36,0.16,0.75],[0.45,0.15,0.71],[0.49,0.14,0.70],[0.34,0.14,0.72],[0.06,0.14,0.75],[-0.16,0.12,0.78],[-0.31,0.12,0.90]] } };
    function rodTable(u,I,K,T,left){ const m=K.mode, p=ftab(u,T.p,m), b=ftab(u,T.b,m), g=K.bp(ftab(u,T.g,m));
      angler(I,K, T.lean?ftab(u,T.lean,m):5, T.yaw?ftab(u,T.yaw,m):26, T.dy?ftab(u,T.dy,m):0); rodGrip(I,K,g,p,16,b,left); }
    const fr=(u,n)=>Math.round(frac(u)*n)%n;

    /* ================= digging — the shaft runs left palm to right palm ================= */
    /* 10.3 arm clearance: the top (left) hand rides out from the body and its elbow turns out (el), so the forearm and palm clear
       the belly and chest in every frame.
       10.3 dig blade: the keys are a stab, a lever and a lift. The shaft runs steeply down and forward of him (pitch -62 to -74
       from the stab through the lever, yaw under 15 deg until the toss), so the blade reads as digging at every facing, and the 1.05 m tool's tip meets the ground on
       frames 2 and 3 (the dig's low point, within GameConfig.HeldShovelGroundToleranceMetres) without going under it. He bends his
       back (lean) and his knees (drop: the pelvis lowers by drop x the build's leg scale) to reach it; both palms stay on the shaft.
       The keys are laid out for the game's action timing (timing.dig): frame 0 is the raised ready, then frames 1 to 9 are swept
       evenly across the strike and the last is held. So each phase owns as many frames as it should last: 1 the stab down, 2 and 3
       the blade held in the ground (the dig's dirt and sound land here), 4 and 5 the lever back, 6 to 8 the lift and toss, 9 the
       recovery. */
    const DIG={ L:[[0.108,0.296,0.829],[0.146,0.29,0.703],[0.157,0.325,0.597],[0.157,0.325,0.597],[0.167,0.26,0.581],[0.178,0.195,0.566],[0.132,0.145,0.56],[0.11,0.15,0.616],[0.132,0.134,0.64],[0.11,0.252,0.811]],
                R:[[0.14,0.392,0.595],[0.172,0.377,0.499],[0.172,0.385,0.416],[0.172,0.385,0.416],[0.189,0.341,0.411],[0.205,0.296,0.405],[0.183,0.287,0.424],[0.226,0.302,0.492],[0.312,0.264,0.52],[0.161,0.362,0.589]],
                lean:[24,30,40,40,35,30,28,22,18,20], yaw:[9,8,8,8,7,6,8,16,24,10], drop:[0.03,0.043,0.091,0.091,0.091,0.091,0.067,0.043,0.03,0.024] };

    /* ================= the saddle ================= */
    function solveLean(I,K,grip,lo,hi){ const D=K.D, arm=D.upper+D.fore+D.palmLen-0.012;
      const need=(deg)=>{ const Bf=bodyOf({ pelvis:I.pelvis, spine:{ pitch:deg*0.6 }, chest:{ pitch:deg*0.4 } }, K.B); return vlen(vsub(grip, fkp(Bf.Wc,[D.shX,0,D.shZ-D.chestZ])))-arm; };
      if(need(lo)<=0) return { deg:lo, solved:false, short_mm:0 };
      if(need(hi)>0) return { deg:hi, solved:true, short_mm:Math.round(need(hi)*1000) };
      let a=lo, b=hi; for(let i=0;i<24;i++){ const m=(a+b)/2; if(need(m)>0) a=m; else b=m; } return { deg:b, solved:true, short_mm:0 }; }
    function saddlePose(u,I,K,up){ const M=K.saddle, bench=M.bench && !up, j=Math.sin(2*TAU*u), sway=sn(u), seat=M.seat;
      /* sat forward on the saddle, toward the tank: from the seat reference this build's legs cannot make the pegs */
      I.pelvis.p=[0, seat[1]+(up?0.22:0.17), seat[2]+0.075+(up?0.02:0)+(up?0.008:0.005)*j]; I.pelvis.pitch=up?10:5;
      const floor=up?22:bench?4:9, lean=solveLean(I,K,M.gripR,floor,up?40:34);
      I.spine.pitch=lean.deg*0.6+(up?1.6:0.9)*j; I.chest.pitch=lean.deg*0.4; I.spine.roll=(up?1.4:0.8)*sway; I.chest.yaw=(up?2.6:1.8)*sway;
      I.neck.pitch=-lean.deg*0.35; I.head.pitch=-lean.deg*0.25;
      const kx=up?0.74:bench?0.39:0.86;
      for(const s of ['L','R']){ const g=G(s), peg=g<0?M.pegL:M.pegR;
        I.legs[s]={ p:[peg[0], peg[1], peg[2]+0.055+g*0.004*j*(up?1:0.5)], yaw:g*6, pitch:-4, splay:kx };
        I.arms[s]={ w:(g<0?M.gripL:M.gripR).slice(), el:[g*0.8,-0.4,-0.6] }; }
      I.plant={ L:true, R:true };
      I.pins.saddle={ posture:up?'standing_on_pegs':bench?'seated_bench':'seated_astride', seat:M.seat, gripL:M.gripL, gripR:M.gripR, pegL:M.pegL, pegR:M.pegR,
        lean:{ deg:+lean.deg.toFixed(2), floor, solved:lean.solved, short_mm:lean.short_mm }, machineLean:M.leanDeg, saddleSupplied:M.supplied };
    }
    /* the mount (9.2). The standing foot stays on the ground until the seat carries the body. mountUp on t (the dismounts run it backward):
         0.00-0.30  a four-step shuffle in beside the machine, the swing foot first, each foot half the way per step: the standing
                    foot ends beside its own peg, the swing foot just behind it
         0.30-0.70  the swing leg over the back of the seat (in front of it on the bench) to the far peg
         0.64-0.90  the body moves over the seat and sits; the hands take the grips; the standing foot has not moved
         0.90-1.00  the seat carries the body and the standing foot comes up onto its peg
       The pelvis is held low enough that every foot reaches its target (a planted foot is never pulled off the ground to follow it);
       hands in transit to the grips are held inside the arm's reach. On a seat too high for the standing leg to sit down on (the
       default saddle's 0.94 m seat is higher than any body can sit on from the ground) the body cannot be carried there with the foot
       down: the last phase lifts it the rest of the way and ikShort reports the shortfall. */
    function mount(u,I,K){ const D=K.D, B=K.B, cab=K.anim==='mountCab'||K.anim==='mountCabDown', rev=K.anim==='mountDown'||K.anim==='mountCabDown';
      const t=rev?1-u:u, s=K.mountSide, restX=s*K.reachX, I0=idleAt(K,0,restX), sk=B.sk, rest=sk.rest, ix=sk.ix;
      const Ks=Object.assign({},K,{ saddle: cab ? Object.assign({},K.saddle,{ bench:true }) : K.saddle }), I1=baseIntent(D); saddlePose(0,I1,Ks,false); const M=Ks.saddle;
      const stand=s<0?'L':'R', swing=s<0?'R':'L', pegN=s<0?M.pegL:M.pegR, pegF=s<0?M.pegR:M.pegL, a=D.ankle, leg=D.thigh+D.shin-0.003, arm=D.upper+D.fore+D.palmLen-0.004;
      const P0=I0.pelvis.p, P1=I1.pelvis.p, A0=I0.legs[swing].p, B0=I0.legs[stand].p, A1=I1.legs[swing].p, B1=I1.legs[stand].p;
      /* the ground spots: the swing foot 5 cm outside the near peg, the standing foot a stance beyond it; then beside its own peg */
      const stN=[pegN[0]+s*0.045, pegN[1], a], swG=[pegN[0]+s*0.01, pegN[1]-0.24, a], stG=stN, xIn=P0[0]+((swG[0]+stG[0])-(A0[0]+B0[0]))/2, yIn=((swG[1]+stG[1])-(A0[1]+B0[1]))/2;
      const s1=seg(t,0.00,0.10), s2=seg(t,0.07,0.17), s3=seg(t,0.13,0.23), s4=seg(t,0.20,0.30), app=seg(t,0.02,0.30);
      const swLin=clamp01((t-0.30)/0.40), sw=0.5*(swLin+sm(swLin)), sit=seg(t,0.64,0.90), lift=seg(t,0.90,1);   // the swing eased half-linear: a long foot path at an even pace
      const gripK={ [stand]:seg(t,0.56,0.89), [swing]:seg(t,0.62,0.90) };
      /* can the seat carry the body before the standing foot leaves the ground? seated pose, standing foot beside its peg on its toes (40 deg) */
      const hip1=fkp(bodyOf(I1,B).Wp, rest[ix['hip_'+stand]]), carryGap=Math.max(0, vlen(vsub(hip1, footPivot(stN,40,a,D.footK)))-leg);
      copyIntent(I,I0);
      /* the feet */
      const hopZ=(k)=>0.05*Math.sin(Math.PI*k);
      const mA=vlerp(A0,swG,0.5), mB=vlerp(B0,stG,0.5);
      let pSw = s3>0 ? vlerp(mA,swG,s3) : vlerp(A0,mA,s1); pSw[2]+=hopZ(s3>0?s3:s1);
      const clearZ = cab ? Math.max(pegF[2], M.seat[2]-0.20)+0.12+a : M.seat[2]+0.08+a, farPeg=A1;
      /* the swing foot passes through W at the middle of its path: behind the seat at the seat's clearance on the saddle (a leg swung back and
         over, never through the hip), in front of the seat on the bench */
      if(sw>0){ const Wm=[lerp(swG[0],farPeg[0],0.5), cab ? lerp(swG[1],farPeg[1],0.5)+0.22 : Math.min(swG[1],farPeg[1],M.seat[1])-0.14, clearZ], ctl=vsub(vmul(Wm,2), vmul(vadd(swG,farPeg),0.5)); pSw=bez(swG,ctl,farPeg,sw); }
      let pSt = s4>0 ? vlerp(mB,stG,s4) : vlerp(B0,mB,s2); pSt[2]+=hopZ(s4>0?s4:s2);
      if(lift>0){ pSt=bez(stN,[lerp(stN[0],B1[0],0.3), stN[1], Math.max(stN[2],B1[2])+0.05],B1,lift); }
      const kSw=Math.max(sw, 0), kSt=lift;
      const spl=lerp(0.10, I1.legs[swing].splay, kSw);
      /* 10.3: on the saddle the swing knee turns about the leg from the standing pole to the seated pole as the foot goes over */
      let knSw=null; if(!cab && sw>0 && sw<1){ const pole=(J,p,splay)=>{ const Wp=bodyOf(J,B).Wp, hL=rest[ix['hip_'+swing]], dn=vnorm(vsub(mTV(Wp.R, vsub(p, Wp.p)), hL)); return vnorm(mV(Wp.R, vadd(vcross([1,0,0],dn),[G(swing)*splay,0,0]))); };
        knSw=vnorm(vlerp(pole(I0,swG,0.10), pole(I1,farPeg,I1.legs[swing].splay), sm(sw))); }
      I.legs[swing]={ p:pSw, yaw:lerp(I0.legs[swing].yaw||0, I1.legs[swing].yaw||0, kSw), pitch:lerp(I0.legs[swing].pitch||0, I1.legs[swing].pitch||0, kSw), splay:spl };
      if(knSw) I.legs[swing].kn=knSw;
      I.legs[stand]={ p:pSt, yaw:lerp(I0.legs[stand].yaw||0, I1.legs[stand].yaw||0, kSt), pitch:lerp(I0.legs[stand].pitch||0, I1.legs[stand].pitch||0, kSt), splay:lerp(0.10, I1.legs[stand].splay, kSt) };
      const stepping=(k)=>k>0 && k<1;
      I.plant[swing] = !(stepping(s1)||stepping(s3)||stepping(sw)); I.plant[stand] = !(stepping(s2)||stepping(s4)||stepping(lift));
      /* the body: in beside the machine, leaning toward it through the swing, then over and down onto the seat */
      const lean=sw*(1-sit);
      I.pelvis.p=[lerp(lerp(P0[0],xIn,app),P1[0],sit)-s*0.02*lean, lerp(P0[1]+yIn*app,P1[1],sit), lerp(P0[2]-0.012*Math.sin(Math.PI*app),P1[2],sit)];
      for(const k of ['yaw','pitch','roll']) I.pelvis[k]=lerp(I0.pelvis[k]||0, I1.pelvis[k]||0, sit);
      for(const part of ['spine','chest','neck','head']) for(const k of ['yaw','pitch','roll']) I[part][k]=lerp(I0[part][k]||0, I1[part][k]||0, sit);
      I.spine.pitch+=(cab?10:8)*lean; I.spine.roll+=-s*(cab?5:7)*lean; I.chest.yaw+=s*(cab?7:10)*lean*(1-sit);
      /* the governor: lower the pelvis until every foot below its hip reaches its target; it lets go as the seat takes the body (t 0.90 -> 1) */
      const hold=1-lift; let seatGap=0, toe=0; if(hold>0){ const Wp=bodyOf(I,B).Wp;
        const zMaxOf=(f)=>{ const T=I.legs[f].p, h=vsub(fkp(Wp, rest[ix['hip_'+f]]), Wp.p), hw=vadd(I.pelvis.p,h), dx=hw[0]-T[0], dy=hw[1]-T[1], r2=leg*leg-dx*dx-dy*dy;
          return (hw[2]<=T[2] || r2<=0) ? Infinity : T[2]+Math.sqrt(r2)-h[2]; };
        /* sitting down onto a seat the flat foot cannot hold: the standing foot rises onto its toes first (up to 40 deg) */
        if(sit>0 && lift<=0 && zMaxOf(stand)<I.pelvis.p[2]){ const base=I.legs[stand].p.slice(), fit=(pd)=>{ I.legs[stand].p=footPivot(base,pd,a,D.footK); I.legs[stand].pitch=pd; return zMaxOf(stand)>=I.pelvis.p[2]; };
          let lo=0, hi=40*sit; if(fit(hi)){ for(let i=0;i<20;i++){ const m=(lo+hi)/2; if(fit(m)) hi=m; else lo=m; } } fit(hi); toe=hi; }
        let dz=0; for(const f of ['L','R']) dz=Math.min(dz, zMaxOf(f)-I.pelvis.p[2]);
        I.pelvis.p[2]+=dz*hold; if(sit>=1 || lift>0) seatGap=-dz*hold; }
      seatGap=Math.max(seatGap, carryGap);
      /* the hands: from the hang to the grips; in transit held inside the arm's reach, on the grip exact */
      const Bf=bodyOf(stooped(I,K),B);
      for(const h of ['L','R']){ const g=G(h), k=gripK[h], cw=fkp(Bf.Wc, I0.arms[h].c), grip=I1.arms[h].w; let w=vlerp(cw, grip, k);
        if(k<=0){ I.arms[h]={ c:I0.arms[h].c.slice(), el:[g*0.12,-1,-0.1] }; continue; }
        if(k<1){ const shw=fkp(Bf.Wc, rest[ix['shoulder_'+h]]), d=vsub(w,shw), dl=vlen(d); if(dl>arm) w=vadd(shw, vmul(d, arm/dl)); }
        I.arms[h]={ w, el:vlerp([g*0.12,-1,-0.1], I1.arms[h].el, k) }; }
      I.pins.saddle=Object.assign({}, I1.pins.saddle, { posture:rev?'dismounting':'mounting', xOff:+I.pelvis.p[0].toFixed(4),
        phase:{ t:+t.toFixed(3), side:s, standSide:stand, swingSide:swing, approach:+app.toFixed(3), swing:+sw.toFixed(3), seated:+sit.toFixed(3), grounded:+(1-lift).toFixed(3), reachX:K.reachX,
          standFoot:lift>0 ? (lift>=1 ? 'peg' : 'rising') : 'ground', swingFoot:sw>=1 ? 'peg' : sw>0 ? 'over' : 'ground', toeDeg:+toe.toFixed(2), seatGap_m:+seatGap.toFixed(4), carried:carryGap<=0.001 } });
      I.meta.handoff = rev ? { from:cab?'astride(bench) f0':'astride f0', to:'idle f0 at xOff' } : { from:'idle f0 at xOff', to:cab?'astride(bench) f0':'astride f0' };
    }

    /* ================= 10.3 player clips (2026-12-06): the two-hand carry, picking shellfish, the bench ================= */
    /* the elbow pole the solver takes when a clip gives none (an arm in its idle hang) */
    const hangEl=(s)=>[G(s)*0.12,-1,-0.1];
    /* a crouch toward the ground with the feet where they stand, at weight c: the pelvis down (sink) and back, tipped forward (tilt), the
       spine and chest bowed over (lean, chest), the neck lifting the face back (neck) and the head looking down at the work (chin) */
    function crouchBody(I,K,c,T){ if(!(c>0)) return;
      I.pelvis.p=[I.pelvis.p[0], I.pelvis.p[1]-T.back*K.k.l*c, I.pelvis.p[2]-T.sink*K.k.l*c]; I.pelvis.pitch=(I.pelvis.pitch||0)+T.tilt*c;
      I.spine.pitch=(I.spine.pitch||0)+T.lean*c; I.chest.pitch=(I.chest.pitch||0)+T.chest*c; I.neck.pitch=(I.neck.pitch||0)-T.neck*c; I.head.pitch=(I.head.pitch||0)+T.chin*c; }
    /* lengths below are in the rig's canonical body, as the other tables are: a build scales them by its k (out by k.x, along the arm
       by k.a, along the leg by k.l; the Fisher's k is 0.93, 1.33 and 1.64). Heights of things in the world (a seat, a rock, a load on the
       ground) are metres and do not scale. */
    /* the two-hand front carry: a tray, tote or crate held by its two sides in front of the belly. The palms from the chest joint (x out;
       y forward and down from the shoulder line) and their elbow pole, the chest leaning back a touch for the weight; the load on the
       ground: its grip height (m) and how far ahead of the pivot it sits; the crouch to it */
    const HOLD2={ x:0.170, y:0.250, down:0.24, el:[0.35,-0.9,-0.3], leanBack:2, groundZ:0.26, groundY:0.243,
      crouch:{ sink:0.22, back:0.05, tilt:10, lean:24, chest:8, neck:10, chin:6 } };
    /* picking shellfish off a low rock with the right hand, the bucket in the left: the rock face where the shellfish sits and the pull back
       off it (x out, y ahead, z up in m), the left palm holding the bucket out low in front, the right palm over its mouth from that palm,
       the elbow poles, the crouch, and the clock (shares of the clip) */
    const PICK={ rock:[0.086,0.243,0.24], pull:[0.129,0.182,0.32], bucket:[-0.065,0.170,0.42], drop:[0.108,0.012,-0.06], elR:[0.6,-0.8,-0.3], elL:[-0.5,-0.9,-0.2],
      crouch:{ sink:0.22, back:0.06, tilt:10, lean:26, chest:8, neck:8, chin:12 },
      at:{ down:[0,0.25], reach:[0.14,0.40], grip:0.42, pull:[0.44,0.58], stow:[0.58,0.74], let:0.76, home:[0.78,0.98], bucket:[0.36,0.56], back:[0.78,0.96], up:[0.76,1] } };
    /* sitting on a bench behind him: the seat height (m, a park bench), the pelvis joint over the seat and where it sits behind the pivot
       (the feet stay where idle has them), the pelvis tipped back and the spine and chest that set the back upright, the lean forward that
       carries his weight over his feet as he lowers and as he rises, the palms on the thighs (out, ahead of the pelvis, over the seat) and
       their elbow pole, the seated breath, and the clocks of the sit and the stand */
    const SIT={ straight:0.988, seatZ:0.44, over:0.061, back:-0.225, tilt:-12, spine:7, chest:2, lean:30, hand:[0.14,0.146,0.091], el:[0.5,-0.9,-0.3], breath:1.2,
      down:{ drop:[0.10,0.85], lean:[0,0.9], hands:[0.45,0.95] }, up:{ rise:[0.20,0.90], lean:[0.05,1], hands:[0.05,0.55] } };
    /* the carry hold on any intent */
    function hold2(I,K){ const D=K.D; I.chest.pitch=(I.chest.pitch||0)-HOLD2.leanBack;
      for(const s of ['L','R']){ const g=G(s); I.arms[s]={ c:[g*HOLD2.x*K.k.x, HOLD2.y*K.k.a, (D.shZ-D.chestZ)-HOLD2.down*K.k.a], el:[g*HOLD2.el[0],HOLD2.el[1],HOLD2.el[2]] }; } }
    const holdAt=(K)=>{ const J=idleAt(K,0,0); hold2(J,K); return J; };
    const groundGrip=(K,s)=>[G(s)*HOLD2.x*K.k.x, HOLD2.groundY*K.k.l, HOLD2.groundZ];
    /* the load layer's pins: the grips themselves are the solved palms (POST), or where the load rests while he is not holding it */
    function loadPins(I,K,holding,phase,t,extra){ I.pins.work=Object.assign({ layer:'load', grip:'sides', hold:holding?1:0, holding, phase, progress:+t.toFixed(3),
      restL:groundGrip(K,'L'), restR:groundGrip(K,'R') }, extra||{}); }
    /* the seated pose: the pelvis on the seat, the back upright, the feet where idle has them, the palms on the thighs */
    function seatPose(I,K){ const D=K.D, k=K.k;
      I.pelvis.p=[0, SIT.back*k.l, SIT.seatZ+SIT.over*k.l]; I.pelvis.pitch=SIT.tilt; I.spine.pitch=SIT.spine; I.chest.pitch=SIT.chest;
      I.legs.L={ p:K.ft(-0.100,0.024), yaw:-8 }; I.legs.R={ p:K.ft(0.092,-0.012), yaw:7 };
      /* 13.0: a short leg cannot reach the floor as far out as the pose puts the foot (a child's left foot hung 15 mm over it): the foot comes in under
         the knee until it stands. A leg that already reaches is not moved. */
      const Wp=bodyOf(stooped(I,K),K.B).Wp, lg=(D.thigh+D.shin)*SIT.straight; for(const s of ['L','R']){ const h=fkp(Wp, K.B.sk.rest[K.B.sk.ix['hip_'+s]]), f=I.legs[s].p, dz=h[2]-f[2], hd=Math.hypot(f[0]-h[0],f[1]-h[1]), mx=Math.sqrt(Math.max(1e-6,lg*lg-dz*dz)); if(hd>mx){ const q=mx/hd; I.legs[s].p=[h[0]+(f[0]-h[0])*q, h[1]+(f[1]-h[1])*q, f[2]]; } }
      for(const s of ['L','R']){ const g=G(s); I.arms[s]={ w:thighHand(K,s), el:[g*SIT.el[0],SIT.el[1],SIT.el[2]] }; } }
    const thighHand=(K,s)=>[G(s)*SIT.hand[0]*K.k.x, (SIT.back+SIT.hand[1])*K.k.l, SIT.seatZ+SIT.hand[2]*K.k.l];
    function seatPins(I,K,seated,phase,t){ I.pins.seat={ seatZ:SIT.seatZ, at:[0,+(SIT.back*K.k.l).toFixed(4),SIT.seatZ], seated:+seated.toFixed(3), phase, progress:+t.toFixed(3) }; }
    function sitIdle(u,I,K){ seatPose(I,K); breath(I,u,SIT.breath); seatPins(I,K,1,'sit',u); }
    const seatedAt=(K)=>{ const J=baseIntent(K.D); sitIdle(0,J,K); return J; };
    /* the carry walk's frame 0, for the walk start to land on */
    const holdWalkAt=(K)=>{ const J=baseIntent(K.D); gait(0,J,K,WALK); hold2(J,K); return J; };

    const POSES = {
      idle,
      walk(u,I,K){ gait(u,I,K,WALK); },
      walkSlow(u,I,K){ gait(u,I,K,WALKSLOW); },
      /* 12.1: the walk of a build whose stance carries into it (STANCES.<stance>.walk: only stooped). The rig adds the stoop; here the hips ride lower. On any other build it is the walk. */
      walkStooped(u,I,K){ const X=C8.STANCES[K.B.b.stance], S=C8.STANCE_WALK; if(!(X && X.walk)){ gait(u,I,K,WALK); return; }
        gait(u,I,K,Object.assign({}, WALK, { v:WALK.v*S.stride, lift:WALK.lift*S.lift, strike:WALK.strike*S.foot, toeOff:WALK.toeOff*S.foot, arm:WALK.arm*S.arm, hipYaw:WALK.hipYaw*S.hip, bob:WALK.bob*S.bob, drop:WALK.drop*S.sink, lean:WALK.lean*S.lean }));
        if(S.drop) I.pelvis.p=[I.pelvis.p[0], I.pelvis.p[1], I.pelvis.p[2]-X.drop*S.drop*K.k.l]; },
      /* stepping round with the catch (the show-catch beat's turn): the walk's legs, the rod kept up as the show starts it, and the fish carried at his hip in a bent left arm */
      walkCarry(u,I,K){ gait(u,I,K,WALK); const dz=[0,0,I.pelvis.p[2]-K.D.pelvisZ];
        rodGrip(I,K,vadd(K.bp(SHOW_FX.grip0),dz),SHOW_FX.pitch0,SHOW_FX.rodYaw,0,null);
        I.arms.L={ w:inReach(I,K,'L',vadd(K.bp(CARRY_FX.hand),dz)), el:CARRY_FX.el }; },
      run(u,I,K){ gait(u,I,K,RUN); },
      hold(u,I,K){ const T=ROD.hold, p=ftab(u,T.p,K.mode), b=ftab(u,T.b,K.mode); angler(I,K,5,26,0); breath(I,u,0.8); rodGrip(I,K,K.bp([0.10,0.22,0.78+0.0015*(p-56)]),p,16,b,'butt'); },
      cast(u,I,K){ rodTable(u,I,K,ROD.cast,'butt'); const f=fr(u,10); face(I,'open',(f>=2&&f<=4)?'knit':'flat', f===5?'open':'flat'); },
      castBack(u,I,K){ rodTable(u,I,K,ROD.castBack,'butt'); if(u>0.5) face(I,'open','knit','flat'); },
      castRelease(u,I,K){ rodTable(u,I,K,ROD.castRelease,'butt'); if(fr(u,8)===2) face(I,'open','knit','open'); },
      bite(u,I,K){ const T=ROD.bite, p=ftab(u,T.p,K.mode), b=ftab(u,T.b,K.mode), jolt=(54-p)/2.1; angler(I,K,6,26,0);
        rodGrip(I,K,K.bp([0.10,0.225+0.008*jolt,0.775-0.014*jolt]),p,16,b,'butt'); I.head.pitch=10; face(I, jolt>0.3?'wide':'open', jolt>0.3?'up':'flat', 'flat'); },
      /* 10.3 arm clearance: through the lift the butt hand's elbow turns out and up, so the forearm clears the chest and face
         (the hand stays on the butt); the last frame's grip sits 0.02 further forward so the butt hand clears the chest */
      strike(u,I,K){ rodTable(u,I,K,ROD.strike,'butt'); if(frac(u)>=0.45) I.arms.L.el=[-0.7,-0.2,0.4]; if(u>=0.45) face(I,'open','knit','grit'); },
      reel(u,I,K){ const T=ROD.reel, p=ftab(u,T.p,K.mode), b=ftab(u,T.b,K.mode); angler(I,K,7,26,0);
        const grip=K.bp([0.10,0.21,0.80+0.002*(p-64)]); rodGrip(I,K,grip,p,16,b,null);
        const d=rodDir(p,16), side=vnorm(vcross([0,0,1],d)), upv=vcross(d,side), th=TAU*frac(u)*2, c=vadd(vadd(grip,vmul(d,0.07)),vmul(side,0.055));
        I.arms.L={ w:vadd(c, vadd(vmul(d,0.04*Math.cos(th)), vmul(upv,0.04*Math.sin(th)))), el:[-0.8,-0.6,-0.6] }; face(I,'open','knit','grit'); },
      land(u,I,K){ const T=ROD.land, m=K.mode, p=ftab(u,T.p,m), b=ftab(u,T.b,m), g=K.bp(ftab(u,T.g,m)); angler(I,K,6,26,0);
        const Lp=T.L.map((q,k)=>q || vsub(T.g[k], vmul(rodDir(T.p[k],16),0.15))); rodGrip(I,K,g,p,16,b,K.bp(ftab(u,Lp,m)));
        const f=fr(u,12); face(I,'open', f>=6&&f<=8?'knit':'flat', f>=6&&f<=8?'open':f>=9?'smile':'flat'); },
      landBeside(u,I,K){ const T=ROD.landBeside, m=K.mode, p=ftab(u,T.p,m), b=ftab(u,T.b,m), ry=ftab(u,T.ry,m), g=K.bp(ftab(u,T.g,m)); angler(I,K,6,26,0);
        const Lp=T.L.map((q,k)=>q || vsub(T.g[k], vmul(rodDir(T.p[k],T.ry[k]),0.15))); rodGrip(I,K,g,p,ry,b,K.bp(ftab(u,Lp,m)));
        const f=fr(u,12); face(I,'open', f>=6&&f<=8?'knit':'flat', f>=6&&f<=8?'open':f>=9?'smile':'flat'); },
      dig(u,I,K){ const D=K.D, m=K.mode, Lh=K.bp(ftab(u,DIG.L,m)), Rh=K.bp(ftab(u,DIG.R,m)), lean=ftab(u,DIG.lean,m), yaw=ftab(u,DIG.yaw,m);
        I.legs.L={ p:K.ft(-0.125,0.13), yaw:-8 }; I.legs.R={ p:K.ft(0.125,-0.08), yaw:20 };
        I.pelvis.p=[0.01,-0.03,D.pelvisZ-0.07-ftab(u,DIG.drop,m)*K.k.l]; I.pelvis.yaw=yaw*0.6; I.spine.yaw=yaw*0.25; I.chest.yaw=yaw*0.15;
        I.spine.pitch=lean*0.55; I.chest.pitch=lean*0.45; I.neck.pitch=-lean*0.3; I.head.pitch=10;
        I.arms.L={ w:Lh, el:[-1,-0.3,-0.3] }; I.arms.R={ w:Rh, el:[0.9,-0.4,-0.6] };
        const d=vsub(Rh,Lh), dl=vlen(d)||1; I.tool={ held:true, kind:'shovel', pitch:Math.asin(d[2]/dl)/DEG, yaw:Math.atan2(d[0],d[1])/DEG, bend:0, len:1.05 };
        const f=fr(u,10); face(I,'open',(f>=1&&f<=3)?'knit':'flat',(f>=1&&f<=3)?'grit':(f===5||f===6)?'open':'flat'); },
      balance(u,I,K){ const D=K.D, s1=sn(u), s2=sn(u,0.25);
        I.legs.L={ p:K.ft(-0.175,0.02), yaw:-14 }; I.legs.R={ p:K.ft(0.175,-0.02), yaw:14 };
        I.pelvis.p=[0.028*s1,0,D.pelvisZ-0.07+0.008*sn(2*u)]; I.pelvis.roll=-2.5*s1;
        I.spine.roll=5*s1; I.chest.roll=3*s1; I.spine.pitch=6; I.chest.pitch=2; I.neck.roll=-3*s1; I.head.roll=-3*s1;
        for(const s of ['L','R']){ const g=G(s); I.arms[s]={ c:[g*(D.shX+0.36*K.k.a), (0.05+0.03*s2*g)*K.k.a, (D.shZ-D.chestZ)+(0.02-0.10*s1*g)*K.k.a], el:[g*0.2,-0.6,-1] }; }
        face(I,'open','knit','flat'); },
      stagger(u,I,K){ const D=K.D, a=D.ankle, SF=(q)=>[Math.sign(q[0])*(D.hipX+(Math.abs(q[0])-0.085)*K.k.l), q[1]*K.k.l, a+(q[2]-a)*K.k.l];
        const lurch=keys(u,[[0,0],[0.18,1],[0.42,-0.45],[0.66,0.35],[0.86,-0.1],[1,0]]);
        I.pelvis.p=[0.07*lurch*K.k.l, 0.02*sn(u), D.pelvisZ-(0.04+0.02*Math.abs(lurch))*K.k.l]; I.pelvis.roll=-4*lurch;
        I.spine.roll=11*lurch; I.chest.roll=6*lurch; I.spine.pitch=8; I.neck.roll=-5*lurch; I.head.roll=-4*lurch;
        I.legs.R={ p:SF(keys(u,[[0,[0.10,0,a]],[0.12,[0.17,0.02,a+0.08]],[0.24,[0.25,0.03,a]],[0.60,[0.25,0.03,a]],[0.70,[0.18,0,a+0.06]],[0.80,[0.10,-0.01,a]],[1,[0.10,0,a]]])), yaw:10 };
        I.legs.L={ p:SF(keys(u,[[0,[-0.10,0,a]],[0.30,[-0.10,0,a]],[0.38,[-0.14,-0.02,a+0.07]],[0.48,[-0.20,-0.03,a]],[0.82,[-0.20,-0.03,a]],[0.90,[-0.15,-0.01,a+0.05]],[1,[-0.10,0,a]]])), yaw:-10 };
        I.plant={ R:I.legs.R.p[2]<a+0.002, L:I.legs.L.p[2]<a+0.002 };
        for(const s of ['L','R']){ const g=G(s); I.arms[s]={ c:[g*(D.shX+0.22*K.k.a), 0.08*K.k.a, (D.shZ-D.chestZ)+(-0.22-0.16*lurch*g)*K.k.a], el:[g*0.3,-0.6,-1] }; }
        face(I,'wide','up','open'); },

      /* ---- idle fidgets: one-shots built on idle f0, so their first and last frames are idle f0 bone for bone ---- */
      /* the weight goes onto the left foot, across onto the right, and back to the middle; the hips slide over the foot that takes it and the
         free hip drops, so the free knee softens. Both feet keep idle f0's ankles, so neither leaves its ground point. */
      idleShift(u,I,K){ const t=fidgetT(u,K), I0=idleAt(K,0,0); copyIntent(I,I0);
        const w=keys(t,IDLE_FX.shiftKeys), aw=Math.abs(w), P0=I0.pelvis.p;
        I.pelvis.p=[P0[0]+IDLE_FX.shiftX*K.k.x*w, P0[1], P0[2]-IDLE_FX.shiftDrop*K.k.l*aw];
        I.pelvis.roll-=IDLE_FX.hipRoll*w; I.spine.roll+=IDLE_FX.hipRoll*0.7*w; I.chest.roll+=IDLE_FX.hipRoll*0.3*w; I.head.roll-=IDLE_FX.hipRoll*0.25*w;
        /* 12.1: the left foot, which takes the weight first, steps out to the side to take it and steps back at the end */
        const F=IDLE_FX, a=(t-F.stepOutT[0])/(F.stepOutT[1]-F.stepOutT[0]), b=(t-F.stepInT[0])/(F.stepInT[1]-F.stepInT[0]), out=seg(t,F.stepOutT[0],F.stepOutT[1])*(1-seg(t,F.stepInT[0],F.stepInT[1]));
        const air=(a>0&&a<1) ? Math.sin(Math.PI*a) : (b>0&&b<1) ? Math.sin(Math.PI*b) : 0, L0=I0.legs.L;
        I.legs.L=Object.assign({}, L0, { p:[L0.p[0]-F.stepOut*K.k.f*out, L0.p[1], L0.p[2]+F.stepLift*K.k.l*air] });
        I.plant={ L:air<=0, R:true }; },
      idleScratch(u,I,K){ const D=K.D, t=fidgetT(u,K), I0=idleAt(K,0,0); copyIntent(I,I0);
        const up=Math.min(clamp01(t/0.46), clamp01((1-t)/0.46)), rub=(t>0.40 && t<0.60) ? (fr(u,C8.ANIMS[K.anim].frames)%2 ? 1 : -1) : 0, sk=K.B.sk, ix=sk.ix;
        const headC=vadd(vadd(sk.rest[ix.neck], sk.rest[ix.head]), D.headMid), back=vadd(headC, [IDLE_FX.scratchX+0.5*IDLE_FX.rub*rub, -IDLE_FX.scratchBack, IDLE_FX.scratchUp+IDLE_FX.rub*rub]);
        /* the elbow leads: the hand rides up close to the chest, past the ear, to behind the crown, the arm bent the whole way */
        const chestFront=vadd(I0.arms.R.c, vmul(IDLE_FX.scratchChest, K.k.a)), ear=vadd(headC, vmul(IDLE_FX.scratchEar, K.k.a));
        I.arms.R=armPath(up, [I0.arms.R.c, chestFront, ear, back], [I0.arms.R.el||[0.12,-1,-0.1], IDLE_FX.scratchElLow, IDLE_FX.scratchElEar, IDLE_FX.scratchEl]);
        I.head.pitch+=IDLE_FX.scratchNod*up; I.head.roll+=IDLE_FX.scratchTilt*up; I.neck.pitch+=IDLE_FX.scratchNod*0.5*up; I.chest.roll-=1.5*up;
        if(up>0.5) face(I,'open','knit','flat'); },
      idleHips(u,I,K){ const D=K.D, t=fidgetT(u,K), I0=idleAt(K,0,0); copyIntent(I,I0);
        const on=seg(t,0.06,0.30)*(1-seg(t,0.72,0.96)), lean=on*(0.75+0.25*seg(t,0.30,0.48)*(1-seg(t,0.56,0.72))), sk=K.B.sk, ix=sk.ix;
        const P0=I0.pelvis.p; I.pelvis.p=[P0[0], P0[1]+IDLE_FX.hipsFwd*lean, P0[2]];
        I.spine.pitch-=IDLE_FX.leanBack*0.6*lean; I.chest.pitch-=IDLE_FX.leanBack*0.4*lean; I.head.pitch+=IDLE_FX.leanBack*0.5*lean;
        const Wp=bodyOf(stooped(I,K),K.B).Wp;
        for(const s of ['L','R']){ const g=G(s), hip=fkp(Wp, sk.rest[ix['hip_'+s]]), w=vadd(hip, [g*IDLE_FX.hipsOut*K.k.x, -IDLE_FX.hipsBack, IDLE_FX.hipsUp]);
          blendArm(I,K,s,I0.arms[s].c,w,on,vlerp(I0.arms[s].el||[g*0.12,-1,-0.1],[g*IDLE_FX.hipsEl[0],IDLE_FX.hipsEl[1],IDLE_FX.hipsEl[2]],on)); }
        if(lean>0.8) face(I,'open','up','flat'); },
      /* a look to the left, across to the right, and on round over the right shoulder (the chest and hips come round with it), then back.
         The feet stay as idle f0 has them. */
      idleLook(u,I,K){ const t=fidgetT(u,K), I0=idleAt(K,0,0), S=IDLE_LOOK.split; copyIntent(I,I0);
        const a=keys(t,IDLE_LOOK.keys), back=Math.max(0, a-55)/70;
        I.pelvis.yaw+=S.pelvis*a; I.spine.yaw+=S.spine*a; I.chest.yaw+=S.chest*a; I.neck.yaw+=S.neck*a; I.head.yaw+=S.head*a;
        I.head.pitch+=IDLE_LOOK.outUp*Math.min(1,Math.abs(a)/55)*(1-back)+IDLE_LOOK.backDown*back;
        I.plant={ L:true, R:true };
        if(a<-IDLE_LOOK.eyesAt) face(I,'left','flat','flat'); else if(a>IDLE_LOOK.eyesAt) face(I,'right','flat','flat'); },
      /* hands into the front pockets, a rock up onto the toes and back onto the heels, hands out. A rocked foot turns about the ground point it
         keeps (the toe or the heel); the hips rise and lean with the ankles, and the hands ride the hips. */
      idlePockets(u,I,K){ const D=K.D, t=fidgetT(u,K), I0=idleAt(K,0,0), X=IDLE_POCKETS, sk=K.B.sk, ix=sk.ix; copyIntent(I,I0);
        const on=seg(t,X.handsIn[0],X.handsIn[1])*(1-seg(t,X.handsOut[0],X.handsOut[1])), r=keys(t,X.rock), pitch = r>0 ? X.toe*r : X.heel*r;
        let rise=0;
        for(const s of ['L','R']){ const L0=I0.legs[s], p=rockFoot(L0.p, L0.yaw, pitch, D.footK, D.ankle); rise+=(p[2]-L0.p[2])/2; I.legs[s]={ p, yaw:L0.yaw, pitch }; }
        const P0=I0.pelvis.p; I.pelvis.p=[P0[0], P0[1]+(r>0 ? X.fwd*r : X.back*r)*K.k.l, P0[2]+rise];
        I.spine.pitch+=X.lean*Math.abs(r)*(r>0 ? -0.5 : 1); I.head.pitch-=X.lean*0.5*Math.abs(r)*(r>0 ? -0.5 : 1);
        I.plant={ L:true, R:true };
        const Wp=bodyOf(stooped(I,K),K.B).Wp;
        /* the pocket on a short-armed body (a child) is held in the arm's reach: the hand stops at the pocket's mouth */
        for(const s of ['L','R']){ const g=G(s), hip=fkp(Wp, sk.rest[ix['hip_'+s]]), w=inReach(I,K,s,vadd(hip, [g*X.pocket[0]*K.k.x, X.pocket[1]*K.k.l, X.pocket[2]*K.k.l]));
          blendArm(I,K,s,I0.arms[s].c,w,on,vlerp(I0.arms[s].el||[g*X.elHang[0],X.elHang[1],X.elHang[2]],[g*X.el[0],X.el[1],X.el[2]],on)); }
        if(on>0.5 && r>0.5) face(I,'open','up','flat'); },
      /* checks the sky: the right hand comes up the chest to the chin, elbow low, and the elbow rises as it goes on to the brow as a visor
         while the head tips up; a look along the sky to the left and the right, then the head comes level and the hand goes down. The brow
         is found through the neck and head as this frame turns them. */
      idleSky(u,I,K){ const D=K.D, t=fidgetT(u,K), I0=idleAt(K,0,0), X=IDLE_SKY, sk=K.B.sk, ix=sk.ix; copyIntent(I,I0);
        const lift=seg(t,X.up[0],X.up[1])*(1-seg(t,X.down[0],X.down[1])), look=keys(t,X.scan);
        I.neck.pitch+=X.pitch*X.neckShare*lift; I.head.pitch+=X.pitch*(1-X.neckShare)*lift; I.neck.yaw+=X.neckShare*look; I.head.yaw+=(1-X.neckShare)*look;
        I.spine.pitch-=X.lean*0.6*lift; I.chest.pitch-=X.lean*0.4*lift; I.plant={ L:true, R:true };
        const off=vmul(X.brow, K.k.a), brow=vadd(sk.rest[ix.neck], mV(eul(I.neck), vadd(sk.rest[ix.head], mV(eul(I.head), vadd(D.headMid, off)))));
        const chest=vadd(I0.arms.R.c, vmul(X.chest, K.k.a)), chin=vadd(brow, vmul(X.chin, K.k.a));
        I.arms.R=armPath(lift, [I0.arms.R.c, chest, chin, brow], [I0.arms.R.el||X.elHang, X.elChest, X.elChin, X.elBrow]);
        if(lift>0.6){ face(I, look<-X.eyesAt ? 'left' : look>X.eyesAt ? 'right' : 'open', 'knit', 'flat'); } },

      /* 12.0: out of the stance and into it. stanceOut goes from idle f0 to the plain idle f0 (the pose every clip outside the idle family
         starts from and ends on); stanceIn is the same frames backwards. A foot that has to move steps: the left in the first half, the
         right in the second, each lifted while it travels and down before the other goes. The hands go round the front of the body. */
      stanceOut(u,I,K){ stanceMove(fidgetT(u,K),I,K); },
      stanceIn(u,I,K){ stanceMove(1-fidgetT(u,K),I,K); },
      /* 12.0: a stretch. Both hands go to the small of the back, the hips come forward and the trunk leans back, the chin lifts; a slow
         lean to one side and the other; then down. Both feet stay planted. */
      idleStretch(u,I,K){ const t=fidgetT(u,K), I0=idleAt(K,0,0), X=IDLE_STRETCH, sk=K.B.sk, ix=sk.ix; copyIntent(I,I0);
        const on=seg(t,X.up[0],X.up[1])*(1-seg(t,X.down[0],X.down[1])), lean=on*seg(t,X.up[0]+0.08,X.up[1]+0.10), side=keys(t,X.side)*on;
        const P0=I0.pelvis.p; I.pelvis.p=[P0[0], P0[1]+X.fwd*K.k.l*lean, P0[2]];
        I.spine.pitch-=X.lean*0.55*lean; I.chest.pitch-=X.lean*0.45*lean; I.neck.pitch-=X.chin*0.4*lean; I.head.pitch-=X.chin*0.6*lean;
        I.spine.roll+=X.roll*0.6*side; I.chest.roll+=X.roll*0.4*side; I.plant={ L:true, R:true };
        const Wp=bodyOf(stooped(I,K),K.B).Wp;
        for(const s of ['L','R']){ const g=G(s), hip=fkp(Wp, sk.rest[ix['hip_'+s]]), w=inReach(I,K,s,vadd(hip, [g*X.hand[0]*K.k.x, X.hand[1]*K.D.td/1.08, X.hand[2]*K.k.l]));
          blendArm(I,K,s,I0.arms[s].c,w,on,vlerp(I0.arms[s].el||[g*0.12,-1,-0.1],[g*X.el[0],X.el[1],X.el[2]],on)); }
        if(lean>0.7) face(I,'shut','up','flat'); },
      /* 12.0: sets the cap straight. The right hand comes up the chest to the peak, the head dips into it as the hand pulls the cap down and
         lifts again, the hand goes down. The hand stops at the cap's front; the cap is the head's and does not move on it. */
      idleCap(u,I,K){ const D=K.D, t=fidgetT(u,K), I0=idleAt(K,0,0), X=IDLE_CAP, sk=K.B.sk, ix=sk.ix; copyIntent(I,I0);
        const lift=seg(t,X.up[0],X.up[1])*(1-seg(t,X.down[0],X.down[1])), tug=keys(t,X.tug);
        I.neck.pitch+=X.dip*0.4*tug; I.head.pitch+=X.dip*0.6*tug; I.head.roll+=X.tilt*tug; I.plant={ L:true, R:true };
        const off=vmul(X.peak, D.kH/0.65), peak=vadd(sk.rest[ix.neck], mV(eul(I.neck), vadd(sk.rest[ix.head], mV(eul(I.head), vadd(D.headMid, off)))));
        const chest=vadd(I0.arms.R.c, vmul(X.chest, K.k.a)), chin=vadd(peak, vmul(X.chin, K.k.a));
        I.arms.R=armPath(lift, [I0.arms.R.c, chest, chin, peak], [I0.arms.R.el||X.elHang, X.elChest, X.elChin, X.elPeak]);
        if(tug>0.5) face(I,'half','flat','flat'); },   /* 12.4: was 'down', a state the face has no shape for (no eyes were drawn on those frames) */
      /* 12.0: a child's bounce on the heels: up onto the toes twice, quick, the hands swinging back a little, the chin up. A foot turns
         about its toe, which stays where it was. */
      idleBounce(u,I,K){ const D=K.D, t=fidgetT(u,K), I0=idleAt(K,0,0), X=IDLE_BOUNCE; copyIntent(I,I0);
        const r=keys(t,X.rock), pitch=X.toe*r; let rise=0;
        for(const s of ['L','R']){ const L0=I0.legs[s], p=rockFoot(L0.p, L0.yaw, pitch, D.footK, D.ankle); rise+=(p[2]-L0.p[2])/2; I.legs[s]={ p, yaw:L0.yaw, pitch }; }
        const P0=I0.pelvis.p; I.pelvis.p=[P0[0], P0[1]+X.fwd*r*K.k.l, P0[2]+rise-X.dip*K.k.l*keys(t,X.dips)];
        I.head.pitch-=X.chin*r; I.chest.pitch-=X.chest*r; I.plant={ L:true, R:true };
        for(const s of ['L','R']) if(I.arms[s].c){ I.arms[s].c=vadd(I0.arms[s].c, [G(s)*X.armOut*r*K.k.a, -X.armBack*r*K.k.a, X.armUp*r*K.k.a]); }
        if(r>0.5) face(I,'open','up','open'); },

      /* ---- show the catch (the game scrubs it, ShowCatchBeat): built on idle f0, square to whoever he faces. The right palm keeps the
         rod up beside him; the left hand brings the fish from the carry at his hip, up in front, to beside his left shoulder, held out clear of
         the chest and the face (frames 0 to 8), then lifts it a touch higher, chin up and a smile (9 to 12). The game holds the top,
         plays the lift and lowers by scrubbing back. ---- */
      showCatch(u,I,K){ const t=fidgetT(u,K), I0=idleAt(K,0,0); copyIntent(I,I0);
        const a=clamp01(t/SHOW_FX.topAt), up=0.5*a+0.5*sm(a), lift=sm(clamp01((t-SHOW_FX.topAt)/(1-SHOW_FX.topAt)));
        I.chest.pitch-=SHOW_FX.leanBack*(0.6*up+0.4*lift); I.spine.pitch-=SHOW_FX.leanBack*0.4*up; I.head.pitch-=SHOW_FX.chinUp*up;
        rodGrip(I,K,K.bp(vlerp(SHOW_FX.grip0,SHOW_FX.grip1,up)),lerp(SHOW_FX.pitch0,SHOW_FX.pitch1,up),SHOW_FX.rodYaw,0,null);
        const Bf=bodyOf(stooped(I,K),K.B), c0=K.bp(CARRY_FX.hand), top=K.bp(SHOW_FX.top);
        const w = t<SHOW_FX.topAt ? bez(c0,K.bp(SHOW_FX.mid),top,up) : vlerp(top,K.bp(SHOW_FX.peak),lift);
        I.arms.L={ w:inReach(I,K,'L',w), el:vlerp(SHOW_FX.el0,SHOW_FX.el1,up) };
        face(I,'open', lift>0.3?'up':'flat', up>0.6?'smile':'flat'); },

      /* ---- stow the catch (the game scrubs it after the show, back round to the water): from the carry at his hip the left hand
         brings the fish in front of his belly, where his own body hides it from a camera behind him; the rod as the show starts it. ---- */
      stowCatch(u,I,K){ const t=fidgetT(u,K), I0=idleAt(K,0,0); copyIntent(I,I0); const s=sm(t);
        rodGrip(I,K,K.bp(SHOW_FX.grip0),SHOW_FX.pitch0,SHOW_FX.rodYaw,0,null);
        const Bf=bodyOf(stooped(I,K),K.B), c0=K.bp(CARRY_FX.hand);
        I.arms.L={ w:inReach(I,K,'L',bez(c0,K.bp(STOW_FX.mid),K.bp(STOW_FX.front),s)), el:vlerp(SHOW_FX.el0,STOW_FX.el1,s) };
        I.head.pitch+=STOW_FX.chinDown*s; },

      /* ---- 10.3 the two-hand carry (mount load: the load rides between work.gripL and work.gripR, level and square to him) ---- */
      twoHandIdle(u,I,K){ idle(u,I,K); hold2(I,K); loadPins(I,K,true,'carry',u); },
      twoHandWalk(u,I,K){ gait(u,I,K,WALK); hold2(I,K); loadPins(I,K,true,'carry',u); },
      /* the first step: from the hold standing to the carry walk's frame 0. The right foot stays where it stands while the figure moves
         off (work.travel_m: its travel since frame 0, from rest to the walk speed), its heel peeling up onto the toe; the left steps
         through to the walk's heel strike; the body blends from the stand to the walk. */
      twoHandStart(u,I,K){ const t=fidgetT(u,K), D=K.D, k=K.k, J0=holdAt(K), J1=holdWalkAt(K); copyIntent(I,J0); blendIntent(I,J1,sm(t));
        const v=WALK.v*k.l, Dst=v*WALK.beta*WALK.T, yR1=Dst/2-Dst*(0.5/WALK.beta), pR1=WALK.toeOff*sm((0.5/WALK.beta-0.6)/0.4), w=WALK.width*k.f;
        const R0=J0.legs.R, L0=J0.legs.L, s=(R0.p[1]-yR1)*t*t, pR=pR1*seg(t,0.35,1);
        I.legs.R={ p:rollFoot([R0.p[0], R0.p[1]-s, D.ankle], pR, D.ankle, D.footK, lerp(R0.yaw, WALK.toeOut, sm(t))), yaw:lerp(R0.yaw, WALK.toeOut, sm(t)), pitch:pR };
        const a=sm(clamp01((t-0.10)/0.90)), pL=-WALK.strike*seg(t,0.55,1);
        I.legs.L={ p:rollFoot([lerp(L0.p[0],-w,a), lerp(L0.p[1],Dst/2,a), D.ankle+WALK.lift*k.l*Math.sin(Math.PI*a)], pL, D.ankle, D.footK, lerp(L0.yaw,-WALK.toeOut,a)), yaw:lerp(L0.yaw,-WALK.toeOut,a), pitch:pL };
        I.plant={ L:a<=0 || t>=1, R:true };
        loadPins(I,K,true,'start',t,{ travel_m:+s.toFixed(4), walk_mps:+v.toFixed(3) }); I.meta.handoff={ from:'twoHandIdle f0', to:'twoHandWalk f0' }; },
      /* the lift: from idle, crouch, grip the load's sides on the ground ahead, and rise into the hold */
      twoHandLift(u,I,K){ const t=fidgetT(u,K), I0=idleAt(K,0,0), J1=holdAt(K); copyIntent(I,I0);
        const c=seg(t,0,0.40)*(1-seg(t,0.52,1)), kr=seg(t,0.04,0.40), up=seg(t,0.50,1);
        crouchBody(I,K,c,HOLD2.crouch); I.chest.pitch-=HOLD2.leanBack*up;
        for(const s of ['L','R']) reachDown(I,K,s,groundGrip(K,s),c);
        for(const s of ['L','R']){ const g=G(s), el=[g*HOLD2.el[0],HOLD2.el[1],HOLD2.el[2]];
          if(t<0.50) blendArm(I,K,s,I0.arms[s].c,groundGrip(K,s),kr,vlerp(hangEl(s),el,kr)); else blendArm(I,K,s,J1.arms[s].c,groundGrip(K,s),1-up,el); }
        const holding=t>=0.46; loadPins(I,K,holding,t<0.40?'reach':t<0.50?'grip':t<0.9?'lift':'carry',t); I.meta.handoff={ from:'idle f0', to:'twoHandIdle f0' };
        if(up>0.05 && up<0.8) face(I,'open','knit','flat'); },
      /* the set-down: from the hold, crouch and put the load on the ground ahead, let go, and stand */
      twoHandSet(u,I,K){ const t=fidgetT(u,K), J0=holdAt(K), I1=idleAt(K,0,0); copyIntent(I,J0);
        const c=seg(t,0,0.48)*(1-seg(t,0.60,1)), down=seg(t,0,0.46), up=seg(t,0.56,1);
        crouchBody(I,K,c,HOLD2.crouch); I.chest.pitch+=HOLD2.leanBack*seg(t,0,0.46);
        for(const s of ['L','R']) reachDown(I,K,s,groundGrip(K,s),c);
        for(const s of ['L','R']){ const g=G(s), el=[g*HOLD2.el[0],HOLD2.el[1],HOLD2.el[2]];
          if(t<0.54) blendArm(I,K,s,J0.arms[s].c,groundGrip(K,s),down,el); else blendArm(I,K,s,I1.arms[s].c,groundGrip(K,s),1-up,vlerp(hangEl(s),el,1-up)); }
        const holding=t<0.52; loadPins(I,K,holding,t<0.46?'lower':t<0.56?'release':'stand',t); I.meta.handoff={ from:'twoHandIdle f0', to:'idle f0' }; },

      /* ---- 10.3 picking shellfish off a low rock (mount free; the bucket hangs from carry_L): from idle with the bucket in the left
         hand, crouch, reach to the rock face, pull the shellfish off, drop it in the bucket the left hand holds out low, and rise ---- */
      pickShell(u,I,K){ const t=fidgetT(u,K), A=PICK.at, I0=idleAt(K,0,0), k=K.k; copyIntent(I,I0);
        const c=seg(t,A.down[0],A.down[1])*(1-seg(t,A.up[0],A.up[1]));
        const rock=[PICK.rock[0]*k.x, PICK.rock[1]*k.l, PICK.rock[2]], pull=[PICK.pull[0]*k.x, PICK.pull[1]*k.l, PICK.pull[2]];
        const bucket=[PICK.bucket[0]*k.x, PICK.bucket[1]*k.l, PICK.bucket[2]], drop=vadd(bucket,[PICK.drop[0]*k.x, PICK.drop[1]*k.l, PICK.drop[2]]);
        crouchBody(I,K,c,PICK.crouch); reachDown(I,K,'R',rock,c); reachDown(I,K,'L',bucket,c);
        const kR=seg(t,A.reach[0],A.reach[1])*(1-seg(t,A.home[0],A.home[1])), kL=seg(t,A.bucket[0],A.bucket[1])*(1-seg(t,A.back[0],A.back[1]));
        const w = t<A.pull[0] ? rock : t<A.stow[0] ? vlerp(rock,pull,seg(t,A.pull[0],A.pull[1])) : vlerp(pull,drop,seg(t,A.stow[0],A.stow[1]));
        blendArm(I,K,'R',I0.arms.R.c,w,kR,vlerp(hangEl('R'),PICK.elR,kR)); blendArm(I,K,'L',I0.arms.L.c,bucket,kL,vlerp(hangEl('L'),PICK.elL,kL));
        const holding=t>=A.grip && t<A.let;
        I.pins.pick={ hand:'R', bucketHand:'L', rock, holding, dropped:t>=A.let, phase:t<A.reach[1]?'reach':t<A.pull[0]?'grip':t<A.stow[0]?'pull':t<A.let?'stow':'rise', progress:+t.toFixed(3) };
        I.meta.handoff={ from:'idle f0 (the bucket in the left hand)', to:'idle f0' };
        if(holding && t<A.pull[1]) face(I,'open','knit','flat'); },

      /* ---- 10.3 the bench (mount free; the seat is behind him, pins.seat): sit down, sit, stand up ---- */
      sitIdle,
      sitDown(u,I,K){ const t=fidgetT(u,K), D=SIT.down, I0=idleAt(K,0,0), J1=seatedAt(K); copyIntent(I,I0);
        const d=sm(seg(t,D.drop[0],D.drop[1])), lean=Math.sin(Math.PI*seg(t,D.lean[0],D.lean[1])), kh=seg(t,D.hands[0],D.hands[1]);
        blendIntent(I,J1,d); I.spine.pitch+=0.65*SIT.lean*lean; I.chest.pitch+=0.35*SIT.lean*lean; I.neck.pitch-=0.6*SIT.lean*lean;
        for(const s of ['L','R']){ const g=G(s); blendArm(I,K,s,I0.arms[s].c,thighHand(K,s),kh,vlerp(hangEl(s),[g*SIT.el[0],SIT.el[1],SIT.el[2]],kh)); }
        seatPins(I,K,d,t<D.drop[1]?'lower':'sit',t); I.meta.handoff={ from:'idle f0, the seat behind him', to:'sitIdle f0' }; },
      standUp(u,I,K){ const t=fidgetT(u,K), U=SIT.up, I0=idleAt(K,0,0), J0=seatedAt(K); copyIntent(I,J0);
        const d=sm(seg(t,U.rise[0],U.rise[1])), lean=Math.sin(Math.PI*seg(t,U.lean[0],U.lean[1])), kh=1-seg(t,U.hands[0],U.hands[1]);
        blendIntent(I,I0,d); I.spine.pitch+=0.65*SIT.lean*lean; I.chest.pitch+=0.35*SIT.lean*lean; I.neck.pitch-=0.6*SIT.lean*lean;
        for(const s of ['L','R']){ const g=G(s); blendArm(I,K,s,I0.arms[s].c,thighHand(K,s),kh,vlerp(hangEl(s),[g*SIT.el[0],SIT.el[1],SIT.el[2]],kh)); }
        seatPins(I,K,1-d,t<U.rise[0]?'lean':t<U.rise[1]?'rise':'stand',t); I.meta.handoff={ from:'sitIdle f0', to:'idle f0' }; },

      /* ---- boarding: built from idle at the dock and idle on the deck ---- */
      board(u,I,K){ const D=K.D, Rz=K.railZ, a=D.ankle, carried=!!K.carry, t=clamp01(u/0.9), I0=idleAt(K,0,0), I1=idleAt(K,Rz,0); copyIntent(I,I0);
        const step=seg(t,0.00,0.54), trail=seg(t,0.36,0.90), drive=seg(t,0.28,0.88), settle=seg(t,0.82,1), reach=seg(t,0.02,0.22);
        const R0=I0.legs.R.p, R1=I1.legs.R.p, L0=I0.legs.L.p, L1=I1.legs.L.p;
        I.legs.R.p=vlerp(bez(R0,[R0[0],0.30,Rz+a+0.10],[R0[0],0.24,Rz+a],step), R1, settle);
        I.legs.L.p=bez(L0,[L0[0],0.12,Rz+a+0.08],L1,trail); I.legs.L.pitch=(I.legs.L.pitch||0)+18*seg(t,0.22,0.32)*(1-trail);
        if(I.legs.L.pitch>0.5) I.legs.L.p=footPivot(I.legs.L.p, I.legs.L.pitch, a, D.footK);
        I.plant.R=step<=0||step>=1; I.plant.L=trail<=0||trail>=1;
        const P0=I0.pelvis.p; I.pelvis.p=[P0[0]+0.012*drive*(1-settle), P0[1]+0.18*drive*(1-settle)+0.03*reach*(1-drive), P0[2]-0.07*step*(1-drive)+Rz*drive-0.03*seg(t,0.72,0.84)*(1-settle)];
        const lean=22*reach*(1-0.7*drive)*(1-settle); I.spine.pitch+=lean*0.6; I.chest.pitch+=lean*0.4; I.head.pitch+=-lean*0.35;
        blendIntent(I,I1,settle);
        const handOn=carried?0:seg(t,0.10,0.24)*(1-seg(t,0.30,0.44)), rail=[-0.13*K.k.x,0.20,Rz];
        /* 10.1: a body taller than the rail is low bends to it (reachDown), and the in-between frames stay in reach (blendArm) */
        if(!carried){ const grip=[rail[0],rail[1],Rz+0.012]; reachDown(I,K,'L',grip,seg(t,0.02,0.22)*(1-seg(t,0.30,0.50))); blendArm(I,K,'L',I0.arms.L.c,grip,handOn,vlerp([-0.12,-1,-0.1],[-0.5,-1,-0.2],handOn)); }
        I.pins.board={ railZ:+Rz.toFixed(4), requested:K.railReq, clamped:K.railReq!==Rz, rise:+(Rz*drive).toFixed(4), phase:t<0.10?'load':t<0.26?'reach':t<0.40?'step':t<0.80?'drive':'settle',
          handOn:+handOn.toFixed(3), gripped:!carried&&handOn>0.5, carried, rail, leadFoot:'R', trailFoot:'L', landing:[0,0,Rz] };
        if(drive>0.1 && drive<0.9) face(I,'open','knit','flat');
        I.meta.handoff={ from:'idle f0 (dock)', to:'idle f0 (deck, +railZ)' }; },
      boardDown(u,I,K){ const D=K.D, Rz=K.railZ, a=D.ankle, t=clamp01(u/(5/6)), I0=idleAt(K,Rz,0), I1=idleAt(K,0,0); copyIntent(I,I0);
        const lead=seg(t,0.02,0.52), shift=seg(t,0.04,0.56), trail=seg(t,0.40,0.90), settle=seg(t,0.58,1), crouch=seg(t,0.06,0.40)*(1-seg(t,0.50,0.92));
        const P0=I0.pelvis.p, px=[P0[0], P0[1]+0.16*shift*(1-settle), P0[2]-Rz*seg(t,0.20,0.86)-0.10*crouch];
        I.pelvis.p=px;
        let leadP=bez(I0.legs.R.p,[I0.legs.R.p[0],0.24,Rz+a+0.06],[I0.legs.R.p[0],0.20,a],lead);
        const hipR=[px[0]+D.hipX,px[1],px[2]-(D.pelvisZ-D.hipZ)], dv=vsub(leadP,hipR), dl=vlen(dv), lr=D.thigh+D.shin-0.01; if(dl>lr) leadP=vadd(hipR,vmul(dv,lr/dl));
        I.legs.R.p=vlerp(leadP, I1.legs.R.p, settle);
        I.legs.L.p=bez(I0.legs.L.p,[I0.legs.L.p[0],0.06,Rz*0.55+a+0.10],I1.legs.L.p,trail); I.legs.L.pitch=(I.legs.L.pitch||0)+16*seg(t,0.30,0.50)*(1-trail);
        I.plant.R=I.legs.R.p[2]<=a+0.002 || lead<=0; I.plant.L=trail<=0||trail>=1;
        I.spine.pitch+=10*lead*(1-settle)+6*crouch; I.chest.pitch+=4*crouch; I.head.pitch+=6*lead*(1-settle);
        for(const s of ['L','R']){ const g=G(s); I.arms[s]={ c:vadd(I0.arms[s].c,[g*0.10*crouch, 0.06*crouch, 0.10*crouch]), el:vlerp([g*0.12,-1,-0.1],[g*0.3,-1,-0.3],crouch) }; }
        blendIntent(I,I1,settle); for(const s of ['L','R']) I.arms[s].c=vlerp(I.arms[s].c, I1.arms[s].c, settle);
        I.pins.board={ railZ:+Rz.toFixed(4), requested:K.railReq, clamped:K.railReq!==Rz, rise:+(I.pelvis.p[2]-I1.pelvis.p[2]).toFixed(4), phase:t<0.02?'lift':t<0.52?'step':t<0.90?'lower':'settle',
          handOn:0, gripped:false, carried:!!K.carry, leadFoot:'R', trailFoot:'L', landing:[0,0,Rz] };
        I.meta.handoff={ from:'idle f0 (deck, +railZ)', to:'idle f0 (dock)' }; },
      haul(u,I,K){ const D=K.D, pull=0.5-0.5*Math.cos(TAU*2*u);
        I.legs.L={ p:K.ft(-0.12,0.10), yaw:-8 }; I.legs.R={ p:K.ft(0.11,-0.10), yaw:18 };
        I.pelvis.p=[0,-0.02-0.02*pull,D.pelvisZ-0.05]; I.pelvis.yaw=6; I.spine.pitch=-6-4*pull; I.chest.pitch=-3-2*pull; I.head.pitch=8; I.neck.pitch=4;
        const path=(ph)=>{ ph=frac(ph); if(ph<0.5) return vlerp([0,0.36,0.97],[0,0.10,0.86],sm(ph/0.5)); const t=sm((ph-0.5)/0.5), q=vlerp([0,0.10,0.86],[0,0.36,0.97],t); q[2]+=0.07*Math.sin(Math.PI*t); q[0]-=0.05*Math.sin(Math.PI*t); return q; };
        const pr=K.bp(path(u)), pl=K.bp(path(u+0.5)); pr[0]+=0.045; pl[0]-=0.01;
        /* the rope runs through the hands wherever they are, so the stroke is held inside each arm's reach */
        I.arms.R={ w:inReach(I,K,'R',pr), el:[0.7,-0.8,-0.5] }; I.arms.L={ w:inReach(I,K,'L',pl), el:[-0.7,-0.8,-0.5] };
        face(I,'open',pull>0.6?'knit':'flat',pull>0.6?'grit':'flat'); I.pins.haul={ lead:'R', tension:+pull.toFixed(3), out:[0,0.5,0.12] }; },
      /* ---- the ladder, body-anchored: the pelvis holds its height, the rungs run up through the clip at the rate,
              and the engine lowers the figure at `rate` (root motion). The loop then closes exactly, with no re-seat. ---- */
      ladderDown(u,I,K){ const D=K.D, r=K.rung, sY=K.standoff, stepZ=2*r, w2=Math.min(0.17,K.ladderW/2-0.05), a=D.ankle, drop=stepZ*u, fy=sY-0.11;
        const rS=seg(u,0.20,0.50), lS=seg(u,0.70,1.0), rz=lerp(r,-r,rS)+0.05*Math.sin(Math.PI*rS)+drop, lz=lerp(0,-2*r,lS)+0.05*Math.sin(Math.PI*lS)+drop;
        I.legs.R={ p:[0.10*K.k.f, fy-0.06*Math.sin(Math.PI*rS), rz+a], yaw:4, pitch:-4, splay:0.6 };
        I.legs.L={ p:[-0.10*K.k.f, fy-0.06*Math.sin(Math.PI*lS), lz+a], yaw:-4, pitch:-4, splay:0.6 };
        I.plant.R=rS<=0||rS>=1; I.plant.L=lS<=0||lS>=1;
        I.pelvis.p=[0,0,D.pelvisZ-0.035]; I.pelvis.pitch=4; I.spine.pitch=4; I.chest.pitch=2; I.neck.pitch=6; I.head.pitch=14;
        const lH=seg(u,0.0,0.38), rH=seg(u,0.50,0.88);
        I.arms.L={ w:[-w2, sY-0.03-0.07*Math.sin(Math.PI*lH), lerp(4*r,2*r,lH)+0.02+0.04*Math.sin(Math.PI*lH)+drop], el:[-0.9,-0.5,-0.5] };
        I.arms.R={ w:[ w2, sY-0.03-0.07*Math.sin(Math.PI*rH), lerp(3*r,r,rH)+0.02+0.04*Math.sin(Math.PI*rH)+drop], el:[0.9,-0.5,-0.5] };
        const moving=rS>0&&rS<1?'R':lS>0&&lS<1?'L':lH>0&&lH<1?'handL':rH>0&&rH<1?'handR':'set';
        I.pins.ladder={ rung:r, requested:K.rungReq, width:K.ladderW, stepZ, descend:+drop.toFixed(4), rate:+(stepZ/1.1).toFixed(3), rootMotion:[0,0,-+(stepZ/1.1).toFixed(3)], standoff:sY, moving,
          airL:I.plant.L?0:1, airR:I.plant.R?0:1, handsOn:true, rungZ:{ L:+lz.toFixed(4), R:+rz.toFixed(4) },
          rig6:'rig 6 anchored the cell to a rung and sank the body; here the rung the lower foot last planted on sits at z = descend' };
        I.meta.speed=+(stepZ/1.1).toFixed(3); },
      /* ---- the deck-work family: workZ is a world metre ---- */
      hauler(u,I,K){ const D=K.D, Z=K.workZ, sv=K.sheave, pull=0.5-0.5*Math.cos(TAU*u);
        I.legs.L={ p:K.ft(-0.12,0.10), yaw:-10 }; I.legs.R={ p:K.ft(0.12,-0.06), yaw:14 };
        I.pelvis.p=[0.01,-0.01-0.03*pull,D.pelvisZ-0.035]; I.pelvis.yaw=10; I.spine.pitch=8-6*pull; I.chest.pitch=4-3*pull; I.spine.yaw=-4; I.head.pitch=10; I.head.yaw=12;
        /* 10.1: the pull's low end is held in the arm's reach (a 10.x body's shoulder is 0.2 m higher than 9.2's) */
        /* 10.3 arm clearance: the sheave hand's elbow turns out (el), so the forearm no longer crosses the belly; the hand is unchanged */
        I.arms.L={ w:inReach(I,K,'L',[sv[0]-0.08, sv[1]-0.06, Z-0.02+0.02*pull]), el:[-0.95,-0.2,-0.2] }; I.arms.R={ w:inReach(I,K,'R',vlerp([0.16,0.30,Z-0.10],[0.20,0.06,Z-0.34],pull)), el:[0.8,-0.8,-0.5] };
        face(I,'open',pull>0.6?'knit':'flat',pull>0.6?'grit':'flat');
        I.pins.work={ layer:'warp', workZ:Z, requested:K.workReq, clamped:K.workReq!==Z, tension:+pull.toFixed(3), turns:+u.toFixed(3), sheave:sv, out:vnorm(vsub(sv,[sv[0]-0.08,sv[1]-0.06,Z])).map(x=>+x.toFixed(4)) }; },
      bench(u,I,K){ const D=K.D, Z=K.workZ, item=[-0.02,0.34,Z], th=TAU*u, band=seg(u,0.55,0.70)*(1-seg(u,0.90,1.0));
        I.legs.L={ p:K.ft(-0.11,0.02), yaw:-6 }; I.legs.R={ p:K.ft(0.11,0), yaw:6 };
        I.pelvis.p=[0,-0.02,D.pelvisZ-0.03]; I.spine.pitch=10; I.chest.pitch=6; I.neck.pitch=8; I.head.pitch=14;
        I.arms.L={ w:[item[0]-0.07,item[1]-0.02,Z+0.05+0.01*sn(u)], el:[-0.7,-0.8,-0.4] };
        I.arms.R={ w:[item[0]+0.08+0.03*Math.cos(2*th), item[1]+0.02*Math.sin(2*th), Z+0.09+0.03*Math.sin(th)], el:[0.7,-0.8,-0.4] };
        I.pins.work={ layer:'bench', workZ:Z, requested:K.workReq, clamped:K.workReq!==Z, item, band:+band.toFixed(3) }; },
      chop(u,I,K){ const D=K.D, Z=K.workZ, m=K.mode, p=ftab(u,[-55.4,-23.2,-14.6,-16.5,-43.3,-59.7,-45.5,-37.2],m), hz=ftab(u,[0.22,0.10,0.03,0.03,0.12,0.24,0.20,0.16],m);
        I.legs.L={ p:K.ft(-0.11,0.04), yaw:-8 }; I.legs.R={ p:K.ft(0.11,-0.02), yaw:10 };
        I.pelvis.p=[0,-0.02,D.pelvisZ-0.03]; I.spine.pitch=12; I.chest.pitch=6; I.neck.pitch=6; I.head.pitch=16;
        I.arms.R={ w:[0.10,0.30,Z+0.07+hz], el:[0.8,-0.8,-0.3] }; I.arms.L={ w:[-0.08,0.31,Z+0.05], el:[-0.7,-0.8,-0.4] };
        I.tool={ held:true, kind:'knife', pitch:p, yaw:10, bend:0, len:0.22 };
        I.pins.work={ layer:'knife', workZ:Z, requested:K.workReq, clamped:K.workReq!==Z, cut:hz<0.05?1:0, lift:+hz.toFixed(3), item:[-0.02,0.32,Z] }; },
      lift(u,I,K){ const D=K.D, Z=K.workZ, t=clamp01(u/0.875), I0=idleAt(K,0,0); copyIntent(I,I0);
        const down=seg(t,0,0.40)*(1-seg(t,0.46,0.98)), grip=seg(t,0.34,0.46), up=seg(t,0.46,1.0), lz=lerp(0.30,Z,up), ly=lerp(0.28,0.34,up);
        I.pelvis.p=[I0.pelvis.p[0], -0.09*down, I0.pelvis.p[2]-0.25*K.k.l*down]; I.pelvis.pitch=10*down;
        I.spine.pitch+=22*down+4*up; I.chest.pitch+=6*down; I.neck.pitch+=-6*down; I.head.pitch+=4*up;
        for(const s of ['L','R']){ const g=G(s); I.legs[s]={ p:vlerp(I0.legs[s].p,K.ft(g*0.13,0.03),seg(t,0,0.2)), yaw:lerp(I0.legs[s].yaw,g*12,seg(t,0,0.2)), splay:lerp(0.10,0.35,seg(t,0,0.2)) };
          blendArm(I,K,s,I0.arms[s].c,[g*0.25,ly,lz],seg(t,0.08,0.42),vlerp([g*0.12,-1,-0.1],[g*0.7,-0.8,-0.4],seg(t,0.08,0.42))); }
        I.pins.work={ layer:'load', workZ:Z, requested:K.workReq, clamped:K.workReq!==Z, mid:[0,+ly.toFixed(4),+lz.toFixed(4)], hold:+grip.toFixed(3), holding:grip>0.5,
          phase:t<0.34?'reach':t<0.46?'grip':t<0.86?'lift':'raise', progress:+t.toFixed(3) };
        if(up>0.05 && up<0.9) face(I,'open','knit','grit'); },
      place(u,I,K){ const D=K.D, Z=K.workZ, t=clamp01(u/0.875), I0=idleAt(K,0,0); copyIntent(I,I0);
        const set=seg(t,0,0.55), rel=seg(t,0.57,1.0), mid=vlerp(K.bp([0,0.24,0.86]),[0,0.42,Z+0.03],set);
        I.spine.pitch+=10*set*(1-rel)+2; I.chest.pitch+=4*set*(1-rel); I.pelvis.p=[I0.pelvis.p[0],0.02*set*(1-rel),I0.pelvis.p[2]-0.03*set*(1-rel)]; I.head.pitch+=8;
        for(const s of ['L','R']){ const g=G(s); blendArm(I,K,s,I0.arms[s].c,vadd(mid,[g*0.25,0,0]),1-rel,vlerp([g*0.12,-1,-0.1],[g*0.7,-0.8,-0.4],1-rel)); }
        const hold=t<0.57?1:0; I.pins.work={ layer:'load', workZ:Z, requested:K.workReq, clamped:K.workReq!==Z, mid:mid.map(x=>+x.toFixed(4)), hold, holding:hold>0.5,
          phase:t<0.55?'set':t<0.57?'release':'clear', progress:+t.toFixed(3) }; },
      toss(u,I,K){ const D=K.D, Z=K.workZ, rel=CONTRACTREL(K), I0=idleAt(K,0,0); copyIntent(I,I0);
        const TK=[[0,[0,0.24,0.82]],[0.20,[0,0.07,0.65]],[0.40,[0,0.30,0.94]],[0.52,[0,0.42,1.08]],[0.70,[0,0.44,1.10]],[0.875,[0,0.38,0.98]]];
        /* the heave is one continuous throw: linear through its keys, eased only into the backswing and out of the follow-through */
        let mid=K.bp(TK[TK.length-1][1]); for(let i=0;i+1<TK.length;i++){ const a=TK[i], b=TK[i+1]; if(u<=b[0]){ let f=(u-a[0])/(b[0]-a[0]); if(i===0||i===TK.length-2) f=sm(f); mid=vlerp(K.bp(a[1]),K.bp(b[1]),f); break; } }
        const wind=seg(u,0.04,0.22)*(1-seg(u,0.24,0.46)), heave=seg(u,0.26,0.56);
        I.pelvis.p=[I0.pelvis.p[0],-0.03*wind+0.04*heave,I0.pelvis.p[2]-0.08*wind]; I.spine.pitch+=14*wind-5*heave; I.chest.pitch+=6*wind-4*heave; I.head.pitch+=-6*heave+4;
        const rp=12*heave*(1-seg(u,0.7,0.875)); I.legs.L={ p:K.ft(-0.11,0.10), yaw:-10 }; I.legs.R={ p:footPivot(K.ft(0.11,-0.05),rp,D.ankle,D.footK), yaw:12, pitch:rp };
        for(const s of ['L','R']){ const g=G(s); I.arms[s]={ w:vadd(mid,[g*0.24,0,0]), el:[g*0.7,-0.8,-0.4] }; }
        const fired=u>=rel-1e-9;
        I.pins.work={ layer:'load', workZ:Z, requested:K.workReq, clamped:K.workReq!==Z, mid:mid.map(x=>+x.toFixed(4)), hold:fired?0:1, holding:!fired, phase:u<0.22?'wind':!fired?'heave':'follow', release:rel, fired, out:[0,0.8682,0.4962] };
        if(heave>0.1 && !fired) face(I,'open','knit','grit'); else if(fired) face(I,'open','up','open'); },
      /* ---- off deck ---- */
      swim(u,I,K){ const D=K.D, Pz=0.40+((K.B.gm ? K.B.gm.skirt : K.B.b.garment==='skirt')?0.05:0);
        /* centred on the body's length: the Fisher's pelvis sits 0.02 forward; a longer or shorter build keeps its midpoint there */
        I.pelvis.p=[0,0.161+(D.pelvisZ-(D.headZ+D.crown[2]-D.pelvisZ))/2,Pz+0.012*sn(u,0.1)]; I.pelvis.pitch=80; I.spine.pitch=-10; I.chest.pitch=-8; I.neck.pitch=-34; I.head.pitch=-26;
        const h=keys(u,[[0,[0.12,0.10,0.60]],[0.12,[0.14,0.10,0.60]],[0.28,[0.40,0.12,0.36]],[0.40,[0.16,0.24,0.16]],[0.52,[0.08,0.20,0.34]],[0.68,[0.11,0.12,0.58]],[1,[0.12,0.10,0.60]]]);
        const f=keys(u,[[0,[0.09,-0.02,-0.51]],[0.40,[0.09,-0.02,-0.51]],[0.55,[0.16,-0.12,-0.30]],[0.66,[0.26,-0.02,-0.44]],[0.76,[0.10,-0.01,-0.51]],[1,[0.09,-0.02,-0.51]]]);
        const point=lerp(65,10,seg(u,0.45,0.6)*(1-seg(u,0.72,0.82)));
        for(const s of ['L','R']){ const g=G(s); const ka=Math.min(1,K.k.a), kl=Math.min(1,K.k.l); /* a build longer than the Fisher glides with its stroke tucked, so the 64 px cell still holds it at E and W */
          I.arms[s]={ c:[g*h[0]*ka,h[1]*ka,h[2]*ka], el:[g*0.6,-0.3,-0.8] }; I.legs[s]={ P:[g*f[0]*Math.min(1,K.k.f),f[1]*kl,f[2]*kl], rel:'shin', pitch:point, yaw:0 }; }
        I.plant={ L:false, R:false };
        const surge=clamp01(0.15+0.85*seg(u,0.62,0.76)*(1-seg(u,0.85,1.0))), kick=seg(u,0.55,0.66)*(1-seg(u,0.66,0.78));
        I.meta.water={ waterZ:+(Pz+0.09).toFixed(4), waterRow:Math.round(82-(Pz+0.09)*Math.cos(40*DEG)*32), phase:u<0.12?'glide':u<0.40?'pull':u<0.55?'recover':u<0.76?'kick':'glide',
          surge:+surge.toFixed(3), kick:+kick.toFixed(3), bob:null, speed:+(0.18+0.42*surge).toFixed(3) };
        I.meta.speed=0.24; if(u>=0.40 && u<0.55) face(I,'open','flat','open'); },
      tread(u,I,K){ const D=K.D, bob=0.016*sn(u);
        I.pelvis.p=[0,0,D.pelvisZ-0.06+bob]; I.spine.pitch=5; I.chest.pitch=2; I.head.pitch=-6; I.neck.pitch=-2;
        for(const s of ['L','R']){ const g=G(s), th=TAU*(u+(s==='L'?0:0.5));
          I.legs[s]={ P:[g*(0.15+0.05*Math.cos(th))*K.k.f, (0.16+0.07*Math.sin(th))*K.k.l, -0.36*K.k.l], rel:'shin', pitch:30, splay:0.7 };
          I.arms[s]={ c:[g*(0.40+0.07*sn(u,g*0.25))*K.k.a, (0.16+0.07*cs(u))*K.k.a, (D.shZ-D.chestZ)-0.12*K.k.a], el:[g*0.5,-0.8,-0.6] }; }
        I.plant={ L:false, R:false }; I.meta.water={ bob }; I.meta.speed=0; },
      sleep(u,I,K){ const D=K.D, bz=K.bedZ, br=0.5-0.5*Math.cos(TAU*u);
        I.pelvis.yaw=180; I.pelvis.pitch=-90; I.pelvis.p=[0,D.pelvisZ-D.heightM/2,bz+0.105];   /* 10.3: centred on the pivot */
        I.spine.pitch=-2-1.2*br; I.chest.pitch=-0.8*br; I.neck.pitch=18; I.head.pitch=10; I.head.roll=9;
        I.legs.L={ P:[-0.105*K.k.f,0.035,-0.515*K.k.l], rel:'pelvis', yaw:-22 }; I.legs.R={ P:[0.095*K.k.f,0.025,-0.515*K.k.l], rel:'pelvis', yaw:18 };
        I.arms.R={ c:[0.05,0.17*K.k.a,0.02], el:[0.6,-0.2,-0.7] }; I.arms.L={ c:[-0.25*K.k.x,0.03,-0.28*K.k.a], el:[-0.2,-1,0] };
        I.plant={ L:false, R:false }; face(I,'shut','flat','flat'); I.pins.bed={ bedZ:bz, breath:+br.toFixed(3), lid:1 }; },
      drive(u,I,K){ const dv=K.drive, j=0.003*Math.sin(2*TAU*u), steer=6*sn(u);
        I.pelvis.p=[0,-0.02,dv.seatZ+0.10+j]; I.pelvis.pitch=-12; I.spine.pitch=6; I.chest.pitch=3; I.neck.pitch=-2; I.head.pitch=2;
        I.legs.L={ p:[-0.10,0.28,0.10], yaw:-4, pitch:-12 }; I.legs.R={ p:[0.10,0.29,0.105+0.004*Math.max(0,sn(u))], yaw:4, pitch:-12 };
        const c=[0,dv.wheelY,dv.wheelZ], r=0.17, tl=28*DEG, e1=[1,0,0], e2=[0,-Math.sin(tl),Math.cos(tl)];
        for(const s of ['L','R']){ const ph=((s==='L'?145:35)-steer)*DEG; I.arms[s]={ w:vadd(c,vadd(vmul(e1,r*Math.cos(ph)),vmul(e2,r*Math.sin(ph)))), el:[G(s)*0.8,-0.6,-0.6] }; }
        I.pins.wheel={ seatZ:dv.seatZ, wheelZ:dv.wheelZ, wheelY:dv.wheelY, clamped:!!dv.clamped, steer:+(steer*DEG).toFixed(4), judder:+(j/0.003).toFixed(3), wheelMid:c, rimRadius:r, tiltDeg:28 }; },
      /* ---- the hand-over (tool continuity law): home by 0.62, the hand opens at 0.72 ---- */
      reach(u,I,K){ const D=K.D, R=K.reach, I0=idleAt(K,0,0); copyIntent(I,I0);
        const arrive=sm(clamp01(u/R.arrive)), released=u>=R.release-1e-9, up=Math.pow(clamp01((u-R.release)/(1-R.release)),0.55), low=clamp01((0.62-R.lift)/0.62), dip=arrive*(1-up);
        I.pelvis.p=[I0.pelvis.p[0]+0.01*dip, -0.10*dip*low, I0.pelvis.p[2]-0.365*K.k.l*dip*low]; I.pelvis.pitch=14*dip*low;
        I.spine.pitch+=30*dip*low+6*dip*(1-low); I.chest.pitch+=16*dip*low; I.neck.pitch+=-12*dip*low; I.head.pitch+=8*dip;
        for(const s of ['L','R']){ const g=G(s); I.legs[s]={ p:vlerp(I0.legs[s].p,K.ft(g*(s==='L'?0.12:0.11), g*-0.06),dip*low), yaw:lerp(I0.legs[s].yaw,g*14,dip*low), splay:lerp(0.10,0.4,dip*low) }; }
        const hold0=K.bp([0.166,0.15,0.62]), gp=vlerp(hold0,R.want,arrive);
        /* after the release the hand is free: it rides the chest back to its hang, so it never asks the arm for
           more than it has while the body stands up */
        let cFree=null; if(released){ const Bf=bodyOf(I,K.B), sh=[K.D.shX,0,K.D.shZ-K.D.chestZ], rr=0.46*K.k.a; let c0=mTV(Bf.Wc.R, vsub(vadd(R.want,[0.02,-0.03,0.06]), Bf.Wc.p));
          const dv=vsub(c0,sh), dl=vlen(dv); if(dl>rr) c0=vadd(sh, vmul(dv,rr/dl)); cFree=vlerp(c0, I0.arms.R.c, up); }
        I.arms.R = released ? { c:cFree, el:vlerp([0.8,-0.8,-0.5],[0.12,-1,-0.1],up) } : { w:gp, el:[0.8,-0.8,-0.5] };
        blendArm(I,K,'L',I0.arms.L.c,[-0.13,0.20,0.40],0.9*dip*low,vlerp([-0.12,-1,-0.1],[-0.6,-1,-0.2],dip*low));   /* 10.1: the brace held in reach */
        I.tool=released?null:{ held:true, kind:'rest', pitch:lerp(-8,-2,arrive), yaw:12, bend:0, len:D.rodLen, advisory:true };
        I.pins.rest={ lift:R.lift, requested:R.requested, clamped:R.clamped, gripRise:R.gripRise, restZ:+(R.lift+R.gripRise).toFixed(4), rest:R.rest, hand:'R', gripped:!released,
          arrive:R.arrive, release:R.release, phase:u<R.arrive-1e-9?'reach':!released?'home':'rise', crouch:+(dip*low).toFixed(3), want:R.want.map(x=>+x.toFixed(4)) };
        I.meta.handoff={ from:'idle f0, rod at the side', to:'idle f0' }; },
      /* ---- the saddle family ---- */
      astride(u,I,K){ saddlePose(u,I,K,false); },
      astrideStand(u,I,K){ saddlePose(u,I,K,true); },
      mountUp:mount, mountDown:mount, mountCab:mount, mountCabDown:mount
    };
    function CONTRACTREL(K){ return (K.o && K.o.release!=null && isFinite(+K.o.release)) ? +K.o.release : L.CONTRACT.tossRelease; }

    /* ================= carry stances (after the clip; tool clips never take one) ================= */
    const carryPin=(I,mode)=>{ I.pins.carry={ mode, swingL:+(I.swing.L||0).toFixed(3), swingR:+(I.swing.R||0).toFixed(3), swingMid:+(I.swing.mid||0).toFixed(3) }; };
    const CARRY_STYLE = {
      buckets(u,I,K){ const D=K.D, a=K.anim, A=a==='run'?15:a==='walk'?9:1.6;
        for(const s of ['L','R']){ const g=G(s); const x=Math.max(D.shX+0.05,D.hangX+0.034), arm=D.upper+D.fore+D.palmLen-0.008, dz=Math.min(0.468*K.k.a, Math.sqrt(Math.max(0.01, arm*arm-(x-D.shX)*(x-D.shX)-0.000144)));
          I.arms[s]={ c:[g*x, 0.012, (D.shZ-D.chestZ)-dz], el:[g*0.3,-1,0] }; }
        I.swing.R=A*Math.sin(TAU*u-0.9); I.swing.L=A*Math.sin(TAU*(u+0.5)-0.9); I.chest.pitch=(I.chest.pitch||0)-2; I.neck.pitch=(I.neck.pitch||0)+1.5; carryPin(I,'buckets'); },
      tray(u,I,K){ const D=K.D; for(const s of ['L','R']){ const g=G(s); I.arms[s]={ c:[g*0.15,0.30*K.k.a,(D.shZ-D.chestZ)-0.30*K.k.a], el:[g*0.9,-0.5,-0.5] }; }
        I.swing.mid=K.anim==='idle'?0.8*sn(u):2.0*Math.cos(2*TAU*u); carryPin(I,'tray'); },
      pot(u,I,K){ const D=K.D; for(const s of ['L','R']){ const g=G(s); I.arms[s]={ c:[g*0.29,0.20*K.k.a,(D.shZ-D.chestZ)-0.34*K.k.a], el:[g*0.8,-0.8,-0.2] }; }
        I.swing.mid=(K.anim==='idle'?0.8*sn(u):2.0*Math.cos(2*TAU*u))*0.6; I.chest.pitch=(I.chest.pitch||0)-4; carryPin(I,'pot'); },
      helm(u,I,K){ const D=K.D;
        if(K.anim==='idle'){ I.legs.L.p=K.ft(-0.15,0.02); I.legs.R.p=K.ft(0.15,-0.02); I.legs.L.yaw=-12; I.legs.R.yaw=12; I.pelvis.p[2]-=0.012; }
        const st=K.anim==='idle'?3*sn(u):1.5*sn(2*u);
        for(const s of ['L','R']){ const g=G(s), ph=((s==='L'?150:30)-st)*DEG; I.arms[s]={ c:[0.17*Math.cos(ph),0.34*K.k.a,(D.shZ-D.chestZ)-0.22*K.k.a+0.10*Math.sin(ph)], el:[g*0.8,-0.6,-0.5] }; }
        carryPin(I,'helm'); I.pins.carry.steer=+(st*DEG).toFixed(4); },
      oars(u,I,K){ const D=K.D, hold=(s,c,el)=>{ I.arms[s]={ w:inReach(I,K,s,fkp(bodyOf(stooped(I,K),K.B).Wc,c)), el }; };   // 9.2: the looms held in the arm's reach (narrow children)
        if(K.anim==='idle'){ for(const s of ['L','R']){ const g=G(s); hold(s,[g*0.25,(0.34+0.02*sn(u))*K.k.a,(D.shZ-D.chestZ)+(-0.26+0.01*cs(u))*K.k.a],[g*0.7,-0.8,-0.3]); } carryPin(I,'oars'); return; }
        const ph=frac(2*u), drive=ph<0.55?sm(ph/0.55):1-sm((ph-0.55)/0.45), recov=ph>=0.55;
        I.legs.L={ p:K.ft(-0.13,0.12), yaw:-10 }; I.legs.R={ p:K.ft(0.12,-0.12), yaw:14 }; I.plant={ L:true, R:true };
        I.pelvis.p=[0,-0.03*drive,D.pelvisZ-(0.04+0.015*drive)*K.k.l]; I.pelvis.yaw=0; I.pelvis.roll=0;
        I.spine.pitch=14-18*drive; I.chest.pitch=6-6*drive; I.spine.yaw=0; I.chest.yaw=0; I.spine.roll=0; I.neck.yaw=0; I.head.yaw=0; I.head.pitch=4+8*drive;
        for(const s of ['L','R']){ const g=G(s); hold(s,[g*0.25, lerp(0.38,0.06,drive)*K.k.a, (D.shZ-D.chestZ)+(-0.26+(recov?0.06*Math.sin(Math.PI*(ph-0.55)/0.45):0))*K.k.a],[g*0.7,-0.8,-0.3]); }
        I.meta.speed=null; carryPin(I,'oars'); I.pins.carry.stroke=+ph.toFixed(3); I.pins.carry.drive=+drive.toFixed(3); face(I,'open',drive>0.6?'knit':'flat','flat'); } };

    /* ================= post-solve pins (need the solved skeleton) ================= */
    function saddlePost(S,P,H){ const s=P.saddle; if(!s || (S.cd.anim!=='astride' && S.cd.anim!=='astrideStand')) return;
      const D=S.B.D, ix=S.B.sk.ix, arm=D.upper+D.fore+D.palmLen;
      const reachOf=(side)=>{ const need=H.vdist(S.W[ix['shoulder_'+side]].p, side==='L'?s.gripL:s.gripR); return { need_m:+need.toFixed(4), have_m:+arm.toFixed(4), over_mm:Math.max(0,Math.round((need-arm)*1000)) }; };
      const oL=reachOf('L'), oR=reachOf('R'), gap=(side)=>Math.round(((S.err['foot'+side])||0)*1000);
      s.overreach={ L:oL, R:oR, worst_mm:Math.max(oL.over_mm,oR.over_mm), fits:Math.max(oL.over_mm,oR.over_mm)===0 };
      s.footgap={ L:{ short_mm:gap('L') }, R:{ short_mm:gap('R') }, worst_mm:Math.max(gap('L'),gap('R')), onPegs:Math.max(gap('L'),gap('R'))<=6 }; }
    /* the two-hand carry: the load's grips are the solved palms while he holds it, else where it rests; its middle, span and up */
    function loadPost(S,P,H){ const w=P.work; if(!w) return; w.gripL = w.holding ? P.handL : w.restL; w.gripR = w.holding ? P.handR : w.restR;
      w.mid=H.r4(H.vlerp(w.gripL,w.gripR,0.5)); w.span_m=+H.vdist(w.gripL,w.gripR).toFixed(4); w.up=[0,0,1]; }
    const POST = {
      twoHandIdle:loadPost, twoHandWalk:loadPost, twoHandStart:loadPost, twoHandLift:loadPost, twoHandSet:loadPost,
      pickShell(S,P){ const k=P.pick; if(!k) return; k.grab=P.handR; k.bucket=P.handL; },
      swim(S,P){ const w=S.I.meta.water; P.water=Object.assign({}, w, { headClear:+(P.head[2]-w.waterZ).toFixed(3) }); },
      tread(S,P){ const ix=S.B.sk.ix, wz=+((S.W[ix.shoulder_L].p[2]+S.W[ix.shoulder_R].p[2])/2-0.05).toFixed(4);
        P.water={ waterZ:wz, waterRow:Math.round(82-wz*Math.cos(40*DEG)*32), phase:'tread', surge:0, kick:+(0.5+0.5*sn(S.u)).toFixed(3), bob:+S.I.meta.water.bob.toFixed(4), speed:0, headClear:+(P.head[2]-wz).toFixed(3) }; },
      sleep(S,P,H){ const d=H.vnorm(H.vsub(P.head,P.hip)); P.bed=Object.assign({}, S.I.pins.bed, { axis:d.map(x=>+x.toFixed(4)), handChest:P.handR, handSide:P.handL }); },
      reach(S,P,H){ const g=P.rest; if(!g) return; g.grip=P.handR; g.slip=+((S.err.handR)||0).toFixed(4); g.slipPx=+(g.slip*32*Math.cos(40*DEG)).toFixed(2); g.toWant=+H.vdist(P.handR,g.want).toFixed(4); },
      ladderDown(S,P){ P.ladder.rungL=[P.footL[0],P.footL[1],P.ladder.rungZ.L]; P.ladder.rungR=[P.footR[0],P.footR[1],P.ladder.rungZ.R]; },
      astride:saddlePost, astrideStand:saddlePost };
    return { POSES, CARRY_STYLE, POST };
  });
})(typeof globalThis!=='undefined' ? globalThis : window);
