'use strict';
// RGBA, filter 0. No resampling between the native image and its integer enlargement.
const zlib=require('node:zlib');
function u32(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b;}
function chunk(tag,b){
  const data=Buffer.concat([Buffer.from(tag),b]);
  return Buffer.concat([u32(b.length),data,u32(zlib.crc32(data))]);
}
function png(w,h,pix,n){
  const stride=w*4*n+1,out=Buffer.alloc(stride*h*n);
  for(let y=0;y<h;y++){
    const base=y*stride*n;
    for(let x=0;x<w;x++)out.fill(pix.subarray((y*w+x)*4,(y*w+x+1)*4),base+1+x*4*n,base+1+(x+1)*4*n);
    for(let i=1;i<n;i++)out.copy(out,base+stride*i,base,base+stride);
  }
  return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([u32(w*n),u32(h*n),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',zlib.deflateSync(out,{level:6})),chunk('IEND',Buffer.alloc(0))]);
}
module.exports=(r,old,write)=>{
  const sheets={},painted_bbox={};
  function sheet(name,entries,cols){
    let left=r.W,right=0,low=0,high=r.H;
    const frames=entries.map(([dir,o])=>{
      const s=old.resolve({paint:'white',weather:0});
      const p=Buffer.from(o.reference?r.raster(dir,old.build(s),old.makeMats(s)):r.render(dir,o));
      let x0=r.W,y0=r.H,x1=0,y1=0;
      for(let i=3;i<p.length;i+=4)if(p[i]){
        const x=(i>>2)%r.W,y=Math.floor((i>>2)/r.W);
        x0=Math.min(x,x0);x1=Math.max(x,x1);y0=Math.min(y,y0);y1=Math.max(y,y1);
      }
      if(!x0||!y0||x1>=r.W-1||y1>=r.H-1||x1<=x0)throw Error('Clipped '+JSON.stringify([name,o,dir,x0,y0,x1,y1]));
      if(name==='day'&&!Object.keys(o).length)painted_bbox[r.order[dir]]=[x0,y0,x1,y1];
      left=Math.min(left,x0);right=Math.max(right,x1);high=Math.min(high,y0);low=Math.max(low,y1);
      return p;
    });
    left-=5;high-=5;
    const cw=right-left+6,ch=low-high+6,w=cw*cols,h=ch*Math.ceil(frames.length/cols),p=Buffer.alloc(w*h*4);
    frames.forEach((f,i)=>{
      for(let y=0;y<ch;y++){
        const a=((high+y)*r.W+left)*4;
        f.copy(p,((Math.floor(i/cols)*ch+y)*w+i%cols*cw)*4,a,a+cw*4);
      }
    });
    for(const n of [1,4])write(name+(n===1?'':'4')+'.png',png(w,h,p,n));
    sheets[name]={cols,cell:[cw,ch],pivot:[r.pivot.x-left,r.pivot.y-high],frames:entries};
  }
  const dirs=o=>r.order.map((_,d)=>[d,o]);
  const open=variant=>Object.fromEntries(r.inspect({variant}).facts.axes.filter(a=>!a.probe).map(a=>[a.control||a.param,1]));
  const entries=[...dirs({}),...dirs(open(r.G.id))];
  for(const variant of r.list())entries.push([3,{variant}],[1,{variant}],[7,{variant,...open(variant)}],[5,{variant,weather:1}]);
  for(const paint of Object.keys(r.BODY))entries.push([3,{paint}],[7,{paint}]);
  entries.push([3,{paint:'white'}],[3,{reference:r.model.reference}]);
  sheet('day',entries,4);
  sheet('night',dirs({night:true}),4);
  return {sheets,painted_bbox};
};
module.exports.png=png;
