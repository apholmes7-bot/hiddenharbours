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
const mode=process.argv[3] || 'all';
const index=path.join(out,'cells.json');
const records = mode !== 'all' && fs.existsSync(index) ? JSON.parse(fs.readFileSync(index)) : {};
const night = c.WeatherSky.at({time:22.5,cloud:.05,wind:.3});
function save(key,r,data) {
  fs.writeFileSync(path.join(out,key+'.png'),png(r.w,r.h,data));
}
function overlay(base,layer) {
  if (!layer) return;
  for(let i=0;i<base.length;i+=4) if(layer[i+3]) base.set(layer.subarray(i,i+4),i);
}
// Choose the most frequent ramp step per face and drawn material course. Keep the
// renderer's directional light and silhouette while removing granular occlusion.
function materialSteps(frame,rgba) {
  const counts=new Map(), fid=frame.gb.fid, occupied=frame.gb.a;
  for(let i=0;i<fid.length;i++) {
    if(!occupied[i]) continue;
    const id=fid[i]*16+frame.gb.sb[i];
    let face=counts.get(id);
    if(!face) {face=new Map();counts.set(id,face);}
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
    const t=tones.get(fid[i]*16+frame.gb.sb[i]),j=4*i;
    rgba[j]=t>>16;rgba[j+1]=(t>>8)&255;rgba[j+2]=t&255;
  }
}
function draw(key,api,dir=4,opts={}) {
  const r=api.render(key,dir,{...opts,flat:true,flatPass:true,lit:0,outline:false,despeckle:true});
  const dark=api.relight(r.frame,night,{lit:0});
  const lit=api.relight(r.frame,night,{lit:1});
  if(c.PortCity.pieces[key]) {
    materialSteps(r.frame,r.rgba); materialSteps(r.frame,dark);
    // Restore the native-size sign letters after shading the face beneath them.
    api.letter(r.frame,r.rgba,opts);
    api.letter(r.frame,dark,opts);
  }
  const mask=glass.glowOf(key,{...r,rgba:lit});
  const gb=r.frame.gb;
  for(let i=0;i<r.w*r.h;i++) {
    if(!gb.a[i]) continue;
    const emitter=r.frame.mdl.EM[gb.em[i]], tag=r.frame.mdl.TAGS[gb.tg[i]];
    if(key==='fishPlant' && emitter==='rooflight') mask.rgba[i*4+3]=0;
    if(key==='exchange' && tag==='clockFace') dark.set([255,246,224,255],4*i);
  }
  overlay(dark,mask.rgba);
  overlay(dark,r.glow);
  // Only the lens takes the lamp colour in this separate lighting study.
  for(let i=0;i<r.w*r.h;i++) if(gb.a[i] && r.frame.mdl.EM[gb.em[i]]==='lamp')
    dark.set([198,180,142,255],4*i);
  save(key,r,r.rgba);save(key+'-night',r,dark);
  records[key]={pivot:[r.px,r.py],label:c.PortCity.pieces[key],panes:mask.panes.length??mask.panes,
    anchors:api.anchors(key,dir,opts)};
}
const frontage=require('./frontages.cjs');
const plaza=require('../nmc-main-street-plaza-kit/lib/draw.cjs');
const host=require('../nmc-main-street-plaza-kit/lib/host.cjs').load();
frontage.fitRoofs(host);
if(mode!=='landmarks'){
  const variants=require('../nmc-main-street-plaza-kit/lib/plan.cjs').plan(host).variants;
  const post=[...variants.values()].find(v=>v.users.includes('structure.nmc_main_street_post_office'));
  const p=plaza.render(host,post);
  save('post',p,p.rgba); records.post={pivot:[p.px,p.py]};
  const shops=require('../nmc-main-street-shops-kit/bake.cjs').build(), n='NmcMainStreet_chandlery';
  fs.writeFileSync(path.join(out,'chandlery.png'),shops[n+'.png'].bytes);
  records.chandlery={pivot:JSON.parse(shops[n+'.json'].text).pivotPx};
  for(const [key,opts] of Object.entries(frontage)){
    const variant={...post,opts,name:key};
    const day=plaza.render(host,variant);
    const raw=host.NmcStores.render('msBlock',4,{...opts,sky:night});
    const fr=raw.fr, gb=fr.gb;
    materialSteps(fr,day.rgba);
    // Empty flats and pulled roller blinds stay dark in the pane-only overlay.
    const upper=fr.mdl.TAGS.map(t=>t==='win.glass');
    for(let i=0;i<gb.a.length;i++) if(gb.a[i] && upper[gb.tg[i]]){
      const em=fr.mdl.EM[gb.em[i]]||'';
      const window=Number(em.split(':')[1]);
      if(em.startsWith('dim') || (window%3===0 && gb.Z[i] > opts.fl[0]+1.55)) gb.em[i]=0;
    }
    const g=plaza.glassOverlay(fr);
    const dark=raw.rgba;
    materialSteps(fr,dark);
    for(let j=0;j<dark.length;j+=4){

      if(upper[gb.tg[j/4]] && g.rgba[j+3]){
        const tone=g.rgba[j]===246?plaza.GLASS.mid:g.rgba[j]===230?plaza.GLASS.edge:plaza.GLASS.shade;
        g.rgba.set(tone,j);
      }
    }
    overlay(dark,g.rgba);
    if(key==='tap') overlay(dark,plaza.signGlow(host,fr,variant).rgba);
    save(key,day,day.rgba);save(key+'-night',day,dark);
    records[key]={pivot:[day.px,day.py],label:c.PortCity.pieces[key],panes:g.panes};
  }
}
if(mode==='shops'){ fs.writeFileSync(index,JSON.stringify(records,null,2));process.exit(0); }
for(const k of Object.keys(c.PortCity.pieces)) if(!frontage[k]) draw(k,kit);
if(mode==='landmarks'){fs.writeFileSync(index,JSON.stringify(records,null,2));process.exit(0);}
for(const k of ['boardwalkLamp','bench','lifeRingPost']) draw(k,c.NmcSetPieces);
draw('fishPlant',kit);
draw('toteStack',kit);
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
