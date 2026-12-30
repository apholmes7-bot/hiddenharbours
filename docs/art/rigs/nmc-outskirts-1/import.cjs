'use strict';
// Run after baking, from the repository root. Preserve all previously issued asset identities.
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const manifest = require('./bake/outskirts.json');
const rig = require('./lib/core.cjs');
const dest = 'Assets/_Project/Art/Sprites/NmcOutskirts';
const template = fs.readFileSync('Assets/_Project/Art/Sprites/NmcTown/nmShed_alma.png.meta','utf8');
const guid = key => crypto.createHash('sha256').update(dest + '/' + key).digest('hex').slice(0,32);
fs.mkdirSync(dest, {recursive:true});
function write(name, bytes, w, h, [x,y]) {
    const file = dest + '/' + name;
    fs.writeFileSync(file, bytes);
    if (!fs.existsSync(file + '.meta'))
        fs.writeFileSync(file + '.meta', template.replace(/guid: \w+/, 'guid: ' + guid(name))
            .replace(/spriteID: \w+/, 'spriteID: ' + guid(name + ':sprite'))
            .replace(/spritePivot: .*/, 'spritePivot: {x: ' + x/w + ', y: ' + (1-y/h) + '}'));
}
function visit(row) {
    if (!row || typeof row !== 'object') return;
    if (!row.file) return Object.values(row).forEach(visit);
    const bytes = fs.readFileSync(path.join(__dirname, 'bake', row.file));
    const image = rig.unpng(bytes);
    if (image.w !== row.w || image.h !== row.h ||
        crypto.createHash('sha256').update(image.rgba).digest('hex') !== row.rgbaSha256)
        throw Error(row.file);
    if (row.file === 'buildings/communityHall_day.png') {
        const label = new rig.Canvas(row.w,row.h), name = 'THE PARISH HALL';
        rig.text(label, 250 - Math.floor(rig.textWidth(name,5,1)/2), 456, name, rig.c('green',1), 5,9,1,1);
        const ink = label.rgba();
        for (let i=0; i<ink.length; i+=4) if (ink[i+3]) ink.copy(image.rgba,i,i,i+4);
        return write(path.basename(row.file),rig.png(row.w,row.h,image.rgba),row.w,row.h,row.pivotPx);
    }
    write(path.basename(row.file), bytes, row.w, row.h, row.pivotPx);
}
visit(manifest);

// Project the rig's sockets once. Keep only the ink bounds, like the other overlays.
for (const [name,b] of Object.entries(manifest.buildings)) {
    if (!b.stringLights?.length || ['gymHall','industrialShed','vehicleDealer'].includes(name)) continue;
    const dots = [];
    for (const span of b.stringLights) {
        for (let i = 0; i < span.bulbs; i++) {
            const t = (i + .5) / span.bulbs;
            const at = axis => span.fromPx[axis]*(1-t) + span.toPx[axis]*t;
            dots.push([Math.round(at(0)),Math.round(at(1)+4*t*(1-t)*span.sagM*rig.UZ),
                Buffer.from(span.colours[i%span.colours.length].slice(1)+'ff','hex')]);
        }
    }
    const xs = dots.map(q => q[0]), ys = dots.map(q => q[1]);
    const x0 = Math.min(...xs)-1, y0 = Math.min(...ys)-1;
    const w = Math.max(...xs)-x0+2, h = Math.max(...ys)-y0+2;
    const out = Buffer.alloc(w*h*4);
    for (const [x,y,c] of dots)
        for (let j=-1;j<=1;j++) for (let k=-1;k<=1;k++)
            c.copy(out,4*((y-y0+j)*w+x-x0+k));
    write(name+'_bulbs.png',rig.png(w,h,out),w,h,[b.day.pivotPx[0]-x0,b.day.pivotPx[1]-y0]);
}

// Keep the working rod counter's existing 5 by 5.5 metre collider and centred threshold.
const source = rig.unpng(fs.readFileSync('Assets/_Project/Art/Sprites/NmcTown/nmTown_chandlery.png'));
const w=160,h=Math.round(w*source.h/source.w), small=Buffer.alloc(w*h*4);
for(let y=0;y<h;y++) for(let x=0;x<w;x++) {
    const off=4*(Math.floor((y+.5)*source.h/h)*source.w+Math.floor((x+.5)*source.w/w));
    source.rgba.copy(small,4*(y*w+x),off,off+4);
}
const board = new rig.Canvas(w,h);
board.rect(47,94,66,9,rig.c('navy',2));
rig.text(board,80-Math.floor(rig.textWidth('CHANDLERY',5,2)/2),95,'CHANDLERY',rig.c('cream',5),5,7,2,1);
const ink=board.rgba();
for(let i=0;i<ink.length;i+=4) if(ink[i+3]) ink.copy(small,i,i,i+4);
write('rodCounter.png',rig.png(w,h,small),w,h,[80,h-88]);

// The market's fourth cell has a blank 96 px board, centred 35 px east of the pivot.
const market = new rig.Canvas(92,11);
market.rect(0,0,92,11,rig.c('cream',4));
rig.text(market,46-Math.floor(rig.textWidth('FISH MARKET',6,2)/2),1,'FISH MARKET',rig.c('navy',0),6,9,2,1);
write('fishMarketBoard.png',rig.png(92,11,market.rgba()),92,11,[11,11]);
