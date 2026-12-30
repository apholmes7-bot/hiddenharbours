/* Modern 3500 — Ram-inspired modern crew-cab dually art rig.
 * New vehicle geometry by Codex, based on the user's visual reference.
 * Reuses the supplied Hidden Harbours rasterizer, primitive helpers and fleet palettes.
 * Stylized art dimensions; not a manufacturer CAD model or vehicle simulation.
 * Self-contained. Exposes globalThis.ModernTruck3500. No runtime dependencies.
 */
(function (root) {
  const PX = 32, S = 32;
  const W = 384, H = 320, cx = 192, groundY = 214;
  const DEG = Math.PI / 180, DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                    // ADR 0031

  // ---- ramps (harbour master ramps, shared with the houses & fleet) ----
  const BODY = {
    white:       ['#8c928c','#a6aaa2','#bfc2b9','#d5d8cf','#e7e9e0','#f3f4ec'],
    cream:       ['#8a6f3c','#a6884b','#c2a35f','#d8bd7c','#e9d59d','#f5e7c1'],
    red:         ['#4a130f','#671b14','#88271c','#a33124','#bd4230','#d25a42'],
    sage:        ['#3a4636','#4a5843','#5c6b52','#718063','#889777','#a1ae90'],
    blue:        ['#33454a','#43585d','#556d72','#6a848a','#849ea3','#a3b9bd'],
    teal:        ['#123a3a','#1b4d4b','#26635e','#357b73','#4d968b','#6cb1a4'],
    gold:        ['#5e4a12','#7c6119','#987a26','#b39440','#c8ab5e','#dbc182'],
    rustOrange:  ['#4a2410','#6a3514','#8c481a','#a85f27','#c07a3a','#d49657'],
    greyShingle: ['#4c463f','#5d564c','#6f665a','#82786a','#968b7b','#a99d8c'],
    plum:        ['#2e2333','#3f3047','#523f5d','#664f73','#7d648b','#9079a1'],
  };
  Object.assign(BODY,{
    graphite:['#151c24','#222c36','#33414e','#485967','#647684','#8b9ba6'],
    silver:['#4c5a66','#687783','#87969f','#a8b6bb','#c8d3d5','#e3e9e7'],
    midnight:['#0c1420','#132235','#20344b','#304c64','#4d6d83','#7895a5'],
    pearl:['#90938f','#acaea5','#c8c9be','#dce0d1','#eff1e2','#fcfbed']
  });
  const TRIM   = ['#8c928c','#a6aaa2','#bfc2b9','#d5d8cf','#e7e9e0','#f3f4ec'];
  const IRON   = ['#111216','#1c1e23','#2a2d33','#3a3e46','#4d525a','#636970'];
  const GALV   = ['#565b5f','#6d7276','#868b8f','#a0a5a8','#bbbfc1','#d6d9da'];
  const RUBBER = ['#121417','#191c20','#22262b','#2c3137','#383e45','#464d55'];
  const CHROME = ['#4a5157','#5f696f','#7b858c','#98a2a8','#b6bec2','#d6dbdd'];
  const CLOTH  = ['#23262b','#2e3238','#3a3f46','#484e56','#575e67','#686f79'];
  const SHADE  = ['#0b0e11','#0f1418','#141a1f','#1a2128','#212a31','#28323a'];
  const GLASSD = ['#1b262b','#243238','#2f4149','#3d545c','#5d7b82','#96b6ba'];
  const GLASSN = ['#141d2b','#1d2a3d','#2a3c53','#3d5570','#6b7f9c','#95a8c0'];
  const GLOW   = ['#7a5a18','#c09a2c','#efd06a','#fdf0b6'];
  const LENSR  = ['#3a0c0a','#5a120e','#7d1c14','#a52a1d','#c93c2a','#e4573f'];
  const LENSA  = ['#4a2c07','#6d420b','#8f5a12','#b0771f','#cc9633','#e5b455'];
  const KEY    = '#1a1c22';

  // ---- shading (identical recipe to camperIsoRig / the fleet) ----
  const GAIN = 3.1, BIAS = 2.55, EDGE = 0.16;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));
  function mulberry32(a){return function(){a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296;};}
  function hex2rgb(h){ return [parseInt(h.slice(1,3),16),parseInt(h.slice(3,5),16),parseInt(h.slice(5,7),16)]; }
  function rgb2hex(r,g,b){ const h=(n)=>Math.max(0,Math.min(255,Math.round(n))).toString(16).padStart(2,'0'); return '#'+h(r)+h(g)+h(b); }
  function mix(a,b,t){ const A=hex2rgb(a),B=hex2rgb(b); return rgb2hex(A[0]+(B[0]-A[0])*t,A[1]+(B[1]-A[1])*t,A[2]+(B[2]-A[2])*t); }
  function desat(hex,t){ const [r,g,b]=hex2rgb(hex); const l=0.3*r+0.59*g+0.11*b; return rgb2hex(r+(l-r)*t,g+(l-g)*t,b+(l-b)*t); }
  function hash2(a,b){ let h=(a*374761393 + b*668265263)>>>0; h=(h^(h>>13))*1274126177>>>0; return ((h^(h>>16))>>>0)/4294967296; }

  function camBasis(opts){ const dir=opts.dir||0, th=dir*Math.PI/4, e=(opts.elev!=null?opts.elev:DEFAULT_ELEV)*DEG;
    return { th, ct:Math.cos(th), stt:Math.sin(th), se:Math.sin(e), ce:Math.cos(e) }; }
  function projVert(x,y,z,B){ const xr=x*B.ct - y*B.stt, yr=x*B.stt + y*B.ct, zr=z;
    return { xr,yr,zr, sx:cx+xr*S, sy:groundY-(yr*B.se+zr*B.ce)*S, d:(yr*B.ce-zr*B.se) }; }
  function normal(a,b,c){ const ux=b.xr-a.xr,uy=b.yr-a.yr,uz=b.zr-a.zr, vx=c.xr-a.xr,vy=c.yr-a.yr,vz=c.zr-a.zr;
    let nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx; const m=Math.hypot(nx,ny,nz)||1; return [nx/m,ny/m,nz/m]; }
  function shadeOf(n, se, ce){ return n[0]*LN[0] + (n[1]*se+n[2]*ce)*LN[1] + (-n[1]*ce+n[2]*se)*LN[2]; }

  // ---- face builders (outward-normal winding, camper conventions) ----
  function F(v,mat,b,db,uv,tex,flat){ return { v, mat, b:b||0, db:db||0, uv:uv||null, tex:tex||null, flat:!!flat }; }
  function quad(out,a,b,c,d,mat,bi,db,uv,tex,flat){ out.push(F([a,b,c,d],mat,bi,db,uv,tex,flat)); }
  function slab(out, pts, z, mat, b, tex){ const uv=tex?pts.map(p=>[p[0],p[1]]):null;
    out.push(F(pts.map(p=>[p[0],p[1],z]), mat, b||0, 0, uv, tex)); }
  // wall at constant x; sgn=+1 faces +x  (needs y increasing first for +x)
  function wallX(out,x,y0,y1,z0,z1,mat,b,sgn,uv,tex){
    if(sgn>0) quad(out,[x,y0,z0],[x,y1,z0],[x,y1,z1],[x,y0,z1],mat,b,0,uv,tex);
    else      quad(out,[x,y1,z0],[x,y0,z0],[x,y0,z1],[x,y1,z1],mat,b,0,uv,tex);
  }
  // wall at constant y; sgn=+1 faces +y
  function wallY(out,y,x0,x1,z0,z1,mat,b,sgn,uv,tex){
    if(sgn>0) quad(out,[x1,y,z0],[x0,y,z0],[x0,y,z1],[x1,y,z1],mat,b,0,uv,tex);
    else      quad(out,[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1],mat,b,0,uv,tex);
  }
  function boxAt(out, x0,x1,y0,y1,z0,z1, mat, b, noTop, tex){
    b=b||0;
    wallY(out,y0,x0,x1,z0,z1,mat,b-0.30,-1,null,tex);
    wallY(out,y1,x0,x1,z0,z1,mat,b+0.10,+1,null,tex);
    wallX(out,x1,y0,y1,z0,z1,mat,b+0.18,+1,null,tex);
    wallX(out,x0,y0,y1,z0,z1,mat,b-0.42,-1,null,tex);
    if(!noTop) slab(out,[[x0,y0],[x1,y0],[x1,y1],[x0,y1]], z1, mat, b+0.34, tex);
  }
  const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]];
  const crs=(a,b)=>[a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]];
  const nrm=(v)=>{ const m=Math.hypot(v[0],v[1],v[2])||1; return [v[0]/m,v[1]/m,v[2]/m]; };
  function tube(out, p0, p1, r, n, mat, b, caps, tex){
    const u=nrm(sub(p1,p0)); const a=Math.abs(u[2])>0.9?[1,0,0]:[0,0,1];
    const e1=nrm(crs(a,u)), e2=nrm(crs(u,e1)); n=n||12; b=b||0;
    const L=Math.hypot(p1[0]-p0[0],p1[1]-p0[1],p1[2]-p0[2]), arc=(2*Math.PI*r)/n;
    const P=(i,end)=>{ const th=(i/n)*Math.PI*2, c=Math.cos(th)*r, s=Math.sin(th)*r, q=end?p1:p0;
      return [q[0]+e1[0]*c+e2[0]*s, q[1]+e1[1]*c+e2[1]*s, q[2]+e1[2]*c+e2[2]*s]; };
    for(let i=0;i<n;i++){ const j=(i+1)%n;
      out.push(F([P(i,0),P(j,0),P(j,1),P(i,1)], mat, b, 0,
        tex?[[i*arc,0],[(i+1)*arc,0],[(i+1)*arc,L],[i*arc,L]]:null, tex)); }
    if(caps!==false){ const top=[],bot=[];
      for(let i=0;i<n;i++){ top.push(P(i,1)); bot.push(P(n-1-i,0)); }
      out.push(F(top, mat, b+0.26)); out.push(F(bot, mat, b-0.5)); }
  }
  const bar = (out,p0,p1,r,mat,b)=> tube(out,p0,p1,r,4,mat,b);

  // ---- textures ----
  function wearTex(w){ return (u,v)=>{ if(w>0.03 && hash2(Math.floor(u*6.5)|0, Math.floor(v*6.5)|0) < w*0.10) return -1; return 0; }; }
  function grilleTex(){ const p=0.088; return (u,v)=>{ const f=((v%p)+p)%p; return f<0.036?2:0; }; }
  function ribTex(){ const p=0.15; return (u,v)=>{ const f=((u%p)+p)%p; return f<0.055?-1:0; }; }
  function treadTex(phase){ const c=2*Math.PI*.455/28; return (u,v)=>{ const f=(((u+phase)%c)+c)%c; return f<c*0.42?-1:0; }; }

  // Modern 3500: newly authored geometry. Metres, +y nose, +x passenger side.
  const G={noseY:3.22,tailY:-3.34,bumpF:[3.20,3.43],bumpR:[-3.54,-3.34],
    cowlY:1.74,cabRear:-1.30,bedFront:-1.39,axF:2.30,axR:-2.37,
    wheelR:0.455,tireW:0.285,frontWX:0.96,rearWXin:0.80,rearWXout:1.135,
    hwSide:1.065,flareHW:1.32,beltZ:1.49,glassTop:2.045,roofZ:2.15,
    bedFloorZ:1.04,railZ:1.59,doorF:[0.35,1.60],doorR:[-1.12,0.27],doorZ0:0.73};
  const TF=.12,TR=.14;
  const BODIES={modern3500:{key:'modern3500',label:'Modern 3500',kind:'crew-cab dually',
    loa:6.996,width:2.652,bodyW:2.13,height:2.19,wheelbase:4.67,wheels:6}};
  const PRESETS={signature:{paint:'graphite',weather:.08,trim:'chrome',steps:true},
    pearl:{paint:'white',weather:.04,trim:'chrome',steps:true},
    blackout:{paint:'midnight',weather:.06,trim:'black',steps:true},
    harbour:{paint:'blue',weather:.32,trim:'chrome',steps:true},
    service:{paint:'silver',weather:.18,hood:1,gate:1},
    nightShift:{paint:'red',weather:.12,night:true,steps:true}};
  const CUES={doors:t=>({dFL:t,dFR:t,dRL:t,dRR:t}),hood:t=>({hood:t}),gate:t=>({gate:t}),
    roll:t=>({roll:t}),steer:t=>({steer:Math.sin(t*2*Math.PI)}),
    bounce:t=>({roll:t,susF:Math.sin(t*2*Math.PI)*.65,susR:Math.sin(t*2*Math.PI+1.15)*.65})};
  function resolve(o={}){
    const val=(k,d)=>{if(o[k]==null)return d;if(typeof o[k]!=='number'||!Number.isFinite(o[k]))throw new TypeError(k+' must be finite');return o[k];};
    const c=(k,d=0)=>Math.max(0,Math.min(1,val(k,d))),s=(k)=>Math.max(-1,Math.min(1,val(k,0)));
    if(o.paint!=null&&!Object.hasOwn(BODY,o.paint))throw new Error('unknown paint '+o.paint);
    if(o.trim!=null&&!['chrome','black'].includes(o.trim))throw new Error('unknown trim '+o.trim);
    return {body:'modern3500',paint:o.paint||'graphite',trim:o.trim||'chrome',weather:c('weather',.08),
      dFL:c('dFL'),dFR:c('dFR'),dRL:c('dRL'),dRR:c('dRR'),hood:c('hood'),gate:c('gate'),
      roll:val('roll',0),wFL:val('wFL',0),wFR:val('wFR',0),wRL:val('wRL',0),wRR:val('wRR',0),
      susF:s('susF'),susR:s('susR'),steer:s('steer'),night:!!o.night,brake:!!o.brake,
      steps:o.steps!==false,mirrors:o.mirrors!==false,hitch:o.hitch!==false,outline:!!o.outline};
  }
  function dims(){return {...BODIES.modern3500,travelF:TF,travelR:TR};}
  const hingeZ=(p,hx,hy,a)=>{let x=p[0]-hx,y=p[1]-hy;return [hx+x*Math.cos(a)-y*Math.sin(a),hy+x*Math.sin(a)+y*Math.cos(a),p[2]];};
  const hingeX=(p,hy,hz,a)=>{let y=p[1]-hy,z=p[2]-hz;return [p[0],hy+y*Math.cos(a)-z*Math.sin(a),hz+y*Math.sin(a)+z*Math.cos(a)];};
  function bodyOffset(y,s){const t=(y-G.axR)/(G.axF-G.axR);return -s.susF*TF*t-s.susR*TR*(1-t);}
  function part(out,fn,xf,group){const a=[];fn(a);for(const f of a){if(xf)f.v=f.v.map(xf);f.group=group;out.push(f);}}
  function rectX(out,sx,x,y0,y1,z0,z1,mat,b=0){wallX(out,sx*x,y0,y1,z0,z1,mat,b,sx);}
  function pairedBox(out,sx,x0,x1,y0,y1,z0,z1,mat,b=0){boxAt(out,Math.min(sx*x0,sx*x1),Math.max(sx*x0,sx*x1),y0,y1,z0,z1,mat,b);}
  function ringY(out,y,outer,inner,mat,b=0){for(let i=0;i<outer.length;i++){let j=(i+1)%outer.length;quad(out,[...outer[j].slice(0,1),y,outer[j][1]],[outer[i][0],y,outer[i][1]],[inner[i][0],y,inner[i][1]],[inner[j][0],y,inner[j][1]],mat,b);}}
  function faceY(out,y,pts,mat,b=0){out.push(F(pts.map(p=>[p[0],y,p[1]]).reverse(),mat,b));}
  // A sampled arch panel and rolled wheel lip, rather than a solid fender block.
  function arch(out,sx,y0,y1,yc,xFn,topFn,r,zc,mat){
    const n=32;
    for(let i=0;i<n;i++){
      let a=y0+(y1-y0)*i/n,b=y0+(y1-y0)*(i+1)/n;
      const low=y=>Math.max(.69,Math.abs(y-yc)<r?zc+Math.sqrt(Math.max(0,r*r-(y-yc)**2)):.69);
      let z0=low(a),z1=low(b),ta=topFn(a),tb=topFn(b),xa=sx*xFn(a),xb=sx*xFn(b);
      let q=[[xa,a,z0],[xb,b,z1],[xb,b,tb],[xa,a,ta]];if(sx<0)q.reverse();out.push(F(q,mat,sx>0?.12:-.25));
    }
    for(let i=0;i<20;i++){
      const a=i*Math.PI/20,b=(i+1)*Math.PI/20;
      const p=(t,rr)=>{let y=yc+Math.cos(t)*rr;return[sx*(xFn(y)+.006),y,zc+Math.sin(t)*rr];};
      let q=[p(a,r),p(b,r),p(b,r+.034),p(a,r+.034)];if(sx<0)q.reverse();out.push(F(q,'paint',.35));
    }
  }
  function chassis(out,s){
    for(const sx of [-1,1]){
      pairedBox(out,sx,.46,.54,-3.35,3.10,.49,.64,'iron',-.4);
      pairedBox(out,sx,.67,.81,G.axR-.65,G.axR+.60,.48,.53,'iron',-.2);
      tube(out,[sx*.72,G.axR+.10,.53],[sx*.89,G.axR+.25,.88],.036,8,'galv',0);
    }
    for(const y of [-2.9,-1.2,.5,1.8,2.8])boxAt(out,-.5,.5,y-.055,y+.055,.50,.60,'iron',-.4);
    boxAt(out,-.90,-.47,-.9,.25,.40,.63,'iron',0);
    tube(out,[.77,-2.83,.36],[.83,-3.32,.33],.067,12,'chrome',.2);
    tube(out,[.83,-3.315,.33],[.83,-3.33,.33],.046,12,'shade',-.8);
    // Chamfered chrome bumper with dark lower intake and inset fog pockets.
    const O=[[-1.08,.60],[-.96,.52],[.96,.52],[1.08,.60],[1.08,.87],[.94,.96],[-.94,.96],[-1.08,.87]];
    faceY(out,3.43,O,'bright',.0);
    boxAt(out,-.98,.98,3.20,3.40,.88,.96,'bright',.2);
    boxAt(out,-.64,.64,3.432,3.44,.64,.80,'shade',-.7);
    for(const sx of [-1,1]){
      pairedBox(out,sx,.74,.99,3.434,3.446,.67,.83,'shade',-.5);
      pairedBox(out,sx,.79,.94,3.447,3.451,.705,.755,s.night?'led':'head',.3);
      tube(out,[sx*.43,3.445,.615],[sx*.43,3.452,.615],.065,10,'iron',-.3);
      pairedBox(out,sx,.86,1.05,3.24,3.40,.955,.976,'rubber',-.2);
    }
    boxAt(out,-.22,.22,3.445,3.454,.77,.90,'shade',-.3);
    wallY(out,3.456,-.17,.17,.795,.875,'plate',.1,1);
    boxAt(out,-1.085,1.085,-3.54,-3.34,.56,.82,'bright',-.15);
    for(const sx of [-1,1])pairedBox(out,sx,.29,1.02,-3.51,-3.37,.817,.838,'rubber',-.2);
    wallY(out,-3.545,-.19,.19,.61,.75,'plate',0,-1);
    if(s.hitch){boxAt(out,-.075,.075,-3.63,-3.40,.37,.49,'iron',-.2);tube(out,[0,-3.59,.49],[0,-3.59,.62],.035,10,'chrome',.2);}
  }
  function front(out,s){
    const start=out.length;
    // Lower wheel shoulders; eased width narrows into a swept nose corner.
    const fx=y=>1.065+.05*Math.exp(-(((y-G.axF)/.48)**2))-.13*Math.max(0,(y-2.83)/.39)**2;
    const top=y=>1.435+.025*Math.exp(-(((y-2.0)/.65)**2))-.07*Math.max(0,(y-2.83)/.39)**2;
    for(const sx of [-1,1]){
      arch(out,sx,1.74,3.22,G.axF,fx,top,.595,.455,'paint');
      // Four transverse strips form a rolled shoulder instead of a single flat ledge.
      for(let j=0;j<24;j++)for(let k=0;k<4;k++){
        const a=1.74+1.48*j/24,b=1.74+1.48*(j+1)/24;
        const P=(y,t)=>{const edge=fx(y),inner=.89-.045*Math.max(0,(y-2.85)/.37);
          return[sx*(inner+(edge-inner)*t),y,top(y)+.065*Math.cos(t*Math.PI/2)];};
        let q=[P(a,k/4),P(b,k/4),P(b,(k+1)/4),P(a,(k+1)/4)];if(sx>0)q.reverse();out.push(F(q,'paint',.18));
      }
      pairedBox(out,sx,fx(3.0)+.005,fx(3.0)+.014,2.96,3.045,1.21,1.26,'amber',.2);
      rectX(out,sx,fx(1.92)+.003,1.82,2.00,1.32,1.365,'chrome',.15);
    }
    // Rounded, lower grille surround; each corner uses five short curved segments.
    const rounded=(w,z0,z1,rx,rz)=>{
      const c=[[-w+rx,z0+rz,Math.PI],[w-rx,z0+rz,Math.PI*1.5],[w-rx,z1-rz,0],[-w+rx,z1-rz,Math.PI*.5]],p=[];
      for(const[x,z,a]of c)for(let i=0;i<=5;i++){const t=a+i*Math.PI/10;p.push([x+Math.cos(t)*rx,z+Math.sin(t)*rz]);}return p;};
    const O=rounded(.80,.965,1.455,.17,.105),I=rounded(.698,1.027,1.39,.12,.075);
    faceY(out,3.238,O,'shade',-.45);ringY(out,3.258,O,I,'bright',.28);
    for(let z=1.06;z<1.35;z+=.072)boxAt(out,-.65,.65,3.24,3.247,z,z+.018,'iron',.5);
    for(let x=-.58;x<.6;x+=.115)wallY(out,3.249,x,x+.018,1.07,1.36,'galv',-.9,1);
    for(const z of [1.08,1.32])boxAt(out,-.655,.655,3.263,3.275,z,z+.032,'bright',.1);
    boxAt(out,-.34,.34,3.278,3.284,1.15,1.29,'shade',-.6);
    // Slim LED signature around separated projector pockets.
    for(const sx of [-1,1]){
      pairedBox(out,sx,.80,1.065,3.208,3.255,1.17,1.42,'shade',-.45);
      for(const x of [.865,1.00]){
        pairedBox(out,sx,x-.047,x+.047,3.257,3.265,1.245,1.335,s.night?'led':'head',.4);
        pairedBox(out,sx,x-.036,x+.036,3.266,3.272,1.269,1.309,s.night?'led':'glass',.8);
      }
      pairedBox(out,sx,.81,1.062,3.27,3.276,1.369,1.405,'led',.5);
      pairedBox(out,sx,1.029,1.062,3.27,3.276,1.19,1.397,'led',.5);
      pairedBox(out,sx,.84,1.062,3.27,3.276,1.172,1.20,'amber',.2);
    }
    // Wrap the front face toward the fenders; apply the same sweep to lamp sockets.
    for(let i=start;i<out.length;i++)out[i].v=out[i].v.map(([x,y,z])=>[x,y>3.20?y-.19*(Math.abs(x)/1.12)**4:y,z]);
    // Real under-hood volumes.
    const engineStart=out.length;
    boxAt(out,-.85,.85,1.79,3.13,.79,1.02,'shade',-.65);
    for(const sx of [-1,1])pairedBox(out,sx,.70,.91,1.79,3.12,1.02,1.58,'iron',-.5);
    boxAt(out,-.43,.43,1.99,2.93,1.04,1.42,'iron',-.2);
    boxAt(out,-.28,.28,2.16,2.85,1.42,1.49,'cover',.0);
    for(let y=2.22;y<2.85;y+=.12)boxAt(out,-.27,.27,y,y+.035,1.489,1.503,'galv',-.35);
    boxAt(out,-.78,-.49,2.55,2.99,1.10,1.40,'rubber',-.1);
    boxAt(out,-.74,-.67,2.73,2.80,1.40,1.43,'red',.2);
    tube(out,[.40,2.15,1.35],[.63,2.80,1.42],.075,10,'rubber',-.1);
    for(let i=engineStart;i<out.length;i++)out[i].v=out[i].v.map(([x,y,z])=>[x,y,z>.95?.95+(z-.95)*.67:z]);
    quad(out,[-.91,1.78,1.50],[.91,1.78,1.50],[.96,1.73,1.62],[-.96,1.73,1.62],'paint',-.2);
    for(let i=start;i<out.length;i++)out[i].group='frontClip';
  }
  function lettering(out,text,x,y,z,size,mat,frontFacing){
    const glyph={R:['110','101','110','101','101'],A:['010','101','111','101','101'],M:['101','111','111','101','101'],H:['101','101','111','101','101'],D:['110','101','101','101','110']};
    for(let n=0;n<text.length;n++){const rows=glyph[text[n]];if(!rows)continue;rows.forEach((r,j)=>[...r].forEach((v,i)=>{if(v==='1')wallY(out,y,x+(n*4+i)*size,x+(n*4+i+1)*size,z+(4-j)*size,z+(5-j)*size,mat,.5,frontFacing?1:-1);}));}
  }
  function hood(out,s){part(out,T=>{
    // Lower, rounded hood crown; leaves the windshield base visibly above the cowl.
    const xs=[-.89,-.69,-.44,0,.44,.69,.89];
    const rows=[{y:1.78,z:1.50},{y:1.99,z:1.515},{y:2.35,z:1.49},{y:2.73,z:1.46},{y:3.02,z:1.43},{y:3.20,z:1.41}];
    const zAt=(row,i)=>row.z+([0,.027,.050,.060,.050,.027,0][i]);
    const hoodPoint=(i,row,under=0)=>{const x=xs[i]*(1-.05*Math.max(0,(row.y-2.85)/.35));return[x,row.y-.095*(Math.abs(x)/.89)**4*Math.max(0,(row.y-2.85)/.35),zAt(row,i)+under];};
    for(let j=0;j<rows.length-1;j++)for(let i=0;i<xs.length-1;i++){
      quad(T,hoodPoint(i,rows[j]),hoodPoint(i+1,rows[j]),hoodPoint(i+1,rows[j+1]),hoodPoint(i,rows[j+1]),i===1||i===4?'hoodAccent':'paint',.1);
      quad(T,hoodPoint(i,rows[j+1],-.025),hoodPoint(i+1,rows[j+1],-.025),hoodPoint(i+1,rows[j],-.025),hoodPoint(i,rows[j],-.025),'shade',-.9);
    }
    for(let i=0;i<xs.length-1;i++){const a=hoodPoint(i,rows[5]),b=hoodPoint(i+1,rows[5]);quad(T,[...a.slice(0,2),a[2]-.045],[...b.slice(0,2),b[2]-.045],b,a,'paint',-.1);}
  },p=>hingeX(p,1.78,1.50,s.hood*48*DEG),'hood');}
  const gx=z=>1.015-(z-1.49)*.26;
  function cab(out,s){
    for(const sx of [-1,1]){
      rectX(out,sx,1.00,-1.28,1.73,.65,.735,'paint',-.55);
      for(const [y0,y1]of [[-1.30,-1.12],[.27,.35],[1.60,1.74]]){
        rectX(out,sx,1.065,y0,y1,.735,1.49,'paint',sx>0?.1:-.25);
        let q=[[sx*gx(1.49),y0,1.49],[sx*gx(1.49),y1,1.49],[sx*gx(2.045),y1,2.045],[sx*gx(2.045),y0,2.045]];if(sx<0)q.reverse();out.push(F(q,y0===.27?'rubber':'paint',-.1));
      }
    }
    // Chamfered roof perimeter, broad crown and a raked windshield.
    const outline=[[-.80,-1.27],[.80,-1.27],[.875,-1.16],[.875,1.32],[.78,1.48],[-.78,1.48],[-.875,1.32],[-.875,-1.16]];
    const inner=outline.map(([x,y])=>[x*.91,y*.97]);
    slab(out,inner,2.15,'paint',.12);
    for(let i=0;i<8;i++){let j=(i+1)%8;quad(out,[...outline[i],2.035],[...outline[j],2.035],[...inner[j],2.15],[...inner[i],2.15],'paint',.06);}
    for(const sx of [-1,1])bar(out,[sx*.795,-1.11,2.147],[sx*.795,1.22,2.147],.012,'paint',-.6);
    const wb={y:1.73,z:1.62},wt={y:1.38,z:2.065};
    const wp=(x,t,off=0)=>[x,wb.y+(wt.y-wb.y)*t+off,wb.z+(wt.z-wb.z)*t+off];
    quad(out,wp(.96,0),wp(-.96,0),wp(-.84,1),wp(.84,1),'rubber',-.5);
    quad(out,wp(.865,.07,.005),wp(-.865,.07,.005),wp(-.775,.91,.005),wp(.775,.91,.005),'glass',-.05);
    quad(out,wp(.52,.1,.009),wp(.28,.1,.009),wp(-.17,.89,.009),wp(.06,.89,.009),'reflect',-.2);
    quad(out,wp(-.865,.1,.009),wp(-.79,.1,.009),wp(-.39,.88,.009),wp(-.47,.88,.009),'reflect',-.55);
    for(const sx of [-1,1])bar(out,wp(sx*.47,.10,.014),wp(sx*.47-.24,.27,.014),.015,'rubber',-.5);
    for(let i=-2;i<=2;i++){boxAt(out,i*.30-.06,i*.30+.06,1.18,1.31,2.143,2.175,'rubber',-.3);boxAt(out,i*.30-.044,i*.30+.044,1.215,1.313,2.171,2.19,'amber',.4);}
    wallY(out,-1.30,-1.045,1.045,.73,1.51,'paint',-.3,-1);
    wallY(out,-1.303,-.87,.87,1.49,2.045,'paint',-.25,-1);
    wallY(out,-1.312,-.77,.77,1.56,1.975,'rubber',-.4,-1);
    wallY(out,-1.316,-.73,.73,1.59,1.945,'glass',-.2,-1);
    for(const x of [-.255,.255])wallY(out,-1.32,x-.016,x+.016,1.58,1.95,'rubber',-.3,-1);
    wallY(out,-1.315,-.22,.22,2.048,2.095,'red',.5,-1);
    slab(out,[[-.96,-1.22],[.96,-1.22],[.96,1.64],[-.96,1.64]],.85,'shade',-.4);
    wallY(out,-1.24,-.96,.96,.85,1.96,'cloth',-.5,1);
  }
  function interior(out,s){
    boxAt(out,-.94,.94,1.32,1.63,1.11,1.52,'dash',-.25);
    boxAt(out,-.16,.16,1.292,1.32,1.17,1.48,'rubber',-.4);
    wallY(out,1.289,-.105,.105,1.22,1.43,'screen',.4,-1);
    boxAt(out,-.18,.18,.32,1.20,.96,1.21,'cloth',-.15);
    for(const y of [.73,.95])tube(out,[0,y,1.211],[0,y,1.22],.052,10,'shade',-.4);
    for(const sx of [-1,1]){
      pairedBox(out,sx,.28,.82,.40,.98,1.02,1.20,'cloth',-.1);
      pairedBox(out,sx,.30,.79,.28,.44,1.19,1.76,'cloth',-.2);
      pairedBox(out,sx,.39,.69,.30,.43,1.77,1.90,'cloth',-.05);
      pairedBox(out,sx,.32,.78,.43,.94,1.20,1.215,'seatInsert',0);
    }
    boxAt(out,-.84,.84,-1.04,-.43,1.02,1.20,'cloth',-.1);
    boxAt(out,-.84,.84,-1.13,-.98,1.20,1.73,'cloth',-.2);
    for(const x of [-.56,0,.56])boxAt(out,x-.12,x+.12,-1.1,-.97,1.75,1.87,'cloth',0);
    // Steering wheel ring and spokes, actual void at centre.
    const centre=[-.51,1.24,1.43];
    for(let i=0;i<14;i++){let a=i*2*Math.PI/14,b=(i+1)*2*Math.PI/14;bar(out,[centre[0]+Math.cos(a)*.17,centre[1],centre[2]+Math.sin(a)*.17],[centre[0]+Math.cos(b)*.17,centre[1],centre[2]+Math.sin(b)*.17],.020,'rubber',-.1);}
    for(const a of [0,Math.PI,Math.PI*1.5])bar(out,centre,[centre[0]+Math.cos(a)*.16,centre[1],centre[2]+Math.sin(a)*.16],.014,'galv',-.1);
  }
  function doors(out,s){
    for(const [id,sx,ys,frontDoor]of [['dFL',-1,G.doorF,true],['dFR',1,G.doorF,true],['dRL',-1,G.doorR,false],['dRR',1,G.doorR,false]]){
      const[y0,y1]=ys;
      slab(out,[[sx*.94,y0],[sx*1.045,y0],[sx*1.045,y1],[sx*.94,y1]],.77,'bright',-.1);
      part(out,T=>{
        // Four-station pressed skin, subtly inset rocker and shoulder highlight.
        const levels=[[.735,1.015],[.85,1.067],[1.22,1.075],[1.49,1.015]];
        for(let i=0;i<3;i++){let[z0,x0]=levels[i],[z1,x1]=levels[i+1];let q=[[sx*x0,y0,z0],[sx*x0,y1,z0],[sx*x1,y1,z1],[sx*x1,y0,z1]];if(sx<0)q.reverse();out.push(F(q,'paint',i===0?-.45:i===2?.22:-.03));}
        rectX(T,sx,1.077,y0+.08,y1-.08,.88,.915,'paint',.33);
        const gq=(a,b,mat,bias,off=0,ya=y0+.035,yb=y1-.035)=>{let q=[[sx*(gx(a)+off),ya,a],[sx*(gx(a)+off),yb,a],[sx*(gx(b)+off),yb,b],[sx*(gx(b)+off),ya,b]];if(sx<0)q.reverse();out.push(F(q,mat,bias));};
        gq(1.49,2.04,'paint',.0);
        gq(1.515,2.017,'rubber',-.25,.008);
        gq(1.55,1.983,'glass',-.2,.014,y0+.095,y1-.105);
        gq(1.925,1.95,'reflect',-.4,.017,y0+.11,y1-.12);
        gq(1.493,1.519,'bright',.0,.021);
        if(frontDoor)gq(1.55,1.98,'rubber',-.3,.019,y1-.285,y1-.265);
        pairedBox(T,sx,1.057,1.09,y0+.14,y0+.39,1.35,1.403,'shade',-.3);
        pairedBox(T,sx,1.091,1.103,y0+.17,y0+.375,1.373,1.415,'bright',.15);
        rectX(T,sx,.955,y0+.04,y1-.04,.80,1.49,'cloth',-.3);
        pairedBox(T,sx,.91,.955,y0+.22,y1-.12,1.11,1.18,'dash',-.1);
        rectX(T,-sx,-.913,y0+.23,y0+.42,.90,1.06,'shade',-.5);
        if(frontDoor&&s.mirrors){
          bar(T,[sx*1.005,y1-.13,1.62],[sx*1.30,y1-.18,1.75],.030,'rubber',-.1);
          bar(T,[sx*1.02,y1-.13,1.49],[sx*1.28,y1-.18,1.55],.023,'rubber',-.2);
          pairedBox(T,sx,1.265,1.415,y1-.32,y1-.08,1.50,1.91,'rubber',-.1);
          pairedBox(T,sx,1.27,1.414,y1-.28,y1-.09,1.82,1.91,'bright',.0);
          wallY(T,y1-.325,Math.min(sx*1.28,sx*1.40),Math.max(sx*1.28,sx*1.40),1.55,1.86,'mirror',.35,-1);
          rectX(T,sx,1.418,y1-.25,y1-.12,1.69,1.727,'amber',.2);
        }
      },p=>hingeZ(p,sx*1.015,y1,sx*s[id]*68*DEG),id);
    }
    if(s.steps)for(const sx of [-1,1]){
      pairedBox(out,sx,1.055,1.20,-1.11,1.48,.55,.605,'bright',.1);
      pairedBox(out,sx,1.07,1.19,-1.04,1.43,.603,.619,'rubber',-.1);
      for(const y of [-.93,.65])pairedBox(out,sx,1.07,1.19,y,y+.43,.62,.627,'stepGrip',.0);
    }
  }
  function bed(out,s){
    // Curved composite flare at each dual wheel: broad crest with swept ends.
    const fx=y=>1.065+.255*Math.sin(Math.PI*Math.max(0,Math.min(1,(y+3.33)/1.92)))**.8;
    for(const sx of [-1,1]){
      arch(out,sx,-3.33,-1.40,G.axR,fx,()=>1.38,.595,.455,'paint');
      for(let i=0;i<24;i++){let a=-3.33+1.93*i/24,b=-3.33+1.93*(i+1)/24;
        let q=[[sx*fx(a),a,1.38],[sx*fx(b),b,1.38],[sx*1.065,b,1.59],[sx*1.065,a,1.59]];if(sx<0)q.reverse();out.push(F(q,'paint',.12));}
      pairedBox(out,sx,.92,1.075,-3.34,-1.39,1.59,1.64,'rubber',.05);
      rectX(out,-sx,-.915,-3.30,-1.46,1.04,1.59,'bedliner',-.2);
      pairedBox(out,sx,.59,.915,G.axR-.58,G.axR+.58,1.04,1.34,'bedliner',.05);
      rectX(out,sx,fx(-1.65)+.005,-1.73,-1.63,1.17,1.23,'amber',.3);
      rectX(out,sx,fx(-3.07)+.005,-3.12,-3.02,1.13,1.19,'red',.3);
      for(const y of [-3.14,-1.56]){
        pairedBox(out,sx,.945,1.027,y-.055,y+.055,1.638,1.645,'shade',-.5);
        tube(out,[sx*.89,y,1.27],[sx*.89,y,1.32],.035,8,'galv',0);
      }
      wallY(out,-2.99,Math.min(sx*1.04,sx*1.28),Math.max(sx*1.04,sx*1.28),.14,.61,'rubber',-.5,-1);
    }
    boxAt(out,-1.06,1.06,-1.46,-1.39,1.04,1.59,'paint',.0);
    boxAt(out,-1.07,1.07,-1.46,-1.39,1.59,1.64,'rubber',0);
    slab(out,[[-.915,-3.29],[.915,-3.29],[.915,-1.46],[-.915,-1.46]],1.04,'bedliner',0,ribTex());
    wallY(out,-3.34,-1.06,1.06,.70,1.04,'paint',-.2,-1);
    for(const sx of [-1,1]){
      pairedBox(out,sx,.98,1.075,-3.367,-3.26,1.045,1.59,'rubber',-.2);
      pairedBox(out,sx,.991,1.064,-3.375,-3.365,1.07,1.565,'red',.1);
      pairedBox(out,sx,.997,1.058,-3.379,-3.373,1.24,1.31,'reverse',.2);
    }
    // Fuel door, cosmetic surface; separate explicit interaction anchor.
    rectX(out,-1,fx(-1.75)+.008,-1.87,-1.67,1.38,1.52,'paint',-.5);
  }
  function gate(out,s){part(out,T=>{
    boxAt(T,-.98,.98,-3.345,-3.285,1.055,1.59,'paint',-.1);
    boxAt(T,-.985,.985,-3.35,-3.28,1.59,1.64,'rubber',.05);
    wallY(T,-3.352,-.80,.80,1.15,1.38,'paint',-.38,-1);
    wallY(T,-3.355,-.78,.78,1.35,1.38,'paint',.25,-1);
    boxAt(T,-.20,.20,-3.36,-3.349,1.44,1.53,'rubber',-.4);
    wallY(T,-3.365,-.12,.12,1.475,1.505,'bright',.2,-1);
    boxAt(T,-.022,.022,-3.369,-3.364,1.44,1.475,'glass',-.5);
    wallY(T,-3.279,-.92,.92,1.09,1.575,'bedliner',-.2,1);
  },p=>hingeX(p,-3.285,1.055,s.gate*92*DEG),'gate');}
  function wheel(out,xc,yc,sx,roll,hub,steerAngle,group){part(out,T=>{
    const r=G.wheelR,w=G.tireW,ph=roll*Math.PI*2;
    tube(T,[xc-w/2,yc,r],[xc+w/2,yc,r],r,20,'rubber',-.1,true,treadTex(roll*2*Math.PI*r));
    const xf=xc+sx*(w/2+.008);
    tube(T,[xc+sx*(w/2-.013),yc,r],[xf,yc,r],r*.84,20,'sidewall',.0);
    if(!hub)return;
    tube(T,[xf,yc,r],[xf+sx*.012,yc,r],r*.65,16,'chrome',.4);
    tube(T,[xf+sx*.013,yc,r],[xf+sx*.019,yc,r],r*.54,16,'alloy',.0);
    // Four large ports between the eight hub fasteners.
    for(let i=0;i<4;i++){
      const a=ph+Math.PI/8+i*Math.PI/2;
      const py=yc+Math.cos(a)*.203,pz=r+Math.sin(a)*.203;
      tube(T,[xf+sx*.020,py,pz],[xf+sx*.024,py,pz],.070,8,'shade',-.6);
    }
    for(let i=0;i<8;i++){
      const a=ph+i*Math.PI/4,py=yc+Math.cos(a)*.118,pz=r+Math.sin(a)*.118;
      tube(T,[xf+sx*.020,py,pz],[xf+sx*.038,py,pz],.022,6,'chrome',.4);
    }
    tube(T,[xf+sx*.025,yc,r],[xf+sx*.065,yc,r],.085,12,'chrome',.3);
    const py=yc+Math.cos(ph+.3)*.335,pz=r+Math.sin(ph+.3)*.335;
    tube(T,[xf+sx*.001,py,pz],[xf+sx*.012,py,pz],.015,5,'galv',-.3);
  },p=>hingeZ(p,xc,yc,steerAngle),group);}
  function build(s){
    const body=[],rolling=[];
    chassis(body,s);front(body,s);hood(body,s);cab(body,s);interior(body,s);doors(body,s);bed(body,s);gate(body,s);
    for(const f of body){f.group=f.group||'body';f.v=f.v.map(p=>[p[0],p[1],p[2]+bodyOffset(p[1],s)]);}
    tube(rolling,[-.96,G.axF,G.wheelR],[.96,G.axF,G.wheelR],.065,10,'iron',-.2);
    tube(rolling,[-1.13,G.axR,G.wheelR],[1.13,G.axR,G.wheelR],.075,10,'iron',-.2);
    tube(rolling,[-.15,G.axR,G.wheelR],[.15,G.axR,G.wheelR],.18,12,'iron',-.2);
    for(const sx of [-1,1]){
      const id=sx<0?'L':'R';
      wheel(rolling,sx*G.frontWX,G.axF,sx,s.roll+s['wF'+id],true,s.steer*28*DEG,'wheelF'+id);
      wheel(rolling,sx*G.rearWXin,G.axR,sx,s.roll+s['wR'+id],false,0,'wheelR'+id+'_inner');
      wheel(rolling,sx*G.rearWXout,G.axR,sx,s.roll+s['wR'+id],true,0,'wheelR'+id+'_outer');
    }
    for(const f of rolling)f.group=f.group||'axles';
    /* JOB 3 — ramp fold, applied inside build() so the game bakes exactly what the sheets show.
       27 baked ramps -> 16. Folds only: no face added, no material name added or renamed, no
       geometry touched. Every folded name stays declared in makeMats; unused ramps are free.
       plate/reverse -> badge, cover -> iron, alloy -> galv, dash/stepGrip/sidewall -> rubber:
         identical ramp expressions (sidewall also drops its 0.05 polish).
       seatInsert -> cloth, reflect -> glass, mirror -> glass: each a .slice() of its target.
       screen -> bedliner: one face, the dash screen. */
    const FOLD={plate:'badge',reverse:'badge',cover:'iron',alloy:'galv',dash:'rubber',stepGrip:'rubber',
      sidewall:'rubber',seatInsert:'cloth',reflect:'glass',mirror:'glass',screen:'bedliner'};
    const out=body.concat(rolling);
    for(const f of out){const t=FOLD[f.mat];if(t)f.mat=t;}
    return out;
  }
  function makeMats(s){
    const cool=r=>s.night?r.map(c=>mix(c,'#101d31',.37)):r;
    const paintRamp=BODY[s.paint];
    const metal=CHROME.map(c=>mix(c,'#555f68',s.weather*.1));
    return {paint:{ramp:cool(paintRamp.map(c=>mix(c,'#665e50',s.weather*.12))),polish:.30},
      hoodAccent:{ramp:cool(paintRamp.map(c=>mix(c,'#202d39',.10))),polish:.25},
      bright:{ramp:cool(s.trim==='black'?IRON:metal)},chrome:{ramp:cool(metal)},badge:{ramp:cool(TRIM)},
      iron:{ramp:cool(IRON)},galv:{ramp:cool(GALV)},rubber:{ramp:cool(RUBBER)},sidewall:{ramp:cool(RUBBER),polish:.05},
      alloy:{ramp:cool(GALV)},shade:{ramp:cool(SHADE)},glass:{ramp:s.night?GLASSN:GLASSD},
      reflect:{ramp:s.night?GLASSN.slice(1):GLASSD.slice(1)},mirror:{ramp:GLASSD.slice(2)},
      cloth:{ramp:cool(CLOTH)},seatInsert:{ramp:cool(CLOTH.slice(1))},dash:{ramp:cool(RUBBER)},
      bedliner:{ramp:cool(['#14191e','#1c232a','#263039','#323e47','#415059','#53636a'])},
      cover:{ramp:cool(IRON)},plate:{ramp:cool(TRIM)},stepGrip:{ramp:cool(RUBBER)},
      screen:{ramp:s.night?['#244961','#396d86','#55949f','#93cfca']:['#122331','#183541','#295165','#3a6d79']},
      head:{ramp:cool(GLASSD.slice(1))},led:{ramp:s.night?['#b9d9ec','#e0f1f4','#f4fbfa','#ffffff']:['#859ba4','#aec1c6','#d7e4e3','#edf1eb']},
      amber:{ramp:s.night?['#a26312','#d89932','#efbd5c','#ffe7a3']:LENSA},
      red:{ramp:s.brake?['#aa2116','#d03920','#f16436','#ff9b65']:s.night?LENSR.slice(2):LENSR},
      reverse:{ramp:cool(TRIM)}};
  }

  // ---- rasteriser (fleet recipe, verbatim) ----
  function paint(faces, B, MATS, s){
    const N=W*H, zbuf=new Float32Array(N).fill(Infinity), dep=new Float32Array(N);
    const rbuf=new Array(N).fill(null), ibuf=new Int16Array(N), nbuf=new Array(N).fill(null);
    for(const f of faces){
      const rv=f.v.map(([x,y,z])=>projVert(x,y,z,B));
      let n=normal(rv[0],rv[1],rv[2]); let sh=shadeOf(n, B.se, B.ce);
      if(sh<0 && f.b<=-0.8) sh=shadeOf([-n[0],-n[1],-n[2]], B.se, B.ce)*0.9;
      const M=MATS[f.mat]||MATS.paint, ramp=M.ramp, tex=f.tex, uv=f.uv, flat=f.flat;
      const shIdx=(nn,sh0)=>{ let v=sh0*GAIN+BIAS+f.b;
        if(M.polish) v += M.polish*(1.55*nn[2] + 0.50*Math.max(0,1-Math.abs(nn[2])/0.30)*Math.max(0,Math.min(1,sh0*2)));
        return v; };
      let fidx=shIdx(n,sh);
      for(let t=1;t+1<rv.length;t++) fillTri(rv[0],rv[t],rv[t+1],0,t,t+1);
      function fillTri(a,b,c,ia,ib,ic){
        const minX=Math.max(0,Math.floor(Math.min(a.sx,b.sx,c.sx))), maxX=Math.min(W-1,Math.ceil(Math.max(a.sx,b.sx,c.sx)));
        const minY=Math.max(0,Math.floor(Math.min(a.sy,b.sy,c.sy))), maxY=Math.min(H-1,Math.ceil(Math.max(a.sy,b.sy,c.sy)));
        const area=(b.sx-a.sx)*(c.sy-a.sy)-(c.sx-a.sx)*(b.sy-a.sy); if(Math.abs(area)<1e-6) return;
        const ua=uv?uv[ia]:null, ub=uv?uv[ib]:null, uc=uv?uv[ic]:null;
        for(let y=minY;y<=maxY;y++) for(let x=minX;x<=maxX;x++){ const px=x+0.5, py=y+0.5;
          const w0=((b.sx-px)*(c.sy-py)-(c.sx-px)*(b.sy-py))/area, w1=((c.sx-px)*(a.sy-py)-(a.sx-px)*(c.sy-py))/area, w2=1-w0-w1;
          if(w0<-0.001||w1<-0.001||w2<-0.001) continue;
          const d=w0*a.d+w1*b.d+w2*c.d, deff=d-f.db, i=y*W+x;
          if(deff<zbuf[i]){ zbuf[i]=deff; dep[i]=d; nbuf[i]=f.mat;
            let fi=fidx;
            if(tex&&uv){ const uu=w0*ua[0]+w1*ub[0]+w2*uc[0], vv=w0*ua[1]+w1*ub[1]+w2*uc[1]; fi+=tex(uu,vv); }
            let idx; if(flat){ idx=Math.round(fi); } else { const base=Math.floor(fi); idx=base+((fi-base)>BAYER[x&3][y&3]?1:0); }
            idx=Math.max(0,Math.min(ramp.length-1,idx)); rbuf[i]=ramp; ibuf[i]=idx; } }
      }
    }
    return { rbuf, ibuf, nbuf, dep };
  }
  function post(bufs, s){
    const { rbuf, ibuf, nbuf, dep }=bufs, N=W*H, out=new Array(N).fill(null);
    for(let i=0;i<N;i++){ if(rbuf[i]) out[i]=rbuf[i][ibuf[i]]; }
    for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x; if(!rbuf[i]) continue;
      for(const [dx,dy] of [[1,0],[0,1]]){ const nx=x+dx,ny=y+dy; if(nx>=W||ny>=H) continue; const j=ny*W+nx; if(!rbuf[j]) continue;
        if(Math.abs(dep[i]-dep[j])>EDGE){ const far=dep[i]>dep[j]?i:j; out[far]=rbuf[far][Math.max(0,ibuf[far]-2)]; } } }
    if(s.weather>0.02){ const rnd=mulberry32(9021);
      for(let i=0;i<N;i++){ const m=nbuf[i]; if(!m||!rbuf[i]) continue;
        if((m==='paint'||m==='galv'||m==='iron'||m==='rubber') && rnd()<s.weather*(m==='paint'?.012:.032))
          out[i]=rbuf[i][Math.max(0,ibuf[i]-1)]; } }
    if(s.night){ for(let y=1;y<H-1;y++) for(let x=1;x<W-1;x++){ const i=y*W+x;
      if(nbuf[i]!=='led' && nbuf[i]!=='amber' && nbuf[i]!=='red') continue;
      for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const j=(y+dy)*W+(x+dx);
        if(out[j] && nbuf[j]!=='led' && nbuf[j]!=='amber' && nbuf[j]!=='red') out[j]=mix(out[j],nbuf[i]==='red'?'#e44a29':nbuf[i]==='amber'?'#efb951':'#d6eaf2',.20); } } }
    for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x; if(!out[i]) continue; let n=0;
      for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const nx=x+dx,ny=y+dy; if(nx>=0&&nx<W&&ny>=0&&ny<H&&out[ny*W+nx]) n++; }
      if(n===0){ out[i]=null; rbuf[i]=null; } }
    if(s.outline){ for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x; if(out[i]) continue; let touch=false;
      for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const nx=x+dx,ny=y+dy; if(nx>=0&&nx<W&&ny>=0&&ny<H&&rbuf[ny*W+nx]){ touch=true; break; } }
      if(touch) out[i]=KEY; } }
    return out;
  }
  function toRGBA(cols){ const rgba=new Uint8ClampedArray(W*H*4);
    for(let i=0;i<W*H;i++){ const c=cols[i]; if(!c){ rgba[i*4+3]=0; continue; }
      const [r,g,b]=hex2rgb(c); rgba[i*4]=r;rgba[i*4+1]=g;rgba[i*4+2]=b;rgba[i*4+3]=255; }
    return rgba;
  }

  function render(dir=3,opts={}){
    if(typeof dir!=='number'||!Number.isFinite(dir))throw new TypeError('facing must be finite');
    if(opts.elev!=null&&(!Number.isFinite(opts.elev)||opts.elev<10||opts.elev>80))throw new RangeError('elevation must be 10..80 degrees');
    const s=resolve(opts),B=camBasis({dir,elev:opts.elev});return toRGBA(post(paint(build(s),B,makeMats(s),s),s));
  }
  function frames(dir,n=8,opts={},cue='doors'){
    if(!Number.isInteger(n)||n<2||n>240)throw new RangeError('frame count must be 2..240');
    if(!Object.hasOwn(CUES,cue))throw new Error('unknown cue '+cue);
    return Array.from({length:n},(_,i)=>render(dir,{...opts,...CUES[cue](i/(['roll','bounce','steer'].includes(cue)?n:n-1))}));
  }
  function project(dir,p,elev=40){const q=projVert(...p,camBasis({dir,elev}));return{x:q.sx,y:q.sy};}
  function anchorPoints(opts={}){
    const s=resolve(opts);
    const points={hitch:[0,-3.59,.59],bed:[0,-2.39,1.04],driverSeat:[-.55,.70,1.20],passengerSeat:[.55,.70,1.20],
      rearSeatL:[-.56,-.72,1.20],rearSeatC:[0,-.72,1.20],rearSeatR:[.56,-.72,1.20],
      fuel:[-1.21,-1.77,1.45],exhaust:[.83,-3.33,.33],headlightL:[-.94,3.27-.19*(.94/1.12)**4,1.29],headlightR:[.94,3.27-.19*(.94/1.12)**4,1.29],
      tailLightL:[-1.03,-3.375,1.37],tailLightR:[1.03,-3.375,1.37]};
    points.hoodLatch=hingeX([0,3.20,1.47],1.78,1.50,s.hood*48*DEG);
    points.gate=hingeX([0,-3.36,1.485],-3.285,1.055,s.gate*92*DEG);
    for(const [id,sx,y]of [['FL',-1,G.doorF],['FR',1,G.doorF],['RL',-1,G.doorR],['RR',1,G.doorR]])points['door'+id]=hingeZ([sx*1.10,y[0]+.27,1.39],sx*1.015,y[1],sx*s['d'+id]*68*DEG);
    for(const p of Object.values(points))p[2]+=bodyOffset(p[1],s);
    for(const sx of [-1,1]){const id=sx<0?'L':'R';points['wheelF'+id]=[sx*G.frontWX,G.axF,G.wheelR];points['wheelR'+id]=[sx*G.rearWXout,G.axR,G.wheelR];}
    return points;
  }
  function anchors(dir,opts={}){return Object.fromEntries(Object.entries(anchorPoints(opts)).map(([k,m])=>[k,{...project(dir,m,opts.elev),m}]));}
  function mesh(opts={}){const s=resolve(opts);return {units:'metres',axes:{x:'passenger/right',y:'forward',z:'up'},
    faces:build(s).map(f=>({vertices:f.v,material:f.mat,group:f.group})),materials:Object.fromEntries(Object.entries(makeMats(s)).map(([k,v])=>[k,v.ramp])),pose:s};}
  function obj(opts={}){
    const m=mesh(opts);let lines=['# Modern 3500 - authored procedural mesh','mtllib modern3500.mtl'],idx=1,group='';
    for(const f of m.faces){if(f.group!==group){group=f.group;lines.push('g '+group);}lines.push('usemtl '+f.material);
      for(const v of f.vertices)lines.push('v '+v.map(n=>n.toFixed(6)).join(' '));
      for(let i=1;i<f.vertices.length-1;i++)lines.push('f '+[idx,idx+i,idx+i+1].join(' '));idx+=f.vertices.length;
    }
    const mtl=Object.entries(m.materials).map(([k,r])=>{let rgb=hex2rgb(r[Math.floor(r.length/2)]).map(v=>(v/255).toFixed(5));return'newmtl '+k+'\nKd '+rgb.join(' ')+'\nKa 0.15 0.15 0.15\nd 1\n';}).join('\n');
    return{obj:lines.join('\n')+'\n',mtl};
  }
  root.ModernTruck3500={W,H,PX,DIRS:8,pivot:{x:cx,y:groundY},defaultElev:40,order:['N','NE','E','SE','S','SW','W','NW'],
    BODY,PRESETS,CUES,G,travel:{F:TF,R:TR},version:'1.1.0-aero-art-candidate',list:()=>['modern3500'],dims,resolve,render,frames,project,
    anchors,anchorPoints,bodyOffset:(y,o={})=>bodyOffset(y,resolve(o)),mesh,obj,KEY,GAIN,BIAS,LN,build};
})(typeof globalThis!=='undefined'?globalThis:window);
