// Run with no arguments for the whole fleet, or body names for a spot check.
const fs=require('node:fs')
const path=require('node:path')
const {hosts,art,prepare,manifest,aboard,mesh,loads}=require('./compose.cjs')
const {Plate,render}=require('./raster.cjs')
const folder=path.join(__dirname,'proof')
fs.mkdirSync(folder,{recursive:true})
const dirs=['N','NE','E','SE','S','SW','W','NW']
const title=s=>s.replaceAll('_',' ').toUpperCase()
const serial=i=>String(i).padStart(2,'0')
function write(file,p){
  for(const n of [1,4])fs.writeFileSync(path.join(folder,file+'-'+n+'x.png'),p.png(n))
}
function heading(p,s,detail){
  p.rect(12,12,6,16,19)
  p.label(s,26,13,8,2)
  p.label(detail,p.w-14-detail.length*6,17,4)
}
function drawPlan(h,containers=false){
  const b=h.data.BODY.collider_bbox
  const bays=h.doc.cargo.bays
  const access=bays.flatMap(b=>b.interact)
  const points=access.flatMap(a=>[a.reach,...(a.fork?[a.fork.from]:[])])
  const minY=Math.min(...b.y,...points.map(p=>p.y))
  const maxY=Math.max(...b.y,...points.map(p=>p.y))
  const half=Math.max(b.x[1],...points.map(p=>Math.abs(p.x)))
  const p=new Plate(Math.ceil(32*(maxY-minY))+44,Math.ceil(64*half)+28,1)
  const X=y=>Math.round((y-minY)*32)+14,Y=x=>Math.round((x+half)*32)+14
  p.rect(X(b.y[0]),Y(b.x[0]),32*(b.y[1]-b.y[0]),64*b.x[1],6)
  for(const ax of h.doc.cargo.axles)for(const y of ax.y) {
    for(const s of [-1,1])p.rect(X(y)-5,Y(b.x[1]*s)-3,10,6,0)
  }
  const center=Y(0)
  for(let j=0;j<4;j++)p.rect(X(maxY)+11+2*j,center-7+2*j,2,14-4*j,4)
  for(const bay of bays){
    // Horizontal scan in plan. The nose points right. Keep the wheel tubs.
    const poly=bay.poly
    for(let i=0;i<p.w;i++){
      const y=(i-14+.5)/32+minY, cuts=[]
      poly.forEach(([x1,y1],k)=>{
        const [x2,y2]=poly[(k+1)%poly.length]
        if((y1>y)!==(y2>y))cuts.push(Y(x1+(x2-x1)*(y-y1)/(y2-y1)))
      })
      cuts.sort((a,b)=>a-b)
      for(let k=0;k<cuts.length;k+=2)p.rect(i,cuts[k],1,cuts[k+1]-cuts[k],0)
    }
    const pallets=bay.palletSlots.length&&!containers
    const slots=pallets?bay.palletSlots:bay.containerSlots.filter(q=>q.id.match(/_c\d+$/))
    for(const [i,q] of slots.entries()){
      const x=X(q.anchor.y),y=Y(q.anchor.x)
      const w=Math.round(q.depth*32)-2,d=Math.round(q.width*32)-2
      p.rect(x-Math.floor(w/2),y-Math.floor(d/2),w,d,pallets?12:3)
      if(d>10)p.label(serial(i+1),x-5,y-3,pallets?0:8)
    }
    for(const a of bay.interact){
      const x=X(a.reach.y),y=Y(a.reach.x)
      p.rect(x-5,y-2,11,5,19);p.rect(x-2,y-5,5,11,19)
      if(!containers&&a.fork){
        const {from,to}=a.fork
        for(const s of [-1,1]){
          const r=Y(from.x+s*.30)
          p.rect(X(from.y),r-1,X(to.y)-X(from.y),3,20)
          p.rect(X(to.y)-3,r-2,4,5,8)
        }
        p.rect(X(from.y),Y(from.x-.3),3,21,20)
      }
    }
  }
  return p
}

function samples(h) {
  let example=h,shift,implement=h.data.FORKS
  const plate=h.data.TOW?.fifth_wheel
  if(plate) {
    example=prepare(hosts.find(([n])=>n==='trailer_flatbed_28'))
    shift={x:0,y:plate.coupling_point[1]-example.data.BODY.kingpin_y,z:0}
  }
  const plan=manifest(example.doc),noBay=!plan.length
  const crates=example.doc.cargo.bays.flatMap(b=>b.containerSlots)
    .filter(s=>s.accepts.includes('container.lobster_crate'))
    .map(slot=>({slot,key:'container.lobster_crate',n:Math.min(slot.stack,2)}))
  function scene(level,open=false,cut=false,alt=false){
    const faces=h.body(open,cut,implement?{forks:1,lift:(.3-implement.fork_heel[2])/implement.travel_m}:{})
    if(implement&&level){
      const [x,y]=implement.fork_heel
      faces.push(...art.place(mesh('palletload.fish_totes',level===1),{x,y:y+.6095,z:.3-.105}))
    } else if(!noBay){
      const inside=example.doc.cargo.bays[0].cutaway
      const freight=level&&(!inside||open||cut)?aboard(alt&&crates.length?crates:plan,level===1):[]
      if(plate)faces.push(...art.place(example.body(false,false,{gear:0}).concat(freight),shift))
      else faces.push(...freight)
    }
    return faces
  }
  const inside=!!example.doc.cargo.bays[0]?.cutaway
  const active=example.doc.cargo.bays.some(b=>b.interact.some(x=>x.state.length))
  const full=scene(2,false,inside)
  const hero=implement?3:1
  const items=[
    ['EMPTY',render(scene(0),hero)],
    [noBay&&!implement?'NO RACK':'HALF'+(inside?' / CUT':''),render(scene(1,false,inside),hero)],
    [noBay&&!implement?'NO STOWAGE':'FULL'+(inside?' / SHUT':''),render(scene(2),hero)],
    [active?'OPEN'+(inside?' / CUT':''):plate?'COUPLED':implement?'CARRIED':'REAR',render(scene(2,true,inside),0)],
    ...dirs.map((dir,i)=>[dir+(inside?' / LOADED CUT':''),render(full,i)]),
    [inside?'OPEN / THROUGH DOOR':plate?'PIN / 28 FT':implement?'ON FORKS':'REAR QUARTER',render(scene(2,true),7)],
    [crates.length?'CRATES / '+crates.reduce((n,q)=>n+q.n,0):active?'LOADING':'SIDE',render(scene(2,true,inside,true),active?1:2)]
  ]
  return {items,example,plate,implement}
}

function sheet(h,i){
  const {items,example,plate,implement}=samples(h)
  const plans=[drawPlan(example),drawPlan(example,true)]
  const cw=Math.max(186,...items.map(([,p])=>p.w+20),...plans.map(p=>p.w+12))
  const rows=Array.from({length:4},(_,i)=>Math.max(128,...items.slice(i*4,i*4+4).map(([,p])=>p.h+36),
    i===3?plans[0].h+41:0))
  const width=4*cw+20,height=rows.reduce((a,b)=>a+b,0)+92
  const p=new Plate(width,height)
  const {payloadKg,bays}=h.doc.cargo
  const dims=bays.map(b=>b.z).join(' / ')
  const detail=plate?'28 FT PUP / TRAILER LOAD ONLY':implement?'FORK CARRIAGE / NO STORAGE':
    !bays.length?'SADDLE ONLY':payloadKg+' KG / DECK '+dims+' M'
  heading(p,serial(i+1)+' / '+title(h.name),detail)
  let y=40
  const panels=items.concat([[example.doc.cargo.bays.some(b=>b.palletSlots.length)?'PLAN / PALLETS':'PLAN / HAND',plans[0]],
    ['PLAN / CONTAINERS',plans[1]]])
  for(const [j,[label,q]] of panels.entries()){
    const x=7+(j%4)*(cw+2),rh=rows[Math.floor(j/4)]
    p.rect(x,y,cw,rh,1)
    p.label(label,x+10,y+9,j<4?21:4)
    p.stamp(q,x+(cw-q.w)/2,y+16+(rh-16-q.h)/2)
    if(j%4===3)y+=rh+2
  }
  const footer=height-26
  p.label('32 PX/M   /   40 DEG   /   NOSE RIGHT IN PLAN',14,footer,4)
  if(example.doc.cargo.bays.length){
    p.label('+ WALKER',width-355,footer,19)
    const fork=example.doc.cargo.bays[0].interact[0].fork
    p.label(fork?'FORK TIPS AT '+fork.to.z+' M':'HAND ONLY',width-280,footer,20)
    p.label('SLOTS IN LOAD ORDER',width-132,footer,8)
  } else p.label('NO PERMANENT BAY',width-116,footer,19)
  write(h.meta.id,p)
}
function library(){
  const items=[]
  for(const [k,l] of Object.entries(loads)){
    const name=title(k.split('.')[1].replace(/^(research|fleet)_/,''))
    if(k.startsWith('palletload.'))items.push([name+' HALF',mesh(k,true)])
    items.push([name,mesh(k)])
    if(k==='container.lobster_crate')items.push(['CRATES X2',mesh(k).concat(art.place(mesh(k),{x:0,y:0,z:l.height}))])
  }
  const p=new Plate(880,42+Math.ceil(items.length/5)*112)
  heading(p,'CARGO / LOAD SETS','32 PX/M   /   NE')
  items.forEach(([label,f],i)=>{
    const x=6+(i%5)*174,y=39+Math.floor(i/5)*112
    p.rect(x,y,172,110,1)
    const q=render(f,1)
    p.stamp(q,x+(172-q.w)/2,y+(90-q.h)/2)
    p.label(label,x+86-3*label.length,y+91,4)
  })
  write('loads',p)
}
const selection=process.argv.slice(2)
if(!selection.length||selection.includes('loads'))library()
hosts.forEach((row,i)=>{
  if(selection.length&&!selection.includes(row[0]))return
  console.log(row[0])
  sheet(prepare(row),i)
})
