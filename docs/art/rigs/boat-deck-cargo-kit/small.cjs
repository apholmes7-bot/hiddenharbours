// x, y, heading, support z, handoff x and y. Rig metres, no sprite offsets.
// Explicit sections where the walk polygon only describes a person's centre.
function small(id,e,poly,z){
 const boxes=[],stop=(reason,...box)=>boxes.push({reason,box})
 let flats=[],can,notes,margin=.01
 if(/^dory/.test(id)){
  // DoryIso T, inside the sheer. Two bearers across the idle forward thwart.
  // The rower faces aft. The second pair of tholes is idle.
  poly=[[-.3,-1.59],[.3,-1.59],[.43,-.72],[.675,-.4],[.69,0],[.66,.56],[.59,1.08],[-.59,1.08],[-.66,.56],[-.69,0],[-.675,-.4],[-.43,-.72]]
  stop('aft rowing station',-.75,-1.22,.75,-.365)
  stop('footwell and tiller',-.05,-1.59,.3,-1.22)
  flats=[[0,.71,0,.41,0,.09],[0,0,0,.41,0,-.63]]
  can=[-.17,-1.394,90,.094,0,-.75]
  notes='Removable bearers at the forward thwart. Use the aft rowing station only. Keep the tiller and footwell to starboard of the strapped can.'
 }else if(/^punt/.test(id)){
  poly=[[-.47,-1.4],[.47,-1.4],[.49,-.25],[.71,.02],[.65,.95],[.58,1.5],[-.58,1.5],[-.65,.95],[-.71,.02],[-.49,-.25]]
  stop('mid rowing station',-.79,-.38,.79,.025)
  stop('tiller',-.79,-2.1,.79,-1.35)
  stop('passage',-.02,-1.35,.49,-.38)
  flats=[[0,1.11,0,.395,0,.49],[0,.4,0,.395,0,-.1]]
  can=[-.255,-1.147,0,.06,.08,-.88]
  notes='Fore thwart bearers ahead of the mid rowing position. Stern bench, rowlocks and starboard footwell remain clear.'
 }else if(id==='oyster_skiff'){
  stop('helm and stern thwart',-.9,-2.2,.9,-1.46)
  stop('passage',.116,-1.46,.68,.59)
  flats=[[-.27,-.11,90,z,.38,-.11]]
  can=[-.43,-1.24,0,z,.3,-1.24]
  notes='Unload the removable oyster crates and bucket before using their port floor space. Retain the transom tank and the culling board.'
 }else if(id==='console_skiff'||id==='sport_skiff_mk2'){
  // The passage is needed aft of the console. Low cargo forward clears the eye ray.
  boxes.push(...e.keep.filter(k=>k.reason!=='forward sight').map(k=>k.reason==='passage'?{...k,box:[k.box[0],k.box[1],k.box[2],.255]}:k))
  const mk=id.endsWith('mk2')
  flats=mk?[[0,.637,0,z,0,1.25]]:[[0,.78,0,z,0,1.4]]
  can=[-.51,mk?-3.22:-2.86,0,z,.2,mk?-3.22:-2.86]
  notes='Single transverse pot forward of console. Access from the bow before departure. Keep the aft sole lids free.'
 }else if(/^sport_skiff/.test(id)){
  boxes.push(...e.keep)
  flats=[[-.218,-1.91,90,z,.4,-1.91]]
  can=[-.32,-2.6,0,z,.4,-2.45]
  notes='Pot to port of the stern passage. Strap the can between the pot and aft bench.'
 }else if(/^zodiac/.test(id)){
  boxes.push(...e.keep)
  can=id==='zodiac_frc'?[-.565,-2.94,0,z,-.63,-2.5]:[-.826,-3.17,90,z,-.94,-2.72]
  notes='Use the open sole abaft the crew seats. Clear the collar and outboard mounts.'
 }else return {poly}
 e.keep=boxes
 e.support=notes
 e.edgeMargin=margin
 return {poly,flats,can}
}
module.exports=small
