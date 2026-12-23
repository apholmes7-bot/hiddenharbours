'use strict';
/* HABITS: what a bird does while it is at its place. Each is a pure function (ctx, t) -> { state, s (seconds into the state), x, y, z,
   dir, hidden, surface }. A bird's day is cut into rounds of fixed length with its own phase; what happens in round n is hashed from
   seed, place, species, slot and n, so any round can be laid out without the one before. */
const C=require('./core.js'); const { lerp, pick, unit, TAG, still, flight, flightLen, clipLen, dirOf, hyp, mod, hourOf, HABITS }=C;
const round=(ctx,t,len)=>{ const p=unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,0,TAG.phase)*len, n=Math.floor((t-p)/len); return { n, s:t-p-n*len, at:p+n*len }; };
const isNight=(ctx,t)=>{ const h=hourOf(t), N=ctx.sp.night; return h>=N[0]||h<N[1]; };
/* perches and water boxes are lists in the place data; each bird keeps its own, so a night
   or a rainy spell at home never moves it, and birds of one place never share one */
function perchOf(ctx){ const P=ctx.entry.perches||ctx.place.perches, k=Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,0,0,TAG.perch)*P.length); return P[(k+ctx.slot)%P.length]; }
function inBox(b,u,v){ return [b[0]+(2*u-1)*b[2], b[1]+(2*v-1)*b[3]]; }

/* CORMORANT (and guillemot): rests and dries on a perch, flies out, dives 4 to 10 times, flies back, shakes, dries.
   round: [dry][rest][fly out][dive 1]...[dive k][fly home][shake] and again */
HABITS.diver=(ctx,t)=>{ const sp=ctx.sp, D=sp.dive, R=round(ctx,t,D.round_s), n=R.n; let s=R.s;
  const home=perchOf(ctx,n), next=perchOf(ctx,n+1), box=ctx.entry.water, wet=(q)=>inBox(box,unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+q,n,TAG.spotU),unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+q,n,TAG.spotV));
  const rain=ctx.world.rain(t)>0, night=isNight(ctx,t), perchDir=Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.dir)*8);
  const rest=(tt,ss)=>{ if (night) return still('sleep',tt,home[0],home[1],perchDir); const i=C.idle(ctx,tt,sp.idle,sp.idle_s,1); return still(i.state,i.s,home[0],home[1],perchDir); };
  // an outing is begun only when all of it falls by day: a bird is at home when night comes, it does not jump there
  // how the round is laid out: the fishing first (counted from its end), the rest takes what is left
  const spots=[wet(0)]; const plan=[]; let work=0; const want=Math.round(pick(ctx,D.dives,ctx.slot,n,TAG.count));
  const out=flightLen(sp,home,spots[0],'takeoff',sp.land_water); work+=out.total;
  for (let k=0;k<want;k++){ const from=spots[k], up=pick(ctx,D.between_s,ctx.slot*64+k,n,TAG.rest), un=pick(ctx,D.under_s,ctx.slot*64+k,n,TAG.spell), r=pick(ctx,D.travel_m,ctx.slot*64+k,n,TAG.travelR);
    // where it comes up: 6 to 25 m off, towards a hashed corner of the box, turned back when that would leave the box
    let v=C.DIR[Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+k,n,TAG.travelA)*8)], to=[from[0]+v[0]*r,from[1]+v[1]*r]; if (Math.abs(to[0]-box[0])>box[2]) to=[from[0]-v[0]*r,to[1]]; if (Math.abs(to[1]-box[1])>box[3]) to=[to[0],from[1]-v[1]*r];
    to=[Math.max(box[0]-box[2],Math.min(box[0]+box[2],to[0])),Math.max(box[1]-box[3],Math.min(box[1]+box[3],to[1]))]; if (hyp(to[0]-from[0],to[1]-from[1])<D.travel_m[0]) to=[from[0]+(from[0]>box[0]?-D.travel_m[0]:D.travel_m[0]),from[1]];
    const got=unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+k,n,TAG.catch)<D.catch_p&&!!sp.states.gulp, one={ from,to,up,un,got,len:up+clipLen(sp,'dive')+un+clipLen(sp,'surface')+(got?clipLen(sp,'gulp'):0) };
    const back=flightLen(sp,to,next,sp.lift_water,'land').total; if (k>=D.dives[0]&&work+one.len+back+D.rest_min_s>D.round_s) break; work+=one.len; plan.push(one); spots.push(to); }
  const last=spots[spots.length-1], back=flightLen(sp,last,next,sp.lift_water,'land'), shake=sp.states.shake?clipLen(sp,'shake')*2:0; work+=back.total+shake;
  const idleLen=D.round_s-work, first=D.first||'dry', dry=Math.min(idleLen*0.8,pick(ctx,D.dry_s,ctx.slot,n,TAG.idle));
  const out1=!isNight(ctx,R.at+idleLen)&&!isNight(ctx,R.at+D.round_s);
  if (s<idleLen||!out1){ if (!night&&s<dry&&(first!=='dry'||!rain)) return still(first,s,home[0],home[1],perchDir); return rest(t); } s-=idleLen;
  if (s<out.total) return flight(sp,home,spots[0],s,'takeoff',sp.land_water,sp.flight.alt[0]); s-=out.total;
  for (const o of plan){ const dir=dirOf(o.to[0]-o.from[0],o.to[1]-o.from[1]);
    if (s<o.up) return still('float',s,o.from[0],o.from[1],dir); s-=o.up; const cd=clipLen(sp,'dive'); if (s<cd) return still('dive',s,o.from[0],o.from[1],dir); s-=cd;
    if (s<o.un){ const q=s/o.un; return still('dive',cd,lerp(o.from[0],o.to[0],q),lerp(o.from[1],o.to[1],q),dir,{ hidden:true, surface:'water' }); } s-=o.un;
    const cs=clipLen(sp,'surface'); if (s<cs) return still('surface',s,o.to[0],o.to[1],dir); s-=cs; if (o.got){ const cg=clipLen(sp,'gulp'); if (s<cg) return still('gulp',s,o.to[0],o.to[1],dir); s-=cg; } }
  const f=flight(sp,last,next,s,sp.lift_water,'land',sp.flight.alt[0]); if (f) return f; s-=back.total;
  return still(sp.states.shake?'shake':'stand',Math.max(0,s),next[0],next[1],dirOf(next[0]-last[0],next[1]-last[1])); };
/* HERON: works a pond edge or a salt pan at any tide it may, and the tide's own edge only while that stands nearly still (near low
   water): this clock's tide runs out faster than a heron wades. Otherwise it stands on the bank. One turn is cycle_s long:
   [stalk to the next spot][look][poise 2 to 10 s][strike][swallow] */
const inEllipse=(e,u,v,k)=>{ // a point in an ellipse without sine: a point of the square, drawn in when it lies outside
  let a=2*u-1,b=2*v-1; const m=hyp(a,b); if (m>1){ a/=m; b/=m; } return [e[0]+a*e[2]*k, e[1]+b*e[3]*k]; };
function waderSpot(ctx,n){ const { sp, place, entry, world }=ctx, W=sp.wade, L=W.cycle_s, t0=n*L, t1=t0+L, night=isNight(ctx,t0+L*0.5), bank=()=>{ const P=entry.bank, k=Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n>>2,TAG.perch)*P.length); return { p:P[k], feed:false, night }; };
  if (night) return bank(); const h0=world.tide(t0), h1=world.tide(t1), hm=(h0+h1)*0.5, u=unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.spotU), v=unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.spotV);
  const early=world.tide(t0+W.flood_look_s)-h0<W.first_flood_m;   // falling, slack, or the first of the flood
  if (entry.pans){ const k=Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n>>3,TAG.perch)*entry.pans.length), e=entry.pans[k], open=e[4]==null||(Math.max(h0,h1)<e[4]&&early); if (open) return { p:inEllipse(e,u,v,0.8), feed:true }; }
  if (entry.edge&&early&&Math.abs(h1-h0)<=W.edge_change_m&&hm-W.depth_mid<entry.edge.below){ const d=C.lineAt(place,hm-W.depth_mid), bed=C.bedAt(place,d); if (Math.min(h0,h1)-bed>=W.depth[0]&&Math.max(h0,h1)-bed<=W.depth[1]){ const g=entry.edge.u, uu=g[0]+(g[1]-g[0])*(0.5+(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,C.birdDay(t0),TAG.lag)-0.5)*0.9)+(u-0.5)*0.03; return { p:C.shoreAt(place,uu,d), feed:true }; } }
  return bank(); }
HABITS.wader=(ctx,t)=>{ const { sp }=ctx, W=sp.wade, L=W.cycle_s, n=Math.floor(t/L), s=t-n*L, a=waderSpot(ctx,n-1), b=waderSpot(ctx,n), dx=b.p[0]-a.p[0], dy=b.p[1]-a.p[1], d=hyp(dx,dy), dir=d>0.05?dirOf(dx,dy):Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n>>2,TAG.dir)*8);
  const len=(k)=>clipLen(sp,k), poise=pick(ctx,W.poise_s,ctx.slot,n,TAG.spell), tail=poise+len('strike')+len('swallow');
  let moved=0; if (d>0.05){ const wade=a.feed&&b.feed, v=wade?sp.states.stalk.v:sp.states.walk_dry.v, T=d/v; if ((wade||(!a.feed&&!b.feed&&d<9))&&T<=L-(b.feed?tail+1:0)){ if (s<T) return still(wade?'stalk':'walk_dry',s,a.p[0]+dx*s/T,a.p[1]+dy*s/T,dir); moved=T; }
    else { const f=flight(sp,a.p,b.p,s,'takeoff','land',sp.flight.alt[0]); if (f) return Object.assign(f,{ surface:f.state==='takeoff'?(a.feed?'wading':'ground'):f.state==='land'?(b.feed?'wading':'ground'):'air' }); moved=flightLen(sp,a.p,b.p,'takeoff','land').total; } }
  const x=b.p[0], y=b.p[1]; if (!b.feed){ if (b.night) return still('roost',t,x,y,dir); const i=C.idle(ctx,t,sp.idle,sp.idle_s,1); return still(i.state,i.s,x,y,dir); }
  const strikeAt=Math.max(moved+poise,L-len('strike')-len('swallow')-unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.hunt)*Math.min(W.spread_s,L-tail-moved));   // the hashed moment of the hunt
  if (s<strikeAt-poise) return still('stand',s-moved,x,y,dir); if (s<strikeAt) return still('poise',s-strikeAt+poise,x,y,dir);
  const q=s-strikeAt, got=unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.catch)<W.catch_p; if (q<len('strike')) return still('strike',q,x,y,dir,{ fish:got }); const r=q-len('strike'); if (r<len('swallow')) return still('swallow',r,x,y,dir); return still('stand',r-len('swallow'),x,y,dir); };
/* TERN: rests with its company, then fishes: [hover][plunge][dip][rise] and on to the next spot, turn after turn. One round is
   round_s long: rest_s of it on the beach, the rest cut into even turns. A caught fish is carried on to the next spot. */
HABITS.plunger=(ctx,t)=>{ const { sp, entry }=ctx, P=sp.plunge, R=round(ctx,t,P.round_s), n=R.n; let s=R.s; const len=(k)=>clipLen(sp,k), B=entry.beach, W=entry.water;
  const seat=(k)=>{ const q=B[Math.floor(unit(ctx.seed,ctx.ph,0,0,0,TAG.perch)*B.length)], sl=ctx.slot; return [q[0]+((sl%4)-1.5)*0.7+unit(ctx.seed,ctx.ph,ctx.sh,sl,0,TAG.spotU)*0.3, q[1]+(Math.floor(sl/4)-1)*0.7+unit(ctx.seed,ctx.ph,ctx.sh,sl,0,TAG.spotV)*0.3]; };
  const home=seat(n), next=seat(n+1), wind=ctx.world.wind(R.at), into=dirOf(-wind[0],-wind[1]), dirRest=into;
  const night=isNight(ctx,t), stays=isNight(ctx,R.at+P.rest_s)||isNight(ctx,R.at+P.round_s); if (night&&(stays||s<P.rest_s)) return still('sleep',t,home[0],home[1],dirRest);
  if (s<P.rest_s||stays){ const i=C.idle(ctx,t,sp.idle,sp.idle_s,1); return still(i.state,i.s,home[0],home[1],dirRest); } s-=P.rest_s;
  const work=P.round_s-P.rest_s, turns=Math.floor(work/P.turn_s), L=work/turns, k=Math.min(turns-1,Math.floor(s/L)), q=s-k*L;   // the last turn flies home
  const spot=(j)=>j<0?home:inBox(W,unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+j,n,TAG.spotU),unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+j,n,TAG.spotV)), high=(j)=>pick(ctx,P.height_m,ctx.slot*64+j,n,TAG.alt), got=(j)=>j>=0&&unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+j,n,TAG.catch)<P.catch_p;
  const a=spot(k-1), za=k===0?C.rose(sp,'takeoff'):C.rose(sp,'rise'), fish=got(k-1);
  if (k===turns-1){ const D=hyp(next[0]-a[0],next[1]-a[1]), T=Math.max(2,D/sp.flight.cruise), dn=len('land'); if (q<T) return still(q>T*0.8?'glide':fish?'carry':'fly',q,lerp(a[0],next[0],q/T),lerp(a[1],next[1],q/T),dirOf(next[0]-a[0],next[1]-a[1]),{ z:Math.min(za+q*sp.flight.climb*1.5,4,C.reach(sp,'land')+(T-q)*sp.flight.sink), surface:'air', wing:true }); if (q<T+dn) return still('land',q-T,next[0],next[1],dirOf(next[0]-a[0],next[1]-a[1]),{ surface:'ground' }); const i=C.idle(ctx,t,sp.idle,sp.idle_s,1); return still(i.state,i.s,next[0],next[1],dirRest); }
  const b=spot(k), z=high(k), fall=z/P.sink, hov=pick(ctx,P.hover_s,ctx.slot*64+k,n,TAG.spell), tail=hov+fall+len('dip')+len('rise'), fly=L-tail, dir=dirOf(b[0]-a[0],b[1]-a[1]);
  if (q<fly){ // from the last spot to this one, along a line that bows out to one side: no sine needed
    const up=k===0?len('takeoff'):0; if (q<up) return still('takeoff',q,a[0],a[1],dir,{ surface:'ground', wing:true }); const u=(q-up)/(fly-up), bow=4*u*(1-u)*P.bow_m*(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+k,n,TAG.wheel)-0.5)*2, D=hyp(b[0]-a[0],b[1]-a[1])||1, nx=-(b[1]-a[1])/D, ny=(b[0]-a[0])/D;
    return still(fish?'carry':(u>0.45&&u<0.6?'glide':'fly'),q-up,lerp(a[0],b[0],u)+nx*bow,lerp(a[1],b[1],u)+ny*bow,dir,{ z:Math.min(za+(q-up)*sp.flight.climb*1.5,z), surface:'air', wing:true }); }
  let r=q-fly; if (r<hov) return still('hover',r,b[0],b[1],into,{ z, surface:'air', wing:true }); r-=hov;
  if (r<fall) return still('plunge',r,b[0],b[1],into,{ z:Math.max(0,z-r*P.sink), surface:'air', wing:true }); r-=fall; if (r<len('dip')) return still('dip',r,b[0],b[1],into,{ surface:'water', wing:true }); r-=len('dip');
  return still(got(k)?'rise':'fly',r,b[0],b[1],into,{ z:got(k)?0:r/len('rise')*C.rose(sp,'rise'), surface:'water', wing:true }); };

/* BLACK DUCK: a company that drifts together. Every turn_s the company has a new middle; each bird keeps its own place round it,
   swims there, then feeds: one tip-up a turn at a hashed moment, dabbling between. On a tidal shore the middle lies where the bed is
   depth_mid under the water; on a pond it lies in the pond. Part of the day (and the night) is spent asleep on the water. */
function company(ctx,n){ const { entry, place, world, sp }=ctx, G=sp.dabble, L=G.turn_s, u=unit(ctx.seed,ctx.ph,ctx.sh,n>>1,1,TAG.spotU), v=unit(ctx.seed,ctx.ph,ctx.sh,n>>1,1,TAG.spotV); if (entry.pond) return inEllipse(entry.pond,u,v,0.55);
  const t=n*L, day=unit(ctx.seed,ctx.ph,ctx.sh,C.birdDay(t),2,TAG.lag), g=entry.shore, d=C.lineAt(place,Math.max(g.bed[0],Math.min(g.bed[1],world.tide(t+L*0.5)-G.depth_mid))); return C.shoreAt(place,g.u[0]+(g.u[1]-g.u[0])*(0.15+0.7*day)+(u-0.5)*0.04,d); }
HABITS.dabbler=(ctx,t)=>{ const { sp }=ctx, G=sp.dabble, L=G.turn_s, n=Math.floor(t/L), s=t-n*L, wp=(k)=>{ const c=company(ctx,k), a=unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,k>>2,TAG.travelR), row=Math.floor(ctx.slot/4), col=ctx.slot%4, r=ctx.entry.spread||1.3; return [c[0]+(col-1.5)*r+(a-0.5)*0.5+(row%2)*0.5, c[1]+(row-0.5)*r*0.8+(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,k>>2,TAG.travelA)-0.5)*0.5]; };
  const a=wp(n-1), b=wp(n), dx=b[0]-a[0], dy=b[1]-a[1], d=hyp(dx,dy), v=Math.max(sp.states.float.v,d/(L*0.45)), T=d/v, dir=d>0.2?dirOf(dx,dy):Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n>>1,TAG.dir)*8);
  if (s<T) return still('float',s,a[0]+dx*s/T,a[1]+dy*s/T,dir);
  const h=hourOf(t), nap=isNight(ctx,t)||(h>=G.nap_h[0]&&h<G.nap_h[1]&&unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,Math.floor(n/8),TAG.rest)<G.nap_p); if (nap) return still(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n>>1,TAG.idle)<0.75?'sleep_float':'float',s-T,b[0],b[1],dir);
  const tip=clipLen(sp,'tipup'), at=T+(L-T-tip)*unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.hunt)*0.95; if (s>=at&&s<at+tip) return still('tipup',s-at,b[0],b[1],dir);
  const i=C.idle(ctx,t,sp.idle,sp.idle_s,1); if (s<at||s-at-tip>0) return still(i.state,s<at?Math.min(i.s,s-T):Math.min(i.s,s-at-tip),b[0],b[1],dir); return still('float',s,b[0],b[1],dir); };
/* EIDER: a raft. It drifts slowly; every wave_s the birds go under one after another, the nearest slot first, and pop up again. */
HABITS.raft=(ctx,t)=>{ const { sp, entry }=ctx, G=sp.raft, L=G.wave_s, n=Math.floor(t/L), s=t-n*L, mid=(k)=>inBox(entry.water,unit(ctx.seed,ctx.ph,ctx.sh,k>>1,1,TAG.spotU),unit(ctx.seed,ctx.ph,ctx.sh,k>>1,1,TAG.spotV)), a=mid(n), b=mid(n+1), q=C.smooth(s/L);
  const c=ctx.slot%G.across, r=Math.floor(ctx.slot/G.across), J=(tag)=>unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,0,tag)-0.5, x=lerp(a[0],b[0],q)+(c-(G.across-1)/2)*G.spacing_m+(r%2)*0.7+J(TAG.travelR)*0.8, y=lerp(a[1],b[1],q)+(r-1)*G.spacing_m*0.8+J(TAG.travelA)*0.7;
  const dx=b[0]-a[0], dy=b[1]-a[1], moving=dx!==0||dy!==0, dir=moving?dirOf(dx,dy):mod(Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,n>>1,3,TAG.dir)*8)+(J(TAG.spell)>0.3?1:0),8);
  if (isNight(ctx,t)) return still('sleep_float',t,x,y,dir); const waves=unit(ctx.seed,ctx.ph,ctx.sh,n,2,TAG.hunt)<G.wave_p;
  if (waves){ const at=4+ctx.slot*G.lag_s+unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.lag)*0.8, un=pick(ctx,G.under_s,ctx.slot,n,TAG.spell), cd=clipLen(sp,'dive'), cs=clipLen(sp,'surface'); let u=s-at; if (u>=0){ if (u<cd) return still('dive',u,x,y,dir); u-=cd; if (u<un) return still('dive',cd,x,y,dir,{ hidden:true, surface:'water' }); u-=un; if (u<cs) return still('surface',u,x,y,dir); } }
  const i=C.idle(ctx,t,sp.idle,sp.idle_s,1); return still(i.state,waves?Math.min(i.s,Math.max(0,s)):i.s,x,y,dir); };

/* EAGLE: sits on one bough and looks down. Now and then, most of all in the morning, it goes out: launch, a few wide rings over the
   water, one snatch, and back to the bough. */
HABITS.percher=(ctx,t)=>{ const { sp, entry }=ctx, G=sp.bough, R=round(ctx,t,G.round_s), B=entry.bough, h=B[2], x=B[0], y=B[1], n=R.n, dir=Math.floor(3+unit(ctx.seed,ctx.ph,ctx.sh,n,0,TAG.dir)*3);
  if (isNight(ctx,t)) return still('sleep',t,x,y,dir,{ z:h }); let home=0; const hour=hourOf(R.at+G.sit_s), go=!!entry.water&&hour>=5.5&&hour<18&&unit(ctx.seed,ctx.ph,ctx.sh,n,0,TAG.hunt)<(hour<11?G.hunt_p[0]:G.hunt_p[1]);
  if (go){ const W=entry.water, p=inBox(W,unit(ctx.seed,ctx.ph,ctx.sh,n,1,TAG.spotU),unit(ctx.seed,ctx.ph,ctx.sh,n,1,TAG.spotV)), r=G.ring_m, V=sp.flight.cruise, D=hyp(p[0]-x,p[1]-y), out=Math.max(4,D/V), P=6.283185307179586*r/V, rings=pick(ctx,G.rings,0,n,TAG.count)*P, sn=clipLen(sp,'snatch'), ln=clipLen(sp,'launch'), la=clipLen(sp,'land'), top=G.soar_m, down=(top)/2.5;
    const w0=C.wheel(p[0],p[1],r,1,P,0,0), d0=dirOf(p[0]-x,p[1]-y); let s=R.s-G.sit_s;
    if (s>=0){ if (s<ln) return still('launch',s,x+(w0.x-x)*0.02*s/ln,y+(w0.y-y)*0.02*s/ln,d0,{ z:h, wing:true }); s-=ln;
      if (s<out){ const q=s/out; return still(q>0.6?'glide':'fly',s,lerp(x+(w0.x-x)*0.02,w0.x,q),lerp(y+(w0.y-y)*0.02,w0.y,q),d0,{ z:lerp(h,top,q), surface:'air', wing:true }); } s-=out;
      if (s<rings){ const w=C.wheel(p[0],p[1],r,1,P,0,s); return still('glide',s,w.x,w.y,dirOf(w.hx,w.hy),{ z:top, surface:'air', wing:true }); }
      const w=C.wheel(p[0],p[1],r,1,P,0,rings); s-=rings; if (s<down) return still('glide',s,lerp(w.x,p[0],s/down),lerp(w.y,p[1],s/down),dirOf(p[0]-w.x,p[1]-w.y),{ z:top*(1-s/down), surface:'air', wing:true }); s-=down;
      const e=[p[0]-w.x,p[1]-w.y], m=hyp(e[0],e[1])||1, f=[p[0]+e[0]/m*3.2,p[1]+e[1]/m*3.2]; if (s<sn) return still('snatch',s,lerp(p[0],f[0],s/sn),lerp(p[1],f[1],s/sn),dirOf(e[0],e[1]),{ surface:'water', wing:true }); s-=sn;
      home=R.s-s; const D2=hyp(x-f[0],y-f[1]), back=Math.max(h/1.2,D2/7), d2=dirOf(x-f[0],y-f[1]), got=unit(ctx.seed,ctx.ph,ctx.sh,n,0,TAG.catch)<G.catch_p; home+=back+la; if (s<back){ const q=s/back; return still(got?'carry':'fly',s,lerp(f[0],x,q),lerp(f[1],y,q),d2,{ z:lerp(C.rose(sp,'snatch'),h+C.reach(sp,'land'),q), surface:'air', wing:true }); } s-=back; if (s<la) return still('land',s,x,y,d2,{ z:h, wing:s<la*0.6 }); } }
  // the turn it breaks off to hunt in, and the one it comes home in, are spent just sitting: a look down is never cut short
  const turn=Math.floor(t/sp.idle_s), b0=turn*sp.idle_s-R.at, cut=go&&b0+sp.idle_s>G.sit_s; if (cut&&(b0<G.sit_s||R.s-b0>0&&b0<home)) return still('perch',t,x,y,dir,{ z:h }); if (turn%G.look_every===0) return still('look_down',t-turn*sp.idle_s,x,y,dir,{ z:h });   // the picture always comes round
  const i=C.idle(ctx,t,sp.idle,sp.idle_s,1); return still(i.state,i.s,x,y,dir,{ z:h }); };
/* GREAT BLACK-BACKED GULL: owns the top of a rock. Stands, preens, throws its head up and calls; once a round it drops to the water,
   sits there a while and comes back up. Every look_every-th turn on the rock is the long call. */
HABITS.loafer=(ctx,t)=>{ const { sp, entry }=ctx, G=sp.loaf, R=round(ctx,t,G.round_s), n=R.n, home=perchOf(ctx,n), next=perchOf(ctx,n+1), w=inBox(entry.water,unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.spotU),unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.spotV)), dirs=Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.dir)*8);
  const L1=flightLen(sp,home,w,'takeoff','splash').total, L2=flightLen(sp,w,next,'takeoff','land').total, sit=pick(ctx,G.water_s,ctx.slot,n,TAG.spell), stay=G.round_s-L1-L2-sit, home1=isNight(ctx,R.at+stay)||isNight(ctx,R.at+G.round_s); let s=R.s;
  if (s<stay||home1){ if (isNight(ctx,t)) return still('sleep',t,home[0],home[1],dirs); const k=Math.floor(t/sp.idle_s), at=t-k*sp.idle_s; if ((k+ctx.slot*2)%G.look_every===0&&s>=at&&(home1||s-at+sp.idle_s<=stay)) return still('call',at,home[0],home[1],dirs); const i=C.idle(ctx,t,sp.idle,sp.idle_s,1); return still(i.state,i.s,home[0],home[1],dirs); } s-=stay;
  if (s<L1) return flight(sp,home,w,s,'takeoff','splash',sp.flight.alt[0]); s-=L1; if (s<sit){ const i=C.idle(ctx,t,sp.idle_water,sp.idle_s,2); return still(i.state,Math.min(i.s,s),w[0],w[1],dirs); } s-=sit;
  const f=flight(sp,w,next,s,'takeoff','land',sp.flight.alt[0]); return f||still('stand',0,next[0],next[1],dirs); };

/* CROW: walks a mussel bed at low water, turning stones. Once a round it takes a mussel up, lets it fall on the stones, comes down
   after it and eats. round: [walk and peck, turn after turn][pick][lift][carry up][drop][glide down][land][eat] */
HABITS.forager=(ctx,t)=>{ const { sp, entry }=ctx, G=sp.forage, R=round(ctx,t,G.round_s), n=R.n, len=(k)=>clipLen(sp,k), T=G.turn_s, turns=Math.floor(G.walk_s/T);
  if (isNight(ctx,t)){ const p=perchOf(ctx,n); return still('sleep',t,p[0],p[1],2); }
  const E=entry.bed, at=(k)=>{ const r=Math.floor(k/(turns+1)), c=inEllipse(E,unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,r,TAG.spotU),unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,r,TAG.spotV),0.8), i=k-r*(turns+1); return [c[0]+(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*32+i,r,TAG.travelR)-0.5)*G.wander_m, c[1]+(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*32+i,r,TAG.travelA)-0.5)*G.wander_m]; }, K=n*(turns+1); let s=R.s;
  if (s<turns*T){ const i=Math.floor(s/T), a=at(K+i), b=at(K+i+1), d=hyp(b[0]-a[0],b[1]-a[1]), W=d/sp.states.walk.v, u=s-i*T, dir=dirOf(b[0]-a[0],b[1]-a[1]); if (u<W) return still('walk',u,lerp(a[0],b[0],u/W),lerp(a[1],b[1],u/W),dir); const q=C.idle(ctx,t,sp.idle,sp.idle_s,1); return still(q.state,Math.min(q.s,u-W),b[0],b[1],dir); } s-=turns*T;
  const from=at(K+turns), v=C.DIR[Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.wheel)*8)], dir=dirOf(v[0],v[1]), z0=C.rose(sp,'lift'), h=G.drop_m, up=(h-z0)/G.climb, far=G.lift_run+up*G.run_ms, top=[from[0]+v[0]*far,from[1]+v[1]*far], P=(m)=>[from[0]+v[0]*m,from[1]+v[1]*m];
  if (s<len('pick')) return still('pick',s,from[0],from[1],dir); s-=len('pick'); if (s<len('lift')){ const p=P(G.lift_run*s/len('lift')); return still('lift',s,p[0],p[1],dir,{ wing:true }); } s-=len('lift');
  if (s<up){ const p=P(G.lift_run+s*G.run_ms); return still('carry',s,p[0],p[1],dir,{ z:z0+s*G.climb, surface:'air', wing:true }); } s-=up; if (s<len('drop')) return still('drop',s,top[0],top[1],dir,{ z:h, surface:'air', wing:true }); s-=len('drop');
  const back=at(K+turns+1), zl=C.reach(sp,'land'), dx=back[0]-top[0], dy=back[1]-top[1], down=Math.max((h-zl)/2,hyp(dx,dy)/6), d2=dirOf(dx,dy); if (s<down){ const q=s/down; return still('glide',s,lerp(top[0],back[0],q),lerp(top[1],back[1],q),d2,{ z:lerp(h,zl,q), surface:'air', wing:true }); } s-=down;
  if (s<len('land')) return still('land',s,back[0],back[1],d2,{ wing:s<len('land')*0.6 }); s-=len('land'); return still('peck',s,back[0],back[1],d2); };
module.exports=HABITS;
