// Run from the repository root with Node 24. Read the same dialled houses and crops as
// VillageBuildingKit. Bake directly from the rig's geometry and sky visibility, before
// lighting, keylines or props. Zero means never, 1..255 is the first cover that settles.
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
const houses = fs.globSync('Assets/_Project/Art/Sprites/Buildings/*/Village_*.json')
    .map(file => JSON.parse(read(file))).filter(s => s.rig === 'house');
for (const s of houses.concat(yard.pieces.filter(s => s.cat === 'fence'))) {
    const fence = s.cat === 'fence';
    const cols = s.cols ?? s.columns;
    const opts = builds[s.build] ?? vm.runInNewContext('('+s.optionsJs+')');
    const w = s.cellW*cols, h = s.cellH*s.rows;
    const rows = Buffer.alloc((w+1)*h);
    for (let d=0; d<s.facings; d++) {
        // CounterClockwise in the rig, corrected to the catalog facing in the sheet.
        const dir = (s.facings-d)%s.facings;
        const frame = fence ? YardIso.frame(s.piece,dir,opts) : HouseIso.frame(dir,opts);
        const {gb,sv,W,H} = frame;
        assert.equal(W,s.nativeCellW ?? yard.nativeCellW);
        assert.equal(H,s.nativeCellH ?? yard.nativeCellH);
        const ox = (d%cols)*s.cellW, oy = Math.floor(d/cols)*s.cellH;
        let count = 0;
        for (let y=0;y<s.cellH;y++) for (let x=0;x<s.cellW;x++) {
            const i = (y+s.cropY)*W+x+s.cropX;
            // CoastalPass 3.2.0 exposure gates. Keep steps clear and exclude emitters.
            if (!gb.a[i] || gb.em[i] || gb.nz[i]<=0.3 || sv[i]<=46 || (!fence && gb.Z[i]<1)) continue;
            const slope = 1-gb.nz[i], shelter = 1-sv[i]/255;
            rows[(oy+y)*(w+1)+ox+x+1] = Math.min(255,Math.round(36+190*slope+100*shelter));
            count++;
        }
        assert(count>0,s.sheet+' empty facing '+d);
    }
    fs.writeFileSync(out+s.sheet,png(w,h,rows));
    console.log(s.sheet,w,h);
}
