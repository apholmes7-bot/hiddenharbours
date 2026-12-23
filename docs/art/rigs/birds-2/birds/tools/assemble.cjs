#!/usr/bin/env node
/* Puts each new rig together: header + shared moves + the bird + shared core -> one file, one global, as the game reads a rig.
     node docs/art/rigs/birds-2/birds/tools/assemble.cjs          write them
     node docs/art/rigs/birds-2/birds/tools/assemble.cjs --check  say whether the written files are what the sources give */
'use strict';
const fs=require('fs'), path=require('path'), SRC=path.join(__dirname,'..','src'), OUT=path.join(__dirname,'..','..');
const read=(f)=>fs.readFileSync(path.join(SRC,f),'utf8');
/* a source with a line //@base <bird> is a look on that bird: its own lines run after the base bird's */
function assemble(name){ let b=read(name+'.js'); const base=b.match(/^\s*\/\/@base (\w+)\n/m); if (base){ const h=b.match(/^(\/\*[\s\S]*?\*\/\n)([\s\S]*)$/); b=h[1]+read(base[1]+'.js').replace(/^\/\*[\s\S]*?\*\/\n/,'')+h[2].replace(base[0],''); } const m=b.match(/^(\/\*[\s\S]*?\*\/\n)([\s\S]*)$/); return { file:name+'IsoRig.js', text:m[1]+'(function (root) {\n'+read('moves.js')+'\n'+m[2].replace('__SECTIONS__',()=>JSON.stringify(JSON.parse(fs.readFileSync(path.join(OUT,'behaviour','data',name+'.json'),'utf8')).sidecar,null,1).replace(/\n\s*/g,' '))+'\n'+read('core.js') }; }
const birds=fs.readdirSync(SRC).filter(f=>f.endsWith('.js')&&!['core.js','moves.js'].includes(f)).map(f=>f.slice(0,-3)).sort();
module.exports={ birds, assemble };
if (require.main===module){ let bad=0; for (const n of birds){ const a=assemble(n), p=path.join(OUT,a.file); if (process.argv.includes('--check')){ if (!fs.existsSync(p)||fs.readFileSync(p,'utf8')!==a.text){ bad++; console.log('STALE '+a.file); } } else fs.writeFileSync(p,a.text); }
  console.log(birds.length+' rigs '+(bad?'STALE':'ok')); process.exit(bad?1:0); }
