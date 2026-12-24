  // ---- fixed ramps (never painted) -------------------------------------------------------------
  const PAINT = ['#5d6a70','#7e8c90','#a3b0b1','#c2cdca','#dde5df','#eef0ea','#f7f8f3'];  // hand-tuned white gelcoat
  const TRIM  = ['#0d3f3c','#14554e','#1c7367','#2ba39a','#49b8aa'];                      // fleet teal
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];            // stainless
  const DECKF = ['#6a7069','#848a82','#9ca29a','#b4bab0','#cad0c5'];                      // moulded non-skid
  const CANV  = ['#2a5750','#3d7469','#559182','#74ad97','#97c6ab'];
  const GLAS  = ['#16333c','#24505a','#3a7680','#5fa3a6','#8fc9c4'];                      // windscreen glass
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];  // dark fittings
  const KEY   = '#101a19';

  // ---- paint mixer (OKLCH): any base colour -> a fleet-legal ramp -------------------------------
  // Shared envelope with puntIsoRig.js and consoleIsoRig.js: the rig owns the ramp SHAPE, the caller
  // only picks base colours. That is what keeps a free colour choice from going off-model.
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
  const CHIP_HUES=[null,22,48,84,132,172,196,232,268,318];
  const CHIP_L=[0.30,0.44,0.57,0.70,0.83,0.94];
  function chipWall(){
    return CHIP_L.map(Lv=>CHIP_HUES.map(h=>{
      if(h==null) return oklch2hex(Lv,0.006,236);
      const env=Math.sin(Math.PI*clamp01((Lv-0.10)/0.88));
      return oklch2hex(Lv, Math.min(C_CAP, 0.018+0.098*env), h);
    }));
  }

  // ---- colourways --------------------------------------------------------------------------------
  // Slots: hull (topsides gelcoat), stripe (boot + sport sheer stripes), cove (hairline), bottom
  // (anti-foul below the chine), deck (moulded non-skid), top (T-top shell), console, uph
  // (upholstery: cushions + coaming bolsters).
  const SCHEMES = {
    'gelcoat-white': { name:'Gelcoat White', hull:'#eef0ea', stripe:'#2ba39a', cove:'#e0b13a', bottom:'#2ba39a',
                       deck:'#b4bab0', top:'#f2f3ee', uph:'#d9c79a',
                       ramps:{ hull:PAINT, stripe:TRIM, deck:DECKF },   // pass-1 bake, kept exact
                       note:'the yard\u2019s own \u2014 white glass, twin teal stripes' },
    'seafoam':       { name:'Seafoam',       hull:'#a3d9c8', stripe:'#7a2f22', cove:'#e6ddc6', bottom:'#7a2f22',
                       deck:'#c6c9bd', top:'#f2f3ee', uph:'#c8b58c',
                       note:'mint topsides, oxblood boot, bone top' },
    'atlantic-navy': { name:'Atlantic Navy', hull:'#254a6b', stripe:'#eef0ea', cove:'#e0b13a', bottom:'#8c3f2c',
                       deck:'#b4bab0', top:'#f2f3ee', console:'#eef0ea', uph:'#d9c79a',
                       note:'deep blue hull, white boot and top' },
    'oyster-bone':   { name:'Oyster Bone',   hull:'#e6ddc6', stripe:'#22354a', cove:'#22354a', bottom:'#22354a',
                       deck:'#b8b7ac', top:'#eef0ea', uph:'#9aa6a4',
                       note:'bone gelcoat, navy boot, grey hides' },
    'graphite':      { name:'Graphite',      hull:'#343b41', stripe:'#c9ccc4', cove:'#e0b13a', bottom:'#8c3f2c',
                       deck:'#8d938c', top:'#3d454b', console:'#3d454b', uph:'#8f8a7e',
                       note:'dark glass, grey stripe, black top' },
    'bottle-green':  { name:'Bottle Green',  hull:'#31694c', stripe:'#e2dcc7', cove:'#e0b13a', bottom:'#8c3f2c',
                       deck:'#c3bda6', top:'#e2dcc7', uph:'#cdb98d',
                       note:'shared with the workboats, value for value' },
    'cranberry':     { name:'Cranberry',     hull:'#a8452f', stripe:'#e6ddc6', cove:'#e0b13a', bottom:'#8c3f2c',
                       deck:'#c0bcae', top:'#e6ddc6', uph:'#e6ddc6',
                       note:'bog red \u2014 the fleet\u2019s loudest hull' },
    'squall-grey':   { name:'Squall Grey',   hull:'#8a99a1', stripe:'#22354a', cove:'#c9ccc4', bottom:'#7c3a2a',
                       deck:'#909c99', top:'#5d6f7a', uph:'#a9b0a8',
                       note:'workaday grey-blue, shared with the punt' },
    'tar-black':     { name:'Tar Black',     hull:'#2a2f33', stripe:'#2ba39a', cove:'#e0b13a', bottom:'#2ba39a',
                       deck:'#7f867e', top:'#2ba39a', uph:'#74ad97',
                       note:'tarred topsides, teal stripe and top' },
  };
  const DEFAULT_SCHEME='gelcoat-white';
  const SLOTS=['hull','stripe','cove','bottom','deck','top','console','uph'];

  const _pal={}; let _palOrder=[];
  function palette(o){
    o=o||{};
    const DF=SCHEMES[DEFAULT_SCHEME];
    const base = o.paint || SCHEMES[o.scheme] || DF;
    const hull=base.hull||DF.hull, stripe=base.stripe||DF.stripe, cove=base.cove||DF.cove;
    const bottom=base.bottom||stripe, deck=base.deck||DF.deck;
    const top=base.top||DF.top, cons=base.console||hull, uph=base.uph||DF.uph;
    const key=[hull,stripe,cove,bottom,deck,top,cons,uph,base.ramps?'baked':'mix'].join('|');
    if(_pal[key]) return _pal[key];
    const R=base.ramps||{};
    const hullR   = R.hull   || rampFrom(hull,7);
    const stripeR = R.stripe || rampFrom(stripe,5,{anchor:0.75});
    const coveR   = R.cove   || rampFrom(cove,3,{anchor:0.85});
    const botR    = bottom===stripe ? stripeR : (R.bottom||rampFrom(bottom,5,{anchor:0.75}));
    const deckR   = R.deck   || rampFrom(deck,5,{anchor:0.70});
    const topR    = R.top    || rampFrom(top,5,{anchor:0.72});
    const consR   = cons===hull ? hullR : (R.console||rampFrom(cons,7));
    const uphR    = R.uph    || rampFrom(uph,5,{anchor:0.72});
    // dith = ordered-dither weight. 0 rounds to the nearest ramp step — crisp banded gelcoat, which
    // is what glass wants; the moulded non-skid and the hides keep a little grain so they read as
    // texture rather than noise.
    const mats = { paint:{ramp:hullR,off:0,dith:0},    stripe:{ramp:stripeR,off:-1,dith:0},
                   cove:{ramp:coveR,off:-1,dith:0},    bottom:{ramp:botR,off:-1,dith:0},
                   liner:{ramp:hullR,off:0,dith:0},    deck:{ramp:deckR,off:0,dith:0},
                   cons:{ramp:consR,off:0,dith:0},     top:{ramp:topR,off:0,dith:0},
                   uph:{ramp:uphR,off:0,dith:0},    steel:{ramp:STEEL,off:0,dith:0},
                   glas:{ramp:GLAS,off:0,dith:0},      moto:{ramp:MOTO,off:0,dith:0},
                   blk:{ramp:MOTO,off:-2,dith:0} };
    const rindex={};
    [hullR,stripeR,coveR,botR,deckR,topR,consR,uphR,STEEL,GLAS,MOTO,PAINT].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id:o.paint?'custom':(SCHEMES[o.scheme]?o.scheme:DEFAULT_SCHEME), name:base.name||'Custom',
                base:{hull,stripe,cove,bottom,deck,top,console:cons,uph}, note:base.note||'',
                ramps:{hull:hullR,stripe:stripeR,cove:coveR,bottom:botR,deck:deckR,top:topR,console:consR,uph:uphR},
                mats, rindex };
    _pal[key]=out; _palOrder.push(key);
    if(_palOrder.length>24){ delete _pal[_palOrder.shift()]; }
    return out;
  }
