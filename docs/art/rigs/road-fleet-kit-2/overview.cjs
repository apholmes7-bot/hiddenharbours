'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict');
const {source,dirs}=require('./generate.cjs'),{png}=require('./sheets.cjs');
const names=dirs(),columns=4,cw=308,ch=272,w=cw*columns,h=ch*Math.ceil(names.length/columns);
const sheet=Buffer.alloc(w*h*4),rows=[];
for(const [i,dir] of names.entries()){
  const {r,symbol}=source(dir),p=Buffer.from(r.render(3));
  let x0=r.W,x1=0,y0=r.H,y1=0;
  for(let y=0;y<r.H;y++)for(let x=0;x<r.W;x++)if(p[4*(y*r.W+x)+3]){
    x0=Math.min(x0,x);x1=Math.max(x1,x);y0=Math.min(y0,y);y1=Math.max(y1,y);
  }
  assert(x1-x0<cw&&y1-y0<ch);
  const X=i%columns*cw+Math.floor((cw-x1+x0)/2),Y=Math.floor(i/columns)*ch+Math.floor((ch-y1+y0)/2);
  for(let y=0;y<=y1-y0;y++){
    const a=((y+y0)*r.W+x0)*4;
    p.copy(sheet,((y+Y)*w+X)*4,a,a+(x1-x0+1)*4);
  }
  for(const variant of r.list()){
    const doc=JSON.parse(fs.readFileSync(dir+'/'+variant+'.gameplay.json'));
    const b=doc.BODY, R=doc.STEERING.radius_rear_centre_m;
    const height=doc.CARGO?.floor.z??(doc.TOW.fifth_wheel?'plate 1.18':'tank');
    rows.push(['['+symbol+']('+dir+'/harness.html)','['+variant+']('+dir+'/'+variant+'.gameplay.json)',doc.id,
      [b.loa_m,b.width_over_fenders_m,b.height_m].join(' × '),b.wheelbase_m,b.wheels,height,b.mass_kg,b.payload_kg,doc.TOW.max_kg,
      R.toFixed(2),(2*R).toFixed(2),(2*doc.STEERING.radius_outer_tyre_centre_m).toFixed(2)].join(' | '));
  }
}
for(const n of [1,4])fs.writeFileSync('fleet'+n+'.png',png(w,h,sheet,n));
fs.writeFileSync('dimensions.md','# Dimensions and docking\n\nLengths in metres. Width over fenders, mirrors excluded. Mass, payload and tow limits in kg are proposals. Turn radius and diameter track the rear axle centre. The last column is the outer front tyre centre circle. Allow for mirrors, body overhang, steering speed and tail sweep when sizing a pier. A zero payload on a plate build excludes bed cargo.\n\nRig | Pick | Vehicle id | L × W × H | Wheelbase | Wheels | Deck | Mass | Payload | Tow | Radius | Diameter | Outer circle\n---|---|---|---|---|---|---|---|---|---|---|---|---\n'+rows.join('\n')+'\n');
