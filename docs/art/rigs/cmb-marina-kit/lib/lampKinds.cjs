'use strict';
/* lampKinds.cjs: the kind of each lamp a Cumberland kit publishes in its sidecars, and the colour that kind casts, after the owner's
   rulings of 2026-12-05 (rounds 5 and 6). Mostly high-pressure sodium on the old streets, metal halide where work goes on at night, LED
   only where a fitting is new (the marina, the resort's new lamps), fluorescent in canopies and work sheds, incandescent on porches,
   cottages and old shops; neon and navigation lights carry their own colour. The game casts the light; no picture paints it.
   A builder names a lamp's kind on the lamp itself (C.lamps[i].kind). A bake may give a fallback kind for the lamps a reused builder
   draws without one; a lamp with neither stops the bake. Used by the marina's, resort's, course's, shore's and houses' bakes. */
const KINDS = {
  'high-pressure sodium': '#ff9a3c',   // orange
  'metal halide': '#e6eeff',           // bright blue-white
  'LED': '#f2f5ff',                    // clean cool white
  'fluorescent': '#e6ffe8',            // green-white
  'incandescent': '#ffc774',           // warm
  'neon': null,                        // its own colour, the lamp's
  'navigation': null };                // red, green or white, the lamp's
function kindOf(l, fallback) { const k = l.kind || fallback;
  if (!Object.prototype.hasOwnProperty.call(KINDS, k)) throw new Error('a lamp at ' + JSON.stringify(l.p) + ' (' + l.c + ', ' + l.I + ', ' + l.r + ' m) names no known kind (' + k + ')');
  return { lampKind: k, colour: KINDS[k] || l.c }; }
/* the era of a piece (the owner's round 7, 2026-12-05): signs and lamps follow the building's own age and look. A rustic or old
   building keeps a painted board, lit if at all by a warm lamp (incandescent, or sodium on a pole); a mid-century one (1950s to 1970s)
   may have sodium or fluorescent lamps and one modest neon word; a contemporary one has LED, metal halide, neon or a backlit box. Each
   kit decides per building and writes it in the sidecar as `era`, beside its boards and lights; eraOf stops the bake when a lamp's kind
   does not belong to its piece's era. */
const ERAS = { rustic: ['incandescent', 'high-pressure sodium'], mid: ['high-pressure sodium', 'fluorescent', 'neon'], contemporary: ['LED', 'metal halide', 'neon'] };
function eraOf(era, lights, what) {
  if (!Object.prototype.hasOwnProperty.call(ERAS, era)) throw new Error(what + ' names no known era (' + era + ')');
  const odd = lights.filter(l => !ERAS[era].includes(l.lampKind));
  if (odd.length) throw new Error(what + ' is ' + era + ', but has ' + [...new Set(odd.map(l => l.lampKind))].join(', ') + ' lamps');
  return era; }
/* the era a sidecar carries: a building's always, any other piece's only when it has a lamp or a board */
const eraFor = (era, sp, lights, boards) => (sp.building || lights.length || (boards || []).length) ? eraOf(era, lights, sp.name) : undefined;
module.exports = { KINDS, kindOf, ERAS, eraOf, eraFor };
