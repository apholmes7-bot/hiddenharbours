// Source review only. Check the whole proposed manifest again on every change.
// grossKg includes the carrier, packaging and contents of every tier in the row.
const assert=require('node:assert/strict')
const {canTareKg,catalogId}=require('./source.cjs')
const loads=require('./loads.json')

function bookingKg(doc,plan,loose=[]){
  const {bays,payloadKg}=doc.cargo
  const slots=new Map()
  for(const bay of bays)for(const q of [...bay.palletSlots,...bay.containerSlots]){
    slots.set(q.id,{bay,q})
  }
  const occupied=new Set(),locked=new Set(),drawn=new Set(),bulk=new Set()
  let total=0
  for(const {slot,key,n,grossKg,empty,containsFuel} of plan){
    const location=slots.get(slot.id)
    assert(location,'Unknown slot')
    const {bay,q}=location
    const id=catalogId(key),load=loads[id]
    assert(load&&q.accepts.some(k=>catalogId(k)===id),'Incompatible footprint')
    assert(Number.isInteger(n)&&n>0&&n<=Math.min(load.stack,q.stack),'Stack limit')
    assert(!occupied.has(q.id)&&!locked.has(q.id)&&!q.excludes.some(i=>occupied.has(i)),'Reserved floor')
    assert(Number.isFinite(grossKg)&&grossKg>0,'Missing gross mass')
    if(bay.floorType==='boot'){
      const can=Object.hasOwn(canTareKg,id)
      assert(!containsFuel&&(!can||(empty===true&&grossKg===n*canTareKg[id])),'Passenger fuel restricted')
    }
    drawn.add(bay.id)
    occupied.add(q.id)
    for(const other of q.excludes)locked.add(other)
    total+=grossKg
  }
  // One aggregated loose booking per bay. Another bay can still hold drawn goods.
  for(const {bayId,litres,kg,containsFuel} of loose){
    const bay=bays.find(b=>b.id===bayId)
    assert(bay&&!drawn.has(bayId)&&!bulk.has(bayId),'Loose goods require an empty bay')
    assert(Number.isFinite(litres)&&litres>0&&litres<=bay.loose.litres&&
      Number.isFinite(kg)&&kg>0&&kg<=bay.loose.kg,'Loose limit')
    assert(bay.floorType!=='boot'||!containsFuel,'Passenger fuel restricted')
    bulk.add(bayId)
    total+=kg
  }
  assert(total<=payloadKg,'Payload exceeded')
  return total
}
module.exports={bookingKg}
