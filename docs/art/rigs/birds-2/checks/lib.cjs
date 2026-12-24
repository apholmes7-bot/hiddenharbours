'use strict';
/* shared by the checks: loads any bird rig (old or new, unchanged) and draws its cells once. Old rigs do not export their
   geometry, so the loader adds four names to the export object IN MEMORY; no file is touched. */
const fs=require('fs'), path=require('path'), vm=require('vm'), crypto=require('crypto');
const RIGS2=path.resolve(__dirname,'..'), RIGS=path.resolve(RIGS2,'..');
const cache={};
function load(file){ if (cache[file]) return cache[file]; let src=fs.readFileSync(file,'utf8');
  if (!/facesOf, camBasis/.test(src)) src=src.replace(/root\.(\w+Iso) = \{/, 'root.$1 = { facesOf, camBasis, projVert,');
  const box={ Math, Float32Array, Int16Array, Int8Array, Int32Array, Uint8Array, Uint8ClampedArray, Object, Array, Map, Set, JSON, Infinity, parseInt, console }; box.globalThis=box; vm.createContext(box); vm.runInContext(src,box,{filename:file});
  const R=Object.values(box).find(v=>v&&v.sheetOrder&&v.render);
  const G={ R, file, name:path.basename(file).replace('IsoRig.js',''), cells:{} };
  G.cell=(a,f,d)=>{ const k=a+f+'_'+d; return G.cells[k]||(G.cells[k]=R.render(d,{anim:a,frame:f})); };
  G.raw=(a,f,d)=>R.facesOf(R.resolve({anim:a,frame:f}),R.camBasis({dir:d}));
  G.pose=(a,f)=>R.POSE[a][f]; G.sidecar=()=>R.gameplayGeometry();
  return cache[file]=G; }
const NEW=()=>JSON.parse(fs.readFileSync(path.join(RIGS2,'birds','order.json'),'utf8')).map(n=>load(path.join(RIGS2,n+'IsoRig.js')));
const OLD=()=>['seagull','cormorant','heron'].map(n=>load(path.join(RIGS,n+'IsoRig.js')));
/* the ten birds as they stood before the third pass (what the new checks must catch), read out of git and never written here */
const BEFORE_COMMIT='2560410f859cc45acf115d40467f8f1f1ac13d3c';
function BEFORE(n){ const f=path.join(require('os').tmpdir(),'birds-before-'+BEFORE_COMMIT.slice(0,8)+'-'+process.pid); fs.mkdirSync(f,{recursive:true}); const file=path.join(f,n+'IsoRig.js');
  if (!cache[file]){ const r=require('child_process').spawnSync('git',['show',BEFORE_COMMIT+':./'+n+'IsoRig.js'],{cwd:RIGS2,maxBuffer:1<<26}); if (r.status) throw new Error('needs commit '+BEFORE_COMMIT+': git fetch origin '+BEFORE_COMMIT); fs.writeFileSync(file,r.stdout); try { load(file); } finally { fs.rmSync(f,{recursive:true,force:true}); } } return cache[file]; }
const sha=(b)=>crypto.createHash('sha256').update(b).digest('hex');
// silhouettes: a Set-free mask with its pivot, shifted by whole pixels when compared
function mask(G,a,f,d){ const c=G.cell(a,f,d), {W,H}=G.R, key='m'+a+f+'_'+d; if (G.cells[key]) return G.cells[key]; const px=G.R.pivot.x,py=G.R.pivot.y,pts=[]; for (let i=0;i<W*H;i++) if (c[i*4+3]>0) pts.push(((i/W|0)-py+256)*512+(i%W)-px+256); return G.cells[key]={ pts,n:pts.length }; }
const plane=new Uint8Array(512*600);
function xorOver(A,B,dx,dy){ const o=dy*512+dx; let both=0; for (const p of A.pts) plane[p]=1; for (const p of B.pts) if (plane[p-o]) both++; for (const p of A.pts) plane[p]=0; const u=A.n+B.n-both; return u?(u-both)/u:0; }
module.exports={ load, NEW, OLD, BEFORE, RIGS, RIGS2, sha, mask, xorOver, fs, path };
