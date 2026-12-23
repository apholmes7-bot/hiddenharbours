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
module.exports=HABITS;
