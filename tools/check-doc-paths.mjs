// Run from the checkout with node tools/check-doc-paths.mjs.
// Git supplies just tracked text files, including generated docs and proof notes.
import { spawnSync } from 'node:child_process';

const pattern = String.raw`([a-z]:[/\\]+users[/\\]+|(^|[^a-z0-9_./-])/(users|home)/)[^/\\[:space:]]`;
const scan = spawnSync('git', ['grep', '-IlEi', pattern, '--', ':(top)docs/'], {
  env: { ...process.env, GIT_NO_LAZY_FETCH: '1' },
  stdio: 'inherit',
});
if (scan.error) throw scan.error;
if (scan.status === 0) {
  console.error('Use project-relative paths or home variables in the files above.');
  process.exitCode = 1;
} else if (scan.status !== 1) {
  process.exitCode = scan.status ?? 2;
}
