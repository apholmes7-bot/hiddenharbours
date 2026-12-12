// Indexed PNG sheets and a small grid alphabet. One source pixel is always
// one plate pixel. The second plate repeats each sample in both dimensions.
const {deflateSync,inflateSync,crc32}=require('node:zlib')
const fs=require('node:fs')
function u32(v){const b=Buffer.alloc(4);b.writeUInt32BE(v);return b}
function chunk(name,data){
  const bytes=Buffer.concat([Buffer.from(name),data])
  return Buffer.concat([u32(data.length),bytes,u32(crc32(bytes))])
}
function png(im,scale){
  const {w,h,rgba}=im, colors=new Map(),pal=[],row=w*scale+1
  const data=Buffer.alloc(row*h*scale)
  for(let j=0;j<h;j++){
    const start=j*row*scale
    for(let i=0;i<w;i++){
      const p=4*(i+j*w), k=(rgba[p]<<16)|(rgba[p+1]<<8)|rgba[p+2]
      if(!colors.has(k)){colors.set(k,colors.size);pal.push(rgba[p],rgba[p+1],rgba[p+2])}
      data.fill(colors.get(k),start+1+i*scale,start+1+(i+1)*scale)
    }
    for(let n=1;n<scale;n++)data.copy(data,start+row*n,start,start+row)
  }
  if(colors.size>256)throw Error('Plate palette overflow '+colors.size)
  return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([u32(w*scale),u32(h*scale),Buffer.from([8,3,0,0,0])])),
    chunk('PLTE',Buffer.from(pal)),chunk('IDAT',deflateSync(data)),chunk('IEND',Buffer.alloc(0))])
}
// The shipped pallet frames are non-interlaced 8-bit RGBA.
function load(file){
  const b=fs.readFileSync(file), w=b.readUInt32BE(16),h=b.readUInt32BE(20), chunks=[]
  if(b[24]!==8||b[25]!==6||b[28])throw Error('Unexpected pallet format')
  for(let i=8;i<b.length;){
    const n=b.readUInt32BE(i)
    if(b.toString('ascii',i+4,i+8)==='IDAT')chunks.push(b.subarray(i+8,i+8+n))
    i+=12+n
  }
  const raw=inflateSync(Buffer.concat(chunks)), rgba=Buffer.alloc(w*h*4)
  for(let y=0;y<h;y++){
    const start=y*(w*4+1),f=raw[start]
    for(let x=0;x<w*4;x++){
      const i=y*w*4+x,a=x>=4?rgba[i-4]:0,u=rgba[i-w*4]||0,c=x>=4?rgba[i-w*4-4]||0:0
      const d=a+u-c,pa=Math.abs(d-a),pb=Math.abs(d-u),pc=Math.abs(d-c)
      rgba[i]=raw[start+1+x]+[0,a,u,(a+u)>>1,pa<=pb&&pa<=pc?a:pb<=pc?u:c][f]
    }
  }
  const [,x,y]=fs.readFileSync(file+'.meta','utf8').match(/pivot: \{x: ([.\d]+), y: ([.\d]+)/)
  return {w,h,rgba,px:Math.round(w*x),py:Math.round(h*(1-y))}
}
const font='A25755 B65656 C34443 D65556 E74647 F74644 G34553 H55755 I72227 J11152 K55655 L44447 M57755 N57775 O25552 P65644 Q25573 R65655 S34216 T72222 U55557 V55552 W55775 X55255 Y55222 Z71247 075557 126227 273247 371717 455711 574617 647557 771222 875757 975711 -00700 .00002 /11244'.split(' ')
function canvas(w,h,bg=0xd5d8cf){
  const rgba=Buffer.alloc(w*h*4), im={rgba,w,h}
  im.rect=(x,y,W,H,col)=>{
    for(let j=y;j<y+H;j++)for(let i=x;i<x+W;i++){
      if(i<0||i>=w||j<0||j>=h)continue
      rgba.writeUInt32BE(col*256+255,(j*w+i)*4)
    }
  }
  im.rect(0,0,w,h,bg)
  im.label=(title,x,y,col=0x27343c,scale=1)=>{
    for(const ch of title.toUpperCase()){
      const g=font.find(r=>r[0]===ch)
      if(g)for(let j=0;j<5;j++)for(let i=0;i<3;i++)
        if(g[j+1]&(4>>i))im.rect(x+i*scale,y+j*scale,scale,scale,col)
      x+=4*scale
    }
  }
  im.blit=(src,x,y)=>{
    for(let j=0;j<src.h;j++)for(let i=0;i<src.w;i++){
      const p=(j*src.w+i)*4
      if(!src.rgba[p+3])continue
      const a=x+i,b=y+j
      if(a<0||a>=w||b<0||b>=h)throw Error('Clipped image')
      rgba.set(src.rgba.subarray(p,p+4),4*(b*w+a))
    }
  }
  return im
}
function layout(title,rows){
  const gap=11,heights=rows.map(row=>Math.max(...row.map(r=>r.im.h))+23)
  const w=Math.max(...rows.map(row=>row.reduce((v,r)=>v+Math.max(r.im.w,r.name.length*4)+gap,0)))+gap
  const sheet=canvas(w,heights.reduce((a,b)=>a+b)+40,0xbfc2b9)
  sheet.rect(0,0,w,28,0x27343c)
  sheet.label(title,10,9,0xf3f4ec,2)
  sheet.label('32 PX/M',w-76,9,0xe9d59d,2)
  let y=34
  rows.forEach((row,j)=>{
    const widths=row.map(r=>Math.max(r.im.w,r.name.length*4)),h=heights[j]
    const pad=(w-gap-widths.reduce((a,b)=>a+b))/row.length
    let x=gap
    row.forEach(({name,im,night},i)=>{
      const width=Math.floor(widths[i]+pad-gap)
      sheet.rect(Math.floor(x),y,width,h-7,night?0x27343c:0xe7e9e0)
      sheet.label(name,Math.floor(x+4),y+4,night?0xe9d59d:0x33454a)
      sheet.blit(im,Math.floor(x+(width-im.w)/2),y+12+Math.floor((h-20-im.h)/2))
      x+=widths[i]+pad
    })
    y+=h
  })
  return sheet
}
module.exports={layout,canvas,png,load}
