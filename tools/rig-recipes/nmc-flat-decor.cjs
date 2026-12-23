// Reuse the published wharf grids and facing order so all existing sprite references survive.
'use strict';
const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto');
const rig = require('../../docs/art/rigs/nine-mile-creek-1/lib/host.cjs');
const source = 'Assets/_Project/Art/Sprites/Wharf/Decor';
const out = process.argv[2] || source;
const ctx = rig.load();
fs.mkdirSync(out, {recursive: true});
for (const key of ctx.WharfDecor.list()) {
    const file = key + '.recipe.json';
    const recipe = JSON.parse(fs.readFileSync(path.join(source, file)));
    const {sheetW, sheetH, cellW, cellH, pivotX, pivotY} = recipe.pack;
    const rgba = Buffer.alloc(sheetW * sheetH * 4);
    recipe.grid.axes[0].values.forEach((dir, i) => {
        // Never erase thin ropes or slats when removing dither on the shared sheets.
        const im = ctx.NineMileCreek1.cleanDecor(key, dir, recipe.call.opts, true);
        const original = ctx.WharfDecor.render(key, dir, recipe.call.opts);
        for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) {
            const from = 4 * (y * im.w + x);
            if (im.rgba[from + 3] !== original[from + 3]) throw Error(key + ' changed silhouette ' + dir);
            if (!im.rgba[from + 3]) continue;
            const u = x - im.px + pivotX, v = y - im.py + pivotY;
            if (u < 0 || v < 0 || u >= cellW || v >= cellH) throw Error(key + ' outside cell ' + dir);
            const pixel = (v + Math.floor(i / recipe.grid.columns) * cellH) * sheetW + u + (i % recipe.grid.columns) * cellW;
            rgba.set(im.rgba.subarray(from, from + 4), pixel * 4);
        }
    });
    const png = rig.png(sheetW, sheetH, rgba);
    recipe.sheetSha256 = crypto.createHash('sha256').update(png).digest('hex');
    fs.writeFileSync(path.join(out, recipe.sheet), png);
    fs.writeFileSync(path.join(out, file), JSON.stringify(recipe, null, 2) + '\n');
}
