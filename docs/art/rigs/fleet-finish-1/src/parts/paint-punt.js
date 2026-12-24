  // paint ramps dark->light (KTC: keyed to the fleet Punt scheme — teal #2ba39a / white #eef0ea / gold #e0b13a)
  const PAINT = ['#5d6a70','#7e8c90','#a3b0b1','#c2cdca','#dde5df','#eef0ea','#f7f8f3'];  // white topsides
  const TRIM  = ['#0d3f3c','#14554e','#1c7367','#2ba39a','#49b8aa'];                      // teal sheer band + bottom
  const GOLD  = ['#7a5a1c','#a8842a','#e0b13a'];                                          // cove pinstripe + cowling
  const WOOD  = ['#33271b','#473627','#5e4630','#6b4f35','#8a6a48','#9a7853','#a98352'];  // bare interior (dory ramp)
  const IRON  = ['#20180f','#2a2014','#3a2c1c'];
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];  // engine grey-blacks
  const RED   = ['#4a100e','#7c1a15','#a8241b','#cf3626','#e2573c'];                      // upgrade stripe/decals
  const ROPE  = ['#6f6040','#8d7b53','#a99567','#c3af7f','#d7c699'];                       // hemp painter (the dory's)
  const TIN   = ['#33393b','#474f53','#5e676c','#78828a','#949da3'];                       // the bailer (the dory's)
  const KEY   = '#101a19';

  // ---- paint mixer (OKLCH): any base colour -> a fleet-legal ramp -------------------------------
  // The rig owns the ramp SHAPE (lightness curve, chroma ceiling, hue rotation); the caller only
  // picks base colours. That is what keeps a free colour choice from going off-model.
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
  function _lin(L,C,h){
    const a=C*Math.cos(h*DEG), b=C*Math.sin(h*DEG);
    const l_=L+0.3963377774*a+0.2158037573*b, m_=L-0.1055613458*a-0.0638541728*b, s_=L-0.0894841775*a-1.2914855480*b;
    const l=l_*l_*l_, m=m_*m_*m_, s=s_*s_*s_;
    return [ 4.0767416621*l-3.3077115913*m+0.2309699292*s,
            -1.2684380046*l+2.6097574011*m-0.3413193965*s,
            -0.0041960863*l-0.7034186147*m+1.7076147010*s ];
  }
  function oklch2hex(L,C,h){                 // gamut-fit by walking chroma down, so hue/value survive
    let c=C;
    for(let i=0;i<14;i++){ const v=_lin(L,c,h); if(v.every(x=>x>=-0.002&&x<=1.002)) break; c*=0.9; }
    const v=_lin(L,c,h).map(x=>('0'+Math.round(clamp01(l2s(x))*255).toString(16)).slice(-2));
    return '#'+v.join('');
  }
  const HUE_WARM=92, HUE_COOL=258;           // key light / sky fill — every ramp in the fleet leans these ways
  const C_CAP=0.115;                         // saturation ceiling: no neon paint in this harbour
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
  // the legal swatch grid a picker offers: chroma peaks midtone, neutral column first
  const CHIP_HUES=[null,22,48,84,132,172,196,232,268,318];
  const CHIP_L=[0.30,0.44,0.57,0.70,0.83,0.94];
  function chipWall(){
    return CHIP_L.map(Lv=>CHIP_HUES.map(h=>{
      if(h==null) return oklch2hex(Lv,0.006,236);
      const env=Math.sin(Math.PI*clamp01((Lv-0.10)/0.88));
      return oklch2hex(Lv, Math.min(C_CAP, 0.018+0.098*env), h);
    }));
  }

  // ---- colourways: presets are just base colours; the mixer derives the ramps -------------------
  const SCHEMES = {
    'harbour-white': { name:'Harbour White', hull:'#eef0ea', trim:'#2ba39a', cove:'#e0b13a',
                       ramps:{ hull:PAINT, trim:TRIM, cove:GOLD },      // hand-tuned pass-1 bake, kept exact
                       note:'the fleet scheme — matches her buoy' },
    'dory-buff':     { name:'Dory Buff',    hull:'#e3d1a4', trim:'#8f3527', cove:'#3b3a33', note:'cream topsides, oxblood rail, bare interior' },
    'bottle-green':  { name:'Bottle Green', hull:'#31694c', trim:'#e2dcc7', cove:'#e0b13a', bottom:'#8c3f2c', interior:'#cdb98d', note:'dark green, cream sheer, buff-painted interior' },
    'squall-grey':   { name:'Squall Grey',  hull:'#8a99a1', trim:'#22354a', cove:'#c9ccc4', bottom:'#7c3a2a', interior:'#909c99', note:'workaday grey-blue, deck-grey interior' },
    'cranberry':     { name:'Cranberry',    hull:'#a8452f', trim:'#e6ddc6', cove:'#e0b13a', note:'bog red, cream boot top' },
    'tar-black':     { name:'Tar Black',    hull:'#2a2f33', trim:'#2ba39a', cove:'#e0b13a', note:'tarred topsides, teal rail' },
  };
  const DEFAULT_SCHEME='harbour-white';

  // ---- sport-motor colourways: the upgrade's cosmetic axis (cowl shell / flash decals / pan) ----
  // ONLY the 'upgraded' motor build reads these mats (cowl / red / blk) — the basic starter is one
  // weathered colourway by design, so its sheet never changes. Same mixer, same envelope as the hull.
  const MOTOR_SCHEMES = {
    'regatta-white': { name:'Regatta White', cowl:'#eef0ea', accent:'#cf3626',
                       ramps:{ cowl:PAINT, accent:RED, pan:MOTO },   // hand-tuned pass-2 bake, kept exact
                       note:'stock sport paint \u2014 white shell, red wrap' },
    'harbour-teal':  { name:'Harbour Teal',  cowl:'#2ba39a', accent:'#eef0ea', note:'fleet teal, white flash' },
    'signal-gold':   { name:'Signal Gold',   cowl:'#e0b13a', accent:'#2a2f33', note:'cove gold, charcoal flash' },
    'oxblood':       { name:'Oxblood',       cowl:'#8f3527', accent:'#e3d1a4', note:'deep red, cream flash' },
    'midnight':      { name:'Midnight',      cowl:'#22354a', accent:'#e0b13a', note:'navy shell, gold flash' },
    'spruce':        { name:'Spruce',        cowl:'#31694c', accent:'#e6ddc6', note:'bottle green, bone flash' },
  };
  const DEFAULT_MOTOR_SCHEME='regatta-white', PAN_BASE='#2b323a';

  const _pal={}; let _palOrder=[];
  function palette(o){
    o=o||{};
    const base = o.paint || SCHEMES[o.scheme] || SCHEMES[DEFAULT_SCHEME];
    const hull=base.hull||SCHEMES[DEFAULT_SCHEME].hull, trim=base.trim||SCHEMES[DEFAULT_SCHEME].trim,
          cove=base.cove||SCHEMES[DEFAULT_SCHEME].cove, bottom=base.bottom||trim, interior=base.interior||null;
    const MD = MOTOR_SCHEMES[DEFAULT_MOTOR_SCHEME];
    const mbase = o.motor || MOTOR_SCHEMES[o.motorScheme] || MD;
    const cowl=mbase.cowl||MD.cowl, accent=mbase.accent||MD.accent, pan=mbase.pan||PAN_BASE;
    const key=[hull,trim,cove,bottom,interior||'bare',base.ramps?'baked':'mix',
               cowl,accent,pan,mbase.ramps?'baked':'mix'].join('|');
    if(_pal[key]) return _pal[key];
    const R=base.ramps||{}, MR=mbase.ramps||{};
    const cowlR=MR.cowl||rampFrom(cowl,7), accR=MR.accent||rampFrom(accent,5,{anchor:0.75}),
          panR=MR.pan||rampFrom(pan,7,{anchor:0.72});
    const hullR=R.hull||rampFrom(hull,7), trimR=R.trim||rampFrom(trim,5,{anchor:0.75}),
          coveR=R.cove||rampFrom(cove,3,{anchor:0.85});
    const botR = bottom===trim ? trimR : rampFrom(bottom,5,{anchor:0.75});
    const intR = interior ? rampFrom(interior,7,{anchor:0.72}) : WOOD;
    const mats = { paint:{ramp:hullR,off:0}, trim:{ramp:trimR,off:-1}, gold:{ramp:coveR,off:-3},
                   bottom:{ramp:botR,off:-1}, wood:{ramp:intR,off:0}, oar:{ramp:WOOD,off:0},
                   iron:{ramp:IRON,off:-2}, moto:{ramp:MOTO,off:0}, blk:{ramp:panR,off:-2},
                   red:{ramp:accR,off:-1}, cowl:{ramp:cowlR,off:0},
                   rope:{ramp:ROPE,off:-1}, tin:{ramp:TIN,off:-1} };   // appended: painter and bailer (the dory's ramps)
    const rindex={};
    [hullR,trimR,coveR,botR,intR,cowlR,accR,panR,WOOD,IRON,MOTO,RED,PAINT,ROPE,TIN].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id:o.paint?'custom':(SCHEMES[o.scheme]?o.scheme:DEFAULT_SCHEME), name:base.name||'Custom',
                base:{hull,trim,cove,bottom,interior}, note:base.note||'',
                ramps:{hull:hullR,trim:trimR,cove:coveR,bottom:botR,interior:intR}, mats, rindex,
                motor:{ id:o.motor?'custom':(MOTOR_SCHEMES[o.motorScheme]?o.motorScheme:DEFAULT_MOTOR_SCHEME),
                        name:mbase.name||'Custom', note:mbase.note||'', base:{cowl,accent,pan},
                        ramps:{cowl:cowlR,accent:accR,pan:panR} } };
    _pal[key]=out; _palOrder.push(key);
    if(_palOrder.length>24){ delete _pal[_palOrder.shift()]; }
    return out;
  }
