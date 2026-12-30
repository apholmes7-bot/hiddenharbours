'use strict'
const fs=require('node:fs'),{sources}=require('./sources.cjs')
const {profiles,heads}=require('./fit.cjs')
const fleet=sources.map(s=>require('./use/'+s.id+'.json'))
const mm=m=>Math.round(m*1000)
const plate=(file,label='')=>'['+label+'1×](proof/'+file+'.1x.png) · [4×](proof/'+file+'.4x.png)'
let text=`# Seat restrictions

Use the exact profile in the relevant table. Heights are measured in metres to the bare skull at frame zero. The highest standing height listed in a row is the tallest **measured** build that clears with a 15 mm margin. A shorter person can still have a taller seated torso. A dash means no tested build clears. Open stations have no ceiling limit. This measures headroom only and confers no driving permission. The tables below repeat every original cushion for each of the four head sizes.

`
for(const [i,head] of heads.entries()){
 const group=profiles.filter(p=>p.head===head)
 text+='## '+head+'\n\nProfile | Standing | Driving rise | Passenger rise\n---|---:|---:|---:\n'
 for(const p of group)text+=[p.key,...[p.height,p.driver,p.passenger].map(x=>x.toFixed(4))].join(' | ')+'\n'
 text+='\nVehicle | Seat | Tallest here | '+group.map(p=>p.key).join(' | ')+'\n'+Array(13).fill('---').join('|')+'\n'
 for(const o of fleet)for(const seat of o.STATIONS){
  const yes=group.map((p,j)=>seat.fit.allowed[j*heads.length+i])
  const max=Math.max(...group.filter((p,j)=>yes[j]).map(p=>p.height))
  text+=[o.id,seat.id,Number.isFinite(max)?max.toFixed(4):'—',...yes.map(y=>y?'yes':'no')].join(' | ')+'\n'
 }
 text+='\n'
}
fs.writeFileSync('fit.md',text.trimEnd()+'\n')
let drivers=`# Regular driver studies

Assignments are size estimates for the likely work, with regular heads. They are not named route assignments. The heavy freight and long-haul reference is deckboss. Packer represents yard and service staff, ginny local family travel, and fisher general island work. The 42 unpowered bodies have no regular driver. See [all seats](fit.md) for eligibility at the actual cushion.

Study columns show the original pose facing east and south, followed by the proposed pose facing east and south. The warm line is the ceiling at the seat centre. Orange and pale green mark the original and proposed seat levels. Keep a failed fit restricted until the cushion and pedal reach are physically revised. The smallest whole-millimetre vertical change includes 15 mm clearance. A move back cannot increase a flat ceiling. No passenger position is lowered.

The steering check uses the local fitting envelope described in the README. Each contact names the first intersected face per body part. The knee correction changes the leg targets in the seated pose. Its value is the lateral component of the knee direction relative to one unit forward. Controls remain fixed. No contact means no sampled penetration and does not establish grip or pedal reach.

Vehicle | Regular size | Height | Stock fit | Seat limit or change | Original contact | Pose | Remaining contact | Study
---|---|---:|---|---|---|---|---|---
`
const list=hits=>Object.entries(hits).map(([part,i])=>part+' '+i).join(', ')||'none'
for(const o of fleet)if(o.regularDriver){
 const p=o.regularDriver
 drivers+=[o.id,p.key,p.height.toFixed(4),p.drop?'no':'yes',p.drop?'restrict, lower '+mm(p.drop)+' mm proposed':'stock cushion',list(p.original),p.spread?'spread '+p.spread:'stock',list(p.remaining),p.drop||p.spread?plate(o.id+'.fit'):'—'].join(' | ')+'\n'
}
fs.writeFileSync('drivers.md',drivers)
let pages='# Parked fleet\n\nThe vehicles are dark and empty. Read left to right. The same groups are used at both scales.\n\n'
for(const [i,ids] of require('./pages.json').entries()){
 const file='fleet_'+String(i+1).padStart(2,'0')
 const width=fs.readFileSync('proof/'+file+'.4x.png').readUInt32BE(16)
 pages+='## Page '+(i+1)+'\n\n'+plate(file)+' · '+(width/4)+' and '+width+' pixels wide\n\n'+ids.join(', ')+'\n\n!['+file+'](proof/'+file+'.1x.png)\n\n'
}
fs.writeFileSync('parked.md',pages.trimEnd()+'\n')
