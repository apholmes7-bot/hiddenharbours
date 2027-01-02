'use strict';
/* node scenes/ground.cjs x0 x1 y0 y1 hour season out.png    bare ground, sea and rock faces, nothing standing */
const [, , a, b, c, d, hour, season, out] = process.argv, St = require('../lib/stage.cjs'), W = require('./world.cjs'), s = St.open([a, b, c, d].map(Number), hour || 'day', { season: season || 'summer' }); W.cliffs(s); St.save(out, s.finish());
