// Audit the public entry points after serialization, separately from the builder.
const assert=require('node:assert/strict')
const {bounds,source,tow}=require('../trailer-kit-2/sources.cjs')
const near=(a,b)=>Math.abs(a-b)<1e-7
module.exports=function audit(V,records){
  const kinds=new Set(Object.values(source('shipyard-iso-kit/shipyardIsoRig.js').ShipyardIso.PARTS).map(p=>p.kind))
  kinds.add('towed_bodies')
  const truck=source('dually-iso-kit/vehicleIsoRig.js','G').inspect.G
  assert(near(truck.axR,-2.12)&&near(truck.wheelR,.42))
  assert(Math.abs(bounds(tow('dually').faces).lo[2])<.011)
  for(const body of V.list()){
    const r=records[body],F=V.mesh({body})
    assert(kinds.has(r.kind)&&r.kg>0&&F.length)
    assert(V.anchors(0,{body}).work.m.every(Number.isFinite))
    const {W,H}=V.cellFor(body)
    assert.equal(V.render(1,{body}).length,4*W*H)
    for(const [name,law] of Object.entries(r.axes)){
      assert(F.some(f=>f.axis===name))
      const moved=V.mesh({body,[name]:1})
      F.forEach((f,i)=>{
        if(f.part==='payout')return
        f.v.forEach((p,j)=>p.forEach((x,k)=>assert(near(moved[i].v[j][k],x+(f.axis===name?law.delta[k]:0)),body+' '+name)))
      })
    }
    // Each declared contact plane must exist as a whole top face in the exported mesh.
    if(r.origin)for(const p of r.contacts){
      const {x,y,z,width:w,length:l,m}=p
      const match=F.find(f=>f.v.length===4&&f.v.every(([X,Y,Z])=>
        near(Math.abs(X-x),w/2)&&near(Math.abs(Y-y),l/2)&&near(Z,z+(X-x)*m)))
      assert(match,body+' missing pad')
      assert(p.gap>=0&&p.gap<=.01)
    }
    if(r.release){
      for(const p of [...Object.values(r.profiles),r.stockLaunch]){
        const a=p.release,q=p.slip
        assert(a.depth>=p.states.bunks_awash.depth)
        assert(near(a.effectiveArea*a.draft*1025,a.kg))
        for(const state of [...Object.values(p.states),a]){
          assert.equal(state.stop,state.depth>=p.driverLimit)
          assert(near(state.fromCrestAtHigh*q.grade+q.high-q.crest,state.depth))
        }
      }
      const v=r.profiles.village.release,l=r.profiles.launch.release
      const {grade}=r.profiles.launch.slip
      const length=r.profiles.launch.extension
      const stock=r.stockLaunch.release
      assert.equal(stock.possibleAtHigh,!length)
      if(length){
        const ext=records[r.extensionBody]
        assert.equal(ext.parent,r.parent)
        assert(near(ext.points.ball[1]-ext.points.socket[1],length))
      }
      assert(near(stock.rear-l.rear,length*grade/Math.hypot(1,grade)))
      assert(near(stock.exhaust-l.exhaust,length*grade/Math.hypot(1,grade)))
      assert(near(stock.depth,l.depth))
      for(const p of Object.values(r.profiles)){
        const {grade:g}=p.slip,cos=1/Math.hypot(1,g)
        const water=p.release.water
        assert(near(p.release.buoyancy-p.release.depth+water,r.boatOrigin[2]*cos+p.release.draft))
        assert(near(p.release.rear,water-(r.tow.offset[1]+p.extension+truck.axR)*g*cos))
        assert(near(p.release.exhaust,water-((r.tow.offset[1]+p.extension-3.30)*g+.222)*cos))
      }
      assert(v.rear>0&&!v.possibleAtHigh)
      assert(l.rear<0&&l.exhaust<0&&l.possibleAtHigh&&l.possibleAtLow)
    }
    if(body==='washer'||body==='jack_dolly'||body.startsWith('hydraulic_')){
      for(const f of F.filter(f=>f.mat==='rubber'&&f.v.length>=12))assert(near(bounds([f]).lo[2],0))
    }
  }
}
