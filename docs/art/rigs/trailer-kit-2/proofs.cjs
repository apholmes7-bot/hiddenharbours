const raster=require('./raster.cjs')
const {project,source,tow,boat,gear}=require('./sources.cjs')
const {canvas,load,layout,png}=require('./plates.cjs')
const carry=source('carry-shellfish-kit/containers.js','',source('carry-shellfish-kit/solid.js')).CarryContainers
const frames=new Map()
function frame(look,dir,half){
  const id=look+dir+half
  if(!frames.has(id)){
    const file=project+'/Art/Sprites/Wharf/Pallets/PalletGma'+look+'_'+(half?'Half':'Full')+'_'+dir+'.png'
    frames.set(id,look==='crate'?carry.PIECES.lobsterCrate.render(half?'part':'full',dir):load(file))
  }
  return frames.get(id)
}
// A load is a separate instance. Also construct a mergeable proof mesh in
// the trailer palette, so even a flattened hull + trailer fits the limit.
function remap(load,mats){
  const rgb=r=>r.match(/\w\w/g).map(v=>parseInt(v,16))
  const mid=m=>rgb(m.ramp[Math.floor(m.ramp.length/2)])
  const slots=Object.keys(mats).filter(k=>!['lensA','lensR','panel'].includes(k))
  const names={}
  for(const [k,v] of Object.entries(load.mats)){
    const src=mid(v)
    const dist=m=>mid(mats[m]).reduce((n,c,i)=>n+(c-src[i])**2,0)
    const wood=load.stack&&{SIDE:'wood',MID:'cream',HEAD:'cream',NET:'iron'}[k]
    names[k]=wood||slots.reduce((a,b)=>dist(a)<dist(b)?a:b)
  }
  return load.faces.map(f=>({v:f.v,mat:names[f.mat],b:f.b||0}))
}
const {seats,restraint,rack}=require('./pots.cjs')
function payload(s,bay,mats,example){
  const groups=[]
  if(s.boat)groups.push({faces:remap(boat(s.boat),mats),offset:s.cradle.origin,mats})
  if(s.family==='trap'){
    const faces=remap(gear('trap'),mats)
    const load=example||rack(s,bay).cases[1]
    for(const slot of seats(bay).filter(k=>load.slots.includes(k.id))){
      const {x,y,z}=slot.anchor
      for(let j=0;j<load.tiers;j++)groups.push({faces,mats,offset:[x,y,z+j*s.pots.step]})
    }
    groups.push({faces:restraint(bay,load),mats,offset:[0,0,bay.z]})
  }
  return groups
}
function plan(bay,containers){
  const [[x0,y0],[x1],[,y1]]=bay.poly
  const X=y=>Math.round(18+(y1-y)*32),Y=x=>Math.round(14+(x-x0)*32)
  const im=canvas(X(y0)+124,Y(x1)+28,0xe7e9e0)
  im.rect(X(y1),Y(x0),X(y0)-X(y1),Y(x1)-Y(x0),0x6d7276)
  const slots=containers?bay.containerSlots.filter(k=>k.accepts.includes(containers)):bay.palletSlots
  slots.forEach(({anchor:p,width,depth},i)=>{
    const u=X(p.y+depth/2),v=Y(p.x-width/2)
    im.rect(u+1,v+1,Math.round(depth*32)-1,Math.round(width*32)-1,i%2?0x26635e:0x43585d)
    im.label(String(i+1),u+4,v+5,0xf3f4ec)
  })
  const {reach,fork}=bay.interact[0]
  if(fork){
    const y=Y(fork.to.x)
    im.rect(X(fork.to.y),y-1,X(fork.from.y)-X(fork.to.y),3,0xd8bd7c)
    im.rect(X(fork.to.y),y-5,3,11,0xd8bd7c)
    im.label('FORK '+fork.to.z.toFixed(2),X(y0)+14,y-10)
  }
  im.rect(X(reach.y)-3,Y(reach.x)-3,7,7,0xa33124)
  im.label('HAND',X(reach.y)-8,Y(reach.x)+7)
  im.label('NOSE',4,im.h-12)
  im.label('Z '+bay.z.toFixed(2)+' M',im.w-52,im.h-12)
  return im
}
function proofs(V,key,d){
  const s=V.BODIES[key],bay=d.cargo.bays[0],rows=[]
  const open=Object.fromEntries(Object.keys(d.DOORS).map(k=>[k,1]))
  const jobs=Object.keys(V.BODY)
  function shot(name,dir,o={}){
    const ctx=V.resolve({body:key,...o}), mats=V.makeMats(ctx)
    let faces=V.build(ctx)
    if(o.look&&s.cover)faces=faces.filter(f=>!['roof','barnL','barnR','ramp'].includes(f.part)&&(f.part!=='shell'||f.v.every(([x,y])=>x>0||y>s.l/2-.20)))
    const groups=[{faces,mats}]
    if(o.special)groups.push(...payload(s,bay,mats,o.example))
    if(o.tow){
      const t=tow(o.tow)
      groups.push({...t,offset:[-t.pos[0],s.pin-t.pos[1],0]})
    }
    const t=-dir*Math.PI/4,c=Math.cos(t),sn=Math.sin(t),e=40*Math.PI/180
    const proj=([x,y,z])=>[32*(x*c-y*sn),-32*((x*sn+y*c)*Math.sin(e)+z*Math.cos(e)),x*sn+y*c]
    let left=Infinity,right=-Infinity,top=Infinity,bottom=-Infinity
    function include(x,y){
      left=Math.min(x,left);right=Math.max(x,right);top=Math.min(y,top);bottom=Math.max(y,bottom)
    }
    for(const {faces,offset:[x,y,z]=[0,0,0]} of groups)
      for(const f of faces)for(const [u,v,w] of f.v)include(...proj([x+u,y+v,z+w]))
    const sprites=[]
    if(o.look){
      const crate=o.look==='crate'
      const img=frame(o.look,crate?(8-dir)%8:V.order[dir],o.half)
      const slots=crate?bay.containerSlots.filter(k=>k.accepts.includes('container.lobster_crate')):bay.palletSlots
      const count=crate?Math.min(slots.length,Math.floor(s.payload/45)):slots.length
      for(const {anchor:{x,y,z}} of slots.slice(0,count)){
        const [u,v,depth]=proj([x,y,z])
        const a=Math.round(u-img.px),b=Math.round(v-img.py)
        sprites.push({img,a,b,depth})
        include(a,b);include(a+img.w,b+img.h)
      }
    }
    const W=Math.ceil(right-left)+12,H=Math.ceil(bottom-top)+12
    const pivot={x:6-Math.floor(left),y:6-Math.floor(top)}
    const im=canvas(W,H,o.night?0x27343c:0xe7e9e0)
    im.blit({w:W,h:H,rgba:raster(dir,{W,H,pivot},groups,o.night)},0,0)
    for(const {img,a,b} of sprites.sort((p,q)=>q.depth-p.depth)) im.blit(img,a+pivot.x,b+pivot.y)
    return {name,im,night:o.night}
  }
  // Paired cardinal and diagonal rows. Keep the large sheets at reviewable widths.
  function pack(items,max){
    let row=[],w=0
    for(const v of items){
      if(row.length&&(row.length===max||w+v.im.w>1380)){rows.push(row);row=[];w=0}
      w+=v.im.w;row.push(v)
    }
    if(row.length)rows.push(row)
  }
  pack(V.order.map((k,i)=>shot(k+' / PARK',i)),4)
  pack(s.mates.map((m,i)=>shot(m.key+' / '+m.z.toFixed(2)+' / FIT ONLY',i%2?7:1,
    {tow:m.key,gear:0,paint:jobs[i%4],special:!!s.boat})),2)
  pack(jobs.slice(0,4).map((paint,i)=>shot(paint+(i===3?' / WORN':''),3,{paint,weather:i===3})),4)
  const overlay=s.removable?'RACK / ':s.cover?'CUT / ':''
  const look=s.family==='live_fish'?'FishTotes':'Groceries'
  const options={rack:s.removable,paint:s.job||'chandler'}
  pack([shot('OPEN / GEAR DOWN',1,open),shot('NIGHT / TAIL',7,{night:true}),
    shot('NIGHT / NOSE',3,{night:true})],3)
  pack([shot(overlay+'EMPTY',7,options),shot(overlay+'HALF',7,{...options,look,half:true}),
    shot(overlay+'FULL',7,{...options,look})],3)
  pack([shot(overlay+'CRATES',7,{...options,look:'crate'}),
    {name:'PLAN / GMA',im:plan(bay)}, {name:'PLAN / CRATES',im:plan(bay,'container.lobster_crate')}],3)
  const views=[['TOTES','container.research_portable_tote_65'],['TUBS','container.research_fish_tub_460'],['LUMBER','load.fleet_lumber']]
  pack(views.filter(([_,id])=>bay.containerSlots.some(k=>k.accepts.includes(id)))
    .map(([name,id])=>({name:'PLAN / '+name,im:plan(bay,id)})),3)
  if(s.boat)pack([shot('LADEN / '+s.boat,3,{special:true,paint:'fish'}),
    shot('LADEN / PROFILE',2,{special:true,paint:'red'})],2)
  if(s.pots)for(const [i,example] of d.cargo.extra.potRack.cases.entries()){
    const options={special:true,example,paint:'fish'}
    const tag=['WORKING',example.withinPayload?'FULL':'REJECT / OVER BY '+(-example.marginKg)+' KG','CENTRED'][i]
    const choice={...bay,containerSlots:seats(bay).filter(k=>example.slots.includes(k.id))}
    const facts=canvas(165,115,0xe7e9e0)
    const accent=example.withinPayload?0x26635e:0xa33124
    facts.rect(0,0,facts.w,19,accent)
    facts.label(example.withinPayload?(i===0?'NORMAL LOAD':'FIVE TIERS'):'OVER PAYLOAD',6,4,0xf3f4ec,2)
    for(const [j,line] of [
      'STACK      '+example.stackM.toFixed(2)+' M',
      'TOP Z      '+example.topZ.toFixed(2)+' M',
      'TRAPS      '+example.kg+' KG',
      'GROSS      '+example.gross+' KG',
      'CG Z       '+example.cgZ.toFixed(3)+' M',
      'TONGUE     '+example.hitchKg.toFixed(1)+' KG'
    ].entries())facts.label(line,5,24+j*15,0x27343c,2)
    pack([shot(tag+' / '+example.tiers+' HIGH / '+example.count+' POTS',7,options),
      shot('PROFILE / '+example.kg+' KG / '+example.stackM.toFixed(2)+' M',2,options),
      shot('HEADBOARD / '+example.gross+' KG GROSS',3,options),
      {name:'PLAN / '+example.slots.length+' STACKS',im:plan(choice,'trap.lobster')},
      {name:'ESTIMATES / TOW OFF',im:facts}],5)
  }
  if(s.tank)pack([0,.5,1].map(fill=>shot('LIQUID / '+Math.round(fill*s.tank)+' L',7,{fill,section:true,paint:'fuel'})),3)
  const sheet=layout(key.replaceAll('_',' ')+'   /   '+s.l.toFixed(2)+' M'+(s.boat==='fast'?' / SPECIALIST DRAWING':''),rows)
  return [png(sheet,1),png(sheet,4)]
}
module.exports={proofs,payload}
