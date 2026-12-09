// sea-guard.mjs: can the sea see the inside planking? A Node port of the sampling in the bake's interior classifier
// (Assets/_Project/Code/Tools/Editor/RigBaking/RigMeshInteriorClassifier.cs, read, not changed): the hull is drawn
// from 193 directions below the horizon at 16 px per metre, and a side of a face counts as seen where it is within
// 4 mm of the frontmost surface at a pixel that lies under the rail. A lining face seen on both sides bakes as
// outside surface and the sea draws over it. This is the same arithmetic in doubles, not the bake itself: it
// reproduced the bake's finding on the canoe, and a pass here still has to be confirmed by a bake.
//   node docs/art/rigs/new-hulls-sail-paddle-kit/checks/sea-guard.mjs [--all]
import fs from 'fs'; import vm from 'vm'; import path from 'path'; import { fileURLToPath } from 'url';
const HERE = path.dirname(fileURLToPath(import.meta.url));
const BOATS = [['paddleCraftIsoRig.js', 'PaddleCraftIso', 'sea_kayak'], ['paddleCraftIsoRig.js', 'PaddleCraftIso', 'canoe'], ['dinghyIsoRig.js', 'DinghyIso', 'sailing_dinghy'], ['bankSchoonerIsoRig.js', 'BankSchoonerIso', 'banks_schooner']];
let failed = 0;
for (const [rig, sym, hull] of BOATS) run(path.join(HERE, '../hull-rigs', rig), sym, hull);
console.log(failed ? '\nRESULT: ' + failed + ' hull(s) FAIL' : '\nRESULT: no lining face is seen by the sea on both sides (4 hulls)'); process.exit(failed ? 1 : 0);
function run(file, sym, hull) {
const ctx = { console }; ctx.globalThis = ctx; ctx.window = ctx; vm.createContext(ctx); vm.runInContext(fs.readFileSync(file, 'utf8'), ctx);
const R = ctx[sym], P = R.byId ? R.byId(hull) : R; const F = P.faceList({}), LIN = (P.RO || R.RO).lining;
const AZ = 32, ELEV = [-8, -18, -30, -45, -62, -80, -90], PPM = 16, EPS = 0.004, f32 = Math.fround;
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], norm = (a) => { const m = Math.hypot(...a) || 1; return a.map(x => x / m); };
function rail() { let y0 = 1e9, y1 = -1e9; for (const f of F) for (const p of f.v) { y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); } const N = 48, hb = new Array(N).fill(0), sh = new Array(N).fill(-1e9), ct = new Array(N).fill(0), sp = y1 - y0, sOf = (p) => Math.max(0, Math.min(N - 1, Math.trunc((p[1] - y0) / sp * N)));
  for (const f of F) for (const p of f.v) hb[sOf(p)] = Math.max(hb[sOf(p)], Math.abs(p[0]));
  for (const f of F) for (const p of f.v) { const s = sOf(p); if (hb[s] <= 1e-5 || Math.abs(p[0]) < 0.8 * hb[s]) continue; ct[s]++; sh[s] = Math.max(sh[s], p[2]); }
  const L = []; for (let i = 0; i < N; i++) if (ct[i] >= 3 && sh[i] > -1e8) L.push(sh[i]); L.sort((a, b) => a - b); return L[Math.max(0, Math.min(L.length - 1, Math.round((L.length - 1) * 0.15)))]; }
const railZ = rail(); const T = [], fn = [];
F.forEach((f, i) => { fn.push(norm(cross(f.v[1].map((x, k) => x - f.v[0][k]), f.v[2].map((x, k) => x - f.v[0][k])))); for (let t = 1; t + 1 < f.v.length; t++) T.push([f.v[0], f.v[t], f.v[t + 1], i]); });
const extF = new Uint8Array(F.length), extB = new Uint8Array(F.length), why = {};
function view(eye, tag) { const n = norm(eye), up = Math.abs(n[2]) > 0.9 ? [0, 1, 0] : [0, 0, 1], u = norm(cross(up, n)), v = cross(n, u);
  const pu = T.map(t => [0, 1, 2].map(k => [f32(dot(t[k], u)), f32(dot(t[k], v)), f32(-dot(t[k], n))])); let a0 = 1e9, a1 = -1e9, b0 = 1e9, b1 = -1e9;
  for (const t of pu) for (const q of t) { a0 = Math.min(a0, q[0]); a1 = Math.max(a1, q[0]); b0 = Math.min(b0, q[1]); b1 = Math.max(b1, q[1]); }
  const w = Math.max(2, Math.ceil((a1 - a0) * PPM) + 2), h = Math.max(2, Math.ceil((b1 - b0) * PPM) + 2), sU = (w - 1) / Math.max(a1 - a0, 1e-6), sV = (h - 1) / Math.max(b1 - b0, 1e-6), depth = new Float32Array(w * h).fill(3e38);
  const ras = (i, phase, mark) => { const t = T[i], [a, b, c] = pu[i]; if (phase && !(Math.min(t[0][2], t[1][2], t[2][2]) < railZ)) return;
    const ax = (a[0] - a0) * sU, ay = (a[1] - b0) * sV, bx = (b[0] - a0) * sU, by = (b[1] - b0) * sV, cx = (c[0] - a0) * sU, cy = (c[1] - b0) * sV;
    const x0 = Math.max(0, Math.floor(Math.min(ax, bx, cx))), x1 = Math.min(w - 1, Math.ceil(Math.max(ax, bx, cx))), y0 = Math.max(0, Math.floor(Math.min(ay, by, cy))), y1 = Math.min(h - 1, Math.ceil(Math.max(ay, by, cy)));
    const area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax); if (Math.abs(area) < 1e-9) return; const inv = 1 / area;
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const px = x + 0.5, py = y + 0.5, w0 = ((bx - px) * (cy - py) - (by - py) * (cx - px)) * inv, w1 = ((cx - px) * (ay - py) - (cy - py) * (ax - px)) * inv, w2 = 1 - w0 - w1; if (w0 < 0 || w1 < 0 || w2 < 0) continue;
      const d = w0 * a[2] + w1 * b[2] + w2 * c[2], idx = y * w + x; if (!phase) { if (d < depth[idx]) depth[idx] = d; } else if (d <= depth[idx] + EPS) { if (w0 * t[0][2] + w1 * t[1][2] + w2 * t[2][2] < railZ) { mark[t[3]] = 1; if (0) { const L = []; for (let j = 0; j < T.length; j++) { const [A, B, C] = pu[j]; const Ax = (A[0] - a0) * sU, Ay = (A[1] - b0) * sV, Bx = (B[0] - a0) * sU, By = (B[1] - b0) * sV, Cx = (C[0] - a0) * sU, Cy = (C[1] - b0) * sV, ar = (Bx - Ax) * (Cy - Ay) - (By - Ay) * (Cx - Ax); if (Math.abs(ar) < 1e-9) continue; const q0 = ((Bx - px) * (Cy - py) - (By - py) * (Cx - px)) / ar, q1 = ((Cx - px) * (Ay - py) - (Cy - py) * (Ax - px)) / ar, q2 = 1 - q0 - q1; if (q0 < -0.02 || q1 < -0.02 || q2 < -0.02) continue; L.push([(q0 * A[2] + q1 * B[2] + q2 * C[2]).toFixed(4), F[T[j][3]].sec || F[T[j][3]].ro, T[j][3], Math.min(q0, q1, q2).toFixed(4)].join(' ')); } console.log(tag, 'px', x, y, 'of', w, h, 'hit model', [0,1,2].map(k => (w0 * t[0][k] + w1 * t[1][k] + w2 * t[2][k]).toFixed(3)).join(','), '\n  ' + L.sort().join('\n  ')); } (why[t[3]] ||= []).push(tag + (mark === extF ? ' front' : ' back') + (d <= depth[idx] ? ' frontmost' : ' within ' + (d - depth[idx]).toFixed(4))); return; } } } };
  for (let i = 0; i < T.length; i++) ras(i, 0);
  for (let i = 0; i < T.length; i++) { const mark = dot(fn[T[i][3]], eye) >= 0 ? extF : extB; if (mark[T[i][3]]) continue; ras(i, 1, mark); } }
for (const e of ELEV) { const el = e * Math.PI / 180, nA = e === -90 ? 1 : AZ; for (let a = 0; a < nA; a++) { const az = 2 * Math.PI * a / AZ; view([Math.cos(el) * Math.cos(az), Math.cos(el) * Math.sin(az), Math.sin(el)], 'el ' + e + ' az ' + (a * 360 / AZ)); } }
const hist = [0, 0, 0, 0]; let n = 0; const bad = [];
F.forEach((f, i) => { if (f.ro !== LIN) return; n++; const code = extF[i] ? (extB[i] ? 0 : 3) : (extB[i] ? 2 : 1); hist[code]++;
  if (code === 0 || (code !== 1 && process.argv.includes('--all'))) { const zs = f.v.map(p => p[2]), xs = f.v.map(p => p[0]), ys = f.v.map(p => p[1]), r = (a) => Math.min(...a).toFixed(3) + '..' + Math.max(...a).toFixed(3);
    (code === 0 ? bad : []).push(i); console.log('  face ' + i + ' code ' + code + ' x ' + r(xs) + ' y ' + r(ys) + ' z ' + r(zs) + ' | ' + (why[i] || []).slice(0, 2).join('; ')); } });
if (bad.length) failed++;
console.log((bad.length ? 'FAIL ' : 'PASS ') + hull + ': ' + F.length + ' faces, rail ' + railZ.toFixed(3) + ' m, ' + n + ' lining faces: ' + hist[1] + ' unseen, ' + hist[2] + ' seen from behind only, ' + hist[3] + ' seen from the front only, ' + hist[0] + ' seen on both sides');
}
