const {art,mesh}=require('../fleet-cargo-kit/compose.cjs')
const {crate,pot}=require('./layout.cjs')
require('../deck-loop-kit/Art/isoSolid.js')
require('../deck-crate-kit/deckCrateRig.js')
const slats=DeckCrate.faces().map(f=>({...f,mat:({LID:'tan',WOOD:'wood',POST:'cream'})[f.mat]||'iron'}))
function material(m){
 for(const [pattern,k] of [[/glass|glas|window/,'glass'],[/wood|teak|board/,'wood'],[/boot|bottom|iron|dark|moto|blk|rub/,'iron'],
 [/safe|orng|gold|yell|lamp/,'amber'],[/red|tube|rust/,'red'],[/cream|white|trim|roof|house/,'white'],
 [/deck|sole|buff|seat|rope|grip/,'tan'],[/hull|paint|navy|blue/,'blue'],[/green|net/,'green']])if(pattern.test(m))return k
 return 'steel'
}
const body=faces=>Array.from(faces,f=>({v:Array.from(f.v,v=>Array.from(v)),mat:material(f.mat),db:f.db}))
function freight(doc,load){
 const slots=doc.cargo.bays.flatMap(b=>[...b.containerSlots,...b.palletSlots])
 const out=[]
 for(const {key,n,slot} of load.items){
  const s=slots.find(s=>s.id===slot)
  for(let i=0;i<n;i++)out.push(...art.place(key===crate?slats:mesh(key===pot?'trap.lobster':key),{...s.anchor,z:s.anchor.z+i*(key===pot?.51:0)},s.heading))
 }
 return out
}
module.exports={body,freight,art}
