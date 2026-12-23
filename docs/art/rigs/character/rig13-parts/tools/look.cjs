#!/usr/bin/env node
/* People from parts: a quick look. node tools/look.cjs LOOKS.json OUT.png [--scale 4] [--dirs 4,3,2,0] [--clip idle] [--frame 0] [--zoom head] [--cols 8] [--ground wharf|grass|sand|snow|grey]
   LOOKS.json: an array of looks (only the fields that differ from the plain one). Each look is a row of headings; --cols puts that many looks side by side. Prints the faces of each. */
'use strict';
const fs = require('fs'), L = require('./load.cjs'), { P, D } = L, A = process.argv.slice(2), opt = (k, d) => { const i = A.indexOf('--' + k); return i < 0 ? d : A[i + 1]; };
const looks = JSON.parse(fs.readFileSync(A[0], 'utf8')), dirs = opt('dirs', '4,3,2,0').split(',').map(Number), scale = +opt('scale', 4), cols = +opt('cols', Math.max(1, Math.floor(24 / dirs.length))), head = opt('zoom') === 'head';
const CR = head ? { cw: 26, ch: 24, ox: 27, oy: 33 } : { cw: 40, ch: 78, ox: 20, oy: 22 }, rows = Math.ceil(looks.length / cols), im = D.mk(cols * dirs.length * CR.cw + (cols - 1) * 4, rows * CR.ch, D.hex(D.GROUND[opt('ground', 'wharf')][0]));
looks.forEach((l, n) => dirs.forEach((d, j) => D.blit(im, P.render(l, { clip: opt('clip', 'idle'), frame: +opt('frame', 0), dir: d }), (n % cols) * (dirs.length * CR.cw + 4) + j * CR.cw, Math.floor(n / cols) * CR.ch, CR)));
D.png(D.scale(im, scale), A[1]); console.log(looks.map((l, i) => i + ':' + P.make(l).mesh.faces.length).join(' '), im.W * scale + 'x' + im.H * scale);
