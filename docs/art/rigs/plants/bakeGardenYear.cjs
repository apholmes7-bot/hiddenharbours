// Run with node after baking Yard, Tavern Street, Wharf Decor and the NMC prop kits.
// Operate on the finished rig rasters so rotations, joins and feet always follow their source.
// No copy of summer: index 0 in the runtime is the original scene sprite.
'use strict';
const fs = require('fs'), path = require('path');
const png = require('../../../../tools/flat-tones/png.cjs');
const art = path.resolve(__dirname, '../../../../Assets/_Project/Art');
const dir = path.join(art, 'Sprites'), output = path.join(art, 'Resources');
const states = ['turning','fall','bare','dust','snow','bud','spring'];
const kinds = [
  ['kitchen', /^IslandYard_garden_/],
  ['basket', /^nmc_(boardwalkLamp_[ab]|route91_bridge)$/],
  ['evergreen', /^(YardLane_hedge|NmcShore_hedge)/],
  ['hedge', /^(TavernStreet_hedge|Yard_hedge|NmcCreek_hedge|hedge_)/],
  ['row', /^(GardenBed$|Yard_(vegRows|potatoDrills)|.*raisedBeds_)/],
  ['flower', /^TavernStreet_flowerClump/],
  ['bed', /^(Yard_(borderBed|barrelPlanter|doryPlanter)|TavernStreet_flowerBedWall|drumPlanter|planterBox|planterBench_|flowerRack_|.*gardenBed_)/]
];
const hash = (x,y) => {
  let v = Math.imul(x+211, 374761393) + Math.imul(y+919, 668265263);
  v = Math.imul(v ^ (v>>>13),1274126177);
  return (v ^ (v>>>16)) >>> 0;
};
const mix = (a,b,t) => a.map((c,i)=>Math.round(c+(b[i]-c)*t));
const wood = [[60,46,43],[84,62,49],[109,83,61],[145,110,73]];
const soil = [[55,44,40],[73,55,45],[86,65,51],[102,79,59]];
const leaf = [[42,61,40],[72,97,46],[115,142,63],[160,176,79]];
const frost = [[143,163,175],[175,194,200],[209,220,222],[232,235,227]];
// The bridge and lamp share nmcSetPieces.basket. Restrict the change to that
// material ramp: road lines, painted railings and lantern panes keep their colours.
const ivy = new Set([0x35572f,0x5e864b,0x4e723f,0x2b462a]);
const bloom = new Set([0x712534,0xda5c66,0xe2c04c,0x942d3e,0x52202c]);
// The Town and Wharf rigs reuse green paint and warm timber beside foliage.
// Match their actual pigment tables so joinery and metal survive a bare day.
const wharfLeaves = new Set([0x384835,0x465a41,0x202a20,0x576d4e,0x2c382a,0x69815e]);
const townPetals = new Set([0xd37494,0xd4b657,0xcd6e7c,0xc85b54,0x876b9a,0xd9dad2,0x923d61,
  0x8c9594,0xd09da3,0x654c7e,0x9d6673,0x513f69,0x6e787c,0x5b676b,0xb57b87,0x8f782f,0x8e374c]);
function draw({w,h,rgba},kind,state,key) {
  const wharf=key==='drumPlanter'||key==='planterBox';
  const town=/^(gardenBed_|flowerRack_|planterBench_|raisedBeds_)/.test(key);
  const raised=key.startsWith('raisedBeds_');
  const border=raised?0xb79266:key.startsWith('gardenBed_')?0xc7bba1:0;
  // These beds face the camera. Restore the back plank hidden behind the stems.
  let rim=-1, plank=border;
  if(border)for(let y=0;y<h;y++){
    let count=0,shadow=0;
    for(let x=0;x<w;x++){
      const i=(y*w+x)*4;
      if(!rgba[i+3])continue;
      const color=(rgba[i]<<16)+(rgba[i+1]<<8)+rgba[i+2];
      if(color===border)count++;
      if(color===0x8f8673)shadow++;
    }
    if(count+(!raised?shadow:0)>w/9){
      rim=y;plank=count>shadow?border:0x8f8673;break;
    }
  }
  const out = Buffer.alloc(w*h*4);
  const winter = ['bare','dust','snow'].includes(state), spring = state==='spring', bud = state==='bud';
  const put = (x,y,rgb) => {
    if(x<0||x>=w||y<0||y>=h)return;
    const i=(y*w+x)*4;
    out[i]=rgb[0];out[i+1]=rgb[1];out[i+2]=rgb[2];out[i+3]=255;
  };
  const top=Array(w).fill(h),bottom=Array(w).fill(-1);
  for(let y=0;y<h;y++) for(let x=0;x<w;x++){
    const i=(y*w+x)*4;
    if(!rgba[i+3])continue;
    const rgb=[rgba[i],rgba[i+1],rgba[i+2]], [r,g,b]=rgb;
    const l=Math.min(3,Math.floor((g+6)/43)), n=hash(x,y);
    if(kind==='basket'){
      const code=(r<<16)+(g<<8)+b;
      const flower=bloom.has(code);
      if(!flower&&!ivy.has(code)){put(x,y,rgb);continue;}
      if(winter){
        if(flower&&state!=='bare')put(x,y,frost[state==='snow'?3:1]);
        else if(!flower)put(x,y,wood[1]);
      }else if(spring)put(x,y,flower?[243,212,105]:leaf[2]);
      else put(x,y,bud?leaf[1]:wood[flower?2:1]);
      continue;
    }
    const hedge=kind==='hedge'||kind==='evergreen';
    const pigment=(r<<16)+(g<<8)+b;
    // wharfDecorRig.pDrumPlanter uses the same sage 'body' pigment for
    // sprouts and paint. Resolve the opening inside each of the eight iron rims.
    const drum=key==='drumPlanter';
    const opening=drum && ((x%(w/8)+.5-w/16)/(w/20))**2+((y+.5-h*.26)/(h*.18))**2<=1;
    const green=drum?opening:wharf?wharfLeaves.has(pigment):g>r+9 && g>b+6 || (g>b+20 && r<g+10);
    const petal=wharf?false:town?townPetals.has(pigment):b>r+10 || r>g+30 || (g>132 && r>130 && b>114 && (kind==='flower'||r-g>4||r===233))
      || (r===209&&g===206&&b===196) || (r===198&&g===183&&b===201);
    if(!hedge && kind!=='flower' && !green && !petal){put(x,y,rgb);continue;}
    if(rim>=0&&(raised||winter||bud)){
      if(y<rim)continue;
      if(y<rim+2){put(x,y,[plank>>16,(plank>>8)&255,plank&255]);continue;}
    }
    top[x]=Math.min(y,top[x]);bottom[x]=Math.max(bottom[x],y);
    if((drum||rim>=0&&!raised) && (winter||bud)){put(x,y,soil[1+(n%3===0?1:0)]);continue;}
    if(hedge){
      if(kind==='hedge'&&(winter||bud))continue;
      const autumn=[g+12,Math.round(g*0.79),Math.round(g*0.48)];
      const target=kind==='evergreen' ? [Math.round(g*0.57),Math.round(g*0.84),Math.round(g*0.68)] : autumn;
      put(x,y,spring||bud ? mix(rgb,leaf[l],bud?.25:.68) : mix(rgb,target,state==='turning'?.43:.88));
    } else if(kind==='row'){
      // Retain each furrow's original relief in the exposed soil.
      put(x,y,raised?soil[1+(n%7===0?1:0)]:soil[Math.min(3,l+(n%5===0?1:0))]);
      if(spring && x%9===4 && y%7===4 && green){
        put(x,y,leaf[0]);put(x-1,y-1,leaf[2]);put(x+1,y-1,leaf[3]);
      }
    } else if(!winter && !bud && !petal){
      put(x,y,spring ? leaf[l] : mix(rgb,[g+17,Math.round(g*.81),Math.round(g*.51)],state==='turning'?.55:.94));
    }
  }
  for(let x=1;x<w-1;x++){
    const t=top[x], foot=bottom[x], span=foot-t;
    if(foot<0)continue;
    const n=hash(x,foot);
    if(kind==='hedge'&&(winter||bud)){
      // Re-root the coppice inside the original crown. Side shoots fork off each stool.
      if(x%4!==2)continue;
      const len=Math.floor(span*(.67+(n%29)/100));
      for(let j=0;j<=len;j++){
        const a=x+Math.round(Math.sin(j*.23+x)*1.4), y=foot-j;
        put(a,y,wood[0]);if(j<len*.68)put(a+1,y,wood[1]);
        if(j<len*.29)put(a-1,y,wood[0]);
        if(j%6===2){
          const d=(j%12===2?1:-1);
          for(let k=0;k<=5;k++)put(a+d*Math.floor(k*.8),y-k,wood[1+(k%2)]);
          if(bud)put(a+d*4,y-5,leaf[3]);
        }
        if(bud&&j===len)put(a,y,leaf[2]);
      }
    }
    if(kind!=='flower'&&kind!=='bed')continue;
    if(kind==='bed'&&(winter||bud)&&span>0){
      // A dark bed behind the rim or plank, leaving the vessel itself intact.
      for(let y=foot-Math.floor(span*(rim>=0?1:.5));y<=foot;y++)if(!out[(y*w+x)*4+3])put(x,y,soil[hash(x,y)%3]);
    }
    if(x%6!==3||span<3)continue;
    const y0=kind==='bed'?foot-Math.floor(span*.4):foot;
    const len=Math.min(span, spring?7:bud?2:winter?4:9);
    if(kind==='bed'&&winter)continue;
    for(let j=0;j<len;j++)put(x,y0-j,spring||bud?leaf[1]:wood[2]);
    if(spring){
      // Early bulbs, cup and trumpet alternating down the bed.
      const y=Math.max(1,Math.max(y0-len,t+1)), yellow=n%2;
      put(x-1,y+1,yellow?[244,204,70]:[164,132,193]);
      put(x+1,y+1,yellow?[252,223,110]:[215,193,223]);
      put(x,y+1,yellow?[221,138,44]:[119,86,162]);
      put(x,y,yellow?[255,232,142]:[214,190,229]);
      put(x,y+2,yellow?[246,194,60]:[175,139,195]);
      put(x-1,y0-1,leaf[3]);put(x+1,y0-2,leaf[2]);
    } else if(!winter&&!bud)put(x,y0-len,[177,142,83]);
  }
  if(kind!=='basket'&&(state==='snow'||state==='dust')){
    const deep=state==='snow';
    for(let x=0;x<w;x++)for(let y=0;y<h;y++){
      const i=(y*w+x)*4,n=hash(x,y);
      if(!out[i+3])continue;
      if((town||wharf)&&(y<top[x]||y>bottom[x]))continue;
      const edge=y===0||!out[i-4*w+3];
      const cap=y-top[x]<(deep?5:2);
      const flat=kind==='row' || kind==='bed' && y>=top[x]&&y<=bottom[x] && out[i]>out[i+1];
      const patch=hash(Math.floor((x+n%2)/4),Math.floor((y+(n>>4&1))/3));
      if((edge||cap||flat)&&(deep||patch%3===0))put(x,y,frost[edge?3:1+patch%2]);
    }
  }
  return out;
}
// The kitchen bed already has an empty stage. Borrow it without moving the
// crop's footprint, and use that crop's own first shoots at leaf-out.
function kitchen(key,state) {
  const species=key.match(/^IslandYard_garden_(.+)_(grown|ready|seedlings)$/);
  const stem=state==='spring'&&species ? 'IslandYard_garden_'+species[1]+'_seedlings' : 'IslandYard_garden_bare';
  const {w,h,rgba}=png.decode(fs.readFileSync(path.join(dir,'StPeters/Yards',stem+'.png')));
  if(state==='snow'||state==='dust'){
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
      const i=(y*w+x)*4, patch=hash(Math.floor(x/5),Math.floor(y/3));
      if(!rgba[i+3] || (state==='dust'&&patch%4!==0))continue;
      const rim=x<4||x>=w-4||y>=h-6;
      if(!rim)rgba.set(frost[1+(y%9<2?0:1)+patch%2],i);
    }
  }
  return Buffer.from(rgba);
}
const sheets=[];
for(const file of fs.readdirSync(dir,{recursive:true}).sort()){
  if(!file.endsWith('.png'))continue;
  const key=path.basename(file,'.png'), k=kinds.find(([,re])=>re.test(key));
  if(!k)continue;
  const source=png.decode(fs.readFileSync(path.join(dir,file)));
  sheets.push({key,kind:k[0],source});
}
const width=4096, rows=[];
let x=1,y=1,line=0;
const data=Buffer.alloc(width*width*4);
for(const {key,kind,source} of sheets.sort((a,b)=>b.source.h-a.source.h)){
  const {w,h}=source, cells=[];
  let bare,fall;
  for(const state of states){
    if(x+w>=width){x=1;y+=line+2;line=0;}
    if(y+h>=width)throw Error('Garden atlas overflow');
    const pixels=kind==='kitchen'?kitchen(key,state):draw(source,kind,state,key);
    if(pixels.length!==w*h*4)throw Error('Source cell changed: '+key);
    if(!pixels.some((v,i)=>i%4===3&&v))throw Error('Empty plant cell: '+key+' '+state);
    if(state==='bare')bare=pixels;
    if(state==='fall')fall=pixels;
    if(state==='snow'&&bare.equals(pixels))throw Error('Missing snow surface: '+key);
    if(state==='spring'&&key!=='IslandYard_garden_bare'&&fall.equals(pixels))
      throw Error('Missing leaf-out: '+key);
    for(let j=0;j<h;j++)pixels.copy(data,((y+j)*width+x)*4,j*w*4,(j+1)*w*4);
    cells.push({x,y});line=Math.max(line,h);x+=w+2;
  }
  rows.push({key,kind,w,h,cells});
}
const height=y+line+1;
for(const row of rows)for(const cell of row.cells)cell.y=height-cell.y-row.h;
fs.writeFileSync(path.join(output,'GardenYear.png'),png.encode(width,height,data));
fs.writeFileSync(path.join(output,'GardenYearIndex.json'),JSON.stringify({states,rows})+'\n');
console.log(rows.length,width,height);
