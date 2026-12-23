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
    write(path.basename(row.file), bytes, row.w, row.h, row.pivotPx);
}
visit(manifest);
