/* DECK CRATE RIG. The lobster crate a pot boat stows her keepers in, and the crate her skipper
   carries up the ladder to the buyer. Drawn on the fleet turntable (deck-loop-kit/Art/isoSolid.js):
   three-quarter view, elevation 40, 45 degree steps clockwise, 32 px = 1 m, no AA, binary alpha,
   RINGLESS (ADR 0031).

   Authored by the art-pipeline lane as a NEW rig on the shared turntable; it edits no existing rig.
   It replaces the hand-made front-on Crate.png (a square face with a brace and a dark outline,
   no top face) wherever a pot day draws its crates.

   FLAT STEPPED TONES. The turntable shades every face from the fixed upper-left key and orders a
   4x4 dither between ramp steps where a face's tone falls between two of them. This rig asks the
   turntable for each face's own tone at the facing being drawn and lands it exactly on a step
   (snap(), below), so every face is ONE flat colour and the dither never fires. Faces are told
   apart by tone alone: the lid lightest, the lit end next, the near side mid, the shaded end
   darkest. No outline is drawn.

   TRUE SIZE. A slatted lobster crate is roughly 0.72 m by 0.56 m and 0.40 m tall, so at 32 px/m it
   is about 23 by 18 px in plan. It is made good at that size, not made big.

   THE PIVOT IS THE GROUND UNDER THE CRATE'S CENTRE (model z = 0, the deck sole or the wharf), so the
   engine stands it on the deck point it is placed at.

   Eight facings, dir 0..7 = compass heading 0, 45, .. 315 of the crate's long axis ACROSS the boat
   (the crate is stowed square to her hull, so its facing is the hull's drawn heading).

   Exposes globalThis.DeckCrate = { W, H, cx, cy, FACINGS, DIMS, RAMPS, render(dir, opts), sheet(opts) }.
   opts = { keyline } (the turntable's live A/B; never on by default). */
(function (root) {
  const K = root.IsoSolid;
  const S = 32, FACINGS = 8;

  // One cell for every facing, so the sheet is a plain row and every pivot sits on one row.
  const W = 36, H = 36, cx = 18, cy = 24;

  // Metres. x = across the boat (the crate's long side), y = along her, z = up from the sole.
  const DIMS = { length: 0.72, width: 0.56, height: 0.40, slat: 0.03, post: 0.05, gap: 0.052, seam: 0.034 };

  // Weathered spruce. VALUE, NOT HUE, CARRIES THE BOX (2026-12-09 pass): the deck under a crate is a mid
  // value at noon and the same mid value tinted orange at sunset (a multiply: it keeps value ratios and takes
  // hue away), so one mid-brown ramp for every face melted into it. The lid is drawn from a LIGHT
  // sun-bleached ramp and the sides from a DARK one, whatever step the key light picks inside each, so the
  // crate is lighter than the deck on top and darker on its sides under any tint, and its sides read as
  // the height of a solid box at a side-on heading. The slat gaps are darker again; the lid's seams are a
  // mid tone between.
  const RAMPS = {
    LID:  ['#a39274', '#b6a585', '#c7b796', '#d6c7a6', '#e3d6b8'],
    WOOD: ['#2e2319', '#382b1f', '#433325', '#4e3c2b', '#5a4632'],
    GAP:  ['#140e09', '#1a130c', '#211810', '#291e14', '#312419'],
    SEAM: ['#5f4c37', '#6f5a42', '#7f684d', '#8f7758', '#9f8663'],
    POST: ['#1f1710', '#271d14', '#302418', '#392b1d', '#433222'],
  };

  // Where each kind of face lands on its ramp, before the key light moves it.
  const TONE = { LID: -1.6, WOOD: -1.4, GAP: -1.2, SEAM: -1.6, POST: -1.4 };
  const lidOf = (faces, tone) => { faces[0] = Object.assign({}, faces[0], { mat: 'LID', b: tone }); return faces; };

  const push = (F, a) => { for (const f of a) F.push(f); };

  function crate() {
    const F = [], d = DIMS;
    const hx = d.length / 2, hy = d.width / 2, h = d.height;
    // the body: a closed box (the lid is on)
    push(F, lidOf(K.box([0, 0, h / 2], [hx, hy, h / 2], 'WOOD', TONE.WOOD), TONE.LID));
    // the corner posts, a hair proud of the slats; their tops are lid-light so the lid keeps its corners
    for (const sx of [-1, 1]) for (const sy of [-1, 1])
      push(F, lidOf(K.box([sx * (hx - d.post / 2 + 0.006), sy * (hy - d.post / 2 + 0.006), h / 2],
                          [d.post / 2, d.post / 2, h / 2 + 0.004], 'POST', TONE.POST, 0.01), TONE.LID));
    // the slat gaps: two courses on every side, a lid seam down the middle of the top
    for (const z of [h * 0.36, h * 0.68]) {
      push(F, K.box([0, -hy - 0.002, z], [hx - d.post, 0.002, d.gap / 2], 'GAP', TONE.GAP, 0.02));
      push(F, K.box([0, hy + 0.002, z], [hx - d.post, 0.002, d.gap / 2], 'GAP', TONE.GAP, 0.02));
      push(F, K.box([-hx - 0.002, 0, z], [0.002, hy - d.post, d.gap / 2], 'GAP', TONE.GAP, 0.02));
      push(F, K.box([hx + 0.002, 0, z], [0.002, hy - d.post, d.gap / 2], 'GAP', TONE.GAP, 0.02));
    }
    for (const x of [-hx / 3, hx / 3])
      push(F, K.box([x, 0, h + 0.002], [d.seam / 2, hy - d.post, 0.002], 'SEAM', TONE.SEAM, 0.02));
    return F;
  }

  // The rotated normal and key-light tone of a face at a facing, exactly as the turntable's paint()
  // computes them, so a bias can land the face on a ramp step.
  function toneOf(f, B) {
    const p = f.v.map(([x, y, z]) => K.proj(x, y, z, B, cx, cy));
    const ux = p[1].xr - p[0].xr, uy = p[1].yr - p[0].yr, uz = p[1].zr - p[0].zr;
    const vx = p[2].xr - p[0].xr, vy = p[2].yr - p[0].yr, vz = p[2].zr - p[0].zr;
    let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    const m = Math.hypot(nx, ny, nz) || 1; nx /= m; ny /= m; nz /= m;
    const LN = K.LN;
    const shade = nx * LN[0] + (ny * B.se + nz * B.ce) * LN[1] + (-ny * B.ce + nz * B.se) * LN[2];
    return shade * K.GAIN + K.BIAS + (f.b || 0);
  }

  // Land every face on a ramp step at this facing: one flat colour per face, no dither.
  function snap(F, dir, elev) {
    const B = K.camBasis({ dir, elev });
    return F.map((f) => {
      const t = toneOf(f, B);
      return Object.assign({}, f, { b: (f.b || 0) + (Math.round(t) - t) });
    });
  }

  const matsOf = () => { const M = {}; for (const k in RAMPS) M[k] = { ramp: RAMPS[k], off: 0 }; return M; };
  let _faces = null;

  function render(dir, opts) {
    opts = opts || {};
    const F = _faces || (_faces = crate());
    const d = ((dir || 0) % FACINGS + FACINGS) % FACINGS;
    const MATS = matsOf();
    const keyline = opts.keyline != null ? opts.keyline : (opts.outline != null ? opts.outline : undefined);
    return K.paint(snap(F, d, opts.elev), { W, H, cx, cy, dir: d, elev: opts.elev, keyline, MATS });
  }

  // The sheet: one cell per facing, left to right, dir 0..7. RGBA, (W*8) x H.
  function sheet(opts) {
    const SW = W * FACINGS, out = new Uint8ClampedArray(SW * H * 4);
    for (let k = 0; k < FACINGS; k++) {
      const c = render(k, opts);
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
        const i = (y * W + x) * 4, j = (y * SW + k * W + x) * 4;
        out[j] = c[i]; out[j + 1] = c[i + 1]; out[j + 2] = c[i + 2]; out[j + 3] = c[i + 3];
      }
    }
    return out;
  }

  // THE MESH CONTRACT. On a mesh hull the crate is not a picture at all: the same faces become a hull
  // fitting drawn in the hull's own facet pass (RigPropMeshBaker, via DeckGearMeshFleet), so it turns with
  // her at every heading, takes her key light and is hidden by her bulwark pixel for pixel. These are the
  // turntable's own shading constants and this rig's own material table, exported so the mesh bake reads
  // them straight off this global with nothing shimmed. Faces are in the crate's model frame: x across the
  // boat, y along her, z up from the sole, origin on the sole under the crate's centre. Adding these
  // changes no pixel of the sheet.
  const MATS = matsOf();
  const faces = () => (_faces || (_faces = crate())).map((f) => Object.assign({}, f));
  const origin = () => [0, 0, 0];
  const footprint = () => [DIMS.length, DIMS.width];

  root.DeckCrate = { W, H, cx, cy, PX_PER_M: S, FACINGS, DIMS, RAMPS, render, sheet,
    MATS, faces, origin, footprint, pivot: { x: cx, y: cy }, PX: S,
    GAIN: K.GAIN, BIAS: K.BIAS, LN: K.LN, BAYER: K.BAYER, defaultElev: K.DEFAULT_ELEV, KEY: '#101a19' };
})(typeof globalThis !== 'undefined' ? globalThis : window);
