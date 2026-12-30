// Removable deck gear on the deck-crate turntable. No hull or effects in this rig.
// The mouth centres double as the launch sockets on the exported prefab.
(function(root){
  const K=root.IsoSolid;
  const MATS={
    oak:{ramp:['#5f4c37','#6f5a42','#7f684d','#8f7758','#9f8663'],off:0},
    steel:{ramp:['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2'],off:0},
    iron:{ramp:['#0e1114','#171b21','#232a32','#333c46'],off:0},
    bore:{ramp:['#0e1114','#16191e','#20242a','#2b3338','#3a4450'],off:-3},
    safety:{ramp:['#7a2a14','#a63a18','#cf5320','#e8722e','#f39a52'],off:0}
  };
  function rack(columns,height){
    const spacing=.42, hx=columns*spacing/2+.07, hy=spacing+.07;
    const F=[], sockets=[];
    const plank=(c,h,m)=>F.push(...K.box(c,h,m,-.6));
    plank([0,0,.06],[hx,hy,.06],'oak');
    for(const side of [-1,1]){
      for(const x of [-hx+.045,hx-.045]){
        plank([x,side*(hy-.045),height*.4],[.045,.045,height*.4],'steel');
        plank([x,side*hy,height*.58],[.052,.02,.105],'safety');
      }
      for(const z of [.23,height*.6]){
        plank([0,side*(hy-.05),z],[hx-.09,.04,.068],'oak');
        plank([side*(hx-.05),0,z],[.04,hy-.09,.068],'oak');
      }
      for(let col=0;col<columns;col++){
        const x=spacing*(col-(columns-1)/2),y=side*spacing/2;
        F.push(...K.tube(x,y,.12,height,.164,.164,10,'iron',{}));
        F.push(...K.tube(x,y,height-.12,height-.06,.169,.169,10,'safety',{}));
        F.push(...K.tube(x,y,height-.045,height,.177,.177,10,'steel',{caps:'top'}));
        F.push(...K.tube(x,y,height,height+.004,.127,.127,10,'bore',{caps:'top'}));
        sockets.push([x,y,height]);
      }
    }
    return {W:80,H:80,PX:32,pivot:{x:40,y:52},defaultElev:K.DEFAULT_ELEV,KEY:'#101a19',
      GAIN:K.GAIN,BIAS:K.BIAS,LN:K.LN,BAYER:K.BAYER,MATS,faces:()=>F,origin:()=>[0,0,0],sockets};
  }
  root.DeckMortarFour=rack(2,.86);
  root.DeckMortarSix=rack(3,1.06);
})(globalThis);
