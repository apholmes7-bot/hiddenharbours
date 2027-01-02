'use strict';
/* a check is (name, run, broken): run() returns '' or what is wrong; broken() runs the same rule on a subject broken on purpose and must return something */
const list = []; const prove = process.argv.includes('--prove');
const check = (name, run, broken) => list.push({ name, run, broken });
const finish = (title) => { let bad = 0; console.log('# ' + title + (prove ? ' --prove' : '')); for (const c of list) { const r = prove ? c.broken() : c.run(), ok = prove ? !!r : !r; if (!ok) bad++; console.log(`${ok ? (prove ? 'CAUGHT' : 'PASS') : prove ? 'MISSED' : 'FAIL'}  ${c.name}${r ? ' :: ' + String(r).slice(0, 220) : ''}`); } console.log(`RESULT: ${list.length - bad} of ${list.length} ${prove ? 'faults caught' : 'pass'}`); process.exitCode = bad ? 1 : 0; };
module.exports = { check, finish, prove };
