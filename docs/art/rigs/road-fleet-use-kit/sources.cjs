'use strict'
const fs=require('node:fs'),vm=require('node:vm')
process.chdir(__dirname)
const read=p=>fs.readFileSync('../'+p,'utf8')
const files=pattern=>fs.globSync(pattern,{cwd:'..'}).sort()
const sources=[]
for(const file of files('{gameplay/vehicles/*,gameplay/dwellings/camperIsoRig.*,road-fleet-kit-2/*/*,trailer-kit-2/*/*}.gameplay.json')){
 const a=JSON.parse(read(file)), rig=a.rig||'modern3500.rig.js'
 const path=rig.includes('/')?rig:file.startsWith('trailer-')?file.replace(/[^/]+$/,rig):files('**/'+rig)[0]
 const box={}
 // Expose closure locals for measurement only. Leave constructors and draw order intact.
 const symbol=a.exportSymbol||'ModernTruck3500'
 const src=read(path).replace(/^  *root\.\w+\s*=\s*\{/gm, m=>m+" build,resolve,makeMats:typeof makeMats==='function'?makeMats:null,")
 vm.runInNewContext(src,box,{filename:path})
 const r=box[symbol]
 const names={AeroSemiIso:'aero_semi',AmphibIso:'otter_8x8',AtvIso:'enduro_250 trike_200 utility_quad',BoxIso:'cabover_box',ClassicSemiIso:'classic_semi',ConvBoxIso:'conv_box',FamilyVanIso:'family_van',ForkliftIso:'forklift',SedanIso:'sedan_4door',SuvIso:'suv_4door',TractorIso:'compact_tractor',VanIso:'hightop_van',VehicleIso:'dually_3500'}
 for(const [body,b] of Object.entries(a.bodies||{default:a})){
  const id=b.id||(symbol==='CamperIso'?a.variant==='clipper'?'dwelling.camper_clipper':'camper.nmc_camp_a6':symbol==='TrailerIso'?'vehiclemesh.trailer_'+body.replace(/(\d+)/,'_$1'):'vehicle.'+(names[symbol]?.split(' ')[['dirtbike','trike','quad'].indexOf(body)]||names[symbol]||symbol.replace('ModernTruck','modern_')))
  const opts={weather:0,variant:a.variant,...(a.bodies?{body}:{}),stand:0,lean:0,awning:false,windows:symbol==="VanIso",screen:symbol==="AmphibIso"}
  const state=o=>r.resolve({...opts,...o})
  const mesh=o=>r.build(state(o))
  sources.push({file,path,id,b,r,mesh,state,body})
 }
}
module.exports={sources,read}
if(require.main===module)for(const s of sources){
 try{const f=s.mesh(); console.log(s.id,f.length,[...new Set(f.map(x=>x.mat))].join(','),Object.keys(s.state()).filter(k=>/^(d[A-Z]|gate|slide|rollup|barn|swing|door|tail|lift|ramp)/.test(k)).join(' '))}
 catch(e){console.log(s.id,e.message)}
}
