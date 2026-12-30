// The town uses the same thresholds and tone bits as village-return. Reconstruct
// the exact installed facings and crops. Keep common props at native resolution,
// reduce the mask (never the artwork) on large sheets with many orientations.
module.exports = function bake({read, writeMask, retention, scatter, WharfBuilding2}) {
    const fs = require('node:fs'), vm = require('node:vm'), path = require('node:path');
    const {decode} = require('../flat-tones/png.cjs');
    const sprites = 'Assets/_Project/Art/Sprites/';
    const town = sprites+'NineMileCreek/', buildings = sprites+'Buildings/NineMileCreek/';
    const sheets = new Set();
    let bytes = 0;
    function bakeSheet(sheet,W,H,scale,draw) {
        const w=Math.ceil(W/scale), h=Math.ceil(H/scale);
        const rows=Buffer.alloc((w+1)*h);
        function mark(x,y,z=1,dim=false,lip=false) {
            const i=Math.floor(y*h/H)*(w+1)+1+Math.floor(x*w/W);
            const patch=retention(x/36,y/16), grain=scatter(x>>2,y>>1);
            if (lip && grain<.21) return;
            const tone=lip ? 3 : dim ? 2 : patch>.61 || grain>.87 ? 1 : 0;
            const threshold=6+24*patch+11*grain+14*(1-z)+(lip?12:0);
            rows[i]=tone*64+Math.min(63,Math.round(threshold));
        }
        function frame(fr,ox=0,oy=0,cx=0,cy=0,cw=W,ch=H,min=.16) {
            const {gb:g,sv,W:width,H:height}=fr;
            for(let y=0;y<ch;y++) for(let x=0;x<cw;x++){
                const u=x+cx,v=y+cy,i=u+v*width;
                if(u<0||u>=width||v<0||v>=height||!g.a[i]||g.nz[i]<.32||
                    g.Z[i]<min||g.em?.[i]||sv[i]<40) continue;
                const lip=!g.a[i+width]||g.nz[i+width]<.3||g.sb[i]<-1;
                mark(ox+x,oy+y,g.nz[i],sv[i]<155||g.ny[i]>.2,lip);
            }
        }
        draw(frame,mark);
        if(!rows.some(Boolean))return;
        if(sheets.has(sheet)) throw Error('duplicate '+sheet);
        sheets.add(sheet); bytes+=w*h;
        writeMask({sheet:sheet+'.png'},w,h,rows);
    }
    // The single-facing kit trims each day/night pair to the ink in its day frame.
    // Match the published ground point, including padding at the edges.
    const kit = '../../docs/art/rigs/nine-mile-creek-1/';
    const ctxTown = require(kit+'lib/host.cjs').load();
    const R = require(kit+'lib/render.cjs'), C = require(kit+'lib/catalog.cjs');
    const pictures = require(kit+'manifest.json').pictures;
    function roof(name, pose) {
        const p = pictures.find(p=>p.name===name);
        const step = p.w*p.h > 280000 ? 2 : 1;
        bakeSheet(name,p.w,p.h,step,frame=>frame(pose.fr,0,0,
            pose.day.px-p.pivotPx[0],pose.day.py-p.pivotPx[1],p.w,p.h,.7));
    }
    for (const b of C.blocks()) roof('nmTown_'+b.id,R.block(ctxTown,b.opts,'none'));
    for (const k of Object.keys(R.SHEDS)) roof('nmShed_'+k,R.shed(ctxTown,k));
    const frontsOnly = process.argv.includes('--town-fronts-only');
    const host=require('../../docs/art/rigs/nmc-main-street-plaza-kit/lib/host.cjs').load();
    const plan=require('../../docs/art/rigs/nmc-main-street-plaza-kit/lib/plan.cjs').plan(host);
    for(const v of plan.variants.values()){
        if(/msCar|forklift/.test(v.kind))continue;
        const retired = v.name.startsWith('msBlock_');
        if (frontsOnly && !retired) continue;
        const fr=host.NmcStores.frame(v.kind,v.dir,v.opts);
        bakeSheet(v.name,fr.W,fr.H,retired?6:fr.W*fr.H>280000?2:1,frame=>frame(fr));
    }
    for(const s of JSON.parse(read(buildings+'Buildings.json')).buildings){
        const retired = pictures.some(p=>p.replaces===s.key);
        if (frontsOnly && !retired) continue;
        const c=JSON.parse(read(buildings+s.sheet.replace('.png','.json')));
        const opts=vm.runInNewContext(s.optionsJs,{WharfBuilding2});
        bakeSheet(s.sheet.slice(0,-4),c.cellW*c.cols,c.cellH*c.rows,retired?9:3,frame=>{
            for(let d=0;d<c.facings;d++){
                const fr=WharfBuilding2.frame((c.facings-d)%c.facings,opts);
                frame(fr,d%c.cols*c.cellW,Math.floor(d/c.cols)*c.cellH,
                    c.cropX-(fr.x0??0),c.cropY-(fr.y0??0),c.cellW,c.cellH,1);
            }
        });
    }
    if (frontsOnly) return;
    const ctx=vm.createContext({console});
    for(const f of ['nmc-set-pieces-kit/lib/weatherSky.js','nmc-set-pieces-kit/lib/coastalPass.js',
        'nmc-set-pieces-kit/nmcSetPieces.js','nmc-fish-plant-kit/nmcFishPlant.js',
        'nmc-community-hall-kit/nmcCommunityHall.js'])
        vm.runInContext(read('docs/art/rigs/'+f),ctx,{filename:f});
    ctx.NmcCommunityHall.install(ctx.NmcFishPlant);
    for(const [sheet,key,opts] of [['NmcCommunityHall','communityHall',{}],['NmcFishPlant','fishPlant',{doors:'closed'}]]){
        const fr=ctx.NmcFishPlant.frame(key,4,opts);
        bakeSheet(sheet+'_exterior',fr.W,fr.H,3,frame=>frame(fr));
    }
    for(const s of JSON.parse(read(town+'SetPieces/nmcSetPieces.contract.json')).pieces){
        if(!['restaurant','fishMarket','officeTrailer','harbourLight'].includes(s.key))continue;
        bakeSheet(s.sheet,s.sheetW,s.sheetH,3,frame=>{
            for(const f of s.frames){
                const fr=ctx.NmcSetPieces.frame(s.key,f.rigDir,JSON.parse(s.optionsJson));
                frame(fr,f.cell%s.cols*s.cellW,Math.floor(f.cell/s.cols)*s.cellH,
                    f.cropX,f.cropY,s.cellW,s.cellH,.85);
            }
        });
    }

    const missing=require('../../docs/art/rigs/nmc-missing-buildings-kit/lib/host.cjs').load();
    const {P}=require('../../docs/art/rigs/nmc-missing-buildings-kit/pieces.cjs');
    for(const s of JSON.parse(read(town+'MissingBuildings/NmcMissingBuildings.sprites.json')).sprites){
        const p=P.find(p=>p.key===s.key);
        const fr=missing.NmcStores.frame('mb_'+p.kind,p.dir,p.opts);
        bakeSheet(s.file.slice(0,-4),s.w,s.h,3,frame=>
            frame(fr,0,0,fr.C.ox-s.pivotPx[0],fr.C.oy-s.pivotPx[1]));
    }

    // Older baked pieces without a common normals contract get the narrow
    // exposed cap only. Test the silhouette in each slice independently, so
    // sky behind a seat back or the arm of a post can receive a second lip.
    for(const file of [...fs.globSync(town+'**/*.png'),...fs.globSync(buildings+'*.png'),
        sprites+'Buildings/NineMileCreekHouseTeal.png']){
        const sheet=path.basename(file,'.png');
        if(sheets.has(sheet)||/night|glow|room|cutaway|^NmcCreek_creekHouse|_car_|WaterSide|floor/i.test(sheet))continue;
        if(!/exterior|NmcMissing|NmcMainStreet|HouseTeal|sign|bench|lamp|trailer|camper|cabin|cottage|shed|planter|hedge|office|house|stand|store|canopy|rack|shelter|post|kiosk|mailbox|pallet|picket|table|fence|gate|deckchair|lodge|gazebo|barn|awning|bin|chair|booth|hut|pylon|cooler|porch|depot|shop/i.test(sheet))continue;
        const {w,h,rgba}=decode(fs.readFileSync(file));
        const step=w*h>500000 ? 5 : w*h>45000 ? 2 : 1;
        bakeSheet(sheet,w,h,step,(_,mark)=>{
            const meta=read(file+'.meta');
            const cells=[...meta.matchAll(/rect:\s+serializedVersion: \d+\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)/g)];
            if(!cells.length)cells.push([null,0,0,w,h]);
            for(const rect of cells){
                const [left,bottom,width,height]=rect.slice(1).map(Number), top=h-bottom-height;
                for(let x=left;x<left+width;x++){
                    let depth=0;
                    const teal=sheet==='NineMileCreekHouseTeal';
                    const cap=teal ? 65 : step+2+Math.floor(4*retention(x/11,top));
                    for(let y=top;y<top+height;y++){
                        const i=(y*w+x)*4;
                        if(rgba[i+3]<160){depth=0;continue;}
                        depth++;
                        if(teal && (y-top>61 || rgba[i]>rgba[i+1]))continue;
                        if(depth<=cap && y<top+height*.84 && (depth>1 || step>1))
                            mark(x,y,1,depth>cap*.67,depth===cap);
                    }
                }
            }
        });
    }
    console.log(sheets.size+' sheets, '+bytes+' bytes R8');
    if(bytes+1024*1024*2>=12000000) throw Error('town snow budget exceeded');
};
