/* Metric exterior studies. The host supplies the existing plant-kit camera, material ramps
   and flat-light renderer. Local +y is the street face at heading 4. */
(function (root) {
  'use strict';
  const pieces = {
    tap: ['Latch & Keg', 10, 10], draper: ['Bolt House', 8, 9], grocer: ['Kettle Stores', 9, 9],
    hotel: ['Soundings House', 24, 14], exchange: ['Tide Exchange', 20, 12], chapel: ['Beacon Chapel', 14, 22],
    quay: ['Quay section', 12, 8], crane: ['Freight jib', 12, 12], table: ['Terrace shade', 2.4, 2.4],
  };
  function install(kit) {
    const H = kit.helpers;
    for (const [key, [name, w, d]] of Object.entries(pieces)) {
      kit.PIECES[key] = {name, defaults: {}, build() {
        const faces = [], words = [], lights = [], signs = [], front = d / 2;
        const box = (...args) => H.box(faces, ...args);
        const cyl = (...args) => H.cyl(faces, ...args);
        const stick = (...args) => H.stick(faces, ...args);
        const face = (vertices, mat, tag, em) => H.F(faces, vertices, mat, 0, tag, em);
        function slab(width, depth, height, thick, mat, y = 0, x = 0) {
          box(x-width/2,x+width/2,y-depth/2,y+depth/2,height,height+thick,mat,'course');
        }
        function panel(x,y,z,width,height,mat,tag,em) {
          H.panelY(faces,y,1,x-width/2,x+width/2,z,z+height,mat,0,tag,null,em);
        }
        function sash(x,y,z,width,height,style='trim',lit=true) {
          panel(x,y+.03,z-.10,width+.24,height+.20,style,'casing');
          panel(x,y+.06,z,width,height,'glass','glass',lit?'win':null);
          panel(x,y+.09,z+height*.54,width,.105,style,'meetingRail');
          panel(x,y+.09,z,.085,height,style,'mullion');
          box(x-width/2-.21,x+width/2+.21,y,y+.24,z-.18,z-.07,style,'sill');
        }
        function gable(x,y,width,depth,eave,rise,wall,roof) {
          const l=x-width/2,r=x+width/2,b=y-depth/2,f=y+depth/2;
          box(l,r,b,f,0,eave,wall,'body');
          face([[r,f,eave],[l,f,eave],[x,f,eave+rise]],wall,'gable');
          face([[l,b,eave],[r,b,eave],[x,b,eave+rise]],wall,'gable');
          face([[l-.2,b-.25,eave],[x,b-.25,eave+rise],[x,f+.25,eave+rise],[l-.2,f+.25,eave]],roof,'slate');
          face([[x,b-.25,eave+rise],[r+.2,b-.25,eave],[r+.2,f+.25,eave],[x,f+.25,eave+rise]],roof,'slate');
        }
        function pediment(x,y,z,width,rise,mat) {
          face([[x+width/2,y,z],[x-width/2,y,z],[x,y,z+rise]],mat,'stone');
        }
        function sign(text,y,z,width,lit) {
          const id='words.port_'+key, h=.72;
          panel(0,y,z,width,h,'board',id);
          const corners=[[width/2,y,z],[-width/2,y,z],[-width/2,y,z+h],[width/2,y,z+h]];
          const word={id,text,corners,ink:kit.RAMPS.navy[0]};
          if(lit) {
            word.glow={sign:'sign.port_'+key,field:kit.RAMPS.red[3],ink:kit.RAMPS.lampW[5]};
            signs.push({id:word.glow.sign,words:id,kind:'backlit box',at:[0,y,z+h/2],when:'openingHours'});
          }
          words.push(word);
        }
        function awning(x,y,z,width,mat) {
          const count=Math.ceil(width/.55), step=width/count;
          for(let i=0;i<count;i++){
            const a=x-width/2+i*step,b=a+step,m=i%2?mat:'trim';
            face([[a,y,z],[b,y,z],[b,y+1.05,z-.42],[a,y+1.05,z-.42]],m,'canvas');
            panel((a+b)/2,y+1.05,z-.62,step,.20,m,'valance');
          }
        }
        function door(x,y,width) {
          panel(x,y+.07,0,width+ .30,2.65,'board','jamb');
          panel(x,y+.10,0,width,2.48,'wood','door');
          sash(x,y+.10,1.03,width-.30,1.10,'wood');
        }
        function lamp(x,y,z) {
          stick([x,y,z+.4],[x,y+.45,z+.4],.12,'iron','bracket');
          box(x-.17,x+.17,y+.3,y+.6,z,z+.34,'lampW','lamp',{em:'lamp'});
          lights.push({id:'light.'+key+'.'+lights.length,at:[x,y+.45,z+.12],lamp:'incandescent',era:'mid'});
        }
        if (['tap','grocer','draper'].includes(key)) {
          const rows=key==='tap'?2:1, h=4.1+rows*3.05, wall=key==='grocer'?'shake':key==='tap'?'red':'board';
          box(-w/2,w/2,-front,front,0,h,wall,'body');
          slab(w+.35,d+.35,h,.27,'trim');
          slab(w-.42,d-.48,h+.27,.14,'galv');
          box(-w/2,-w/2+.27,-front,front,h+.3,h+.94,wall,'parapet');
          box(w/2-.27,w/2,-front,front,h+.3,h+.94,wall,'parapet');
          box(-w/2,w/2,front-.22,front,h+.3,h+.70,wall,'parapet');
          if(key==='draper') pediment(0,front+.04,h+.68,w*.82,1.9,'board');
          for(let i=0;i<3;i++) for(let j=0;j<rows;j++){
            const x=(i-1)*w*.30, z=4.6+j*3;
            sash(x,front,z,1.35,1.80,'trim');
            if(key==='tap') pediment(x,front+.09,z+1.93,1.75,.35,'board');
          }
          for(const side of [-1,1]) {
            const x=side*w*.31;
            sash(x,front,.54,w*.29,2.14,key==='tap'?'wood':'trim');
            box(side*(w/2-.20)-.13,side*(w/2-.20)+.13,front,front+.2,0,3.85,'board','pier');
          }
          door(0,front,1.45);
          slab(w+.16,.45,3.82,.22,'trim',front);
          sign(key==='tap'?'LATCH AND KEG':key==='grocer'?'KETTLE STORES':'BOLT HOUSE',front+.26,3.02,w*.77,key==='tap');
          if(key!=='tap') awning(0,front+.14,2.98,w-.40,key==='grocer'?'skylite':'navy');
          // Party-wall chimney, coping and a pitched skylight over the rear stair.
          slab(1.75,2.45,h+.38,.30,'iron',-1.3,1.2);
          slab(1.42,2.12,h+.68,.15,'glass',-1.3,1.2);
          for(const yy of [-1.88,-1.22,-.56]) slab(1.5,.10,h+.83,.08,'galv',yy,1.2);
          for(const x of [-w*.42,w*.42]) box(x-.14,x+.14,front,front+.22,4.08,h,'board','pilaster');
          box(-w*.38,-w*.38+.8,-front+.9,-front+1.72,h,h+1.5,'red','chimney');
          lamp(w*.13,front,2.28);
        } else if(key==='hotel') {
          for(const [width,depth,z,height,y] of [[24,14,0,6.9,0],[20,10,7,7.9,-1],[14,7,15,4,-2.4]]) {
            slab(width,depth,z,height,'red',y);
            slab(width+.36,depth+.36,z+height,.22,'board',y);
            const count=Math.floor(width/2.9), floors=height>5?2:1;
            for(let i=0;i<count;i++) for(let j=0;j<floors;j++){
              const x=(i+.5-count/2)*width/count;
              sash(x,y+depth/2,z+1+j*3.4,1.56,1.86,'board',(i+j)%4!==1);
            }
          }
          // Roof access and vent bank sit behind the top coping.
          slab(4.2,3.3,19.22,1.65,'red',-2.8,-2.5);
          slab(4.5,3.55,20.87,.18,'galv',-2.8,-2.5);
          for(const x of [1.8,3.65]) {
            slab(1.18,1.5,19.22,.64,'alum',-2.9,x);
            for(const off of [-.30,0,.30]) slab(.12,1.10,19.86,.06,'iron',-2.9,x+off);
          }
          for(const x of [-11.6,11.6,-6.8,6.8]) box(x-.15,x+.15,front,front+.20,0,6.9,'board','quoin');
          slab(6,3.1,3.45,.45,'skylite',front+.85);
          for(const x of [-2.65,2.65]) cyl(x,front+2.1,0,3.46,.16,.16,8,'board','porch');
          door(0,front,2.2); sign('SOUNDINGS',front+.1,4.6,6,true);
          for(const x of [-3.5,3.5]) lamp(x,front,2.8);
        } else if(key==='exchange') {
          slab(w,d,0,7.8,'board'); slab(w+.45,d+.45,7.8,.35,'trim');
          // Four slate planes meet a short ridge behind the clock tower.
          const ridge=11.8, eave=8.15;
          face([[-10,-6,eave],[10,-6,eave],[6.4,0,ridge],[-6.4,0,ridge]],'iron','slate');
          face([[-6.4,0,ridge],[6.4,0,ridge],[10,6,eave],[-10,6,eave]],'iron','slate');
          face([[-10,6,eave],[-10,-6,eave],[-6.4,0,ridge]],'iron','hip');
          face([[10,-6,eave],[10,6,eave],[6.4,0,ridge]],'iron','hip');
          for(const side of [-1,1]) for(let row=0;row<9;row++){
            const width=row%2?.6:1.1;
            const x=side*(10-width/2);
            box(x-width/2,x+width/2,front,front+.16,row*.83,row*.83+.65,'trim','quoin');
          }
          for(const x of [-7,7]) {
            box(x-.53,x+.53,-3.9,-2.8,8.37,10.63,'board','chimney');
            slab(1.32,1.38,10.63,.22,'trim',-3.35,x);
          }
          for(const x of [-9.6,-3.8,3.8,9.6]) box(x-.19,x+.19,front,front+.19,0,7.8,'trim','pilaster');
          for(const x of [-8,-5,5,8]) for(const z of [1,4.4]) sash(x,front,z,1.40,2.12,'trim');
          for(let i=0;i<3;i++) slab(7-i*.38,2.6-i*.5,i*.19,.19,'conc',front+.95);
          for(const x of [-2.9,-1.0,1.0,2.9]) cyl(x,front+1.7,.57,5.55,.27,.23,10,'trim','column');
          door(0,front,1.75); slab(7.4,2.45,5.55,.45,'trim',front+.85);
          pediment(0,front+2.08,6,7.4,1.8,'trim');
          slab(4.1,4.1,8.1,7.4,'board');
          const ring=(r,y,mat)=>face(Array.from({length:24},(_,i)=>{
            const a=-2*Math.PI*i/24;return [Math.cos(a)*r,y,13.40+Math.sin(a)*r];}),mat,'dial');
          ring(1.17,2.10,'iron'); ring(.99,2.14,'trim');
          stick([0,2.19,13.40],[-.55,2.19,13.80],.13,'iron','hand');
          stick([0,2.19,13.40],[.20,2.19,14.15],.10,'iron','hand');
          slab(4.55,4.55,15.50,.35,'trim'); cyl(0,0,15.85,18.85,2.56,.33,4,'skylite','lantern');
          cyl(0,0,18.85,20.0,.13,.07,6,'galv','finial');
        } else if(key==='chapel') {
          gable(0,0,w-3,d,9.5,5,'board','iron');
          // The transverse ridge and four stone abutments break the long nave roof.
          const transept=[[-6.8,-2.4,9.6],[6.8,-2.4,9.6],[6.8,.3,13.5],[-6.8,.3,13.5]];
          face(transept,'iron','slate');face([transept[3],transept[2],[6.8,3,9.6],[-6.8,3,9.6]],'iron','slate');
          for(const yy of [-8,-3.6,2,7]) for(const s of [-1,1]){
            const x=s*5.5;box(x-.4,x+.4,yy-.46,yy+.46,0,9.7,'board','buttress');
          }
          for(const x of [-5.15,5.15]) {
            for(const [z,h,b,m] of [[0,11,3.7,'board'],[11,.32,4,'trim'],[11.32,4.65,3.05,'board'],[15.97,.35,3.5,'trim']]) slab(b,b,z,h,m,front-1.7,x);
            sash(x,front+.17,6.2,1.18,2.95,'shake');
            for(const off of [-.57,.57]) {panel(x+off,front-.14,12.25,.65,2.6,'wood','louvre');}
            cyl(x,front-1.7,16.32,18.1,1.90,1.57,8,'shake','belfry');
            cyl(x,front-1.7,18.1,18.5,1.78,1.78,8,'trim','cornice');
            cyl(x,front-1.7,18.5,29.8,1.85,.09,8,'iron','spire');
            stick([x,front-1.7,29.80],[x,front-1.7,31.05],.12,'galv','finial');
          }
          for(const x of [-2,0,2]){
            const z=x===0?6.0:5.5; sash(x,front,z,1.17,2.92,'board');
            pediment(x,front+.08,z+2.92,1.16,1.22,'glass');
            door(x,front,1.38);pediment(x,front+.18,2.64,1.85,1.32,'board');
          }
          const oculus = (radius,y,mat,emit) => face(Array.from({length:24},(_,i)=>{
            const a=-2*Math.PI*i/24;return [radius*Math.cos(a),y,11.2+radius*Math.sin(a)];}),mat,'oculus',emit);
          oculus(1.2,front+.08,'trim');oculus(.95,front+.13,'glass','win');
          for(let k=0;k<3;k++){
            const a=k*Math.PI/3;const dx=.95*Math.cos(a),dz=.95*Math.sin(a);
            stick([-dx,front+.18,11.2-dz],[dx,front+.18,11.2+dz],.12,'board','tracery');
          }
          for(let i=0;i<3;i++) slab(8.2-i*.35,2.2-i*.38,i*.14,.14,'conc',front+.68);
        } else if(key==='crane') {
          for(const x of [-4.65,4.65]) for(const y of [-4.65,4.65]){
            box(x-.6,x+.6,y-.75,y+.75,0,.9,'iron','bogie');
            stick([x,y,.9],[x*.65,y*.65,8.2],.68,'yellow','leg');
          }
          slab(9,8,8.2,.8,'yellow');cyl(0,0,9,10,3.6,3.6,16,'iron','ring');
          box(-3.8,3.6,-3,2.4,10,13,'yellow','machinery');
          sash(-1.4,2.4,10.55,2.7,1.40,'iron');
          for(const y of [-1.1,1.1]){
            stick([1,y,12],[13,y,20],.33,'yellow','boom');
            stick([1,y,14.25],[13,y,20.55],.29,'yellow','boom');
            for(let i=0;i<6;i++)stick([1+2*i,y,12+8*i/6],[3+2*i,y,14.25+6.3*(i+1)/6],.19,'yellow','truss');
            stick([-2.8,y,13],[0,y,18],.28,'iron','mast');stick([0,y,18],[12.8,y,20.15],.13,'iron','stay');
          }
          stick([13,0,20],[13,0,6.4],.16,'iron','wire');box(12.5,13.5,-.45,.45,5.9,6.5,'yellow','block');
        } else if(key==='quay') {
          slab(w,d,0,1.85,'conc');slab(w,d,1.85,.20,'board');
          for(const x of [-4.25,0,4.25]){
            box(x-.22,x+.22,front,front+.3,.26,1.78,'tyre','fender');
            cyl(x,front-.55,2.05,2.48,.20,.23,10,'iron','bollard');
          }
        } else {
          cyl(0,0,0,.80,.13,.13,8,'iron','stem');cyl(0,0,.80,.92,.65,.65,12,'wood','table');
          cyl(0,0,.92,2.55,.07,.07,8,'wood','pole');
          for(let i=0;i<8;i++){
            const rim=j=>[1.2*Math.cos(j*Math.PI/4),1.2*Math.sin(j*Math.PI/4),2.1];
            face([rim(i),rim(i+1),[0,0,2.59]],i%2?'trim':'red','canvas');
          }
        }
        return {faces,mats:H.allMats(faces),anchors:{words,signs,lights}};
      }};
    }
  }
  root.PortCity = {VERSION:'1.0.0',pieces,install};
})(typeof globalThis==='object'?globalThis:this);
