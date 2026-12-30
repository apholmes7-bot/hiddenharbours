'use strict'
// Reads the vehicle rigs without changing them. In memory only, the ordered-dot threshold becomes a
// plain half, so the older rigs draw in flat steps.
const fs = require('node:fs'), path = require('node:path'), vm = require('node:vm')
const { Cv } = require('./px.cjs'), REPO = path.resolve(__dirname, '../../../../../..'), cache = {}
function rig(file) {
  if (cache[file]) return cache[file]
  const c = {}; let s = fs.readFileSync(path.join(REPO, file), 'utf8'); s = s.replaceAll('BAYER[x&3][y&3]', '.5')
  vm.runInNewContext(s, c, { filename: file }); const api = Object.values(c).find(v => v && v.render && v.BODY); if (!api) throw Error('No rig in ' + file)
  return cache[file] = api
}
function draw(file, dir, opts) {
  const a = rig(file), p = a.render(dir, opts), c = new Cv(a.W, a.H); let b = [1e9, 1e9, -1, -1]
  for (let i = 0; i < a.W * a.H; i++) if (p[i * 4 + 3]) { const x = i % a.W, y = Math.floor(i / a.W); c.set(x, y, p[i * 4] << 16 | p[i * 4 + 1] << 8 | p[i * 4 + 2]); b = [Math.min(b[0], x), Math.min(b[1], y), Math.max(b[2], x), Math.max(b[3], y)] }
  return c.cut(b[0], b[1], b[2] - b[0] + 1, b[3] - b[1] + 1)
}
module.exports = { rig, draw }
