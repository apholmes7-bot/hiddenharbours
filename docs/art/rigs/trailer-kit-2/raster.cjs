// Orthographic metre-space compositing. A constant shade per polygon, even
// across its fan diagonals. Sprites join at the same 32 px/m in proofs.cjs.
function raster(dir,cell,groups,night=false){
  const {W,H,pivot}=cell, pixels=new Uint8ClampedArray(4*W*H)
  const depth=new Float32Array(W*H).fill(Infinity)
  const t=-dir*Math.PI/4,c=Math.cos(t),s=Math.sin(t)
  const se=Math.sin(40*Math.PI/180),ce=Math.cos(40*Math.PI/180)
  for(const {faces,mats,offset=[0,0,0]} of groups){
    const ramps={}
    for(const [name,m] of Object.entries(mats))ramps[name]=m.ramp.map(v=>parseInt(v.slice(1),16))
    function project([x,y,z]){
      x+=offset[0]; y+=offset[1]; z+=offset[2]
      const u=x*c-y*s, v=x*s+y*c
      return [pivot.x+32*u,pivot.y-32*(v*se+z*ce),v*ce-z*se]
    }
    for(const f of faces){
      const P=f.v.map(project), A=P[0], B=P[1], C=P[2]
      const x=(B[0]-A[0])/32,y=(A[1]-B[1])/32,z=A[2]-B[2]
      const X=(C[0]-A[0])/32,Y=(A[1]-C[1])/32,Z=A[2]-C[2]
      const nx=y*Z-z*Y,ny=z*X-x*Z,nz=x*Y-y*X
      const normal=Math.hypot(nx,ny,nz)||1
      const key=(-.42*nx+.72*ny+.52*nz)/normal
      const ramp=ramps[f.mat], n=ramp.length-1
      const lamp=f.mat==='lensA'||f.mat==='lensR'
      let tone=Math.round((2.05+key*2.65+(f.b||0)+(mats[f.mat].off||0))*n/5)
      if(night)tone=lamp?n:tone-2
      const rgb=ramp[Math.min(n,Math.max(0,tone))]
      for(let i=2;i<P.length;i++){
        const p=P[i-1],q=P[i],dx=p[0]-A[0],dy=p[1]-A[1],ex=q[0]-A[0],ey=q[1]-A[1]
        const det=dx*ey-ex*dy
        if(Math.abs(det)<1e-8)continue
        const x0=Math.max(0,Math.floor(Math.min(A[0],p[0],q[0])))
        const x1=Math.min(W,Math.ceil(Math.max(A[0],p[0],q[0])))
        const y0=Math.max(0,Math.floor(Math.min(A[1],p[1],q[1])))
        const y1=Math.min(H,Math.ceil(Math.max(A[1],p[1],q[1])))
        for(let j=y0;j<y1;j++)for(let k=x0;k<x1;k++){
          const u=k+.5-A[0],v=j+.5-A[1],a=(u*ey-v*ex)/det,b=(v*dx-u*dy)/det
          if(a< -1e-8||b< -1e-8||a+b>1+1e-8)continue
          const d=A[2]+a*(p[2]-A[2])+b*(q[2]-A[2]),idx=j*W+k
          if(depth[idx]<d-1e-7)continue
          depth[idx]=d
          pixels[4*idx]=rgb>>16;pixels[4*idx+1]=(rgb>>8)&255
          pixels[4*idx+2]=rgb&255;pixels[4*idx+3]=255
        }
      }
    }
  }
  return pixels
}
module.exports=raster
