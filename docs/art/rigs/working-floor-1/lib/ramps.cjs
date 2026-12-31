'use strict';
/* ramps.cjs: the colours. The shop fittings', tavern's and home furniture's ramps as they are, with that kit's own day tint, and a few added. */
const c = require('../../shop-fittings-1/lib/host.cjs').load(), R = Object.assign({}, c.NmcStores.RAMP);
Object.assign(R, {
  wfWood: ['#322d26', '#463f35', '#635947', '#7f735e', '#9a8e76', '#b3a88f'],      // the lobster crate's weathered spruce (carry-shellfish-kit), one step more
  wfTimber: ['#4b3b28', '#654f35', '#806746', '#9b8059', '#b3986e', '#c9b088'],    // sound timber, scrubbed: frames and legs
  wfBelt: ['#2a211b', '#382c23', '#47382c', '#584636', '#695542', '#7b6550'],      // tanned canvas, brown with use
  wfMud: ['#33271d', '#453528', '#5a4635', '#705945', '#876e56', '#9c836a'],       // mud on a clam
  wfClam: ['#7d6140', '#9c7f57', '#c9b083', '#dcc89a', '#e7d8b0', '#f3ebd2'],      // the clam tote's soft-shell clams
  wfWater: ['#31535c', '#426a73', '#57838b', '#6f9aa0', '#8db3b6', '#b9d3d2'], wfMudWater: ['#43362a', '#544536', '#665543', '#7a6752', '#8e7a63', '#a39079'], wfCloud: ['#4d6660', '#5f7a73', '#758f86', '#8ba399', '#a4b9ae', '#c4d2c8'],
  wfWeed: ['#2c3518', '#3b4720', '#4c5a2a', '#5f6f36', '#758545', '#8c9b58'],      // rockweed
  wfRust: ['#47271d', '#5d3628', '#774836', '#8c5a45', '#a07058', '#b48a74'], wfTin: ['#56595a', '#6b6e6e', '#838684', '#9a9d98', '#b0b2ab', '#c4c5bd'], wfTar: ['#20242a', '#2a2f35', '#363b41', '#43484d', '#50555a', '#5f6468'],      // the cannery's roof, its patches
  wfBoard: ['#3f3b34', '#544f46', '#6c665b', '#847d70', '#9c9586', '#b3ac9c'], wfRedBoard: ['#451f18', '#5c2a20', '#77382a', '#8f4836', '#a35d48', '#b6765f'],      // its grey boards, and those with paint left
  wfWorn: ['#54463a', '#6a5a48', '#7c6a55', '#8a7862', '#97856d', '#a5937a', '#b8a78c'],      // an old plank floor, scrubbed by boots
  wfCan: ['#565a5c', '#74797a', '#929795', '#b0b3ae', '#cfd0c8', '#d9b19b', '#3a3e40', '#34566e', '#477492', '#6d9ab5'], wfFire: ['#8a2f12', '#c4501a', '#ee8a2c', '#ffd071'],      // a tin can: five tones, what is in it, its dark inside; a fire behind its door
  wfFit: ['#1d4a66', '#2f6d8f', '#5a9cbc', '#a4d0e2', '#e0f1f6'], wfNo: ['#6e2408', '#9c3a10', '#cc5a1c', '#ee8b45', '#ffc793'],      // fits, does not fit
  wfFloor: ['#6d5a40', '#80694a', '#957c58', '#a98f68', '#bba37c', '#ccb692'],     // the first shed's floor (pull request 2033)
});
const t = [118, 134, 152], k = 0.07, out = {};
for (const m of Object.keys(R)) if (Array.isArray(R[m])) out[m] = R[m].map((h) => [0, 1, 2].reduce((a, i) => a * 256 + Math.round(parseInt(h.slice(1 + i * 2, 3 + i * 2), 16) * (1 - k) + t[i] * k), 0) + 0x1000000);
module.exports = out;
