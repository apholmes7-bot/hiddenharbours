// Project the rig's sockets into three matching night overlays. One draw per span.
const fs = require('fs');
const {png} = require('../../docs/art/rigs/nine-mile-creek-1/lib/host.cjs');
const {pictures, ppu, elevDeg} = require('../../docs/art/rigs/nine-mile-creek-1/manifest.json');
const root = 'Assets/_Project/Art/Sprites/NmcTown/';
const angle = Math.PI * elevDeg / 180;
for (const name of ['nm_Bulbs8', 'nm_Bulbs12', 'nm_TreeDressed']) {
    const p = pictures.find(p => p.name === name);
    const data = Buffer.alloc(4*p.w*p.h);
    const colours = pictures.find(p => p.name === 'nm_Bulbs8').string.colours;
    function light([x,y,z], i, r = 3) {
        const cx = Math.round(p.pivotPx[0]+x*ppu);
        const cy = Math.round(p.pivotPx[1]-(y*Math.sin(angle)+z*Math.cos(angle))*ppu);
        const rgb = Buffer.from(colours[i%colours.length].slice(1),'hex');
        for (let u=cx-r;u<=cx+r;u++) for (let v=cy-r;v<=cy+r;v++) {
            if (u<0 || v<0 || u>=p.w || v>=p.h) continue;
            const d=Math.hypot(u-cx,v-cy);
            if (d>r) continue;
            const j=4*(u+v*p.w);
            rgb.copy(data,j);
            data[j+3] = d<=1 ? 255 : Math.round(90*(1-d/r));
        }
    }
    (p.string || p).bulbsM.forEach((at,i)=>light(at,i));
    if (p.starM) light(p.starM,0,5);
    const dest = root+name+'_night.png';
    fs.writeFileSync(dest,png(p.w,p.h,data));
    if (!fs.existsSync(dest+'.meta')) {
        const meta = fs.readFileSync(root+name+'.png.meta','utf8').replace(/(guid|spriteID): \w+/g,
            (_,key)=>key+': '+require('crypto').randomUUID().replaceAll('-',''));
        fs.writeFileSync(dest+'.meta',meta);
    }
}
