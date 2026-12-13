'use strict'
const fs=require('node:fs'),{sources}=require('./sources.cjs')
require('./tables.cjs')
const join=a=>a.join(', ')||'—'
let survey=`# Fleet survey

Records follow the parked row. Source light columns name gameplay fields first and lens materials second. Seat entries before the arrow name source references. Numbers after the arrow count individual proposed positions, with the number with at least one restricted size in parentheses. A continuous bench can supply several positions. The glass names expand to zero-based face lists in the linked record. Door controls are exact rigid candidates unless marked † for a non-single or fixed part. **!** means held shut, **~** means shortened travel and **+** means hinge contact only. See [Needs a rig revision](revisions.md) before enabling a control.

All powered records carry low, high, tail, stop, both turns, reverse and dash. C adds clearance and marker circuits. D adds dome, W work and beacon, L cargo. Tow-only bodies have rear and clearance circuits. The two light counts give total and substitute locations. The last column counts raw material names with zero added.

Vehicle and source | Existing lamp records and lens materials | Source seats → positions (blocked) | Glass sets | Doors | Lights / substitutes | Night review | Proofs | Materials
---|---|---|---|---|---|---|---|---
`
let revisions=`# Needs a rig revision

All nine stay closed. Each axis runs through the listed point in metres. For shutters the point identifies the track corner or first slat. The occupant is shown through existing glazing. See the linked records for face numbers.

Vehicle | Control | Line | Face set | Reason
---|---|---|---|---
`
let holds=`
## Sweep classification

Zero travel is a hold. Separate the moving and fixed faces listed before enabling that source path. A shortened limit is a fraction of the original travel and does not certify that a ramp reaches ground. Joint means every sampled crossing stayed within one pixel of the hinge.

Vehicle | Control | Moving × stationary face | Materials | Fraction | Class | Travel limit
---|---|---|---|---|---|---
`
let report=''
for(const s of sources){
 const o=JSON.parse(fs.readFileSync('use/'+s.id+'.json')),b=s.b,A=s.mesh(),L=o.light.lights
 const lamps=[...Object.keys(b.LIGHTS||{}).filter(k=>!/swap|world/.test(k)),...Object.keys(b.ATTACH||{}).filter(k=>/lamp|light|marker|beacon/.test(k))]
 const materials=[...new Set(A.map(f=>f.mat))]
 const refs=[...(b.SEATS||b.CAB?.seats||[]).map(r=>r.id),...(b.CARGO?.bench_seats||[]).map(r=>r.id)]
 if(b.SADDLE)refs.push('SADDLE')
 const count=o.STATIONS.length,blocked=o.STATIONS.filter(v=>v.fit.allowed.includes(false)).length
 const n=o.STATIONS[0]?.visible.filter(Boolean).length
 const tags=['clearance_l','dome','work_l','cargo'].map((k,i)=>L.some(l=>l.id==='lamp.'+k)?'CDWL'[i]:'').join('')
 const night=count?(!o.STATIONS[0].preview?'Restricted driver study only':n===0?'Roof hides head in all eight closed views':n===8?'Exposed rider competes with lamps':('Driver reads in '+n+'/8 closed views')):b.hull?'Only part of the seated figure reads':L.some(l=>l.id==='lamp.cargo')?'Loading light has no pane to carry it':'Dark deck loses depth head-on'
 const issue=L.some(l=>l.id.includes('indicator')&&l.fallback)?'turn shares trim':L.some(l=>l.id==='lamp.reverse'&&l.fallback)?'no reverse lens':'small rear whites'
 const doors=o.doors.map(m=>m.param+(m.blocked?'!':m.review.limit<1?'~':m.review.kind==='joint'?'+':''))
 const rev=o.revisions.map(m=>m.param)
 const link='['+s.id+'](use/'+s.id+'.json)'
 for(const m of o.revisions)revisions+=[link,m.param,m.axis+' '+m.pivot.map(x=>+x.toFixed(3)).join(', '),Array.isArray(m.faces)?m.faces.length+' faces in revisions.faces':m.faces,m.reason].join(' | ')+'\n'
 for(const m of o.doors)if(m.contact){
  const hit=m.review.hit||m.contact
  holds+=[link,m.param,hit.slice(0,2).join(' × '),hit.slice(0,2).map(i=>A[i].mat).join(' × '),hit[2].toFixed(4),m.review.kind,m.review.limit].join(' | ')+'\n'
 }
 const proofs=['',...(count?['.road']:[])].flatMap(kind=>[1,4].map(n=>'['+(kind?'road ':'')+n+'×](proof/'+s.id+kind+'.'+n+'x.png)'))
 const totals=L.length+' '+tags+' / '+L.filter(l=>l.fallback).length
 survey+=[link+' [source](../'+s.file+')',join(lamps)+' · '+join(materials.filter(k=>/^(head|led|lensA|lensR|amber|tail|red)$/.test(k))),join(refs)+' → '+count+' ('+blocked+')',join(Object.keys(o.windows)),join([...doors,...rev.map(k=>k+'†')]),totals,night+', '+issue,proofs.join(' '),materials.length].join(' | ')+'\n'
 report+=[s.id,totals,count+' ('+blocked+')',join(doors),join(rev),night+', '+issue].join(' | ')+'\n'
}
fs.writeFileSync('fleet.md',survey)
fs.writeFileSync('revisions.md',revisions+holds)
if(process.argv.includes('--report'))process.stdout.write(report)
