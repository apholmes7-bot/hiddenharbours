/* WHICH REGION the shore tools work on. Each region is one file in regions/: its size, its files, and what stands where on its shore.

     node places11.js --region NineMileCreek        St Peters, if none is named

   The name goes on to the threads and the programs a tool starts. */
'use strict';
const fs = require('fs'), path = require('path');
const named = process.argv.indexOf('--region'), name = named >= 0 ? process.argv[named + 1] : process.env.COAST11_REGION || 'StPeters', file = path.join(__dirname, 'regions', name + '.js');
if (!/^\w+$/.test(name || '') || !fs.existsSync(file)) throw new Error(`no region "${name}". There are: ${fs.readdirSync(path.join(__dirname, 'regions')).map(f => f.replace('.js', '')).join(', ')}`);
process.env.COAST11_REGION = name;
module.exports = require(file);
