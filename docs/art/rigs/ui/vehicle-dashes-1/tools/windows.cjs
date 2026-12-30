'use strict'
// node tools/windows.cjs [NAME ...]: opens the page in a browser, drives it, and keeps the three windows as pictures.
const { chromium } = require('playwright'), path = require('node:path'), fs = require('node:fs'), P = require('../lib/px.cjs'), zlib = require('node:zlib')
const ROOT = path.join(__dirname, '..'), list = process.argv.slice(2).length ? process.argv.slice(2) : require('../defs/_index.cjs')
;(async () => {
  const b = await chromium.launch(), errors = []
  const q = [...list]; await Promise.all(Array.from({ length: 4 }, async () => { while (q.length) { const n = q.shift()
    const p = await b.newPage({ viewport: { width: 1980, height: 1300 } }); p.on('pageerror', e => errors.push(n + ': ' + e.message)); p.on('requestfailed', r => errors.push(n + ' missing ' + r.url().split('/').pop()))
    const id = JSON.parse(fs.readFileSync(path.join(ROOT, 'dashes', n + '.json'))).vehicles.at(-1).id
    for (const [win, st] of [['844x390', 'day'], ['1280x720', 'day'], ['1920x1080', 'night']]) {
      await p.goto('file://' + path.join(ROOT, `page/index.html?car=${id}&win=${win}&state=${st}&marks=0`)); await p.waitForLoadState('networkidle'); await p.addStyleTag({ content: 'canvas{outline:0 !important}' }); await p.focus('#c')
      await p.keyboard.down('w'); await p.waitForTimeout(900); await p.keyboard.down('a'); await p.waitForTimeout(250)
      const s = await p.evaluate(() => [S.v, S.steer]); if (!(s[0] > .5 && s[1] > .2)) errors.push(`${n} does not drive: ${s}`)
      const url = await p.evaluate(() => { const c = document.getElementById('c'); return c.width }); if (url !== +win.split('x')[0]) errors.push('window ' + win)
      await p.locator('#c').screenshot({ path: path.join(ROOT, 'review', `window_${n}_${win}.png`) }); await p.keyboard.up('w'); await p.keyboard.up('a')
      if (win === '844x390') { // a finger on the pedal, then on the wheel, on the phone
        await p.keyboard.press('Space'); await p.waitForTimeout(600); const q = await p.locator('#c').boundingBox(); await p.mouse.move(q.x + 844 - 30, q.y + 340); await p.mouse.down(); await p.waitForTimeout(500); const v = await p.evaluate(() => S.v); await p.mouse.up(); if (!(v > .3)) errors.push(n + ': the go pedal does nothing')
        await p.check('#areas'); await p.waitForTimeout(80); await p.locator('#c').screenshot({ path: path.join(ROOT, 'review', `window_${n}_touch.png`) }) }
    } await p.close() }
  })); await b.close(); errors.forEach(e => console.log(e)); console.log('RESULT: ' + (errors.length ? 'FAIL' : 'PASS')); process.exit(errors.length ? 1 : 0)
})()
