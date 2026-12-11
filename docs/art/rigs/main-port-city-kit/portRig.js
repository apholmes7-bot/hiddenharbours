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
    Object.assign(kit.RAMPS, {
      brickCity:['#3a1912','#4c2218','#5f2c1f','#743828','#894634','#9c5642'],
      stoneCity:['#6d6150','#857761','#9d8e74','#b4a589','#c8ba9e','#d9cdb3'],
      slateCity:['#14171a','#1c2024','#25292e','#2f343a','#3a4047','#464d55'],
    });
    for (const [key, [name, w, d]] of Object.entries(pieces)) {
      if (['tap','draper','grocer'].includes(key)) continue;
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
          if(lit && z>3 && Math.floor(x+2*z)%4===0)
            panel(x,y+.078,z+height*.61,width,height*.39,'wood','rollerBlind');
          panel(x,y+.09,z+height*.54,width,.075,style,'meetingRail');
          panel(x,y+.09,z,.06,height,style,'mullion');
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
        function pediment(x,y,z,width,rise,mat,em) {
          face([[x+width/2,y,z],[x-width/2,y,z],[x,y,z+rise]],mat,'stone',em);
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
        if(key==='hotel') {
          for(const [width,depth,z,height,y] of [[24,14,0,6.9,0],[20,10,7,7.9,-1],[14,7,15,4,-2.4]]) {
            slab(width,depth,z,height,z===0?'stoneCity':'brickCity',y);
            // Rooms turn the two side elevations at the same sill and head.
            for(const end of [-1,1]) for(let n=-depth/2+1.45;n<depth/2-.6;n+=2.8){
              for(let floor=0;floor<(height>5?2:1);floor++){
                const x=end*width/2, cy=y+n, sill=z+1+floor*3.4;
                const pane=(off,dz,hw,dh,mat,tag,em)=>H.panelX(faces,x+end*off,end,cy-hw,cy+hw,sill+dz,sill+dz+dh,mat,0,tag,null,em);
                pane(.025,-.10,.77,2,'board','casing');
                pane(.05,0,.65,1.8,'glass','glass',Math.round(cy+floor)%3?'win':null);
                pane(.07,.88,.65,.09,'wood','rail');pane(.075,0,.045,1.8,'wood','muntin');
              }
            }
            if(z<15){
              const railZ=z+height+.25, ey=y+depth/2-.2;
              for(let x=-width/2+.3;x<width/2;x+=.85)
                box(x-.035,x+.035,ey-.04,ey+.04,railZ,railZ+.78,'iron','baluster');
              box(-width/2+.2,width/2-.2,ey-.065,ey+.065,railZ+.75,railZ+.85,'iron','rail');
              for(const ex of [-width/2+.24,width/2-.24]){
                box(ex-.045,ex+.045,y-depth/2+.2,ey,railZ+.75,railZ+.85,'iron','rail');
                for(let yy=y-depth/2+.25;yy<ey;yy+=.85)
                  box(ex-.035,ex+.035,yy-.035,yy+.035,railZ,railZ+.78,'iron','baluster');
              }
            }
            slab(width+.36,depth+.36,z+height,.22,'conc',y);
            faces[faces.length-1].tag='terraceDeck';
            const count=Math.floor(width/2.9), floors=height>5?2:1;
            for(let i=0;i<count;i++) for(let j=0;j<floors;j++){
              const x=(i+.5-count/2)*width/count;
              sash(x,y+depth/2,z+1+j*3.4,1.56,1.86,'board',(i+j)%4!==1);
            }
          }
          // Roof access and vent bank sit behind the top coping.
          slab(4.2,3.3,19.22,1.65,'brickCity',-2.8,-2.5);
          slab(4.5,3.55,20.87,.18,'galv',-2.8,-2.5);
          for(const side of [-1,1]){
            const eaveY=-2.8+side*1.9;
            face([[-4.9,eaveY,21],[-.1,eaveY,21],[-.1,-2.8,22.2],[-4.9,-2.8,22.2]],'slateCity','slate');
          }
          for(const x of [-4.89,-.11])
            face([[x,-4.7,21],[x,-.9,21],[x,-2.8,22.2]],'brickCity','gable');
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
          faces[faces.length-1].tag='clockFace';
          for(let i=0;i<12;i++){
            const a=i*Math.PI/6;
            stick([.77*Math.sin(a),2.18,13.4+.77*Math.cos(a)],
                  [.89*Math.sin(a),2.18,13.4+.89*Math.cos(a)],.065,'iron','clockTick');
          }
          stick([0,2.19,13.40],[-.55,2.19,13.80],.13,'iron','hand');
          stick([0,2.19,13.40],[.20,2.19,14.15],.10,'iron','hand');
          slab(4.55,4.55,15.50,.35,'trim'); cyl(0,0,15.85,18.85,2.56,.33,4,'skylite','lantern');
          cyl(0,0,18.85,20.0,.13,.07,6,'galv','finial');
        } else if(key==='chapel') {
          gable(0,0,w-3,d,9.5,5,'board','iron');
          // The transverse ridge and four stone abutments break the long nave roof.
          const transept=[[-6.8,-2.4,9.6],[6.8,-2.4,9.6],[6.8,.3,13.5],[-6.8,.3,13.5]];
          box(-6.8,6.8,-2.4,3,0,9.6,'board','body');
          for(const end of [-6.8,6.8]){
            face([[end,-2.4,9.6],[end,3,9.6],[end,.3,13.5]],'stoneCity','gable');
            const side=end<0?-1:1;
            for(const yy of [-.66,1.26]){
              H.panelX(faces,end+side*.04,side,yy-.53,yy+.53,3.0,7.35,'trim',0,'archStone');
              H.panelX(faces,end+side*.07,side,yy-.42,yy+.42,3.12,7.16,'glass',0,'glass',null,'win');
              H.panelX(faces,end+side*.10,side,yy-.42,yy+.42,5.28,5.40,'board',0,'transom');
            }
          }
          face(transept,'iron','slate');face([transept[3],transept[2],[6.8,3,9.6],[-6.8,3,9.6]],'iron','slate');
          for(const end of [-1,1]) for(const yy of [-7,-2.8,1.6,6.2]){
            const sx=end*(w-3)/2;
            const wallPane=(off,half,z,h,m,tag,em)=>H.panelX(faces,sx+end*off,end,yy-half,yy+half,z,z+h,m,0,tag,null,em);
            wallPane(.05,.9,2.6,4.7,'trim','archStone');wallPane(.08,.72,2.8,4.20,'glass','glass','win');
            wallPane(.11,.065,2.8,4.24,'board','tracery');wallPane(.12,.75,5.7,.11,'board','transom');
            const peak=(off,half,z,h,mat)=>face([[sx+end*off,yy-half,z],[sx+end*off,yy+half,z],[sx+end*off,yy,z+h]],mat,'lancet');
            peak(.06,.9,7.28,1.15,'trim');peak(.09,.72,7,1.08,'glass');
          }
          for(const yy of [-9.3,-4.9,-.6,3.8,8.5]) for(const s of [-1,1]){
            const x=s*5.5;box(x-.4,x+.4,yy-.46,yy+.46,0,9.7,'board','buttress');
          }
          for(const x of [-5.15,5.15]) {
            for(const [z,h,b,m] of [[0,11,3.7,'board'],[11,.32,4,'trim'],[11.32,4.65,3.05,'board'],[15.97,.35,3.5,'trim']]) slab(b,b,z,h,m,front-1.7,x);
            sash(x,front+.17,6.2,1.18,2.95,'shake');
            for(const off of [-.57,.57]){
              panel(x+off,front-.14,12.25,.65,2.6,'iron','louvre');
              for(let z=12.38;z<14.75;z+=.28)
                panel(x+off,front-.10,z,.65,.12,'wood','louvreBlade');
              pediment(x+off,front-.10,14.85,.65,.38,'iron');
            }
            cyl(x,front-1.7,16.32,18.1,1.90,1.57,8,'shake','belfry');
            cyl(x,front-1.7,18.1,18.5,1.78,1.78,8,'trim','cornice');
            cyl(x,front-1.7,18.5,29.8,1.85,.09,8,'iron','spire');
            for(const z of [20.6,23.7,26.7]){
              const radius=1.85-(1.76*(z-18.5)/11.3);
              cyl(x,front-1.7,z,z+.14,radius+.055,radius+.025,8,'galv','spireBand');
            }
            stick([x,front-1.7,29.80],[x,front-1.7,31.05],.12,'galv','finial');
          }
          for(const x of [-2,0,2]){
            const z=x===0?6.0:5.5; sash(x,front,z,1.17,2.92,'board');
            pediment(x,front+.08,z+2.92,1.16,1.22,'glass','win');
            panel(x,front+.10,z+2.92,.065,.86,'board','tracery');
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
        if(['hotel','chapel','exchange'].includes(key)){
          // Material coordinates are bound to the building before its lot is turned.
          const frac=x=>x-Math.floor(x);
          const bond=(run,course,joint)=>(u,v)=>{
            const row=Math.floor(v/course);
            return frac(v/course)<joint/course || frac(u/run+(row%2)*.5)<joint/run ? -1 : 0;
          };
          const brick=bond(.56,.22,.045), stone=bond(1.16,.46,.055), slate=bond(.34,.20,.04);
          for(const f of faces){
            const verts=f.v, vertical=verts.some(p=>p[2]!==verts[0][2]);
            if((f.tag==='course'||f.tag==='body'||f.tag==='gable'||f.tag==='buttress') && vertical){
              if(f.mat==='board') f.mat='stoneCity';
              if(f.mat==='red') f.mat='brickCity';
              if(['brickCity','stoneCity'].includes(f.mat)){
                f.tex=f.mat==='brickCity'?brick:stone;
                f.uv=verts.map(([x,y,z])=>[x+y,z]);
              }
            }
            if(f.tag==='terraceDeck'){
              f.tex=bond(1.2,.60,.044); f.uv=verts.map(([x,y])=>[x,y]);
            }
            if(['slate','hip','spire'].includes(f.tag)){
              f.mat='slateCity'; f.tex=slate;
              const [a,b,c]=verts, u=b.map((v,i)=>v-a[i]), v=c.map((n,i)=>n-a[i]);
              const nx=u[1]*v[2]-u[2]*v[1], ny=u[2]*v[0]-u[0]*v[2], nz=u[0]*v[1]-u[1]*v[0];
              const run=Math.hypot(nx,ny)||1, slope=Math.hypot(run,nz)/run;
              f.uv=verts.map(([x,y,z])=>[(x*ny-y*nx)/run,z*slope]);
            }
          }
          const angle=({hotel:-18,chapel:23,exchange:-8})[key]*Math.PI/180;
          const turn=([x,y,z])=>[x*Math.cos(angle)-y*Math.sin(angle),x*Math.sin(angle)+y*Math.cos(angle),z];
          for(const f of faces) f.v=f.v.map(turn);
          // Keep the hotel name on a street-facing blade with independent lettering.
          for(const word of words){
            const face=faces.find(f=>f.tag===word.id), centre=turn([0,front+.82,4.6]);
            const half=3.0, [x,y,z]=centre;
            word.corners=[[x+half,y,z],[x-half,y,z],[x-half,y,z+.72],[x+half,y,z+.72]];
            if(face) face.v=word.corners;
          }
          for(const a of [...lights,...signs]) a.at=turn(a.at);
        }
        return {faces,mats:H.allMats(faces),anchors:{words,signs,lights}};
      }};
    }
  }
  root.PortCity = {VERSION:'1.1.0',pieces,install};
})(typeof globalThis==='object'?globalThis:this);
