'use strict';
/* HABITS: what a bird does while it is at its place. Each is a pure function (ctx, t) -> { state, s (seconds into the state), x, y, z,
   dir, hidden, surface }. A bird's day is cut into rounds of fixed length with its own phase; what happens in round n is hashed from
   seed, place, species, slot and n, so any round can be laid out without the one before. */
const C=require('./core.js'); const { lerp, pick, unit, TAG, still, flight, flightLen, clipLen, dirOf, hyp, mod, hourOf, HABITS }=C;
const round=(ctx,t,len)=>{ const p=unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,0,TAG.phase)*len, n=Math.floor((t-p)/len); return { n, s:t-p-n*len, at:p+n*len }; };
const isNight=(ctx,t)=>{ const h=hourOf(t), N=ctx.sp.night; return h>=N[0]||h<N[1]; };
/* perches and water boxes are lists in the place data; birds of one place never share a perch in the same round */
function perchOf(ctx,n){ const P=ctx.entry.perches||ctx.place.perches, k=Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,n>>2,0,TAG.perch)*P.length); return P[(k+ctx.slot)%P.length]; }
function inBox(b,u,v){ return [b[0]+(2*u-1)*b[2], b[1]+(2*v-1)*b[3]]; }

/* CORMORANT (and guillemot): rests and dries on a perch, flies out, dives 4 to 10 times, flies back, shakes, dries.
   round: [dry][rest][fly out][dive 1]...[dive k][fly home][shake] and again */
HABITS.diver=(ctx,t)=>{ const sp=ctx.sp, D=sp.dive, R=round(ctx,t,D.round_s), n=R.n; let s=R.s;
  const home=perchOf(ctx,n), next=perchOf(ctx,n+1), box=ctx.entry.water, wet=(q)=>inBox(box,unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+q,n,TAG.spotU),unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot*64+q,n,TAG.spotV));
  const rain=ctx.world.rain(t)>0, night=isNight(ctx,t), perchDir=Math.floor(unit(ctx.seed,ctx.ph,ctx.sh,ctx.slot,n,TAG.dir)*8);
  const rest=(tt,ss)=>{ if (night) return still('sleep',tt,home[0],home[1],perchDir); const i=C.idle(ctx,tt,sp.idle,sp.idle_s,1); return still(i.state,i.s,home[0],home[1],perchDir); };
  if (night) return rest(t);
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
  const idleLen=D.round_s-work, dry=sp.states.dry?Math.min(idleLen*0.8,pick(ctx,D.dry_s,ctx.slot,n,TAG.idle)):0;
  if (s<idleLen){ if (s<dry&&!rain) return still('dry',s,home[0],home[1],perchDir); return rest(t); } s-=idleLen;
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
module.exports=HABITS;
