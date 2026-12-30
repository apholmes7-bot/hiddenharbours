  // ==== the shared moves: flight beat, landing, walk, water. Copied into every rig by birds/tools/assemble.cjs. ====
  const PI2 = Math.PI*2, mk=(...a)=>Object.assign({},...a);
  // one wing beat in 8 frames: three down, five up with the wrist folded. amp scales the beat, bob the body's answer (metres).
  const BEAT = [ // dh    eh    ph    sw    es    hs    ck
    [ 0.78, 0.62, 0.66, 0.05, 0.00, 0.12, 1.00],
    [ 0.36, 0.40, 0.62, 0.00,-0.04, 0.05, 1.00],
    [-0.16,-0.10, 0.10,-0.04,-0.08, 0.02, 1.00],
    [-0.52,-0.56,-0.52, 0.00,-0.05, 0.12, 1.00],
    [-0.42,-0.24,-0.86, 0.10,-0.22, 0.55, 0.96],
    [-0.04, 0.22,-0.78, 0.22,-0.38, 1.00, 0.92],
    [ 0.38, 0.52,-0.20, 0.20,-0.34, 0.95, 0.92],
    [ 0.68, 0.70, 0.34, 0.12,-0.16, 0.50, 0.96] ];
  const BOB = [-0.6,0.0,0.8,1.0,0.55,0.05,-0.5,-0.9];
  function beat(i, amp, bob, o){ const b=BEAT[((i%8)+8)%8], j=Math.floor(i), k=o||{}, up=k.fold==null?1:k.fold;
    return { f:0, dh:b[0]*amp+(k.rise||0), eh:b[1]*amp+(k.rise||0)*0.6, ph:b[2]*amp, sw:b[3]*up+(k.sweep||0), es:b[4]*up, hs:b[5]*up+(k.hand||0), ck:b[6], z:(k.z||0)+BOB[((i%8)+8)%8]*bob }; }
  // clips start at the foot of the beat (row 4), so that a take-off, which ends on its downstroke, runs straight on into flight
  const flyBeat=(i,amp,bob,o)=>beat(i+4,amp,bob,o);
  // a walk: the planted foot goes back exactly as fast as the bird goes forward (v), the lifted one swings past; the head
  // waits in the world while the body passes under it, then thrusts, twice a cycle.
  function walk(base, i, n, v, ms, o){ const cyc=n*ms/1000, D=0.625, half=v*cyc*D/2, p=(q)=>{ const t=((i/n+q)%1+1)%1; if (t<D) return [o.y0+half-v*cyc*t, 0]; const u=(t-D)/(1-D), e=u*u*(3-2*u); return [o.y0-half+2*half*e, Math.sin(Math.PI*u)*o.lift]; };
    const ph=((i/n*2)%1+1)%1, step=v*cyc/2, hold=0.62, hd = ph<hold ? step*(hold/2-ph) : step*(-hold/2+hold*(ph-hold)/(1-hold));
    return mk(base,{ lm:1, fl:p(0), fr:p(0.5), hdy:base.hdy+hd*o.head, z:base.z-0.006*Math.cos(i/n*PI2*2), roll:o.roll*Math.sin(i/n*PI2) }); }
