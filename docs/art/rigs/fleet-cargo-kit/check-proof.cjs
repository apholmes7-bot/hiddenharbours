// Validate indexed, unfiltered plates directly so a filtered resample, palette
// leak, damaged chunk, LFS pointer or missing body is a loud error.
const assert=require('node:assert/strict')
const fs=require('node:fs')
const path=require('node:path')
const zlib=require('node:zlib')
const {hosts,source}=require('./source.cjs')
const {art}=require('./compose.cjs')
const proof=path.join(__dirname,'proof')
const palette=Buffer.from(art.colors.join('').replaceAll('#',''),'hex')
function read(name,n){
  const file=fs.readFileSync(path.join(proof,name+'-'+n+'x.png'))
  assert.equal(file.subarray(0,8).toString('hex'),'89504e470d0a1a0a')
  let w,h,p
  const chunks=[]
  for(let i=8;i<file.length;){
    const end=i+8+file.readUInt32BE(i),tag=file.toString('ascii',i+4,i+8)
    const data=file.subarray(i+8,end)
    assert.equal(zlib.crc32(file.subarray(i+4,end)),file.readUInt32BE(end))
    chunks.push(tag)
    if(tag==='IHDR'){
      w=data.readUInt32BE();h=data.readUInt32BE(4)
      assert.deepEqual([...data.subarray(8)],[8,3,0,0,0])
    }
    if(tag==='PLTE')assert.deepEqual(data,palette)
    if(tag==='IDAT')p=zlib.inflateSync(data)
    i=end+4
  }
  assert.deepEqual(chunks,['IHDR','PLTE','IDAT','IEND'])
  assert.equal(p.length,(w+1)*h)
  return {w,h,p}
}
const all=['loads',...hosts.map(h=>source(h).meta.id)]
for(const name of all){
  const a=read(name,1),b=read(name,4)
  assert.equal(b.w,a.w*4);assert.equal(b.h,a.h*4)
  const row=Buffer.alloc(b.w+1)
  for(let y=0;y<a.h;y++){
    assert.equal(a.p[y*(a.w+1)],0)
    for(let x=0;x<a.w;x++){
      const k=a.p[y*(a.w+1)+x+1]
      assert(k<art.colors.length)
      row.writeUInt32LE(k*0x01010101,x*4+1)
    }
    for(let j=0;j<4;j++){
      const start=(y*4+j)*row.length
      assert(b.p.subarray(start,start+row.length).equals(row),name+' row '+y)
    }
  }
}
console.log(all.length+' plate pairs measured at 1x and 4x')
