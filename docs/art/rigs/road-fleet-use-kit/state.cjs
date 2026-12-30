'use strict'
const policy=require('./policy.json')
function state(o,{worldMs,parked,player,activeRound,signal,working}){
 const i=policy.indicator,b=policy.beacon
 const occupied=!!o.STATIONS.length&&!parked&&!!(player||activeRound)
 return {
  occupied,
  indicator:!parked&&signal&&worldMs%i.periodMs<i.periodMs*i.onFraction?signal:null,
  beacon:!parked&&working?b.strength[Math.floor(worldMs/b.stepMs)%b.strength.length]:0,
  power:!parked
 }
}
function entry(o){
 if(o.revisions.length)return null
 const param=o.STATIONS[0]?.door
 return o.doors.find(m=>(!param||m.param===param)&&m.review.limit>0)||null
}
module.exports={state,entry}
