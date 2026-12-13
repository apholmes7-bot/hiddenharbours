// Indexed, point-sampled plates. Orthographic camera south at 40 degrees.
// No texture sampling, edge pass, interpolation of colours or light map.
const zlib=require('node:zlib')
const {art}=require('./compose.cjs')
const sin=Math.sin(40*Math.PI/180),cos=Math.cos(40*Math.PI/180)
const ramps=Object.fromEntries(Object.entries(art.MATS).map(([k,m])=>[k,m.ramp.map(c=>art.colors.indexOf(c))]))
const font={
 A:'0e11111f111111',B:'1e11111e11111e',C:'0f10101010100f',D:'1e11111111111e',
 E:'1f10101e10101f',F:'1f10101e101010',G:'0f10101311110f',H:'1111111f111111',
 I:'0e04040404040e',J:'0702020202120c',K:'11121418141211',L:'1010101010101f',
 M:'111b1515111111',N:'11191513111111',O:'0e11111111110e',P:'1e11111e101010',
 Q:'0e11111115120d',R:'1e11111e141211',S:'0f10100e01011e',T:'1f040404040404',
 U:'1111111111110e',V:'11111111110a04',W:'1111111515150a',X:'11110a040a1111',
 Y:'11110a04040404',Z:'1f01020408101f','/':'01010204081010','-':'0000000e000000',
 '0':'0e11131519110e','1':'040c040404040e','2':'0e11010204081f','3':'1e01010e01011e',
 '4':'02060a121f0202','5':'1f10101e01011e','6':'0e10101e11110e','7':'1f010204080808',
 '8':'0e11110e11110e','9':'0e11110f01010e','.':'00000000000606','+':'0004041f040400'
}
class Plate {
  constructor(w,h,bg=0) {
    this.w=w;this.h=h;this.p=Buffer.alloc(w*h,bg)
  }
  rect(x,y,w,h,ink) {
    x=Math.round(x);y=Math.round(y);w=Math.round(w);h=Math.round(h)
    for(let r=Math.max(0,y);r<Math.min(y+h,this.h);r++)
      this.p.fill(ink,r*this.w+Math.max(0,x),r*this.w+Math.min(x+w,this.w))
  }
  label(s,x,y,ink=8,n=1){
    for(const c of String(s).toUpperCase()){
      const g=font[c]
      if(g)for(let i=0;i<7;i++)for(let j=0;j<5;j++)
        if(parseInt(g.slice(2*i,2*i+2),16)&(16>>j))this.rect(x+j*n,y+i*n,n,n,ink)
      x+=6*n
    }
  }
  stamp(p,x,y){
    x=Math.round(x);y=Math.round(y)
    if(x<0||y<0||x+p.w>this.w||y+p.h>this.h)throw Error('Panel overflow')
    for(let i=0;i<p.h;i++)p.p.copy(this.p,(y+i)*this.w+x,i*p.w,(i+1)*p.w)
  }
  // Remove sub-four-pixel islands without softening any edges. Only merge
  // into an adjacent patch. Leave the background and type alone.
  simplify(bg){
    const {p,w}=this, seen=new Uint8Array(p.length)
    for(let i=0;i<p.length;i++){
      const c=p[i]
      if(c===bg||seen[i])continue
      const todo=[i],border=new Map()
      seen[i]=1
      for(let k=0;k<todo.length;k++){
        const j=todo[k]
        for(const n of [j-1,j+1,j-w,j+w]){
          if(p[n]===c){if(!seen[n]){seen[n]=1;todo.push(n)}}
          else if(todo.length<4&&p[n]!==bg)border.set(p[n],1+(border.get(p[n])||0))
        }
      }
      if(todo.length<4){
        const replacement=[...border].sort((a,b)=>b[1]-a[1])[0]?.[0]??bg
        for(const j of todo)p[j]=replacement
      }
    }
    return this
  }
  png(scale=1){
    const w=this.w*scale,h=this.h*scale,pixels=Buffer.alloc((w+1)*h)
    for(let y=0;y<this.h;y++){
      const offset=y*scale*(w+1)
      for(let x=0;x<this.w;x++)for(let i=0;i<scale;i++)pixels[offset+1+x*scale+i]=this.p[y*this.w+x]
      for(let j=1;j<scale;j++)pixels.copy(pixels,offset+j*(w+1),offset,offset+w+1)
    }
    function chunk(tag,buf) {
      const b=Buffer.alloc(12+buf.length)
      b.writeUInt32BE(buf.length);b.write(tag,4);buf.copy(b,8)
      b.writeUInt32BE(zlib.crc32(b.subarray(4,-4)),b.length-4)
      return b
    }
    const head=Buffer.alloc(13)
    head.writeUInt32BE(w);head.writeUInt32BE(h,4);head[8]=8;head[9]=3
    return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',head),
      chunk('PLTE',Buffer.from(art.colors.join('').replaceAll('#',''),'hex')),
      chunk('IDAT',zlib.deflateSync(pixels,{level:7})),chunk('IEND',Buffer.alloc(0))])
  }
}

function render(faces,dir,bg=1) {
  const a=dir*Math.PI/4,s=Math.sin(a),c=Math.cos(a)
  let left=Infinity,top=Infinity,right=-Infinity,bottom=-Infinity
  const polys=faces.map(f=>{
    const v=f.v.map(([x,y,z])=>{
      const u=(x*c+y*s)*32,away=y*c-x*s
      const t=-(away*sin+z*cos)*32
      left=Math.min(left,u);right=Math.max(right,u)
      top=Math.min(top,t);bottom=Math.max(bottom,t)
      return [u,t,z*sin-away*cos]
    })
    // Quantise by plane (top, end or flank). No cast light or baked shadows.
    const [p,q,r]=f.v
    const u=q[0]-p[0],w=q[1]-p[1],h=q[2]-p[2],m=r[0]-p[0],n=r[1]-p[1],l=r[2]-p[2]
    const nx=w*l-h*n,ny=h*m-u*l,nz=u*n-w*m
    const step=Math.abs(nz)>.66*Math.hypot(nx,ny)?2:Math.abs(nx)>Math.abs(ny)?1:0
    return {v,ink:ramps[f.mat][step],bias:(f.db||0)*.005}
  })
  left=Math.floor(left)-2;top=Math.floor(top)-2
  const plate=new Plate(Math.ceil(right)-left+2,Math.ceil(bottom)-top+2,bg)
  const zbuf=new Float64Array(plate.p.length).fill(-Infinity)
  for(const {v,ink,bias} of polys)for(let k=2;k<v.length;k++){
    const [x,y,z]=v[0],[u,t,d]=v[k-1],[m,n,e]=v[k]
    const det=(u-x)*(n-y)-(m-x)*(t-y)
    if(Math.abs(det)<1e-9)continue
    const x0=Math.floor(Math.min(x,u,m)),x1=Math.ceil(Math.max(x,u,m))
    const y0=Math.floor(Math.min(y,t,n)),y1=Math.ceil(Math.max(y,t,n))
    for(let j=y0;j<y1;j++)for(let i=x0;i<x1;i++){
      const px=i+.5-x,py=j+.5-y
      const U=(px*(n-y)-py*(m-x))/det,V=(py*(u-x)-px*(t-y))/det
      if(U< -1e-8||V< -1e-8||U+V>1.00000001)continue
      const at=(j-top)*plate.w+i-left
      const depth=z+U*(d-z)+V*(e-z)+bias
      if(depth>=zbuf[at]-1e-8){plate.p[at]=ink;zbuf[at]=depth}
    }
  }
  return plate.simplify(bg).simplify(bg)
}
module.exports={render,Plate}
