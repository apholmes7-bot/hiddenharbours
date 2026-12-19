const {rows}=require('./layout.cjs'),{art}=require('./art.cjs')
const fs=require('fs'),z=require('zlib'),assert=require('assert/strict')
function read(file){
 const b=fs.readFileSync('proof/'+file+'.png')
 assert.equal(b.readUInt8(25),3)
 const w=b.readUInt32BE(16),h=b.readUInt32BE(20)
 let data=[]
 for(let i=8;i<b.length;){
  const n=b.readUInt32BE(i),key=b.toString('ascii',i+4,i+8),v=b.subarray(i+8,i+8+n)
  if(key==='PLTE')assert.equal(v.toString('hex'),art.colors.join('').replaceAll('#','').toLowerCase())
  if(key==='IDAT')data.push(v)
  assert.equal(z.crc32(b.subarray(i+4,i+8+n)),b.readUInt32BE(i+8+n))
  i+=n+12
 }
 const pixels=z.inflateSync(Buffer.concat(data))
 assert.equal(pixels.length,(w+1)*h)
 return {w,h,pixels}
}
const names=['helm'],expected=new Map()
for(const {id,length,def} of rows){
 names.push(id+'-plan')
 const step=length>45?1:length>19?2:4
 const e=require('./'+(def?'boat.':'hull.')+id+'.json').cargo.extra
 for(let i=0;i<8;i+=step){
  const name=id+'-'+'n ne e se s sw w nw'.split(' ')[i]
  names.push(name)
  expected.set(name,{step,count:1+Object.keys(e.loads).length})
 }
}
assert.equal(fs.readdirSync('proof').length,names.length*2)
for(const name of names){
 const a=read(name+'-1x'),b=read(name+'-4x')
 assert.equal(a.w*4,b.w);assert.equal(a.h*4,b.h)
 if(expected.has(name)){
  const {step,count}=expected.get(name)
  const runs=(n,at)=>{let r=0;for(let i=1;i<n;i++)if(at(i)&&!at(i-1))r++;return r}
  assert.equal(runs(a.h,i=>i>27&&a.pixels[i*(a.w+1)+2]),count,name+' load rows')
  assert.equal(runs(a.w,i=>a.pixels[29*(a.w+1)+i+1]),step,name+' headings')
 }
 const line=Buffer.alloc(b.w+1)
 for(let i=0;i<a.h;i++){
  const off=i*(a.w+1)
  assert.equal(a.pixels[off],0)
  for(let j=0;j<a.w;j++){
   const c=a.pixels[off+1+j]
   assert(c<art.colors.length)
   line.writeUInt32LE(c*0x01010101,1+j*4)
  }
  for(let y=4*i;y<4*i+4;y++)assert(line.equals(b.pixels.subarray(y*line.length,(y+1)*line.length)),name)
 }
}
console.log(names.length,'indexed pairs')
