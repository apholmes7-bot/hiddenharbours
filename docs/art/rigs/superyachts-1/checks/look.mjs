#!/usr/bin/env node
// A quick look at one rig: node checks/look.mjs <stem> <Global> <out.png> [dirs=7,1] [k=1] [state=json] [scheme] [night] [crop=x,y,w,h]
import path from 'node:path'; import { KIT, Img, draw, loadFile, cutList } from './draw.mjs';
const a = Object.fromEntries(process.argv.slice(5).map((s) => { const i = s.indexOf('='); return i < 0 ? [s, true] : [s.slice(0, i), s.slice(i + 1)]; })), [stem, sym, out] = process.argv.slice(2);
const R = loadFile(path.join(KIT, 'rigs', stem + '.js'), sym), st = a.state ? JSON.parse(a.state) : {}, mats = R.matsFor(a.scheme || undefined, { night: !!a.night }).MATS, k = +(a.k || 1);
const fs_ = a.cut ? cutList(R, a.cut, st) : [...R.faceList(st), ...R.doorFaces(+(a.door || 0)), ...R.waterFaces()], ims = String(a.dirs || '7,1').split(',').map((d) => draw(fs_, { dir: +d, mats, water: R.DWL, waterHex: '#2b5468', waterFill: true, margin: 24 }));
if (a.crop) { const [x, y, w, h] = a.crop.split(',').map(Number); ims.forEach((im, i) => { const c = new Img(w, h, '#2b5468'); c.blit(im, 0, 0, { x, y, w, h }); ims[i] = c; }); }
const sh = ims.map((im) => k > 1 ? im.shrink(k) : im), cols = +(a.cols || 1), cw = Math.max(...sh.map((i) => i.w)), ch = Math.max(...sh.map((i) => i.h)), S = new Img(cw * cols, ch * Math.ceil(sh.length / cols), '#2b5468'); sh.forEach((im, i) => S.blit(im, (i % cols) * cw + ((cw - im.w) >> 1), Math.floor(i / cols) * ch + ((ch - im.h) >> 1))); S.png(out);
let tri = 0; for (const f of fs_) tri += f.v.length - 2; console.log(S.w + ' x ' + S.h, 'faces', fs_.length, 'triangles', tri, 'full', ims.map((i) => i.w + 'x' + i.h).join(' '));
