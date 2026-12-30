const assert=require('node:assert/strict')
const profiles={
  village:{label:'village slip: hand launch and carriage only',grade:.15},
  launch:{label:'launch-grade slip',grade:.265}
}
for(const p of Object.values(profiles))Object.assign(p,{run:20,crest:2.2,toe:2.2-20*p.grade,low:0,high:1.8})

// The dry limit depends on separation along the ramp. Extra concrete beyond
// the toe cannot change the vertical gap between boat and rear wheels.
function launchAt(profile,T,D,dy,extension=0){
  const {grade,run,crest,low,high}=profile
  const c=1/Math.hypot(1,grade),s=grade*c,A=Math.min(...T.axles),Z=T.cradle.origin[2]
  const depth=(y,z)=>(y-A)*s+z*c
  const rear=depth(dy+extension-2.12,0),lip=depth(dy+extension-3.30,.222)
  const driverLimit=Math.min(rear,lip)
  const supports=Math.max(...T.cradle.rests.map(p=>depth(p.y+p.l/2,p.z+(p.roller?.07:0))))
  const buoyancy=depth(0,Z)+D.draft
  const required=Math.max(buoyancy,supports)
  function state(d){
    const water=d+A*s
    return {depth:d,water,atCentre:water/c,aboveKeel:water/c-Z,
      rear:d-rear,exhaust:d-lip,stop:d>=driverLimit,
      fromCrestAtLow:(crest-low+d)/grade,fromCrestAtHigh:(crest-high+d)/grade,
      axles:T.axles.map(y=>d-depth(y,T.radius))}
  }
  const release=state(required)
  Object.assign(release,{basis:'provisional_declared_draught',kg:D.kg,draft:D.draft,
    effectiveArea:D.kg/(1025*D.draft),buoyancy,supports,
    withinRunAtHigh:release.fromCrestAtHigh<=run,
    possibleAtHigh:!release.stop&&release.fromCrestAtHigh<=run,
    possibleAtLow:!release.stop&&release.fromCrestAtLow<=run})
  const states={dry:state(0),hubs_wet:state(T.radius*c-.045),axle_under:state(T.radius*c+.065),bunks_awash:state(supports)}
  return {slip:profile,extension,driverLimit,release,states}
}
function assign(D,P){
  const id=D.id.slice(5)
  const repair={state:'open_under_repair',stands:'stand_'+id,beside:['washer','spares']}
  const cover=id==='lobster_boat'?'wrap_'+id:D.L<=8||id==='go_fast'?'cover_'+id:null
  D.winter=cover?{state:'covered',cover,stands:repair.stands}:repair
  D.repair=repair
  if(id==='dory'||id==='dory_outboard')return {method:'hand_slip',default:true,profile:'village',later:'launch_bunk_dory',reason:'Hand line and timber rollers from the start'}
  if(D.kg===null)return {method:'specialist_lift',reason:'No declared mass for village equipment'}
  if(D.kg<=150)return {method:'hand_carry',reason:'Light paddle craft, crew carry'}
  if(D.kg<=400)return {method:'hand_cart',reason:'Small craft, crew cart on village slip'}
  if(D.L>15||D.kg>12000)return {method:'regional_dock',reason:D.L>15?'Over 15 m village set length':'Over 12 t village study range'}
  if(id==='sloop_30')return {method:'specialist_lift',reason:'Deep fin needs a keel slot and slings'}
  for(const [profile,p] of Object.entries(profiles)){
    const c=1/Math.hypot(1,p.grade)
    const reserve=p.high-p.toe-(.31*D.L*p.grade+P.h)*c-D.draft
    if(reserve>=0)return {method:'village_service',paid:true,profile,reserve,carriage:'ways_'+id,carrier:'hydraulic_'+id}
  }
  return {method:'specialist_lift',reason:'Insufficient depth at carriage foot'}
}
function auditFleet(defs,records){
  const expected=['hull.banks_schooner','hull.island_landing_craft','hull.lobster_carrier','hull.mussel_boat','hull.sailing_dinghy']
  assert.deepEqual(Object.keys(defs).filter(id=>id.startsWith('hull.')).sort(),expected)
  for(const r of Object.values(records))for(const id of r.hulls)assert(defs[id],id)
  for(const D of Object.values(defs)){
    const a=D.ashore
    const fits=k=>assert(records[k]?.hulls.includes(D.id),D.id+' '+k)
    fits(D.repair.stands)
    for(const k of D.repair.beside)assert(records[k])
    if(D.winter.state==='covered')fits(D.winter.cover)
    else assert.equal(D.winter.state,'open_under_repair')
    if(D.L<=8)assert.equal(D.winter.state,'covered')
    if(a.method==='village_service'){
      fits(a.carriage);fits(a.carrier)
      assert(a.paid&&a.reserve>=0&&records[a.carriage].cable)
      assert.equal(records[a.carriage].rail.grade,profiles[a.profile].grade)
      assert.equal(records[a.carrier].coupling.vehicle,'tractor')
    }else assert(a.reason)
  }
}
module.exports={profiles,launchAt,assign,auditFleet}
