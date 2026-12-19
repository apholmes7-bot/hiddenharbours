// Produce the fleet and both launch tables from the committed sidecars.
const fs=require('node:fs'),assert=require('node:assert/strict')
process.chdir(__dirname)
const fleet=require('./fleet.json')
const launches=fs.readdirSync('.').filter(k=>k.startsWith('launch_')&&k.endsWith('.gameplay.json')).map(k=>require('./'+k))
const n=x=>x.toFixed(3)
assert.equal(launches.length,6)
function table(profile){
  const row=r=>{
    const p=r.profiles[profile],a=p.release
    const ref=profile==='launch'?r.stockLaunch.release:a
    return '| '+[r.hulls[0],r.parent.split('trailer_')[1],n(ref.depth),n(-ref.rear),n(p.extension),n(-a.rear),n(-a.exhaust),n(a.fromCrestAtHigh),n(a.fromCrestAtLow),a.possibleAtHigh?'Release':'Stop'].join(' | ')+' |'
  }
  return ['| Hull | Trailer | Depth | Stock rear | Extension | Rear | Exhaust | High | Low | Result |',
    '|---|---|---:|---:|---:|---:|---:|---:|---:|---|',...launches.map(row)].join('\n')
}
const routes=Object.values(fleet).map(d=>{
  const a=d.ashore,k=d.id.slice(5)
  const via=a.method==='village_service'?'Paid service on '+a.profile+' slip, [rail]('+a.carriage+'.html) and [yard trailer]('+a.carrier+'.html)':a.method.replaceAll('_',' ')+' — '+a.reason
  const winter=d.winter.cover?'[Covered]('+d.winter.cover+'.html)':'[Open under repair](stand_'+k+'.html)'
  return '| '+[d.id,via,winter].join(' | ')+' |'
})
const section=['<!-- measured -->','### village slip: hand launch and carriage only','',
 '15% grade (8.53°), 20 m horizontal run, 3 m fall, toe −0.8 m. Each stock rig reaches the tyre stop first. The long tandem also runs beyond the toe at high water.','',table('village'),'',
 '### Launch-grade slip','','26.5% grade (14.84°), 20 m horizontal run, 5.3 m fall, toe −3.1 m. The longest required aft axle station is 18.868 m at low water. The four smaller pairs keep their original hitch spacing. The tandem results use the extensions shown.','',table('launch'),'',
 '## Ways ashore and winter placement','',
 'The paid sets pair a fitted rail carriage and fixed capstan with the matching hydraulic trailer and a shared tractor. Every repair uses the matching stand set, a washer and spare gear alongside. The winter column gives the default scene.','',
 '| Hull | Way ashore and reason | Winter |','|---|---|---|',...routes,'<!-- /measured -->'].join('\n')
const before=fs.readFileSync('README.md','utf8')
const after=before.replace(/<!-- measured -->[\s\S]*?<!-- \/measured -->/,()=>section)
assert(after.includes(section))
if(process.argv.includes('--write'))fs.writeFileSync('README.md',after)
else assert.equal(before,after,'Stale README measurements')
