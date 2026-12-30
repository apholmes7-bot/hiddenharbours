'use strict'
// Design notes only. Each entry retains zero permitted travel.
function revision(s,m){
 const g=s.r.G
 if(m.param==='swing'){
  m.reason='Bind the handle tube to the same fixed vertex ring as the leaf and rotate both 104° about the forward jamb. Export the step separately with its own delayed cue beginning at 42%.'
 }else if(m.param==='gate'){
  const p=g.gate
  m.pivot=[0,p.pivotY,p.pivotZ]
  m.reason='Separate the support arms, '+p.mainD+' m platform and '+p.flipD+' m flip leaf. Carry the fold axis on the platform edge. Deploy to y '+p.deployY+' at z '+p.dockZ+' by 45%, unfold 180° by 70%, then lower to z '+p.groundZ+'.'
 }else if(m.param==='rollup'&&s.b.ARTICULATION){
  const slats=s.b.ARTICULATION.filter(a=>a.control==='rollup')
  m.pivot=slats[0].pivot
  m.reason='Preserve the '+slats.length+' separate slat groups ('+slats[0].faces[0]+' through '+slats.at(-1).faces[1]+'). Export each local x pivot and path under rollup, with hardware on its own slat. No single leaf rotation.'
 }else if(m.param==='rollup'){
  m.pivot=[0,g.boxR+.03,g.sillZ+g.vTrack]
  m.reason='Keep '+g.slats+' rigid 0.16 m slats. Replace the discontinuous track corner with linked x joints into z '+g.stackZ+'. Keep the bottom rail and handle bound below the first slat across the 1.5 m cutoff. Leave both rails fixed.'
 }else if(m.param==='trunk'){
  m.pivot=[0,-1.58,.92]
  m.faces='deck between x ±0.82 and the inset rear panel above z 0.80'
  m.reason='Separate the lid from both quarters at the deck step. Bind the latch to it. Keep lights, lower plate recess and bumper stationary.'
 }
 return m
}
module.exports={revision}
