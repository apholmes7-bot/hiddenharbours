'use strict';
// sha256 of a text file with CRLF read as LF (how the intake stamps and the tests hash a rig). node lf-sha256.cjs file...
const fs = require('fs'), crypto = require('crypto');
for (const f of process.argv.slice(2))
  console.log(crypto.createHash('sha256').update(Buffer.from(fs.readFileSync(f, 'latin1').replace(/\r\n/g, '\n'), 'latin1')).digest('hex') + '  ' + f);
