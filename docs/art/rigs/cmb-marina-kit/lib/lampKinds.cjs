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
module.exports = { KINDS, kindOf };
