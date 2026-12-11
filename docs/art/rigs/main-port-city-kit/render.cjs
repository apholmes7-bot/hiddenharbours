'use strict';
// Render study cells in a scratch directory. Never writes to an input kit or the game.
const fs = require('fs'), path = require('path'), vm = require('vm');
const {load,png} = require('../nmc-buildings-bake/bake.cjs');
const glass = require('../nmc-warm-glass/warmGlass.cjs');
const out = process.argv[2];
if (!out) throw Error('Supply a scratch output directory');
fs.mkdirSync(out,{recursive:true});
const c = load(), kit = c.NmcFishPlant;
vm.runInContext(fs.readFileSync(path.join(__dirname,'portRig.js'),'utf8'),c);
c.PortCity.install(kit);
const records = {};
const night = c.WeatherSky.at({time:22.5,cloud:.05,wind:.3});
function save(key,r,data) {
  fs.writeFileSync(path.join(out,key+'.png'),png(r.w,r.h,data));
}
function overlay(base,layer) {
  if (!layer) return;
  for(let i=0;i<base.length;i+=4) if(layer[i+3]) base.set(layer.subarray(i,i+4),i);
}
// Choose the most frequent existing ramp step per visible face. This keeps the
// renderer's directional light and silhouette while removing granular occlusion.
function flatFaces(frame,rgba) {
  const counts=new Map(), fid=frame.gb.fid, occupied=frame.gb.a;
  for(let i=0;i<fid.length;i++) {
    if(!occupied[i]) continue;
    let face=counts.get(fid[i]);
    if(!face) {face=new Map();counts.set(fid[i],face);}
    const j=4*i, tone=(rgba[j]<<16)|(rgba[j+1]<<8)|rgba[j+2];
    face.set(tone,(face.get(tone)||0)+1);
  }
  const tones=new Map();
  for(const [id,face] of counts) {
    let best=-1,bestTone=0;
    for(const [tone,count] of face) if(count>best){best=count;bestTone=tone;}
    tones.set(id,bestTone);
  }
  for(let i=0;i<fid.length;i++) if(occupied[i]){
    const t=tones.get(fid[i]),j=4*i;
    rgba[j]=t>>16;rgba[j+1]=(t>>8)&255;rgba[j+2]=t&255;
  }
}
function draw(key,api,dir=4,opts={}) {
  const r=api.render(key,dir,{...opts,flat:true,flatPass:true,lit:0,outline:false,despeckle:true});
  const dark=api.relight(r.frame,night,{lit:0});
  const lit=api.relight(r.frame,night,{lit:1});
  if(c.PortCity.pieces[key]) {
    flatFaces(r.frame,r.rgba); flatFaces(r.frame,dark);
    // Restore the native-size sign letters after shading the face beneath them.
    api.letter(r.frame,r.rgba,opts);
    api.letter(r.frame,dark,opts);
  }
  const mask=glass.glowOf(key,{...r,rgba:lit});
  overlay(dark,mask.rgba);
  overlay(dark,r.glow);
  // Only the lens takes the lamp colour in this separate lighting study.
  const gb=r.frame.gb;
  for(let i=0;i<r.w*r.h;i++) if(gb.a[i] && r.frame.mdl.EM[gb.em[i]]==='lamp')
    dark.set([242,237,207,255],4*i);
  save(key,r,r.rgba);save(key+'-night',r,dark);
  records[key]={pivot:[r.px,r.py],label:c.PortCity.pieces[key],panes:mask.panes.length??mask.panes,
    anchors:api.anchors(key,dir,opts)};
}
for(const k of Object.keys(c.PortCity.pieces)) draw(k,kit);
for(const k of ['boardwalkLamp','bench','lifeRingPost']) draw(k,c.NmcSetPieces);
draw('fishPlant',kit);
const shops=require('../nmc-main-street-shops-kit/bake.cjs').build();
const n='NmcMainStreet_chandlery';
fs.writeFileSync(path.join(out,'chandlery.png'),shops[n+'.png'].bytes);
records.chandlery={pivot:JSON.parse(shops[n+'.json'].text).pivotPx};
const host=require('../nmc-main-street-plaza-kit/lib/host.cjs').load();
const variants=require('../nmc-main-street-plaza-kit/lib/plan.cjs').plan(host).variants;
const post=[...variants.values()].find(v=>v.users.includes('structure.nmc_main_street_post_office'));
const p=require('../nmc-main-street-plaza-kit/lib/draw.cjs').render(host,post);
save('post',p,p.rgba); records.post={pivot:[p.px,p.py]};
for(const [file,api,key,dir] of [['harbourTugIsoRig.js','HarbourTugIso','tug',2],['doryIsoRig.js','DoryIso','dory',3],['cruiserIsoRig.js','CruiserIso','cruiser',6]]){
  vm.runInContext(fs.readFileSync(path.join(__dirname,'..',file),'utf8'),c);
  const boat=c[api], options={outline:false,keyline:false,flat:true};
  if(key==='cruiser') {
    options.mats=Object.fromEntries(Object.entries(boat.matsFor().MATS)
      .map(([id,paint])=>[id,{...paint,dith:0}]));
  }
  const rgba=boat.render(dir,options);
  save(key,{w:boat.W,h:boat.H},rgba);
  records[key]={pivot:[boat.pivot.x,boat.pivot.y]};
}
// Assemble the existing east recreational float with its landward gangway at this tide.
const marinaSources = [
  ...['wharfRig2.geo','wharfRig2.fam','wharfRig2.verbs','wharfRig2','wharfRig2.kit'].map(s=>'nmc-shipyard-kit/'+s),
  ...['marinaRig','marinaBoats','marinaKit','nmcWharf','marinaGangway'].map(s=>'nmc-marina-kit/'+s)
];
for (const file of marinaSources) vm.runInContext(fs.readFileSync(path.join(__dirname,'..',file+'.js'),'utf8'),c);
c.NmcWharf.defineHarbours();
const east=c.WharfRig2Kit.HARBOURS.nmc_east;
const layout=east.layout({tideRange:east.tideRange});
const pontoon=JSON.parse(JSON.stringify(layout.mods.find(m=>m.id==='recFloat')));
pontoon.at=[0,0];pontoon.o.deckZ=c.WharfGeo2.resolve(pontoon.key,pontoon.o).deckZ-2.2;
const gang={id:'access',hinge:[0,10,2.05],u:[0,-1],L:9,W:1.24,floatGrp:null,landZ:()=>.55};
c.WharfRig2Kit.define('portProofFloat',{label:'Park basin landing',tideRange:4.4,bed:()=>-8,
  layout:()=>({mods:[pontoon],gangs:[gang],lines:[]})});
const wharf=c.WharfRig2,frame=wharf.frame('harbour:portProofFloat',{dir:0,ppu:32,tide:0,flat:true});
save('float',frame,wharf.view(frame,'lit',c.WeatherSky.at({time:14,cloud:.1,wind:.3}),{flat:true,outline:false}));
save('float-night',frame,wharf.view(frame,'lit',night,{flat:true,outline:false}));
records.float={pivot:[frame.px,frame.py]};
fs.writeFileSync(path.join(out,'cells.json'),JSON.stringify(records,null,2));
