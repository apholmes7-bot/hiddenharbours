// Closed structural schema. Also usable on the embedded cargo of a new rig.
const assert=require('node:assert/strict')
const num=Number.isFinite, text=x=>typeof x==='string'&&x.trim().length>0
const nonnegative=x=>num(x)&&x>=0, positive=x=>num(x)&&x>0
const id=x=>text(x)&&/^[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*$/.test(x)
const integer=x=>Number.isInteger(x)&&x>0
const oneOf=(...values)=>x=>values.includes(x)
const list=(item,min=0,max=Infinity)=>({item,min,max})
const point={x:num,y:num,z:num}
const directions=list(oneOf('N','NE','E','SE','S','SW','W','NW'),1,8)
const side=oneOf('left','right','front','rear')
const fork={slot:id,from:point,to:point,visible_facings:directions,transfer:oneOf('direct','relay')}
const access={id,action:oneOf('storage'),label:text,prompt:text,area:oneOf('road'),at:point,reach:point,side,
  kind:oneOf('tailgate','rear_doors','side_door','curtain_side','liftgate','roll_up','ramp','lid','open'),
  width:positive,height:positive,visible_facings:directions,state:list(text),
  clearAt:x=>nonnegative(x)&&x<=1,fork:{nullable:fork}}
const slot={id,anchor:point,heading:x=>num(x)&&x>=0&&x<360,access:id,side,width:positive,depth:positive,
  accepts:list(id,1),stack:integer,excludes:list(id),draw:oneOf('deck','inside')}
const cut={ghost:{loading:list(text,1)},gate:{loading:list(text,1)},shows:{loading:text}}
const bay={id,floorType:oneOf('flat','box','pickup','boot','rack'),cover:oneOf('open','covered','enclosed','refrigerated'),
  poly:list(list(num,2,2),3),z:nonnegative,clearHeight:positive,tieDowns:list(point),
  loose:{litres:nonnegative,kg:nonnegative},palletSlots:list(slot),containerSlots:list(slot),
  interact:list(access,1),cutaway:{nullable:cut}}
const cargo={payloadKg:nonnegative,basis:text,axles:list({kind:oneOf('front','rear','pin','bogie'),y:list(num,1)}),bays:list(bay)}
const root={schema:oneOf('fleet-cargo/1'),id,rig:text,sidecar:text,pick:text,
  derivedFromRigSha256:x=>text(x)&&/^[0-9a-f]{64}$/.test(x),cargo}
const load={width:positive,depth:positive,height:positive,kg:positive,stack:integer,source:text}
function validate(x,s=root,path='root'){
  if(typeof s==='function')return assert(s(x),path+' invalid '+JSON.stringify(x))
  if(s.nullable)return x===null?undefined:validate(x,s.nullable,path)
  if(s.item){
    assert(Array.isArray(x)&&x.length>=s.min&&x.length<=s.max,path+' array length')
    return x.forEach((v,i)=>validate(v,s.item,path+'['+i+']'))
  }
  assert(x&&typeof x==='object'&&!Array.isArray(x),path+' object')
  for(const k of Object.keys(x)){
    if(s===cargo&&k==='extra'){assert(x.extra&&typeof x.extra==='object'&&!Array.isArray(x.extra));continue}
    assert(Object.hasOwn(s,k),path+' unknown '+k)
  }
  for(const [k,rule] of Object.entries(s))validate(x[k],rule,path+'.'+k)
}
module.exports={validate,cargo,load,id}
