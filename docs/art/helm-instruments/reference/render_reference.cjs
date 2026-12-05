// Renders the EXISTING finished helm rigs to PNG, so contact.py can set the new pieces beside them.
// Reference only: these are the rigs' own drawings (docs/art/rigs/ui), unchanged.
//
//   node docs/art/helm-instruments/reference/render_reference.cjs
//
// Needs Node and Playwright with a Chromium. The PNGs it writes are committed, so contact.py runs on
// Python alone; re-run this only when a rig changes.
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const UI = path.join(__dirname, '..', '..', 'rigs', 'ui');
const OUT = __dirname;
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  await p.setContent('<html><body></body></html>');
  for (const f of ['console-wheel/Art/wheelRig.js', 'lever-rig/Art/leverRig.js', 'outboard-tiller/Art/tillerRig.js',
                   'compass/Art/compassRig.js', 'wind-dial/Art/windRig.js'])
    await p.addScriptTag({ content: fs.readFileSync(path.join(UI, f), 'utf8') });
  const shots = await p.evaluate(() => {
    const o = {}, put = (k, c) => { o[k] = c.toDataURL('image/png'); };
    const cv = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
    put('wheel', WheelRig.render({ deg: 0 }));
    put('wheel_turned', WheelRig.render({ deg: 30 }));
    put('lever', LeverRig.render(0.5, 'chrome').c);
    put('lever_neutral', LeverRig.render(0, 'chrome').c);
    put('tiller', TillerRig.render({ throttle: 0.4, running: true, gear: 'F' }));
    for (const night of [false, true]) {          // the flush unit in the band's compass piece box (16,32,80,80)
      const c = cv(112, 144); CompassRig.paintFlush(c.getContext('2d'), 16, 32, 80, 80, { heading: 30, night });
      put(night ? 'compass_flush_night' : 'compass_flush', c);
    }
    put('wind_piece_dial', WindRig.render({ grade: 'dial', size: 'piece', awa: 40, aws: 12 }));
    put('wind_piece_dial_night', WindRig.render({ grade: 'dial', size: 'piece', awa: 40, aws: 12, night: true }));
    return o;
  });
  for (const [k, v] of Object.entries(shots)) fs.writeFileSync(path.join(OUT, k + '.png'), Buffer.from(v.split(',')[1], 'base64'));
  console.log(Object.keys(shots).join(' '));
  await b.close();
})().catch(e => { console.error(e); process.exit(1); });
