'use strict';
/* marinatables.cjs: the tables of section 13 of docs/design/world-chart.md, made from marinas.cjs through lib/cruise.cjs. tables.cjs writes them. */
const M = require('./marinas.cjs'), Q = require('./lib/cruise.cjs'), { R } = require('./world.cjs'), { PLACES, ROADS, NONE, NEXT, ROUNDS, BOATS, LARGE, TRIP } = M;
const num = n => String(Math.round(n)).replace(/\B(?=(\d{3})+(?!\d))/g, ','), one = n => n.toFixed(1), up = s => s[0].toUpperCase() + s.slice(1), md = (h, rows) => `| ${h.join(' | ')} |\n|${h.map(() => '---').join('|')}|\n${rows.map(r => `| ${r.join(' | ')} |`).join('\n')}\n`;
const list = Object.entries(PLACES), LONG = { N: 'north', NE: 'north-east', E: 'east', SE: 'south-east', S: 'south', SW: 'south-west', W: 'west', NW: 'north-west' }, and = a => a.length < 2 ? a.join('') : a.slice(0, -1).join(', ') + ' and ' + a[a.length - 1];
const STATE = { drawn: 'drawn', kept: 'room kept by its artist', new: 'new here' };
const boats = p => p.berths.reduce((n, b) => n + b.count, 0), kind = p => p.kind === 'quay' ? (p.town ? 'yacht quay and town marina' : 'yacht quay and small marina') : p.kind === 'small' ? 'small marina' : 'guest moorings';
const water = (id, b) => { const s = Q.S[id + '.' + b.id]; return b.dries ? 'dries' : one(s.least) + (s.dig > 0 && !b.quay ? `, ${one(b.want)} when ${num(s.dig)} m³ are dug` : ''); };
const from = at => { const w = Q.winds(at); return w.open.length ? 'all but ' + and(w.open.map(q => LONG[q])) : 'all winds'; };
const near = (id, n) => Q.next(id).slice(0, n).map(([b, m]) => `${PLACES[b].name.replace('The bight, ', '')} ${num(m)} m, ${Math.round(Q.min(m, TRIP.slow))} / ${Math.max(1, Math.round(Q.min(m, TRIP.fast)))}`).join('; ');
/** every place: what, how many, water, wind, the next two */
function places() { return md(['No.', 'Place', 'What', 'Boats, and the largest', 'Sheltered from', 'Next, minutes at 6 / 20 knots'], list.map(([id, p]) => [p.n, `**${p.name}**`, up(kind(p)), up(p.room), up(from(p.door)), near(id, 2)])); }
/** every berth with its water */
function berths() { return md(['Place', 'Berth', 'State', 'Boats', 'Takes up to', 'Water at the lowest tide, m'], list.flatMap(([id, p]) => p.berths.map((b, i) => [i ? '' : `**${p.name}**`, up(b.what), STATE[b.state], b.count, `${b.takes[0]} m long, ${b.takes[1]} m deep`, water(id, b)]))); }
/** the way in, the land, who must agree, and why stop */
function visits() { return list.map(([, p]) => `**${p.n}. ${p.name}.** *Why stop:* ${p.why}.\n\n- **In by day:** ${p.day}.\n- **By night:** ${p.night}.\n- **What it needs:** ${p.land}.\n- **Who must agree:** ${p.who}.\n`).join('\n'); }
/** yachts of 58, 78 and 104 m against the long faces */
function yachts() { const rows = list.flatMap(([id, p]) => p.berths.filter(b => b.quay || b.takes[0] >= 58).map(b => { const s = Q.S[id + '.' + b.id], dig = s.dig + (s.lane ? s.lane.dig : 0); return [`**${p.name}**`, up(b.what), one(s.least), ...LARGE.map(y => ({ yes: 'yes', dug: `after ${num(Math.round(dig / 100) * 100)} m³ are dug`, 'too long': 'no, too long', 'too deep': 'no, too shallow' })[Q.fits(id, b.id, y)])]; })); return md(['Harbour', 'Berth', 'Water at the lowest tide, m', '58 m', '78 m', '104 m'], rows); }
/** the anchorages */
function roads() { return md(['', 'Where', 'Middle, x, y', 'Largest yacht', 'Depth at the lowest tide, m', 'Room to swing: has / wants, m', 'Sheltered from', 'Her tender lands at', 'What for'], Object.keys(ROADS).map(k => { const q = Q.road(k), l = q.r.landing; return [q.r.n, `**${up(q.r.name)}**`, q.r.at.join(', '), q.b.L < 13 ? 'small boats' : `${q.b.L} m`, one(q.deep), `${q.has} / ${Math.round(q.wants)}${q.r.moored ? ', on the buoy' : ''}`, up(and(q.lee.map(w => LONG[w]))), `${l.what}, ${l.when}`, up(q.r.use)]; })); }
function none() { return md(['Region no.', 'Region', 'Why none'], Object.entries(NONE).sort((a, b) => R[a[0]].n - R[b[0]].n).map(([k, w]) => [R[k].n, `**${R[k].name}**`, up(w)])); }
function more() { return md(['What', 'Where', 'What it costs'], NEXT.map(([a, b, c]) => [`**${a}**`, up(b), up(c)])); }
/** the four rounds */
const span = n => n === 1 ? '1 night' : n + ' nights';
function rounds() { return ROUNDS.map(r => { const q = Q.round(r), b = q.b; return `**${r.name}**, in ${b.name}, ${b.knots} knots. ${up(r.when)}. ${up(r.who)}.\n\n` + md(['', 'From', 'To', 'Metres', 'Minutes', 'Stays', 'What for'], q.trips.flatMap(t => t.legs.map((l, i) => [i ? '' : `**${t.name}**`, l.from.name, l.to.name, num(l.m), one(l.min), l.to.nights ? span(l.to.nights) : i === t.legs.length - 1 && !l.to.what ? 'home' : 'some hours', l.to.what ? up(l.to.what) + (l.to.dark ? '. She sails before dawn' : '') : ''])).concat([['**Together**', '', '', `**${num(q.trips.reduce((n, t) => n + t.m, 0))}**`, `**${Math.round(q.trips.reduce((n, t) => n + t.min, 0))}**`, `**${span(q.trips.reduce((n, t) => n + t.nights, 0))}**`, '']])); }).join('\n'); }
const parts = () => ({ 'table: marinas': places(), 'table: berths': berths(), 'table: visits': visits(), 'table: yachts': yachts(), 'table: anchorages': roads(), 'table: nomarina': none(), 'table: moremarinas': more(), 'table: cruises': rounds() });
module.exports = { parts, kind, boats, from };
if (require.main === module) for (const [k, v] of Object.entries(parts())) console.log(k + '\n' + v);
