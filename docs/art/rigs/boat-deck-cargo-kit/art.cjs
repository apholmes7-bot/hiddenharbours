const {art,mesh}=require('../fleet-cargo-kit/compose.cjs')
const {crate,pot,loads,fuel}=require('./layout.cjs')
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
const {locker,fishBox,drum}=require('./service.cjs')
const vm=require('vm'),fs=require('fs')
const context={IsoSolid:globalThis.IsoSolid}
vm.runInNewContext(fs.readFileSync('../deck-loop-kit/Art/deckGearRig.js','utf8')
 .replace('root.DeckGear = {','root.DeckGear = {facesOf,'),context)
const cargoMeshes={
 [crate]:slats,
 [fishBox]:context.DeckGear.facesOf('baitbox',{}).map(f=>({v:f.v,mat:f.mat==='VOID'?'iron':'teal'})),
 [drum]:require('../fleet-cargo-kit/source.cjs').goods().fuel('drum','s60',{fill:0,wear:'new'}).F
  .map(f=>({v:f.v.map(([x,y,z])=>[x,y,z+.002]),mat:f.mat==='body'?'blue':'steel'})),
 [fuel]:mesh(fuel).slice(),[locker]:[]
}
for(const x of [-.077,.077])art.box(cargoMeshes[fuel],x,0,.002,.035,.146,.365,'iron')
art.box(cargoMeshes[locker],0,0,0,.32,.24,.405,'red')
art.box(cargoMeshes[locker],0,0,.405,.32,.24,.035,'white')
for(const side of [-1,1])for(const z of [.065,.32])
 art.box(cargoMeshes[locker],0,side*.118,z,.22,.004,.04,'iron')
const {mixed,lot}=require('./service.cjs')
cargoMeshes[mixed]=lot.flatMap(([key,n,x,y,z,heading])=>
 Array.from({length:n},(_,i)=>art.place(cargoMeshes[key]||mesh(key),{x,y,z:z+i*loads[key].height},heading)).flat())
function freight(doc,load){
 const slots=doc.cargo.bays.flatMap(b=>[...b.containerSlots,...b.palletSlots])
 const out=[]
 for(const {key,n,slot} of load.items){
  const s=slots.find(s=>s.id===slot)
  if(s.anchor.z>doc.cargo.extra.deckZ+.2){
   for(const x of [-.29,.29])art.box(out,x,s.anchor.y,s.anchor.z-.075,.065,.69,.075,'wood')
  }
  for(let i=0;i<n;i++)out.push(...art.place(cargoMeshes[key]||mesh(key===pot?'trap.lobster':key),
    {...s.anchor,z:s.anchor.z+i*loads[key].height},s.heading))
 }
 return out
}
module.exports={body,freight,art}
