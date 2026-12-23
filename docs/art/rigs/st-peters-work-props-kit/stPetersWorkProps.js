/* Hidden Harbours | St Peters. Fixed-view pixel rigs, 32 px/m at 40 degrees.
   Like Yard and Lane, each raised piece has one view. Coordinates are cell
   corners from the top left (ADR 0026). The camera looks north. */
(function (root) {
  'use strict';
  const VERSION = '1.0.0', PPU = 32, ELEVATION = 40;
  const UP = PPU * Math.cos(ELEVATION * Math.PI / 180);
  const NORTH = PPU * Math.sin(ELEVATION * Math.PI / 180);

  // Cut oak and silvered spruce, iron, Atlantic water and unbleached paper.
  const TONES = {
    endSun: '#dac293', end: '#bd9f71', endCool: '#9d896b',
    bleach: '#b69b74', oak: '#9c805b', grey: '#897660', grain: '#755c44',
    damp: '#604c3b', recess: '#473829',
    steel: '#97a69f', iron: '#516566', cold: '#35494e', dark: '#26383d',
    inlet: '#25556a', pool: '#39899b', sky: '#6dbec4', shine: '#d3e8db',
    paper: '#fff1cc', leaf: '#ebd6ab', turn: '#d8b985', fold: '#956d4a', tuck: '#ac8b61'
  };
  const RGB = {};
  for (const k of Object.keys(TONES)) {
    const v = parseInt(TONES[k].slice(1), 16);
    RGB[k] = [v >> 16, (v >> 8) & 255, v & 255, 255];
  }
  function canvas(w, h, px, py) {
    const rgba = new Uint8ClampedArray(w * h * 4);
    const dot = (x, y, tone) => {
      if (x < 0 || x >= w || y < 0 || y >= h) throw new RangeError('Outside cell');
      rgba.set(RGB[tone], (y * w + x) * 4);
    };
    function run(y, x0, x1, tone) { for (let x = x0; x < x1; x++) dot(x, y, tone); }
    return { picture: { w, h, px, py, rgba }, dot, run };
  }

  const CASK = { belly: 0.8125, mouth: 0.75, foot: 0.6875, height: 0.82, freeboard: 0.08 };
  function seawaterBarrel() {
    const cx = PPU * CASK.belly / 2;
    const cy = Math.round(NORTH * CASK.mouth / 2);
    const foot = cy + Math.round(UP * CASK.height);
    const C = canvas(cx * 2, foot + Math.round(NORTH * CASK.foot / 2), cx, foot);
    // Front edges of the turned profiles. Each is one half, outside to
    // centre. Rows are exclusive. The chimes draw in below the lower hoop.
    const lip = [8,10,12,13,14,14,15,15,15,16,16,16,16];
    const base = [0,0,30,32,33,33,34,34,35,35,35,35,35];
    const upper = [12,12,14,15,16,16,17,17,17,18,18,18,18];
    const lower = [22,23,25,26,27,27,28,28,28,29,29,29,29];
    function stave(x, y) {
      const swell = y >= 18 && y < 29 ? 1 : 0;
      const u = x < cx ? x + swell : x - swell;
      if (u < 3) return 'grain';
      if (u < 6) return 'grey';
      if (u < 7) return 'grain';
      if (u < 11) return 'bleach';
      if (u < 12) return 'grain';
      if (u < 16) return 'oak';
      if (u < 17) return 'damp';
      if (u < 20) return 'grey';
      if (u < 21) return 'damp';
      if (u < 23) return 'grain';
      return 'damp';
    }
    const wet = { bleach: 'oak', oak: 'grey', grey: 'grain', grain: 'damp', damp: 'recess' };
    for (let x = 0; x < cx * 2; x++) {
      const e = Math.min(x, cx * 2 - 1 - x);
      const bottom = e < 2 ? (e === 0 ? 24 : 28) : base[e];
      for (let y = e === 0 ? 15 : lip[e]; y < bottom; y++) {
        const tone = stave(x, y);
        // Broad ends of the damp staves just below the lower hoop.
        if (y >= lower[e] + 3) {
          if (x < 6) C.dot(x, y, 'grain');
          else if (x >= 20) C.dot(x, y, 'damp');
          else C.dot(x, y, (x === 11 || x === 16 || y < base[e] - 2) ? tone : wet[tone]);
        } else C.dot(x, y, tone);
      }
    }
    // Broad salt-bleached cuts on individual staves, away from the joints.
    for (let y = 16; y < 18; y++) C.run(y, 12, 15, 'bleach');
    for (let y = 20; y < 25; y++) C.run(y, 6, 8, 'end');
    for (let y = 26; y < 29; y++) C.run(y, 11, 13, 'grain');
    for (let y = 24; y < 29; y++) C.run(y, 14, 16, 'grey');
    for (let y = 18; y < 22; y++) C.run(y, 18, 20, 'grain');

    // Rolled iron catches a short light on the left. The bands follow
    // the bulge, keeping the lower stave ends visible below the second.
    function hoop(x, y) {
      const face = x < 4 ? 'cold' : x < 10 ? 'iron' : x < 19 ? 'cold' : 'dark';
      C.dot(x, y, x < 4 ? 'cold' : x < 9 ? 'steel' : x < 17 ? 'iron' : x < 22 ? 'cold' : 'dark');
      C.dot(x, y + 1, face);
      C.dot(x, y + 2, x < 9 ? 'cold' : 'dark');
    }
    for (let x = 0; x < cx * 2; x++) {
      const e = Math.min(x, cx * 2 - 1 - x);
      hoop(x, upper[e]);
      hoop(x, lower[e]);
    }

    // Continuous open rim, shaded inside rear wall and a recessed pool.
    const back = [0,0,0,6,5,4,3,3,2,2,2,2,2];
    const front = [0,0,0,10,11,12,13,13,14,14,14,14,14];
    for (let x = 1; x < cx * 2 - 1; x++) {
      const e = Math.min(x, cx * 2 - 1 - x);
      for (let y = 2 * cy - lip[e]; y < lip[e]; y++) {
        let tone = x < 9 ? 'endSun' : x < 18 ? 'end' : 'endCool';
        if (e >= 3 && y >= back[e] && y < front[e]) {
          const depth = y - back[e];
          if (depth < Math.round(UP * CASK.freeboard)) {
            tone = x < 9 ? 'recess' : x < 16 ? 'damp' : 'grain';
          } else {
            tone = depth < 4 ? 'inlet' : 'pool';
          }
        }
        C.dot(x, y, tone);
      }
    }
    // Two darker pieces of end grain across the front lip.
    for (let y = 14; y < 16; y++) {
      C.run(y, 9, 11, 'endCool');
      C.run(y, 16, 18, 'endCool');
    }
    // Sky reflected between two shallow ripples. One broken crest of light.
    C.run(7, 15, 20, 'sky');
    C.run(8, 14, 20, 'sky');
    C.run(9, 6, 17, 'sky');
    C.run(10, 8, 12, 'sky');
    C.run(8, 7, 11, 'shine');
    C.run(9, 6, 9, 'shine');
    C.run(11, 15, 19, 'sky');
    return C.picture;
  }

  // East-facing black rural postbox. The shaded end of the envelope
  // tucks under the edge of the door. Position from the post's ground
  // pivot, never from the image centre or an interaction icon.
  const HOST = {
    def: 'proppiece.yard_mailbox_east_black', file: 'YardLane_mailboxEastBlack.png',
    defAsset: 'Assets/_Project/Data/PropPieces/YardAndLane/PropPiece_YardLane_mailboxEastBlack.asset',
    spritePath: 'Assets/_Project/Art/Sprites/Yard/YardAndLane/YardLane_mailboxEastBlack.png',
    w: 16, h: 39, pivotPx: [8, 38], socketPx: [16, 14]
  };
  function nedsLetter() {
    const C = canvas(10, 8, 3, 4);
    // Each step of the flap is a pair of pixels. Light on the folded
    // triangle, a warm crease, then the darker underside of the paper.
    const inks = { i: 'paper', c: 'leaf', t: 'turn', f: 'fold', s: 'tuck' };
    const rows = [
      ' ttiiii   ',
      ' ffiiiiiii',
      'stffiiiiff',
      'stcffiiffc',
      'stccffffcc',
      'stcccffccc',
      'sttttccccc',
      '     ttttt'
    ];
    rows.forEach((row, y) => {
      for (let x = 0; x < row.length; x++) if (inks[row[x]]) C.dot(x, y, inks[row[x]]);
    });
    return C.picture;
  }

  const KEYS = ['seawaterBarrel', 'nedsLetter'];
  function render(key, dir = 4) {
    if (dir !== 4) throw new RangeError('One fixed south-facing view (dir 4)');
    if (key === KEYS[0]) return seawaterBarrel();
    if (key === KEYS[1]) return nedsLetter();
    throw new RangeError('Unknown piece ' + key);
  }
  function anchors(key) {
    const { px, py } = render(key);
    if (key === KEYS[0]) return {
      groundPx: [px, py], rimCentrePx: [px, py - Math.round(CASK.height * UP)],
      waterCentrePx: [px, py - Math.round((CASK.height - CASK.freeboard) * UP)]
    };
    const [x, y] = HOST.socketPx, [gx, gy] = HOST.pivotPx;
    return {
      host: { ...HOST, pivotPx: [gx, gy], socketPx: [x, y] },
      insertPx: [px, py], topLeftInHostPx: [x - px, y - py],
      fromHostPivotPxRightDown: [x - gx, y - gy],
      localXY: [(x - gx) / PPU, (gy - y) / PPU]
    };
  }
  function gameplay(key) {
    const { w, h, px, py } = render(key);
    const barrel = key === KEYS[0];
    return {
      schema: 'hidden-harbours/st-peters-work-prop@1', generatedBy: 'StPetersWorkProps ' + VERSION,
      piece: key, ppu: PPU, elevationDegrees: ELEVATION, dir: 4, layer: 'raised',
      sprite: { file: key + '.png', w, h, pivotPx: [px, py], pivotUnity: [px / w, (h - py) / h] },
      importHints: { spriteMode: 2, rect: [0, 0, w, h], alignment: 9, filter: 'Point',
        compression: 'None', mipMaps: false, tint: '#ffffffff', localScale: [1, 1, 1] },
      units: 'Cell corners in px from top left, +x right +y down. Unity localXY in projected world units, +y up.',
      mount: barrel ? 'ground' : 'mailbox door', anchors: anchors(key),
      sizeMetres: barrel ? { east: CASK.belly, north: CASK.belly, up: CASK.height, baseDiameter: CASK.foot,
        rimDiameter: CASK.mouth, freeboard: CASK.freeboard } : { width: w / PPU, paperHeight: 7 / UP },
      sortLine: barrel ? 'ground centre' : 'host ground centre, overlay in front of box',
      lights: [], castsShadow: barrel, colliders: [],
      binding: barrel ? { object: 'WetBucketSpot', fixture: 'fixture.st_peters.wet_bucket' }
        : { object: 'NedsLetter', npc: 'npc.ned_letter', quest: 'quest.the_letter', completionFlag: 'read_logbook' }
    };
  }
  const api = { VERSION, PPU, ELEVATION, TONES, KEYS, render, anchors, gameplay };
  root.StPetersWorkProps = api;
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
})(typeof globalThis !== 'undefined' ? globalThis : this);
