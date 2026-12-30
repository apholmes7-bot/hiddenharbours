module.exports=function publish({bodies,records,emit,json,mats,yard,raster}){
  const assert=require('node:assert/strict'),crypto=require('node:crypto')
  const ids=['yard.village_service',...Object.values(records).map(r=>r.id)]
  assert.equal(new Set(ids).size,ids.length)
  ids.forEach(id=>assert.match(id,/^[a-z]+\.[a-z][a-z0-9_]*$/))
  const grep=require('node:child_process').spawnSync('git',['grep','-I','-l','-w','-F',...ids.flatMap(id=>['-e',id]),'origin/main','--',':/'],{encoding:'utf8'})
  assert.equal(grep.status,1,grep.stdout+grep.stderr)
  const code='globalThis.BoatsAshoreIso=('+yard+')({\n'+Object.keys(bodies).map(k=>JSON.stringify(k)+':'+JSON.stringify(bodies[k])).join(',\n')+'\n},'+JSON.stringify(mats)+','+raster+')\n'
  const ctx={}
  require('node:vm').runInNewContext(code,ctx)
  const V=ctx.BoatsAshoreIso
  require('./audit.cjs')(V,records)
  for(const k of 'W H PX pivot defaultElev DIRS order KEY KEYLINE_DEFAULT GAIN BIAS LN BAYER F MATS BODY BODIES cellOf cellFor pivotFor list resolve assembly build mesh anchors project render makeMats'.split(' '))assert(k in V,k)
  emit('ashore.rig.js',code)
  const meta={rig:'ashore.rig.js',exportSymbol:'BoatsAshoreIso',derivedFromRigSha256:crypto.createHash('sha256').update(code).digest('hex')}
  let links=''
  for(const [key,r] of Object.entries(records)){
    const title=key.replaceAll('_',' ')
    r.frame={units:'m',axes:'+x starboard +y bow/uphill +z up',cell:V.cellOf(key)}
    const common={...meta,kind:r.kind,label:title}
    emit(key+'.gameplay.json',json({...common,...r}))
    emit(key+'.contract.json',json({...common,body:key,sidecar:key+'.gameplay.json',bake:{scale_px_per_m:32,dirs:8,order:V.order,camera:{elev_deg:40,step_deg:45},keyline:{default:false},shading:{gain:V.GAIN,bias:V.BIAS,dith:0},cells:{[key]:r.frame.cell}},weather:[false,true],axes:r.axes}))
    links+='<li><a href="'+key+'.html">'+title+'</a></li>'
    emit(key+'.html',`<!doctype html><meta charset=utf-8><title>${title}</title>
<style>body{font:16px system-ui;background:#e7e9e0;color:#27343c;margin:2em}canvas,img{image-rendering:pixelated}label,a{margin-right:1em}canvas{display:block;background:#d5d8cf;margin:1em 0}</style>
<a href="harness.html">Inventory</a><a href="${key}.gameplay.json">Measurements</a><a href="${key}-4x.png">4×</a>
<h2>${title}</h2><form><label>Heading <input type=range max=7 value=1 id=turn></label><label><input type=checkbox id=aged>Weathered</label>${r.frameOnly?'<label><input type=checkbox name=bows>Frame only</label>':''}</form>
<canvas></canvas><img src="${key}-1x.png" alt="Placement views"><script src="ashore.rig.js"></script>
<script>
const V=BoatsAshoreIso,body='${key}',c=document.querySelector('canvas'),form=document.querySelector('form')
const {W,H}=V.cellOf(body)
c.width=W;c.height=H
for(const [name,a] of Object.entries(V.BODIES[body].axes))form.insertAdjacentHTML('beforeend','<label>'+name+'<input type=range max=100 name="'+name+'" value="'+100*a.rest+'"></label>')
function draw(){
const o={body,weather:aged.checked}
o.frameOnly=form.elements.bows?.checked;for(const k in V.BODIES[body].axes)o[k]=form.elements[k].value/100
c.getContext('2d').putImageData(new ImageData(V.render(+turn.value,o),W,H),0,0)
}
form.oninput=draw;draw()
</script>\n`)
  }
  emit('harness.html','<!doctype html><meta charset=utf-8><title>Boats ashore</title><style>body{font:16px/1.7 system-ui;margin:3em;background:#e7e9e0}ul{columns:3}a{color:#27343c}</style><h1>Boats ashore</h1><a href="hand_slip.html">Default hand launch</a> · <a href="village_service-1x.png">Paid service</a> · <a href="village_service-4x.png">4×</a> · <a href="winter_yard-1x.png">Winter yard</a><ul>'+links+'</ul>\n')
}
