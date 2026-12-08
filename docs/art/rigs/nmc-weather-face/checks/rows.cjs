'use strict';
// The weather face's set-piece rows, read from the key scene record: nothing about a row is restated here.
const fs = require('node:fs'), path = require('node:path'), vm = require('node:vm'), crypto = require('node:crypto');
const ROOT = path.resolve(__dirname, '../../../../..');
const KIT = path.join(ROOT, 'docs/art/rigs/nmc-set-pieces-kit');
const SCRIPTS = ['lib/weatherSky.js', 'lib/coastalPass.js', 'nmcSetPieces.js'];
const RECORD = 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_weather_face.asset';
const SHEETS = 'Assets/_Project/Art/Sprites/NineMileCreek/WeatherFace';
const TODAY = SHEETS + '/nmcWeatherFace.today.json', CONTRACT = SHEETS + '/nmcWeatherFace.contract.json';
const BAKE = {sky: {time: 14, cloud: 0.1, wind: 0.3}, lit: 0, outline: false, facings: 8, importSizeCap: 4096};
const PIXELS_PER_METRE = 32, ELEVATION_DEG = 40;
const sha = bytes => crypto.createHash('sha256').update(bytes).digest('hex');
const lf = file => Buffer.from(fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n'));
function loadKit() {
  const ctx = vm.createContext({console});
  for (const file of SCRIPTS) vm.runInContext(fs.readFileSync(path.join(KIT, file), 'utf8'), ctx, {filename: file});
  return ctx;
}
function unquote(text) {
  const t = text.trim();
  if (t.startsWith("'") && t.endsWith("'")) return t.slice(1, -1).replace(/''/g, "'");
  if (t.startsWith('"') && t.endsWith('"')) return JSON.parse(t);
  return t;
}
/** Every row of the record whose kit is the set pieces kit: its id, kind, facing and its own bake options. */
function rows() {
  const text = fs.readFileSync(path.join(ROOT, RECORD), 'utf8').replace(/\r\n/g, '\n');
  const body = text.slice(text.indexOf('\n  Pieces:\n'), text.indexOf('\n  RetiredIds:'));
  return body.split('\n  - Id: ').slice(1).map((block, index) => {
    const field = name => { const m = new RegExp('\\n    ' + name + ': (.*)').exec(block); return m ? unquote(m[1]) : ''; };
    const options = {};
    const list = block.slice(block.indexOf('\n    Options:'));
    for (const m of list.matchAll(/\n    - Key: (\S+)\n      Value: (.*)/g)) {
      if (m[1].startsWith('nmc.')) continue;
      const value = unquote(m[2]);
      options[m[1]] = value !== '' && isFinite(value) ? Number(value) : value;
    }
    return {index, id: block.split('\n')[0].trim(), kind: field('Kind'), kit: field('Kit'), piece: field('Piece'),
      dir: Number(field('Dir')), options};
  }).filter(row => row.kind === 'setPiece' && row.kit.startsWith('NmcSetPieces'));
}
module.exports = {ROOT, KIT, SCRIPTS, RECORD, SHEETS, TODAY, CONTRACT, BAKE, PIXELS_PER_METRE, ELEVATION_DEG, sha, lf, loadKit, rows};
