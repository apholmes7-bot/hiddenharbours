// Node 18+, built-ins only. No network, editor or repository lookup.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const png = require('./lib/png.cjs');
const source = require.resolve('./stPetersWorkProps.js');
const rig = require(source);
const sha = bytes => crypto.createHash('sha256').update(bytes).digest('hex');

function bake() {
  const files = new Map();
  const sourceHash = sha(fs.readFileSync(source));
  for (const key of rig.KEYS) {
    const { w, h, rgba } = rig.render(key);
    const picture = png.write(null, w, h, rgba);
    const data = rig.gameplay(key);
    data.derivedFromRigSha256 = sourceHash;
    data.sprite.sha256 = sha(picture);
    if (data.anchors.host) {
      const host = data.anchors.host;
      host.sha256 = sha(fs.readFileSync(path.join(__dirname, 'review/refs', host.file)));
    }
    files.set('sprites/' + data.sprite.file, picture);
    files.set('gameplay/' + key + '.gameplay.json', Buffer.from(JSON.stringify(data, null, 2) + '\n'));
  }
  return files;
}
if (require.main === module) {
  const files = bake();
  const review = require('./review/plates.cjs');
  for (const [name, data] of review.plates(files)) files.set('review/' + name, data);
  for (const [name, bytes] of files) {
    const out = path.join(__dirname, name);
    fs.mkdirSync(path.dirname(out), { recursive: true });
    fs.writeFileSync(out, bytes);
    console.log(name, bytes.length, 'bytes');
  }
}
module.exports = { bake };
