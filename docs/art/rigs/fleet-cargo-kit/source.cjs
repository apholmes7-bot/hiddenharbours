// Read existing geometry without changing a source file. Only expose closure-local
// functions in a private VM, as the vehicle extractor does for these older rigs.
const fs = require('node:fs')
const path = require('node:path')
const vm = require('node:vm')
const crypto = require('node:crypto')
const rigs = path.resolve(__dirname, '..')
const read = file => fs.readFileSync(path.join(rigs, file), 'utf8')
const load = id => JSON.parse(fs.readFileSync(path.join(__dirname, id + '.json')))

// The research asset is pinned outside this kit. Resolve its original id by
// stable asset identity so old drafts can be read without publishing a second key.
const data=path.resolve(__dirname,'../../../../Assets/_Project/Data')
const research=path.join(data,'GoodsModelResearch')
const bucketMeta=fs.readdirSync(research).find(file=>file.endsWith('.asset.meta') &&
  fs.readFileSync(path.join(research,file),'utf8').includes('guid: 3befe119b3c74942803924cffd46e1fa'))
if(!bucketMeta) throw Error('Missing bucket research source')
const bucketId=fs.readFileSync(path.join(research,bucketMeta.slice(0,-5)),'utf8').match(/Id: (\S+)/)[1]
const catalogId=id=>id===bucketId?'container.research_bucket':id

const canTareKg={}
for(const size of ['s5','s20']){
  const def=fs.readFileSync(path.join(data,'FuelContainers','jerry_'+size+'_gas.asset'),'utf8')
  canTareKg[def.match(/Id: (\S+)/)[1]]=Number(def.match(/TareKg: ([\d.]+)/)[1])
}

function run(ctx, file, marker, expose) {
  let src = read(file)
  if (marker) {
    if (src.split(marker).length !== 2) throw Error('Unexpected export in ' + file)
    src = src.replace(marker, expose + marker)
  }
  vm.runInNewContext(src, ctx, {filename: file})
}

function goods() {
  const c = {}
  run(c, 'deck-loop-kit/Art/isoSolid.js')
  run(c, 'deck-crate-kit/deckPotRig.js')
  run(c, 'deck-loop-kit/Art/trapIsoRig.js', 'root.TrapIso =', 'root.wire=buildWire; ')
  run(c, 'fuel-storage-kit/fuelRig.js', 'root.FuelIso =', 'root.fuel=geo; ')
  run(c, 'carry-shellfish-kit/solid.js')
  run(c, 'carry-shellfish-kit/containers.js')
  return c
}

const hosts = [
  ['dually_3500','dually-iso-kit/vehicleIsoRig'],
  ...['350','2500','3500'].map(n => ['modern_'+n,'modern'+n+'-kit/modern'+n+'.rig']),
  ['cabover_box','road-fleet-kit/boxtruck-cabover/boxIsoRig'],
  ['conv_box','road-fleet-kit/boxtruck-conventional/convBoxIsoRig'],
  ['hightop_van','road-fleet-kit/hightop-van/vanIsoRig'],
  ['aero_semi','road-fleet-kit/semi-aero/aeroSemiIsoRig'],
  ['classic_semi','road-fleet-kit/semi-classic/classicSemiIsoRig'],
  ['family_van','family-van-kit/familyVanIsoRig'],
  ['sedan_4door','sedan-kit/sedanIsoRig'],
  ['suv_4door','suv-kit/suvIsoRig'],
  ['compact_tractor','tractor-kit/tractorIsoRig'],
  ['forklift','forklift-kit/forkliftIsoRig'],
  ['otter_8x8','otter-iso-kit/amphibIsoRig'],
  ...['enduro_250','trike_200','utility_quad'].map((n,i) =>
    [n,'atv-pack/atvIsoRig',['dirtbike','trike','quad'][i]]),
  ...['flatbed','reefer'].flatMap(k => [28,53].map(n =>
    ['trailer_'+k+'_'+n,'road-fleet-kit/trailers/trailerIsoRig',k+n]))
]

function source([name, base, variant]) {
  const id = (name.startsWith('trailer_') ? 'vehiclemesh.' : 'vehicle.') + name
  const rig = base + '.js'
  const sidecar = 'gameplay/vehicles/' + fs.readdirSync(path.join(rigs,'gameplay/vehicles'))
    .find(f => f.startsWith(path.basename(base)+'.'))
  const root = JSON.parse(read(sidecar))
  const pick = variant || root.variant || 'modern3500'
  const data = root.bodies ? root.bodies[pick] : root
  const sha = crypto.createHash('sha256').update(read(rig)).digest('hex')
  const c = {}
  run(c,rig,'function build(s)', 'globalThis.raw={build,resolve,makeMats}; ')
  const api = Object.values(c).find(v => v.render)
  const pose = (opts={}) => c.raw.resolve({body:pick,...opts})
  if (pose().body !== pick || !data) throw Error('Wrong body for '+name)
  const faces = opts => c.raw.build(pose(opts))
  return {name, meta:{schema:'fleet-cargo/1',id,rig,sidecar,pick,derivedFromRigSha256:sha},
    root, data, api, pose, faces}
}
module.exports = {source, hosts, load, goods, read, catalogId, canTareKg}
