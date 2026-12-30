// Seasonal attachments for village-return, tavern furniture and the island mooring.
// Run node docs/art/rigs/festive.cjs. Points are projected art pixels relative to
// the host ground pivot, +y up, at the facing in St Peters. Keep base sheets untouched.
const fs = require('fs'), path = require('path');
const png = require('./tavern-street-kit/lib/png.cjs');
for (const rig of ['treeIsoRig4','treeMaps4','treeIsoRig6'])
  (0,eval)(fs.readFileSync(path.join(__dirname,rig+'.js'),'utf8'));
const root = path.resolve(__dirname,'../../../Assets/_Project');
const size=1024, atlas=Buffer.alloc(size*size*4), pieces=[];
let left=0, top=0, shelf=0;
const colours = [0xff5031,0xffbc47,0x52db92,0xff983c,0x67a6ff,0xffcf70];
const fir = [0x142f2d,0x204734,0x356449,0x648259];
const red = [0x761f28,0xbc3433,0xe75639];
const amber = 0xffc859;
function hash(key) {
  let n=0;
  for(const c of key) n=(Math.imul(n,31)+c.charCodeAt(0))>>>0;
  return n;
}
function fixture(host,slot,at,draw,until,face=-1) {
  const indoor=!['green','shell','boat'].includes(slot);
  let pixels=[], bulbs=[], glow=[], seed=hash(host);
  const point=(x,y,c,a=255,layer=pixels)=>layer.push([Math.round(x),Math.round(y),c,a]);
  function disc(x,y,r,c,a=255,layer=pixels) {
    for(let i=-Math.floor(r);i<=r;i++) for(let j=-Math.floor(r);j<=r;j++)
      if(i*i+j*j<=r*r) point(x+i,y+j,c,a,layer);
  }
  function bulb(x,y,c,small=false) {
    if(slot==='boat') bulbs.push({x:Math.round(x)+.5,y:Math.round(y)+.5,rgb:c});
    const r=small?1:1.5;
    disc(x,y,r+.5,0x263636);
    disc(x,y,r,c);
    point(x,y+1,0xffe8bc);
    for(const [radius,alpha] of (indoor ? [[4,10],[2,26],[r,180]] : [[8,13],[5,29],[3,80],[r,255]]))
      disc(x,y,radius,c,alpha,glow);
    point(x,y,0xffefd0,255,glow);
  }
  function swag(a,b,count,sag,green=false) {
    const dx=b[0]-a[0], dy=b[1]-a[1], length=Math.ceil(Math.hypot(dx,dy));
    const pos=t=>[a[0]+t*dx,a[1]+t*dy-4*t*(1-t)*sag];
    for(let i=0;i<=length;i++){
      const [x,y]=pos(i/length);
      if(green){
        disc(x,y,2.3,fir[0]);disc(x,y+i%3,1.7,fir[1+i%3]);
        if(i%12===4) disc(x,y,1.4,red[2]);
      } else point(x,y,0x243739);
    }
    for(let i=0;i<count;i++){
      const [x,y]=pos((i+.5)/count);
      point(x,y-1,0x493825);
      bulb(x,y-3,colours[(seed++)%colours.length],green);
    }
  }
  function wreath(x,y,r=7,squeeze=1){
    for(let i=0;i<48;i++){
      let a=i*Math.PI/24,xx=x+r*squeeze*Math.cos(a),yy=y+r*Math.sin(a);
      disc(xx,yy,2.8,fir[0]);disc(xx,yy+1,2,fir[1+i%3]);
      if(i%7===1) disc(xx,yy,1,red[2]);
    }
    for(let dir of [-1,1]) for(let i=1;i<=5;i++){
      disc(x+i*dir,y+r,Math.ceil(i/2),red[1]); point(x+i*dir,y+r+Math.ceil(i/2),red[2]);
      disc(x+dir*i*.6,y+r-i,1.2,red[1]);
    }
    disc(x,y+r,1.5,red[0]);point(x,y+r+1,amber);
  }
  function candle(x,y){
    for(let i=0;i<5;i++) disc(x,y+i,1,0xffd69a);
    bulb(x,y+6,amber,true);point(x,y+8,amber,235,glow);
  }
  function tree(stage,variant,scale){
    const fr=TreeRig6.frame('BalsamFir',{stage,variant}), rgba=TreeRig6.light(fr);
    let rows=new Map();
    for(let y=0;y<fr.h;y++)for(let x=0;x<fr.w;x++){
      const i=4*(x+y*fr.w);
      if(!rgba[i+3])continue;
      const xx=Math.round((x-fr.pivot[0])*scale),yy=Math.round((fr.pivot[1]-y)*scale);
      const c=(rgba[i]<<16)+(rgba[i+1]<<8)+rgba[i+2];
      // The keeper cuts a wider fir. Keep whole needles and the same floor pivot.
      const spread=host==='tavern' && indoor ? 2 : 1;
      for(let j=0;j<spread;j++) point(xx*spread+j,yy,c);
      if(!rows.has(yy))rows.set(yy,[]);
      rows.get(yy).push(xx*spread);
    }
    const h=Math.max(...rows.keys());
    for(let y=Math.round(h*.23);y<h-6;y+=Math.max(10,Math.round(h/6))){
      let row=rows.get(y);
      if(!row||row.length<6)continue;
      let l=row[1],r=row[row.length-2];
      swag([l,y],[r,y+3],Math.max(2,Math.round((r-l)/8)),3);
    }
    for(let i=-5;i<=5;i++){
      point(i,h,amber);point(0,h+i,amber);
      point(i,h,amber,220,glow);point(0,h+i,amber,220,glow);
    }
    bulb(0,h,amber,true);
  }
  draw({swag,wreath,candle,tree,bulb});
  if(!pixels.length)return;
  const all=pixels.concat(glow), xs=all.map(p=>p[0]),ys=all.map(p=>p[1]);
  const x0=Math.min(...xs),y0=Math.min(...ys),w=Math.max(...xs)-x0+1,h=Math.max(...ys)-y0+1;
  const width=(w+2)*(glow.length?2:1);
  if(left+width>size){top+=shelf;left=shelf=0;}
  if(top+h>size||width>size)throw Error('atlas full');
  function write(list,offset){
    for(let [x,y,c,a] of list)atlas.writeUInt32BE(c*256+a,4*(left+offset+x-x0+size*(top+h-1-y+y0)));
  }
  write(pixels,0);write(glow,w+2);
  pieces.push({host,slot,...(bulbs.length?{bulbs}:{}),face,footX:at[0],footY:at[1],x0,y0,x:left,y:size-top-h,w,h,
    gain:indoor ? .09 : 1.65,lit:!!glow.length,until:until??(22.5+(seed%6)/4)});
  left+=width;shelf=Math.max(shelf,h+2);
}

// Optional household overrides. Missing levels take a stable pick by site.
// 0 bare, 1 bow only, 2 window light, 3 full strings. A side door has no bow socket.
const homes=[
  {key:'tavern',face:4,level:3,end:24,door:[0,-48],runs:[
    [[-192,57],[-64,57],7,7],[[-64,57],[64,57],7,8],[[64,57],[192,57],7,7],
    [[-28,-23],[0,-14],2,2],[[0,-14],[28,-23],2,2]]},
  {key:'generalStore',face:4,level:3,end:22.75,runs:[
    [[-137,43],[0,104],7,5],[[0,104],[137,43],7,5],
    [[-119,-70],[0,-70],5,4],[[0,-70],[119,-70],5,4]]},
  {key:'harbourGable',face:4,level:1,door:[0,-36]},
  {key:'whiteFarmhouse',face:1,level:3,door:[-113,-32,6,.7],pane:[37,-41],runs:[
    [[-233,-18],[-167,-54],4,4],[[-128,-81],[-61,-123],4,4],
    [[-235,88],[-134,26],5,6],[[-134,26],[-61,-24],4,6]]},
  {key:'whiteGable',face:4,level:0,door:[0,-39]},
  {key:'creamSaltbox',face:4,level:3,door:[0,-39],runs:[
    [[-112,-10],[-30,-10],4,4],[[30,-10],[112,-10],4,4],
    [[32,-91],[108,-91],4,3]]},
  {key:'redSaltbox',face:2,level:2,pane:[-43,-32]},
  {key:'sageCottage',face:2,level:2,pane:[-104,-32]},
  {key:'basil_house',face:4,door:[0,-39],pane:[-66,-46],runs:[
    [[-109,-90],[-31,-90],5,3],[[31,-90],[109,-90],5,3]]}
];
for(const home of homes){
  home.level ??= hash(home.key)%4;
  if(!home.level) continue;
  fixture(home.key,'shell',[0,0],({swag,wreath,candle,bulb})=>{
    if(home.door) wreath(...home.door);
    if(home.level>=2 && home.pane) {
      const [x,y]=home.pane;
      candle(x,y);
      // Two colours of the tree beyond the glass, clear of the mullion.
      bulb(x+12,y+4,colours[0],true);
      bulb(x+7,y+17,colours[2],true);
    }
    if(home.level>=3) for(const run of home.runs||[])swag(...run);
  },home.end,home.face);
}
fixture('tavern','green',[228,-41],({tree})=>tree('young',2,1),24);
fixture('Moored_owner.landry_monique','boat',[0,0],({swag})=>{
  swag([-5,149],[133,72],9,16);
},23,90);
// Endpoints on the mesh, in rig metres (starboard, forward, up).
Object.assign(pieces.at(-1), {
  mast:{x:1.41,y:0.25,z:4.05},rail:{x:0,y:-4.21,z:1.23},
  from:{x:-5,y:149},to:{x:133,y:72}
});

// TavernFurniture ground anchors. Separate the beam, counter and floor pieces
// so a visitor can stand between them. The entry tree is west of the door.
fixture('tavern','tree',[-48,-72],({tree})=>tree('sapling',0,1),24,4);
fixture('tavern','bar',[57,32],({swag})=>{
  swag([-35,24],[0,24],2,4,true);
  swag([0,24],[35,24],2,4,true);
},24,4);
fixture('tavern','beam',[0,87],({swag,wreath})=>{
  swag([-188,87],[-98,87],5,7,true);
  swag([-98,87],[6,87],5,7,true);
  swag([70,87],[186,87],6,7,true);
  wreath(-62,65,7);
},24,4);
fixture('generalStore','shelves',[0,80],({swag})=>{
  swag([-67,3],[-10,3],3,4,true);
  swag([26,3],[86,3],3,4,true);
},22.75,4);
fixture('generalStore','counter',[-24,-47],({swag})=>{
  swag([-31,15],[21,15],4,4,true);
  swag([95,26],[95,-19],3,0,true);
},22.75,4);
for(const [key,at] of [
  ['redSaltbox',[-114,59]], ['sageCottage',[-116,64]], ['whiteFarmhouse',[-171,-10]]
]){
  const home=homes.find(h=>h.key===key);
  if(home.level<2)continue;
  const end=pieces.find(p=>p.host===key).until;
  fixture(key,'tree',at,({tree})=>tree('sapling',1,1),end,home.face);
}

// Append to the free shelves. The island's cells and lighting stay byte-for-byte
// where they were. Coordinates are relative to each committed sprite's ground pivot.
const islandCount=pieces.length;
function trim(host,draw,until=24) {
  fixture(host,'facade',[0,0],draw,until);
  pieces.at(-1).gain=.52;
}
const front='structure.nmc_main_street_';
trim(front+'flowers',({swag})=>swag([-86,39],[86,39],9,9,true));
trim(front+'antiques',({swag,wreath})=>{
  swag([-92,40],[92,40],11,12);
  wreath(2,75,9);
});
trim(front+'west_block',({swag})=>{
  swag([-199,33],[-5,33],10,10,true);
  swag([3,33],[200,33],12,8);
});
trim(front+'outfitter',({swag})=>swag([-99,32],[99,32],10,9,true));
trim(front+'corner_block',({swag})=>{
  swag([-176,40],[-43,40],8,10);
  swag([-39,40],[100,40],9,12,true);
});
for(const [prefix,count] of [['water_street',7],['route_91_town',2],
                              ['main_street_lot',1],['water_street_east',3]]){
  for(let i=1;i<=count;i++) trim('prop.nmc_'+prefix+'_lamp_'+i,({wreath,bulb})=>{
    wreath(0,76,7);
    if(i%2) bulb(0,67,amber,true);
  });
}
pieces.push({...pieces.find(p=>p.slot==='green'),host:'structure.nmc_square_fountain',footX:154,footY:113});
trim('structure.nmc_restaurant',({swag,wreath})=>{
  swag([-248,-23],[-65,-23],10,9,true);
  swag([35,-23],[237,-23],12,10);
  wreath(-14,-39,9);
});
trim('structure.nmc_shed_hughie',({swag})=>swag([-72,7],[72,7],9,9,true));
fixture('Moored_owner.campbell_hughie','boat',[0,0],({swag})=>{
  swag([0,0],[132,0],8,11);
},24,90);
Object.assign(pieces.at(-1),{
  mast:{x:0,y:0,z:3.5},rail:{x:0,y:-4,z:1.1},from:{x:0,y:0},to:{x:132,y:0},gain:.5
});

trim('lanternPost_4',({swag})=>swag([0,55],[505,55],24,19));
const creek=pieces.splice(islandCount);

if(!process.argv.includes('--layout-only')) png.write(root+'/Art/Foliage/Festive.png',size,size,atlas);
fs.writeFileSync(root+'/Data/Config/Festive.json',JSON.stringify({
  region:'StPeters',ppu:32,strength:1.25,pieces,
  regions:[{region:'NineMileCreek',ppu:32,strength:1.25,pieces:creek}]
},null,2)+'\n');
