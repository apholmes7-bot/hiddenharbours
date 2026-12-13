// The trap Def supplies mass. This rack uses the actual DeckPot contact planes.
const {read,project,gear}=require('./sources.cjs')
const def=read(project+'/Data/Traps/LobsterTrap.asset')
const prop=name=>def.match(new RegExp('^  '+name+': (.+)$','m'))[1]
const potId=prop('Id'),unitKg=Number(prop('MassKg'))
const {stack,dims,hi}=gear('trap')
const step=stack.step_m, height=hi[2], normal=4, high=5
const stackHeight=n=>height+(n-1)*step
function recipe(axles){
  // Proposed component split of the original tare, including the permanent
  // cage and restraints. Keep the same centred longitudinal tare assumption.
  return {step,height,normal,high,axleKg:120*axles,rackKg:axles===1?90:125}
}
const seats=bay=>bay.containerSlots.filter(q=>q.accepts.includes(potId))
function rack(s,bay){
  const base=seats(bay),{rackKg,axleKg}=s.pots
  const frameKg=s.tare-rackKg-axleKg
  const tareParts=[
    {part:'running gear',kg:axleKg,z:s.radius},
    {part:'frame and deck',kg:frameKg,z:s.deck-.1},
    {part:'rack and restraint',kg:rackKg,z:s.deck+stackHeight(high)/2}]
  const tareZ=tareParts.reduce((v,c)=>v+c.kg*c.z,0)/s.tare
  const bogie=s.axles.reduce((v,y)=>v+y,0)/s.axles.length
  function example(tiers,slots){
    const count=slots.length*tiers,kg=count*unitKg,gross=s.tare+kg
    const cargoY=slots.reduce((v,q)=>v+q.anchor.y,0)/slots.length
    const cargoZ=s.deck+stackHeight(tiers)/2
    const cgZ=(s.tare*tareZ+kg*cargoZ)/gross
    const hitchKg=(kg*cargoY-gross*bogie)/(s.pin-bogie)
    const axleKg=gross-hitchKg
    // Level, quasi-static, no lateral support from the ball. The axle
    // group carries the roll moment. Zero inner tyre reaction at this ratio.
    const liftG=axleKg*s.track/(gross*cgZ)
    return {tiers,slots:slots.map(q=>q.id),count,kg,gross,stackM:stackHeight(tiers),
      topZ:s.deck+stackHeight(tiers),cargoZ,cgZ,hitchKg,perAxleKg:axleKg/s.axles.length,
      liftG,marginKg:s.payload-kg,withinPayload:kg<=s.payload,
      use:kg>s.payload?'rejected: over payload':tiers===normal?'normal':'restrained maximum'}
  }
  const cases=[example(normal,base),example(high,base)]
  if(s.axles.length===2)cases.push(example(high,base.slice(2,-2)))
  return {load:potId,normal,high,unitKg,massIsAssumption:prop('MassIsAssumption')==='1',
    def:'Assets/_Project/Data/Traps/LobsterTrap.asset',height,step,runnerM:dims.base,
    mode:'Restrained rack only. Keep the bay exclusive. Ordinary slots are single tier.',
    prototype:s.axles.length===1?'Five full tiers exceed payload. Use the tandem for 50.':'Centre 50 pots on the middle five rows.',
    tareParts,tareZ,cases}
}
// Separate fixed restraint sets for the two stack heights. No mesh scales
// during travel. One overband per row, end straps at the occupied extents.
function restraint(bay,example){
  const faces=[]
  function block(x,y,z,w,d,h,mat){
    const corners=[[-1,-1],[1,-1],[1,1],[-1,1]]
    const ring=t=>corners.map(([i,j])=>[x+i*w/2,y+j*d/2,z+t*h/2])
    const a=ring(-1),b=ring(1)
    const add=v=>faces.push({v,mat,b:0,part:'webbing'})
    add(a.slice().reverse()); add(b)
    for(let i=0;i<4;i++){
      const j=(i+1)%4
      add([a[i],a[j],b[j],b[i]])
    }
  }
  const rows=[...new Set(seats(bay).filter(q=>example.slots.includes(q.id)).map(q=>q.anchor.y))]
  const top=example.stackM+.012
  for(const y of rows){
    block(0,y,top,2.336,.076,.024,'red')
    for(const x of [-1.157,1.157]){
      block(x,y,top/2,.022,.076,top,'red')
      block(x*1.009,y,.31,.037,.115,.155,'iron')
      block(x*1.009,y,.35,.044,.084,.062,'galv')
    }
  }
  for(const y of [Math.min(...rows)-.364,Math.max(...rows)+.364]){
    for(const h of [.32,top-.28])block(0,y,h,2.334,.025,.095,'red')
    for(const x of [-1.157,1.157])block(x,y,top/2,.022,.025,top,'red')
  }
  return faces
}
module.exports={restraint,rack,recipe,seats,stackHeight,unitKg,potId}
