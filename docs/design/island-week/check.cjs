// Reads every page in this folder back and tests each line against the game's own sums. Run: node check.cjs
// Last line is RESULT: PASS or RESULT: FAIL. node check.cjs --prove also spoils copies of the pages in memory and expects to be caught.
'use strict';
const fs = require('fs'), path = require('path'), w = require('./week.cjs'), { PLACE, DEED } = require('./names.cjs');
const DATA = w.DATA;
const mins = t => { const m = /^(\d\d):(\d\d)$/.exec(t.trim()); if (!m) throw new Error('not a time: ' + t); return +m[1] * 60 + +m[2]; };
const norm = s => s.toLowerCase().replace(/[^a-z0-9]+/g, ' ').trim();
const BACK = Object.fromEntries(Object.entries(PLACE).map(([k, v]) => [v, k]));
const DEEDS = Object.fromEntries(Object.values(DEED).map(d => [d[0], d]));

// ---- what the game says already: the longest line sets the limit, and none of it may be said again --------
function spoken() {
  const out = [], walk = dir => { for (const f of fs.readdirSync(dir, { withFileTypes: true })) { const p = path.join(dir, f.name);
    if (f.isDirectory()) walk(p); else if (f.name.endsWith('.asset')) {
      const t = w.read(p).replace(/\n {4,}(?=\S)(?!- |[A-Z]\w+:)/g, ' ');
      for (const m of t.matchAll(/^\s*(?:- |Text: |Line: )(.+)$/gm)) { let s = m[1].trim(); if (/^\{|^\w+: /.test(s)) continue;
        if (s[0] === "'") s = s.slice(1, -1).replace(/''/g, "'"); else if (s[0] === '"') { try { s = JSON.parse(s.replace(/\\\s/g, ' ')); } catch { continue; } }
        if (/\s/.test(s)) out.push(s); } } } };
  walk(path.join(DATA, 'NPCs')); return out;
}
const OLD = spoken(), LIMIT = Math.max(...OLD.filter(s => !/^\{/.test(s)).map(s => s.length)), OLDSET = new Set(OLD.map(norm));
const SOFT = 120, TALK = 65; // tighter than the game's own longest, on purpose

// ---- words that must not be on these pages (kept in halves so this file may be read by the same test) -------
const BANNED = [['se', 'at'], ['bo', 'x'], ['hel', 'per'], ['coordin', 'ator'], ['la', 'ne'], ['rou', 'nd'], ['own', 'er'], ['clau', 'de'], ['g', 'pt'], ['cod', 'ex'], ['hidden ', 'harbours'], ['anth', 'ropic']].map(a => a.join(''));
const BAN = new RegExp('\\b(' + BANNED.join('|') + ')s?\\b', 'i'), TWO = new RegExp('\\b' + 'A' + 'I\\b');
const SENSE = /\b(tides?|low water|high water|flood|ebb|neaps?|springs|lowest|biggest low|fog|mist|haze|wind|breath|breeze|blow(ing|s)?|blew|gale|calm|rain(ed|s)?|sou'?west|weather|flat sea|still she is|shut on a morning)\b/i;

/** Tests one "must be true" word on a day, over a window. Returns what is wrong, or ''. */
function fact(word, day, from, to) {
  const at = m => (day - 1) * 24 + m / 60, all = test => { for (let m = from; m <= to; m += 5) if (!test(at(m))) return w.clock(m / 60); return ''; };
  const no = (test, what) => { const t = all(test); return t ? word + ' is not true at ' + t + (what ? ' (' + what(at(mins(t))) + ')' : '') : ''; };
  const near = high => h => w.TURNS.some(t => t.high === high && Math.abs(t.hour - h) <= 0.76), lv = h => w.tide(h).toFixed(2);
  const lows = d => w.TURNS.filter(t => !t.high && Math.floor(t.hour / 24) === d - 1 && t.hour % 24 > 5)[0].level;
  const both = f => h => f(w.windRead(w.TODAY, h).speed) && f(w.windRead(w.MEANT, h).speed);
  const both2 = h => w.windRead(w.TODAY, h).speed.toFixed(1) + ' and ' + w.windRead(w.MEANT, h).speed.toFixed(1);
  let m;
  switch (word) {
    case 'none': case 'general': case 'names a day': case 'supper': case 'dish': case 'children': case 'dory on the slip': return '';
    case 'low': return no(near(false), lv); case 'high': return no(near(true), lv);
    case 'making': return no(h => w.tide(h + 0.02) > w.tide(h), lv); case 'going': return no(h => w.tide(h + 0.02) < w.tide(h), lv);
    case 'bare': return no(h => w.tide(h) <= 0, lv); case 'covered': return no(h => w.tide(h) > 0, lv);
    case 'lowest of the week': { const l = Math.min(...w.TURNS.filter(t => t.hour > 7.5).map(t => t.level)), t = w.TURNS.find(x => x.level === l); return Math.floor(t.hour / 24) === day - 1 ? '' : word + ' falls on day ' + (1 + Math.floor(t.hour / 24)); }
    case 'smaller than Monday': return day > 1 && lows(day) > lows(1) + 0.3 ? '' : word + ' is not true';
    case 'smaller than yesterday': return day > 1 && lows(day) > lows(day - 1) ? '' : word + ' is not true';
    case 'tides shrink all week': { for (let d = 2; d <= 7; d++) if (lows(d) <= lows(d - 1)) return word + ' fails on day ' + d; return ''; }
    case 'fog': return no(h => w.visibility(h) < 0.65); case 'no fog': return no(h => w.visibility(h) >= 0.65); case 'clear': return no(h => w.visibility(h) >= 0.85);
    case 'dry today': { for (let h = 0; h < 24; h += 0.5) if (Math.max(w.rain(w.TODAY, (day - 1) * 24 + h), w.rain(w.MEANT, (day - 1) * 24 + h)) > 0.02) return 'it rains that day at ' + h; return ''; }
    case 'wind easy': return no(both(s => s < 3), both2); case 'breeze': return no(both(s => s >= 2 && s < 6), both2);
    case 'blowing': return no(h => w.windRead(w.MEANT, h).speed >= w.DORY_LIMIT); 
    case 'blow coming': { for (let h = at(to); h < at(to) + 4; h += 0.25) if (w.windRead(w.MEANT, h).speed >= w.DORY_LIMIT) return ''; return 'no blow comes in the next four hours'; }
    case 'blew last night': { for (let h = (day - 1) * 24 - 3; h < (day - 1) * 24 + 5; h += 0.25) if (w.windRead(w.MEANT, h).speed >= 11) return w.windRead(w.MEANT, at(from)).speed < w.DORY_LIMIT ? '' : 'it is still blowing'; return 'there was no blow last night'; }
  }
  if ((m = /^(low|high) at (\d\d:\d\d)$/.exec(word))) return w.TURNS.some(t => t.high === (m[1] === 'high') && Math.abs(t.hour - at(mins(m[2]))) <= 0.1) ? '' : word + ' is wrong';
  if ((m = /^was fog (\d\d:\d\d)-(\d\d:\d\d)$/.exec(word))) { if (mins(m[2]) > from) return word + ' is not over yet'; return fact('fog', day, mins(m[1]), mins(m[2])); }
  if ((m = /^lifts by (\d\d:\d\d)$/.exec(word))) return w.visibility(at(mins(m[1]) + 10)) >= 0.65 ? '' : 'the fog is still down at ' + m[1];
  return 'unknown word in "must be true": ' + word;
}

function check(pages) {
  const bad = [], said = new Map(), n = { day: 0, deed: 0, talk: 0, talks: 0, general: 0 };
  const line = (where, text, most, words) => {
    if (text.length > most) bad.push(`${where}: ${text.length} characters, ${most} allowed: ${text}`);
    const sentences = text.replace(/^\.\.\./, '').split(/[.?!]+(?:\s|$)/).filter(s => s.trim() && !/^(One, two, three)$/.test(s.trim())).length;
    if (most === SOFT && sentences > 2) bad.push(`${where}: ${sentences} sentences: ${text}`);
    const k = norm(text); if (said.has(k)) bad.push(`${where}: said already in ${said.get(k)}: ${text}`); said.set(k, where);
    if (OLDSET.has(k)) bad.push(`${where}: the game says this already: ${text}`);
    if (SENSE.test(text) && (!words.length || words.includes('none'))) bad.push(`${where}: speaks of tide or weather and does not say what must be true: ${text}`);
    if (words.includes('general')) n.general++;
  };
  const facts = (where, words, day, from, to) => { for (const x of words) { const e = fact(x, day, from, to); if (e) bad.push(`${where}: ${e}`); } };
  const names = (where, text, day, words) => { for (const d of w.DAYS) if (new RegExp('\\b' + d + 's?\\b').test(text) && d !== w.DAYS[day - 1] && !words.includes('names a day')) bad.push(`${where}: names ${d} on a ${w.DAYS[day - 1]}`); };
  const cells = row => row.split(/(?<!\\)\|/).slice(1, -1).map(c => c.trim());
  const split = s => s.split(';').map(x => x.trim()).filter(Boolean);

  for (const [file, text] of Object.entries(pages)) {
    text.split('\n').forEach((l, i) => { if (BAN.test(l) || TWO.test(l)) bad.push(`${file}:${i + 1}: a word that must not be here: ${(BAN.exec(l) || TWO.exec(l))[0]}`); if (/\b(19|20)\d\d\b/.test(l.replace(/\b1[89]\d\d\b(?=[^\d]|$)/g, m => /(?:change|request)s?[^|]*$/.test(l.slice(0, l.indexOf(m))) ? '' : m)) && !file.endsWith('.cjs')) bad.push(`${file}:${i + 1}: a year?`); });
    if (!file.endsWith('.md')) continue;
    const person = /^people\/(\w+)\.md$/.exec(file), who = person && person[1];
    let table = '';
    text.split('\n').forEach((l, i) => {
      const at = `${file}:${i + 1}`;
      if (!l.startsWith('|')) { table = ''; return; }
      if (!table) { table = l; return; } if (/^\|[-|: ]+\|$/.test(l)) return;
      const c = cells(l);
      if (table.startsWith('| Days | Sets off') && who) { // the printed week must still be the week the game walks
        const day = c[0] === 'Wednesday' ? 3 : 1, m = mins(c[3]) - 1, p = w.where(who, day, m / 60);
        const place = p ? PLACE[p.station] : 'Nine Mile Creek'; if (place !== c[4]) bad.push(`${at}: the routine has ${who} at ${place} just before ${c[3]}, the page says ${c[4]}`);
        if (/^\d/.test(c[2]) && p && p.walking) bad.push(`${at}: not there yet at ${c[3]}`);
      } else if (table.startsWith('| Day | From | To | Place |')) {
        const col = table.includes('| Who |') ? 1 : 0, speaker = col ? key(c[4]) : who, day = w.DAYS.indexOf(c[0]) + 1, from = mins(c[1]), to = mins(c[2]), said1 = c[4 + col].replace(/^"|"$/g, ''), words = split(c[5 + col]);
        if (!day) return bad.push(`${at}: no such day: ${c[0]}`); n.day++;
        line(at, said1, SOFT, words); facts(at, words, day, from, to); names(at, said1, day, words); present(at, speaker, day, from, to, c[3]);
      } else if (table.startsWith('| He has | Line |')) {
        n.deed++; const d = DEEDS[c[0]]; if (!d) return bad.push(`${at}: unknown deed: ${c[0]}`);
        // about a blow, about low water, about the foggy errand: true whenever the deed is
        const l1 = c[1].replace(/^"|"$/g, ''), blow = [DEED.blow, DEED.asked, DEED.dish].includes(d); line(at, l1, SOFT, blow ? ['general'] : ['none']);
        if ((c[2] === 'yes') !== d[1]) bad.push(`${at}: the save ${d[1] ? 'does' : 'does not'} keep this`);
      }
    });
    // the supper: walks to the hall by the island's own paths, and what is said there
    let kind = '';
    text.split('\n').forEach((l, i) => {
      const at = `${file}:${i + 1}`; if (!l.startsWith('|')) { kind = ''; return; } if (!kind) { kind = l; return; } if (/^\|[-|: ]+\|$/.test(l)) return;
      const c = cells(l);
      if (kind.startsWith('| Who | Leaves | From | At the hall')) {
        const k = key(c[0]), a = w.PLACES['station.st_peters.' + BACK[c[2]]]; if (!w.PEOPLE[k] || !a) return bad.push(`${at}: who, or from where?`);
        const t = mins(c[1]) + 60 * w.len(w.route(a, w.PLACES['station.st_peters.hall_step'])) / w.PEOPLE[k].speed / w.PER_HOUR; n.walk = (n.walk || 0) + 1;
        if (Math.abs(t - mins(c[3])) > 2) bad.push(`${at}: ${c[0]} would be at the hall at ${w.clock(t / 60)}, not ${c[3]}`);
      } else if (kind.startsWith('| At | Who | Line |')) { if (!w.PEOPLE[key(c[1])]) bad.push(`${at}: who?`); n.day++; const words = split(c[3]); line(at, c[2].replace(/^"|"$/g, ''), SOFT, words); facts(at, words, 6, mins(c[0]), mins(c[0])); }
    });
    // talks: a heading, a line of facts, then the words
    for (const t of text.matchAll(/^### (.+)\n\n(?:[^-#>\n].*\n)*\n?- Where: (.+)\n- Who: (.+)\n- When: (.+?), (\d\d:\d\d) to (\d\d:\d\d)\n- Must be true: (.+)\n\n((?:> .+\n?)+)/gm)) {
      const at = `${file}, "${t[1]}"`, two = t[3].split(' and ').map(key), days = t[4] === 'any day' ? [1, 2, 3, 4, 5, 6, 7] : t[4].split(/, | and /).map(d => w.DAYS.indexOf(d) + 1), from = mins(t[5]), to = mins(t[6]), words = split(t[7]);
      n.talks++; if (two.length !== 2 || two.some(k => !w.PEOPLE[k])) { bad.push(`${at}: who? ${t[3]}`); continue; }
      if (days.includes(0)) { bad.push(`${at}: which day? ${t[4]}`); continue; }
      for (const d of days) { facts(at, words, d, from, to); const p = two.map(k => present(at, k, d, from, to, null));
        if (p[0] && p[1]) { const a0 = p[0].place.at, a1 = p[1].place.at, far = a0 && a1 ? w.dist(a0, a1) : 999; if (far > 7) bad.push(`${at}: ${far.toFixed(0)} m apart on ${w.DAYS[d - 1]}`); if (!p.some(x => PLACE[x.station] === t[2])) bad.push(`${at}: neither is at ${t[2]} (${p.map(x => PLACE[x.station])})`); } }
      const lines = t[8].trim().split('\n').map(x => /^> \*\*(.+?):\*\* "(.+)"\s*$/.exec(x));
      if (lines.length < 2 || lines.length > 6) bad.push(`${at}: ${lines.length} lines`);
      let last = ''; for (const x of lines) { if (!x) { bad.push(`${at}: a line that cannot be read`); continue; } n.talk++; const k = key(x[1]); if (!two.includes(k)) bad.push(`${at}: ${x[1]} is not in this talk`); if (k === last) bad.push(`${at}: ${x[1]} speaks twice running`); last = k; line(at, x[2], TALK, words); }
    }
  }
  { const heads = (pages['overheard.md'] || '').match(/^### /gm) || []; if (heads.length !== n.talks) bad.push('overheard.md: ' + heads.length + ' headings but ' + n.talks + ' talks could be read'); }
  function key(name) { const k = name.replace(/^Aunt /, '').split(' ')[0].normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase(); return k; }
  function present(at, who, day, from, to, place) {
    let first = null;
    for (let m = from; m <= to; m++) { const p = w.where(who, day, m / 60);
      if (!p) { bad.push(`${at}: ${who} is off the island at ${w.clock(m / 60)} on ${w.DAYS[day - 1]}`); return null; }
      if (p.walking) { bad.push(`${at}: ${who} is still walking to ${PLACE[p.station]} at ${w.clock(m / 60)} on ${w.DAYS[day - 1]}`); return null; }
      if (first && p.station !== first.station) { bad.push(`${at}: ${who} leaves ${PLACE[first.station]} before ${w.clock(to / 60)} on ${w.DAYS[day - 1]}`); return null; } first = p; }
    if (place && PLACE[first.station] !== place) bad.push(`${at}: ${who} is at ${PLACE[first.station]}, not ${place}`);
    return first;
  }
  return { bad, n };
}

const pages = {};
for (const dir of ['', 'people']) { const full = path.join(__dirname, dir); if (fs.existsSync(full)) for (const f of fs.readdirSync(full).sort()) if (/\.(md|cjs)$/.test(f)) pages[(dir ? dir + '/' : '') + f] = w.read(path.join(full, f)); }
const { bad, n } = check(pages), base = bad.length;
console.log(`limits: the game's longest line is ${LIMIT} characters; these pages allow ${SOFT} to a person and ${TALK} in a talk overheard`);
if (SOFT > LIMIT) bad.push('the limit here is longer than the game\'s longest line');
console.log(`read ${Object.keys(pages).length} files: ${n.day} day lines, ${n.deed} lines that remember, ${n.talks} talks of ${n.talk} lines, against ${OLD.length} lines the game has now`);
console.log(`${n.general} lines speak of weather in a general way and are not tied to an hour`);
if (process.argv.includes('--prove')) { // each spoiled copy must be caught
  const spoil = (name, file, a, b) => { const t = { ...pages }; if (!t[file] || !t[file].includes(a)) { bad.push(`proof "${name}": nothing to spoil in ${file}`); return; } t[file] = t[file].replace(a, () => b); const r = check(t).bad.length - base; console.log(`proof: ${name}: ${r > 0 ? 'caught' : 'MISSED'}`); if (!r) bad.push(`proof "${name}" was missed`); };
  const g = 'people/ginny.md', o = 'overheard.md';
  spoil('wrong tide', g, '| low; lowest of the week |', '| high |'); spoil('wrong sky', g, '| fog |', '| clear |');
  spoil('a person not there', g, '| Monday | 07:35 | 09:00 |', '| Monday | 07:35 | 17:30 |'); spoil('a line too long', g, 'Get your boots on.', 'Get your boots on, ' + 'and then the other one '.repeat(5) + '.');
  spoil('a line said twice', g, "Sit, if you know how.\"", "Sit, if you know how.\" | none | day and hour |\n| Sunday | 09:00 | 16:30 | the green, by the crossing | \"There's nothing wants doing today that won't keep. Sit, if you know how.\"");
  spoil('a word that must not be here', g, 'big pot', 'big ' + BANNED[1]); spoil('wind that is not easy', g, '| wind easy; no fog |', '| blowing |');
  spoil('weather said and not marked', g, '| fog | day', '| none | day'); if (pages[o]) { spoil('two people apart', o, '- Who: Dougie MacNeil and Rene Chiasson', '- Who: Dougie MacNeil and Odile Marchand'); spoil('a talk at the wrong hour', o, '06:22 to 06:55', '08:22 to 08:55'); }
}
for (const b of bad) console.log('  ' + b);
console.log(bad.length ? `RESULT: FAIL (${bad.length})` : 'RESULT: PASS');
process.exitCode = bad.length ? 1 : 0;