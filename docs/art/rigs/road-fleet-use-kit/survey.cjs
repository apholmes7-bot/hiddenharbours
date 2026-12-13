'use strict'
const fs=require('node:fs'),{sources}=require('./sources.cjs')
const join=a=>a.join(', ')||'—'
let survey=`# Fleet survey

Records follow the parked row. Source light columns name gameplay fields first and lens materials second. Seat entries before the arrow name source references. Numbers after the arrow count individual proposed positions, with the number of blocked fits in parentheses. A continuous bench can supply several positions. The glass names expand to zero-based face lists in the linked record. Door controls are exact rigid candidates unless marked † for a non-single or fixed part. **!** means contact was detected. See [Needs a rig revision](revisions.md) before enabling a control.

All powered records carry low, high, tail, stop, both turns, reverse and dash. C adds clearance and marker circuits. D adds dome, W work and beacon, L cargo. Tow-only bodies have rear and clearance circuits. The two light counts give total and substitute locations. The last column counts raw material names with zero added.

Vehicle and source | Existing lamp records and lens materials | Source seats → positions (blocked) | Glass sets | Doors | Lights / substitutes | Night review | Proofs | Materials
---|---|---|---|---|---|---|---|---
`
let revisions=`# Needs a rig revision

Split the indicated faces from the stationary shell before animating. The axis runs through the listed point in metres. Track and lift points are approximate design references. For a handle or slat keep the complete hardware with its leaf. No new cut is present here.

Vehicle | Control | Line | Face set | Reason
---|---|---|---|---
`
let holds=`
## Exact motion with sampled penetration

The control moves rigidly, but the original mesh crosses a stationary face at the recorded fraction. Inspect the two faces, including their thickness and any shared jamb. The linked record gives the full moving set, hinge or translation, and reserved area. These are review holds even where the contact looks cosmetic.

Vehicle | Control | Moving × stationary face | Fraction
---|---|---|---
`
let report=''
for(const s of sources){
 const o=JSON.parse(fs.readFileSync('use/'+s.id+'.json')),b=s.b,A=s.mesh(),L=o.light.lights
 const lamps=[...Object.keys(b.LIGHTS||{}).filter(k=>!/swap|world/.test(k)),...Object.keys(b.ATTACH||{}).filter(k=>/lamp|light|marker|beacon/.test(k))]
 const materials=[...new Set(A.map(f=>f.mat))]
 const refs=[...(b.SEATS||b.CAB?.seats||[]).map(r=>r.id),...(b.CARGO?.bench_seats||[]).map(r=>r.id)]
 if(b.SADDLE)refs.push('SADDLE')
 const count=o.STATIONS.length,blocked=o.STATIONS.filter(v=>v.blocked).length
 const n=o.STATIONS[0]?.visible.filter(Boolean).length
 const tags=['clearance_l','dome','work_l','cargo'].map((k,i)=>L.some(l=>l.id==='lamp.'+k)?'CDWL'[i]:'').join('')
 const night=count?(n===0?'Roof hides driver in all eight closed views':n===8?'Exposed rider competes with lamps':('Driver reads in '+n+'/8 closed views')):b.hull?'Warm side glass dominates small tails':L.some(l=>l.id==='lamp.cargo')?'Loading light has no pane to carry it':'Dark deck loses depth head-on'
 const issue=L.some(l=>l.id.includes('indicator')&&l.fallback)?'turn shares trim':L.some(l=>l.id==='lamp.reverse'&&l.fallback)?'no reverse lens':'small rear whites'
 const doors=o.doors.map(m=>m.param+(m.contact?'!':''))
 const rev=o.revisions.map(m=>m.param)
 const link='['+s.id+'](use/'+s.id+'.json)'
 for(const m of o.revisions)revisions+=[link,m.param,m.axis+' '+m.pivot.map(x=>+x.toFixed(3)).join(', '),Array.isArray(m.faces)?m.faces.length+' faces in revisions.faces':m.faces,m.reason].join(' | ')+'\n'
 for(const m of o.doors)if(m.contact)holds+=[link,m.param,m.contact.slice(0,2).join(' × '),m.contact[2].toFixed(4)].join(' | ')+'\n'
 const proofs=['',...(count?['.road']:[])].flatMap(kind=>[1,4].map(n=>'['+(kind?'road ':'')+n+'×](proof/'+s.id+kind+'.'+n+'x.png)'))
 const totals=L.length+' '+tags+' / '+L.filter(l=>l.fallback).length
 survey+=[link+' [source](../'+s.file+')',join(lamps)+' · '+join(materials.filter(k=>/^(head|led|lensA|lensR|amber|tail|red)$/.test(k))),join(refs)+' → '+count+' ('+blocked+')',join(Object.keys(o.windows)),join([...doors,...rev.map(k=>k+'†')]),totals,night+', '+issue,proofs.join(' '),materials.length].join(' | ')+'\n'
 report+=[s.id,totals,count+' ('+blocked+')',join(doors),join(rev),night+', '+issue].join(' | ')+'\n'
}
fs.writeFileSync('fleet.md',survey)
fs.writeFileSync('revisions.md',revisions+holds)
if(process.argv.includes('--report'))process.stdout.write(report)
