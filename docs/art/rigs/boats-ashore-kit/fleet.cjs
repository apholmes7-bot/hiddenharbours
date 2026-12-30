const fs=require("node:fs"),walks=fs.readdirSync(__dirname+"/../gameplay").filter(k=>k.endsWith(".walk.json")).map(k=>require("../gameplay/"+k))
const {source,boat,bounds}=require('../trailer-kit-2/sources.cjs')
const paired={dory:'dory',punt:'punt',oyster_skiff:'oyster',sport_skiff:'sport',bowrider:'bowrider',go_fast:'fast'}
const stems={dory_outboard:'dory',punt_upgraded:'punt',console_skiff:'console',sport_skiff_twin:'sportSkiffMk2',
  express_cruiser:'cruiser',coast_guard_lifeboat:'lifeboat',sea_kayak:'paddleCraft',canoe:'paddleCraft',
  sloop_30:'sail-rig-kit/sloop-30/sloop',sloop_88:'sail-rig-kit/sloop-88/sloop88',sailing_dinghy:'dinghy',
  island_landing_craft:'landingCraft',banks_schooner:'bankSchooner'}
const cache={}
function load(D){
  const id=D.id.split('.')[1],lob=/^lobster_(inshore|standard|offshore)_/.test(id)
  let stem=lob?'lobsterBoatVariants':id.startsWith('zodiac')?'zodiac':id.startsWith('sport_fisher')?'sportFisher':stems[id]||id.replace(/_(.)/g,(_,c)=>c.toUpperCase())
  const file=stem+'IsoRig'+(stem==='sportFisher'?'2':'')+'.js'
  const extra=({lobsterBoat:'matsFor',lobsterBoatVariants:'matsFor',capeIslander:'palette',coastalPacket:'MATS',tanker:'MATS',sportSkiffMk2:'F,palette',console:'F,palette',zodiac:'facesOf,MATS'})[stem]||(stem.includes('/')?'palette':'')
  let g,dwl,beam,variant
  if(paired[id]||id==='punt_upgraded'){
    g=boat(paired[id]||'punt')
    const v=Object.values(source(g.file))[0]
    dwl=v.DWL??v.byId?.(v.hullIds[0]).DWL
    beam=walks.find(w=>w.rig===g.file)?.beam_m
  }else{
    const ctx=cache[file]??=source(file,extra),p=ctx.inspect
    const V=Object.values(ctx).filter(v=>v!==p).at(-1)
    if(V.byId){
      const name=V.hullIds.length===1?V.hullIds[0]:id.split('_').at(-1)
      const h=V.byId(id==='sea_kayak'?id:name)
      const w=walks.find(w=>w.hull===h.id)||walks.find(w=>w.rig===file)
      dwl=h.DWL;beam=w.beam_m
      if(!D.L){D.L=w.loa_m;D.draft=dwl}
      g={faces:h.faceList({}),mats:h.matsFor(h.defaultScheme).MATS}
    }else if(stem==='zodiac'){
      variant=id.slice(7)
      g={faces:p.facesOf(V.BUILDS[variant]).F,mats:p.MATS}
    }else{
      if(lob){
        const [,size,style,region]=id.split('_')
        variant={size,style,region}
        beam=V.hullMeta(variant).beam
      }
      dwl=V.DWL
      g={faces:p.F||V.faces(variant),mats:p.MATS||p.palette?.({}).mats||p.matsFor().MATS}
    }
  }
  const {lo,hi}=bounds(g.faces)
  for(const f of g.faces)if(!g.mats?.[f.mat]?.ramp)throw Error(id+' '+f.mat)
  const keel=/dory|punt|scow|landing|mussel|canoe|kayak|jet_ski/.test(id)?'flat':/sloop|schooner|tug|trawler|dragger|seiner|packet|tanker|carrier|lobster|cape/.test(id)?'full':'skeg'
  Object.assign(D,{file:g.file||file,variant,beam:beam||hi[0]-lo[0],dwl,keel,tandem:['bowrider','go_fast'].includes(id)?id==='go_fast'?'specialist':'fit':'no',lo,hi})
  return g
}
module.exports={load,extras:{banks_schooner:358000,sailing_dinghy:250,mussel_boat:null,lobster_carrier:null,island_landing_craft:null}}
