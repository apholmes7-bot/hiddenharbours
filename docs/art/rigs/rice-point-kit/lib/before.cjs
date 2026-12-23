'use strict';
/* before.cjs: the Rice Point kit as it was first committed (the first pass, commit 9ccb49852), taken out of git's own history into a
   scratch folder, so that a sheet or a check can draw the old pictures through the old code beside the new. Nothing is written in the tree. */
const fs = require('fs'), os = require('os'), path = require('path'), cp = require('child_process');
const REF = '9ccb4985298b210c8df59b37cf32ec40b65a641d', ROOT = path.resolve(__dirname, '../../../../..');
const NEED = ['docs/art/rigs/rice-point-kit', 'docs/art/rigs/plaza-stores/nmcStores.js', 'docs/art/rigs/nmc-set-pieces-kit/lib', 'docs/art/rigs/nmc-shore-kit/lib', 'Assets/_Project/Data/KeyScenes'];
function before() { const dir = path.join(os.tmpdir(), 'rpt-before-' + REF.slice(0, 9)); if (!fs.existsSync(path.join(dir, '.done'))) { fs.mkdirSync(dir, { recursive: true }); const tar = cp.execFileSync('git', ['archive', '--format=tar', REF, '--'].concat(NEED), { cwd: ROOT, maxBuffer: 1 << 29, env: Object.assign({}, process.env, { GIT_LFS_SKIP_SMUDGE: '1' }) }); cp.execFileSync('tar', ['-x', '-C', dir], { input: tar }); fs.writeFileSync(path.join(dir, '.done'), REF); }
  const kit = path.join(dir, 'docs/art/rigs/rice-point-kit'); return { REF, dir, BK: require(path.join(kit, 'bake.cjs')), H: require(path.join(kit, 'lib/host.cjs')), GR: require(path.join(kit, 'lib/groups.cjs')) }; }
module.exports = { before, REF };
