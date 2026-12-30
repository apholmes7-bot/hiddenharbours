// Run from the repository root with Node 24. Read the same dialled houses and crops as
// VillageBuildingKit. Bake directly from the rig's geometry and sky visibility, before
// lighting, keylines or props. The low six bits encode first cover (zero never), the top two encode relief.
const fs = require('node:fs');
const vm = require('node:vm');
const zlib = require('node:zlib');
const assert = require('node:assert/strict');
const art = 'docs/art/rigs/village-return/houses-kit/Art/';
const read = name => fs.readFileSync(name, 'utf8');
for (const file of [art+'building-lifecycle-kit/buildingLifecycleRig.js',
    'docs/art/rigs/interiorPropRig.js', art+'coastalPass.js', art+'houseIsoRig.js'])
    vm.runInThisContext(read(file), {filename:file});

// Read the literal Build.FromDialled dictionaries. Fail on a new expression.
function dials(body) {
    const options = {};
    for (const line of body.split('\n')) {
        const match = line.match(/^\s*\["(\w+)"\]\s*=\s*([^,]+)/);
        if (match) options[match[1]] = JSON.parse(match[2]);
    }
    return options;
}
const builds = {};
const catalog = read('Assets/_Project/Art/Editor/VillageBuildingKit.cs');
for (const [,key,body] of catalog.matchAll(/Build\.FromDialled\("(\w+)", "[^"]+", "house", [^{]+\{([^}]+)}/g))
    builds[key] = dials(body);
const ginny = read('Assets/_Project/Code/Tools/Editor/RigBaking/GinnyCottageShellBake.cs');
builds.ginnyCottage = {...builds.sageCottage, size:Number(ginny.match(/double SizeDial = ([\d.]+)/)[1]), ...dials(ginny)};

function chunk(type, data) {
    const bytes = Buffer.concat([Buffer.from(type),data]);
    const out = Buffer.alloc(8 + bytes.length);
    out.writeUInt32BE(data.length);
    bytes.copy(out,4);
    out.writeUInt32BE(zlib.crc32(bytes),4+bytes.length);
    return out;
}
function png(width,height,rows) {
    const hdr = Buffer.alloc(13);
    hdr.writeUInt32BE(width);
    hdr.writeUInt32BE(height,4);
    hdr[8] = 8;
    return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',hdr),
        chunk('IDAT',zlib.deflateSync(rows)),chunk('IEND',Buffer.alloc(0))]);
}

vm.runInThisContext(read('docs/art/rigs/village-return/yard-landscaping-kit/yardIsoRig.js'));
const yard = JSON.parse(read('Assets/_Project/Art/Sprites/Yard/yardIso.contract.json'));
const out = 'Assets/_Project/Art/Resources/HouseSnow/';
fs.mkdirSync(out,{recursive:true});
for (const suffix of ['.geo.js','.js'])
    vm.runInThisContext(read('docs/art/rigs/wharf-building-kit-v2/wharfBuildingRig2'+suffix));
for (const [,key,preset,settings] of catalog.matchAll(/"(\w+)", "[^"]+", "wharfBuilding2", "(\w+)",\s*([^\n]+)/g)) {
    const decay = settings.match(/decay: "(\w+)"/);
    const dial = settings.match(/\{ "(\w+)", ([^ ]+) }/);
    builds[key] = {...WharfBuilding2.PRESETS[preset],
        ...decay ? {decay:decay[1]} : {[dial[1]]:JSON.parse(dial[2])}};
}
const houses = fs.globSync('Assets/_Project/Art/Sprites/Buildings/*/Village_*.json')
    .map(file => JSON.parse(read(file))).filter(s => ['house','wharfBuilding2'].includes(s.rig));
// Break courses in short runs. Work in rig pixels so the marks stay fixed at every zoom.
function scatter(x,y) {
    let n = Math.imul(x, 374761393) + Math.imul(y, 668265263);
    n = Math.imul(n ^ (n >>> 13), 1274126177);
    return ((n ^ (n >>> 16)) >>> 0) / 4294967296;
}

function retention(x,y) {
    const a=Math.floor(x), b=Math.floor(y), u=x-a, v=y-b;
    const mix=(l,r,t)=>l+t*(r-l);
    return mix(mix(scatter(a,b),scatter(a+1,b),u),
               mix(scatter(a,b+1),scatter(a+1,b+1),u),v);
}

function roofMask(frame) {
    const {gb:g,mdl,sv,W} = frame;
    // The brick stack extends down through the roof. Project its footprint onto
    // the receiving plane, leaving the warm flashing and its snow-free margin.
    const stacks = mdl.faces.filter(f => f.mi === mdl.MI.brick && f.v.length === 4)
        .map(f => f.v.reduce(([x0,x1,y0,y1],[x,y]) =>
            [Math.min(x0,x), Math.max(x1,x), Math.min(y0,y), Math.max(y1,y)],
            [Infinity,-Infinity,Infinity,-Infinity]));
    const up = j => g.a[j] && g.nz[j] > 0.3 && g.Z[j] >= 1;
    return (i,x,y) => {
        const X=g.X[i], Y=g.Y[i];
        if (stacks.some(([l,r,b,t]) => X>l-.17 && X<r+.17 && Y>b-.17 && Y<t+.17)) return 0;
        const grain = scatter(x,y);
        const run = scatter(x>>3,y>>2);
        const edge = 1 + Math.floor(3*scatter(x>>2,7) + 2*grain);
        const lip = !up(i+W*edge) || !up(i-W) || !up(i+1) || !up(i-1);
        if (lip && run + grain < .92) return 0;
        // Read actual recessed joints from CoastalPass, including metal seams.
        const recess = frame.s ? -1 : -2;
        const hood = mdl.TAGS[g.tg[i]] === 'entry.hood';
        const joint = hood ? Math.floor(g.Z[i]*32)%4 === 0 :
            g.sb[i] <= recess && (g.sb[i-W] > recess || g.sb[i-1] > recess);
        const shade = g.ny[i] - g.nx[i]*.7;
        let tone = shade > .12 ? 2 : shade < -.45 ? 1 : 0;
        if (!hood && sv[i] < 175) tone = 2;
        if (lip || (joint && run > .59)) tone = 3;
        else if (g.sb[i] <= recess && run > .24) tone = 1;
        // A thaw first uncovers the lip and joints. Vary retention
        // along the course and across a handful of adjoining courses.
        const patch = retention(x/34,y/16);
        const threshold = 4 + 13*(1-g.nz[i]) + 10*(1-sv[i]/255)
            + 25*patch + 8*run + 4*grain + (lip || joint ? 12 : 0);
        return tone*64 + Math.min(63,Math.round(threshold));
    };
}

// --nmc-only avoids re-baking the island when updating just the town.
require('./nmc-house-snow.cjs')({read, writeMask, retention, scatter, WharfBuilding2});
if (process.argv.includes('--nmc-only') || process.argv.includes('--town-fronts-only')) return;

for (const s of houses.concat(yard.pieces.filter(s => ['fence','bed','hedge','planter'].includes(s.cat) || s.piece === 'doryPlanter'))) {
    const landscaping = !!s.cat;
    const cols = s.cols ?? s.columns;
    const opts = builds[s.build] ?? vm.runInNewContext('('+s.optionsJs+')');
    const w = s.cellW*cols, h = s.cellH*s.rows;
    const rows = Buffer.alloc((w+1)*h);
    for (let d=0; d<s.facings; d++) {
        // CounterClockwise in the rig, corrected to the catalog facing in the sheet.
        const dir = (s.facings-d)%s.facings;
        const wharf = s.rig === 'wharfBuilding2';
        const frame = landscaping ? YardIso.frame(s.piece,dir,opts)
            : (wharf ? WharfBuilding2 : HouseIso).frame(dir,opts);
        const {gb,sv,W,H} = frame;
        if (!wharf) assert.equal(W,s.nativeCellW ?? yard.nativeCellW);
        if (!wharf) assert.equal(H,s.nativeCellH ?? yard.nativeCellH);
        const ox = (d%cols)*s.cellW, oy = Math.floor(d/cols)*s.cellH;
        const roof = landscaping ? null : roofMask(frame);
        const dormant = new Set(Object.entries(frame.mdl.MI)
            .filter(([name]) => /^(leaf|bloom|weed)/.test(name)).map(([,id]) => id));
        let count = 0;
        for (let y=0;y<s.cellH;y++) for (let x=0;x<s.cellW;x++) {
            const u = x+s.cropX-(frame.x0 ?? 0), v = y+s.cropY-(frame.y0 ?? 0);
            if (u<0 || v<0 || u>=W || v>=H) continue;
            const i = v*W+u;
            // CoastalPass 3.2.0 exposure gates. Keep steps clear and exclude emitters.
            if (!gb.a[i] || gb.em[i]) continue;
            const at = (oy+y)*(w+1)+ox+x+1;
            if (landscaping && dormant.has(gb.mi[i])) {
                // 64 is dormant growth below an exposed shelf.
                rows[at] = sv[i]>75 && (gb.nz[i]>.06 || sv[i]>185) ?
                    (gb.nz[i]>.5 ? 14 : 88) : 64;
                count++;
                continue;
            }
            if (gb.nz[i]<=0.3 || sv[i]<=46 || (!landscaping && gb.Z[i]<1)) continue;
            const slope = 1-gb.nz[i], shelter = 1-sv[i]/255;
            rows[at] = landscaping
                ? Math.min(63,Math.round(9+47*slope+25*shelter)) : roof(i,x,y);
            count++;
        }
        assert(count>0,s.sheet+' empty facing '+d);
    }
    writeMask(s,w,h,rows);
}

function writeMask(s,w,h,rows) {
    // Only create importer settings for brand new R8 sheets.
    if (!fs.existsSync(out+s.sheet+'.meta')) {
        const guid = require('node:crypto').randomUUID().replaceAll('-','');
        const meta = read(out+'Village_whiteGable.png.meta').replace(/guid: .+/, 'guid: '+guid);
        fs.writeFileSync(out+s.sheet+'.meta', w>2048 ? meta.replaceAll('2048','4096') : meta);
    }
    fs.writeFileSync(out+s.sheet,png(w,h,rows));
    console.log(s.sheet,w,h);
}

// The smokehouse is a stepped 2D rig. Its own material keys distinguish the
// front pitch from brick, fascia and wall, even where the chimney interrupts it.
const street = require('../../docs/art/rigs/tavern-street-kit/tavernStreet.js');
{
    const {w,h} = street.render('Smokehouse'), keys = street.toneKeys('Smokehouse');
    const rows = Buffer.alloc((w+1)*h);
    for (let i=0;i<keys.length;i++) {
        if (!keys[i]?.startsWith('shingle.')) continue;
        const x=i%w, y=Math.floor(i/w);
        if ([-3,3,-3*w].some(offset=>keys[i+offset]?.startsWith('brick.'))) continue;
        if (!keys[i+w*3]?.startsWith('shingle.') && scatter(x,y)<.46) continue;
        rows[i+y+1] = keys[i]==='shingle.dark' && scatter(x>>3,y)>.5 ? 230 : 20;
    }
    writeMask({sheet:'TavernStreet_smokehouse.png'},w,h,rows);
}

const creek = require('../../docs/art/rigs/north-creek-bake/bakeLib.cjs')
    .load(['north-creek-bake/shoreLaneLib.js','north-creek/nmcCreekHouses.js']);
const manifest = JSON.parse(read('Assets/_Project/Art/Sprites/NineMileCreek/NorthCreek/NmcNorthCreek.sprites.json'));
for (const s of manifest.sprites.filter(s=>s.piece==='creekHouse')) {
    const frame = creek.NmcStores.frame(s.piece,s.dir,s.options);
    const {gb,sv,W,H} = frame, {w,h} = s;
    let left=W,top=H,right=0,bottom=0;
    for (let i=0;i<W*H;i++) if (gb.a[i]) {
        const x=i%W, y=Math.floor(i/W);
        left=Math.min(left,x); top=Math.min(top,y);
        right=Math.max(right,x); bottom=Math.max(bottom,y);
    }
    assert.equal(right-left+1,w);
    assert.equal(bottom-top+1,h);
    const rows = Buffer.alloc((w+1)*h), roof = roofMask(frame);
    for (let y=0;y<h;y++) for (let x=0;x<w;x++) {
        const i=(y+top)*W+x+left;
        if (gb.a[i] && !gb.em[i] && gb.nz[i]>.3 && sv[i]>46 && gb.Z[i]>=1)
            rows[y*(w+1)+1+x]=roof(i,x,y);
    }
    writeMask({sheet:s.file},w,h,rows);
}

// The street kit has keyed materials instead of normals. Light and tip
// are the sky-facing crown. Bury flower clumps but keep the bed's low rim.
for (const key of street.KEYS.filter(k=>/^(Hedge|Flower)/.test(k))) {
    const camel = key.replaceAll('_','').replaceAll('EW','Ew').replaceAll('NS','Ns');
    const sheet = 'TavernStreet_'+camel[0].toLowerCase()+camel.slice(1)+'.png';
    if (!fs.existsSync('Assets/_Project/Art/Sprites/TavernStreet/'+sheet)) continue;
    const {w,h} = street.render(key), keys = street.toneKeys(key);
    const rows = Buffer.alloc((w+1)*h);
    for (let i=0;i<keys.length;i++) {
        const tone=keys[i];
        if (!tone) continue;
        const y=Math.floor(i/w);
        rows[i+y+1] = key.startsWith('FlowerClump') ? 128 :
            key.startsWith('FlowerBed') ? (y < h*.55 ? 128 : tone.startsWith('soil') ? 64 : 16) :
            y<h*.43 ? (/tip|light/.test(tone) ? 12 : 86) :
            y<h*.73 && /tip|light/.test(tone) ? 148 : 64;
    }
    writeMask({sheet},w,h,rows);
}
