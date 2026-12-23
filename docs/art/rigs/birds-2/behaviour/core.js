'use strict';
/* BIRD BEHAVIOUR: the shared arithmetic. Plain Node, no clock, no memory, no chance: everything here is a function of what it is
   given, so any moment can be asked in any order. All times are GAME SECONDS (a day 1800, an hour 75, a season 28 days).
   Only + - x / min max floor and smoothstep. Lengths use hyp() below (Newton steps, no library root). Sine and cosine come in
   one place, wheel(), for the paths of birds on the wing. Every number a bird can be tuned by is in behaviour/data/. */
const DAY=1800, HOUR=75, SEASON_DAYS=28, YEAR_DAYS=112, GRID=10, NARROW=0.01, TICK=0.25;
const clamp01=(x)=>x<0?0:x>1?1:x, lerp=(a,b,t)=>a+(b-a)*t, smooth=(x)=>{ const t=clamp01(x); return t*t*(3-2*t); };
const mod=(a,n)=>a-Math.floor(a/n)*n;
/* the length of (dx, dy) with + - x / only: four Newton steps from a close start, the same in every language */
function hyp(dx,dy){ const p=dx<0?-dx:dx, q=dy<0?-dy:dy, a=Math.max(p,q), b=Math.min(p,q); if (a===0) return 0; const r=b/a, s=1+r*r; let y=1+0.4142135623730951*r*r; for (let i=0;i<4;i++) y=(y+s/y)*0.5; return a*y; }
/* eight headings, clockwise from north, by comparing: no arc tangent. 0.41421356237309503 = tan 22.5 deg */
function dirOf(dx,dy){ const ax=dx<0?-dx:dx, ay=dy<0?-dy:dy, k=0.41421356237309503; if (ax===0&&ay===0) return 4; if (ax<=ay*k) return dy>0?0:4; if (ay<=ax*k) return dx>0?2:6; return dx>0?(dy>0?1:3):(dy>0?7:5); }
const DIR=[[0,1],[0.7071067811865476,0.7071067811865476],[1,0],[0.7071067811865476,-0.7071067811865476],[0,-1],[-0.7071067811865476,-0.7071067811865476],[-1,0],[-0.7071067811865476,0.7071067811865476]];

/* ---- hashes: GullSchedule.cs (FNV-1a, finished by mulberry32), with the SPECIES folded in after the place ---- */
const FNV=2166136261, PRIME=16777619;
function id(s){ let h=FNV>>>0; for (let i=0;i<s.length;i++){ h=(h^s.charCodeAt(i))>>>0; h=Math.imul(h,PRIME)>>>0; } return h; }
function mix(h,v){ v=v>>>0; for (let i=0;i<4;i++){ h=(h^((v>>>(i*8))&255))>>>0; h=Math.imul(h,PRIME)>>>0; } return h; }
function mulberry(a){ a=(a+0x6D2B79F5)>>>0; let t=Math.imul(a^(a>>>15),1|a); t=((t+Math.imul(t^(t>>>7),61|t))^t)>>>0; return ((t^(t>>>14))>>>0)/4294967296; }
const unit=(seed,place,species,a,b,tag)=>mulberry(mix(mix(mix(mix(mix(mix(FNV>>>0,seed),place),species),a),b),tag));
const TAG={ jitter:1, arrive:2, spotU:3, spotV:4, phase:5, count:6, spell:7, travelR:8, travelA:9, rest:10, perch:11, idle:12, dir:13, catch:14, hunt:15, territory:16, alt:17, wheel:18, lag:19, lead:20, dress:21 };

/* ---- the calendar ---- */
const hourOf=(t)=>mod(t,DAY)/HOUR, dayOf=(t)=>Math.floor(t/DAY), birdDay=(t)=>Math.floor((t-3*HOUR)/DAY);   // a bird's day turns at 03:00, when nothing moves
const seasonOf=(t)=>Math.floor(mod(dayOf(t),YEAR_DAYS)/SEASON_DAYS), progressOf=(t)=>mod(dayOf(t),SEASON_DAYS)/SEASON_DAYS;
/* straight lines through (hour, value) points; the first and last value hold outside */
function curve(pts,x){ if (x<=pts[0][0]) return pts[0][1]; for (let i=1;i<pts.length;i++) if (x<=pts[i][0]){ const a=pts[i-1],b=pts[i]; return b[0]===a[0]?b[1]:lerp(a[1],b[1],(x-a[0])/(b[0]-a[0])); } return pts[pts.length-1][1]; }

/* ---- who is here: the gulls' way. A slot is filled while the expected number is above its threshold. ---- */
const frozen=(place,world,t)=>!!place.freezes&&world.ice(t)>0;
function expected(ctx,t){ const { sp, place, entry, world, seed, ph, sh }=ctx, d=sp.presence; if (frozen(place,world,t)) return 0;
  if (sp.territorial&&!owns(ctx,t)) return 0;
  const s=seasonOf(t), day=birdDay(t), w=d.season[s], sw=Array.isArray(w)?curve(w,progressOf(t)):w, ew=(entry.seasons||[1,1,1,1])[s]; if (!(sw*ew>0)) return 0;
  const j=1+d.day_jitter*(2*unit(seed,ph,sh,day,0,TAG.jitter)-1), storm=Math.max(world.storm(t),world.storm(t+d.gale_tell_h*HOUR)), keep=place.sheltered?d.shelter_keep:0;
  const wind=storm<=d.storm[0]?1:storm>=d.storm[1]?keep:lerp(1,keep,(storm-d.storm[0])/(d.storm[1]-d.storm[0])), fog=lerp(1,d.fog_keep,clamp01(world.fog(t)));
  let tide=1; if (entry.tide){ const h=world.tide(t); tide=lerp(entry.tide.high_keep,1,smooth((entry.tide.below-h)/entry.tide.ramp)); }
  return Math.min(entry.cap, entry.typical*j*sw*ew*curve(d.day,hourOf(t))*wind*fog*tide); }
/* one bird to a territory: which of its places it uses is drawn afresh each day, among the places open to it that day */
function owns(ctx,t){ const { place, sp, seed, sh, world, region }=ctx, all=region.places.filter(p=>p.birds[sp.key]&&p.territory===place.territory&&!frozen(p,world,t)&&(p.birds[sp.key].seasons||[1,1,1,1])[seasonOf(t)]>0);
  if (all.length<2) return true; const n=Math.min(all.length-1,Math.floor(unit(seed,id(place.territory),sh,birdDay(t),0,TAG.territory)*all.length)); return all[n]===place; }
const isHere=(ctx,t)=>expected(ctx,t)>ctx.slot+unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,birdDay(t),TAG.arrive);
/* the last moment within `back` seconds at which f changed, or null: a fixed 10 s grid, then halved down to 0.01 s */
function lastChange(f,t,back){ const now=f(t); let hi=t, g=Math.floor(t/GRID)*GRID; if (g===t) g-=GRID; const end=t-back; for (;; g-=GRID){ if (f(g)!==now) break; hi=g; if (g<=end) return null; } let lo=g; while (hi-lo>NARROW){ const m=(lo+hi)*0.5; if (f(m)===now) hi=m; else lo=m; } return { at:hi, now }; }

/* ---- the ground of a place ---- */
/* a shore: from -> to is its line, out the way to the sea, knots [metres from the line (+ inland), height]. Where is the bed at h? */
function shoreAt(place,u,d){ const s=place.shore; return [lerp(s.from[0],s.to[0],u)-s.out[0]*d, lerp(s.from[1],s.to[1],u)-s.out[1]*d]; }
function bedAt(place,d){ return curve(place.shore.rising, d); }
function lineAt(place,h){ const k=place.shore.rising; if (h<=k[0][1]) return k[0][0]; for (let i=1;i<k.length;i++) if (h<=k[i][1]){ const a=k[i-1],b=k[i]; return b[1]===a[1]?b[0]:lerp(a[0],b[0],(h-a[1])/(b[1]-a[1])); } return k[k.length-1][0]; }

/* ---- clips ---- */
function frameOf(sp,state,s){ const c=sp.states[state]; const f=Math.floor(Math.max(0,s)*1000/c.ms); return c.loop?mod(f,c.frames):Math.min(f,c.frames-1); }
const clipLen=(sp,state)=>sp.states[state].frames*sp.states[state].ms/1000;
const still=(state,s,x,y,dir,o)=>Object.assign({ state, s, x, y, z:0, dir, hidden:false },o||{});

/* ---- a flight from a to b that starts at 0: up, along, down, calm speeds. Returns the moment s, or null when it is over ---- */
/* the pictures of a take-off already carry the bird up inside the cell (baked_z, metres, one a frame): the flight goes on from there, and comes down to where the landing's first picture has it */
const rose=(sp,st)=>{ const z=sp.states[st].baked_z; return Math.max(0,z[z.length-1]-sp.states.fly.baked_z[0]); }, reach=(sp,st)=>Math.max(0,sp.states[st].baked_z[0]-sp.states.fly.baked_z[0]);
function flightLen(sp,a,b,from,to){ const F=sp.flight, d=hyp(b[0]-a[0],b[1]-a[1]), up=clipLen(sp,from)*(from==='patter'?3:1), dn=clipLen(sp,to); return { d, up, dn, air:Math.max(1.2,d/F.cruise), total:up+Math.max(1.2,d/F.cruise)+dn }; }
function flight(sp,a,b,s,from,to,alt){ const L=flightLen(sp,a,b,from,to); if (s<0||s>=L.total) return null; const dx=b[0]-a[0], dy=b[1]-a[1], dir=dirOf(dx,dy), F=sp.flight, k=L.d>0?1/L.d:0;
  // the lift-off and the landing take the ground their clips' speed gives; the rest is flown evenly between
  const r0=Math.min(L.d*0.25, F.lift*L.up*0.5), r1=Math.min(L.d*0.25, sp.states[to].travel||0.6);
  if (s<L.up){ const u=s/L.up; return still(from,s,a[0]+dx*k*r0*u*u,a[1]+dy*k*r0*u*u,dir,{ surface:from==='patter'?'water':sp.states[from].surface, wing:true }); }
  if (s>=L.total-L.dn){ const u=s-(L.total-L.dn), q=1-u/L.dn, e=q*q; return still(to,u,b[0]-dx*k*r1*e,b[1]-dy*k*r1*e,dir,{ surface:sp.states[to].surface, wing:u<L.dn*0.6 }); }
  const q=(s-L.up)/L.air, z=Math.min(alt, Math.min(rose(sp,from)+(s-L.up)*F.climb, reach(sp,to)+(L.total-L.dn-s)*F.sink)), g=r0+(L.d-r0-r1)*q, gl=q>0.72&&L.air>3; return still(gl?'glide':'fly',s-L.up,a[0]+dx*k*g,a[1]+dy*k*g,dir,{ z, surface:'air', wing:true }); }
/* round and round a point: the only sine and cosine in the schedule */
function wheel(cx,cy,r,squash,period,phase,s){ const a=6.283185307179586*(s/period+phase), c=Math.cos(a), q=Math.sin(a); return { x:cx+r*c, y:cy+r*squash*q, hx:-q, hy:squash*c }; }

/* ---- small idle turns: every `every` seconds a new choice from a weighted list, the same for ever ---- */
function idle(ctx,t,list,every,key){ const n=Math.floor(t/every), u=unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.idle+100*key); let k=0; for (const [st,w] of list){ k+=w; if (u<k){ const c=ctx.sp.states[st], s=t-n*every, len=c.frames*c.ms/1000; return !c.loop&&s>=len ? { state:list[0][0], s:s-len } : { state:st, s }; } } return { state:list[0][0], s:t-n*every }; }
/* a hashed number between two bounds */
const pick=(ctx,range,a,b,tag)=>lerp(range[0],range[1],unit(ctx.seed,ctx.ph,ctx.sh,a,b,tag));

const HABITS={};
/* ---- SCHEDULE ------------------------------------------------------------------------------------------------------------ */
function context(seed,region,place,species,slot,world){ return { seed:seed|0, region, place, sp:species, slot:slot|0, world, entry:place.birds[species.key], ph:id(place.id), sh:id(species.id) }; }
/* Is this bird here now, where, and in which state and frame?  -> { here, state, frame, x, y, z, dir, hidden, surface } */
function schedule(seed,region,place,species,slot,t,world){
  const ctx=context(seed,region,place,species,slot,world), none={ here:false,state:null,frame:0,x:0,y:0,z:0,dir:0,hidden:true,surface:null };
  if (!ctx.entry||slot>=ctx.entry.cap) return none;
  const H=HABITS[species.habit], dress=(st)=>{ const H=species.hen; return H&&unit(ctx.seed,ctx.ph,ctx.sh,slot,0,TAG.dress)<H.share ? (H.states[st]||st) : st; }, out=(m)=>{ const st=dress(m.state); return { here:true, state:st, frame:frameOf(species,st,m.s), x:m.x, y:m.y, z:m.z, dir:m.dir, hidden:!!m.hidden, surface:m.surface||species.states[st].surface }; };
  const here=isHere(ctx,t), ch=lastChange(q=>isHere(ctx,q),t,30);
  if (!here){ if (!ch) return none; // on its way out: up and off along the place's own way, seen until it is out of sight
    const m=H(ctx,ch.at); if (m.hidden) return none; const A=[m.x,m.y], w=place.away, B=[A[0]+w[0]*species.flight.out_m,A[1]+w[1]*species.flight.out_m], s=t-ch.at;
    if (m.wing||m.z>1){ const k=s*species.flight.cruise; if (k>species.flight.out_m) return none; return out(still('fly',s,A[0]+w[0]*k,A[1]+w[1]*k,dirOf(w[0],w[1]),{ z:m.z+Math.min(s*species.flight.climb,species.flight.alt[1]), surface:'air' })); }
    const wet=m.surface==='water', f=flight(species,A,B,s,wet?species.lift_water:'takeoff',wet?species.land_water:'land',species.flight.alt[1]); if (!f||f.state==='land'||f.state==='splash'||f.state==='glide') return none; return out(f); }
  if (ch){ // just come: in from where it left to
    const s=t-ch.at, F=species.flight, T=F.out_m/F.cruise, m0=H(ctx,ch.at+T+1.5), w=place.away, wet=m0.surface==='water', to=wet?species.land_water:'land';
    if (m0.hidden){ if (s<T+1.5) return none; } else { const B=[m0.x,m0.y], A=[B[0]+w[0]*F.out_m,B[1]+w[1]*F.out_m], dn=m0.wing?0:clipLen(species,to), a=T+1.5-dn;
      if (s<a){ const q=s/a; return out(still(q>0.75?'glide':'fly',s,lerp(A[0],B[0],q),lerp(A[1],B[1],q),dirOf(-w[0],-w[1]),{ z:Math.min(F.alt[1],m0.z+(m0.wing?0:reach(species,to))+(a-s)*F.sink), surface:'air' })); }
      if (s<T+1.5) return out(still(m0.wing?m0.state:to,s-a,B[0],B[1],m0.wing?m0.dir:dirOf(-w[0],-w[1]),{ z:m0.z, surface:m0.surface })); } }
  return out(H(ctx,t)); }

/* ---- REACT: the only live part --------------------------------------------------------------------------------------------- */
/* mode: calm > alert > crouch > away > back. `state` keeps its own tuning (k) and clocks; nothing in it is saved.
   distance        metres to the person (to the tree's foot for an eagle)
   closingSpeed    his speed towards the bird, the mean over the last 2 seconds (closing() below)
   wind            -1..1: +1 the wind blows full from him to the bird, -1 full the other way (windAlong() below) */
const begin=(species)=>({ k:species.react, mode:'calm', s:0, still:0, calm:0, hasty:false, water:false });
const windScale=(w)=>w>=0?lerp(1,1.5,Math.min(1,w)):lerp(1,0.7,Math.min(1,-w));
function react(state,distance,closingSpeed,wind,dt){ if (!(dt>0)) return state; const k=state.k, n=Object.assign({},state,{ s:state.s+dt }), W=windScale(wind), slow=closingSpeed<=k.slow_ms, fast=closingSpeed>k.fast_ms;
  const warn=(slow?k.careful_m:k.hasty_m)*W+k.alert_margin_m*W, go=(fast?k.hasty_m:k.careful_m)*W, near=distance<warn;
  n.still = closingSpeed<=k.still_ms ? state.still+dt : 0; n.calm = distance<(k.hasty_m+k.alert_margin_m)*W ? 0 : state.calm+dt;
  const to=(m)=>{ n.mode=m; n.s=0; };
  switch (state.mode){
    case 'calm': if (distance<go) to('alert'), n.must=true; else if (near&&n.still<k.settle_s) to('alert'), n.must=false; break;
    // the warning always comes first: at least warn_s of it, however fast he is
    case 'alert': if (distance<go) n.must=true; if (n.must&&n.s>=k.warn_s) to('crouch'); else if (!n.must&&n.still>=k.settle_s) to('calm'); else if (!n.must&&!near&&n.s>k.settle_s) to('calm'); break;
    case 'crouch': if (n.s>=k.crouch_s) to('away'); break;
    case 'away': if (n.calm>=k.return_s) to('back'); break;
    case 'back': if (n.s>=k.back_s) to('calm'); break; }
  return n; }
/* his mean speed towards the bird over the last 2 s, from the two distances */
const closing=(before2s,now)=>(before2s-now)/2;
/* wind: the way it blows, m/s. Full scent from full_ms up. */
function windAlong(px,py,bx,by,wx,wy,fullMs){ const dx=bx-px,dy=by-py,d=hyp(dx,dy),w=hyp(wx,wy); if (d===0||w===0) return 0; const c=(dx*wx+dy*wy)/(d*w), s=Math.min(1,w/(fullMs||4)); return Math.max(-1,Math.min(1,c*s)); }
/* what the frightened bird does on screen: warn, crouch, alarm, away to a spot 24 to 40 m on (or its next place), alert there, then calm */
function escape(ctx,from,away,n){ const R=ctx.sp.react, d=pick(ctx,R.relocate_m,ctx.slot,n,TAG.lead), a=hyp(away[0],away[1])||1; return [from[0]+away[0]/a*d, from[1]+away[1]/a*d]; }

/* ---- BOATS: the rule of GullFlush.cs, with its shipped numbers ---- */
const BOAT={ slowLengths:1.25, fastLengths:3, fastMs:5, reactionS:2, marginM:2, movingMs:0.15 };
const boatLead=(speed,length)=>speed<=BOAT.movingMs?0:length*lerp(BOAT.slowLengths,BOAT.fastLengths,clamp01(speed/BOAT.fastMs))+speed*BOAT.reactionS;
/* A bird coming in asks with scale 1.5 before its water landing (land_water), a diver before it surfaces; where the answer is yes it goes
   round again, or stays under. boat: { x, y (middle), vx, vy, bx, by (bow, unit), length, beam }; is a bird at x, y in her way? scale 1 to get up, 1.5 to put down */
function boatThreatens(b,x,y,ring,scale){ const sp=hyp(b.vx,b.vy), hl=b.length/2, hb=b.beam/2, lx=x-b.x, ly=y-b.y; if (sp>BOAT.movingMs){ const vx=b.vx/sp, vy=b.vy/sp, a=lx*vx+ly*vy, l=Math.abs(lx*vy-ly*vx); if (l<=hb+BOAT.marginM*scale+ring*scale&&a>=-hl-ring*scale&&a<=hl+boatLead(sp,b.length)*scale) return true; }
  const al=Math.abs(lx*b.bx+ly*b.by), ac=Math.abs(lx*b.by-ly*b.bx); return hyp(Math.max(0,al-hl),Math.max(0,ac-hb))<ring*scale; }

/* an eagle on the wing: birds under it lift as if he had rushed them. True while it flies within reach_m of them */
const underEagle=(eagle,x,y,reach_m)=>!!eagle&&eagle.here&&eagle.surface==='air'&&hyp(eagle.x-x,eagle.y-y)<reach_m;

module.exports={ underEagle,DAY,HOUR,SEASON_DAYS,YEAR_DAYS,GRID,NARROW,TICK,DIR,TAG,clamp01,lerp,smooth,mod,hyp,dirOf,id,mix,mulberry,unit,hourOf,dayOf,birdDay,seasonOf,progressOf,curve,frozen,expected,owns,isHere,lastChange,shoreAt,bedAt,lineAt,frameOf,clipLen,still,flightLen,flight,wheel,rose,reach,idle,pick,HABITS,context,schedule,begin,react,closing,windScale,windAlong,escape,BOAT,boatLead,boatThreatens };
require('./habits.js');
