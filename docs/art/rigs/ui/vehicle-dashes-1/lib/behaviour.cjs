'use strict'
// Writes behaviour.md from the same definitions the pieces are baked from.
module.exports = (D, pieces, all) => {
  const out = [`# What each dash does

One table a vehicle. \`today\`: the key works in the game now. \`proposal\`: drawn or planned here, not in the
game. Every gamepad and touch entry is a proposal, because driving has no gamepad or touch binding yet. A click with the
mouse on a touch area does the same as a finger.

On a pad: right trigger goes, left trigger stops and then backs, left stick steers. On the phone: two pedals at the right.
The stop pedal, held for 0.4 seconds once she stands still, backs her up. The needle reads reverse the same way as forward.
Keys: \`H\` would suit a horn but the boats use it, so \`B\` is offered. \`L\` is already the lamp on foot and on boats.
`]
  for (const n of all) {
    const d = D.find(q => q.id === 'vehicle_dash.' + n), def = require('../defs/' + n + '.cjs'); if (!d) continue
    const has = w => d.touch.some(t => t.what === w), pod = d.shape === 'pod', stick = def.wheel.name === 'stick'
    const what = stick ? 'the T-bar' : pod && !def.wheel.round ? 'the bars' : 'the wheel', rows = []
    const row = (...r) => rows.push('| ' + r.join(' | ') + ' |')
    row('go', 'W, up', 'right trigger', 'right pedal', def.goes || 'speed needle', 'pulls away, up to ' + Math.max(...d.vehicles.map(v => v.top_speed)).toFixed(1) + ' m/s', 'today (keys)')
    row('back', 'S, down', 'left trigger from a stand', 'stop pedal, held', 'speed needle' + (d.stack.some(s => pieces[s.piece].parts.some(q => (q.lamps || []).some(l => l.lamp === 'reverse'))) ? ', reverse lamp' : ''), 'backs, up to ' + Math.max(...d.vehicles.map(v => v.reverse)).toFixed(1) + ' m/s', 'today (keys)')
    row('steer', 'A D, left, right', 'left stick', `press the left or right of ${what}`, what + ', lock to lock', stick ? 'turns by slowing one track' : 'turns; +1 is left', 'today (keys)')
    row('brake', 'Space', 'left trigger', 'left pedal', 'brake lamp', 'stops', 'today (keys)')
    row('get out', 'E', 'A', has('get out') ? 'press the door' : 'the game\'s own button', 'dash goes dark', 'driver steps down', 'today (keys)')
    if (has('forks up')) row('forks up, down', 'R, F', 'right stick', 'hold the lift lever, top or bottom', 'lift lever, fork scale', 'raises or lowers', 'today (keys)')
    row('lamps', 'L', 'd-pad up', (def.parts || []).some(p => p.name === 'lamp_switch') ? 'press the switch' : 'press the headlamp lamp', (def.parts || []).some(p => p.name === 'lamp_switch') ? 'switch, headlamp lamp' : 'headlamp lamp', 'lamps on or off by hand; today they light by themselves in the dark', 'proposal')
    if (has('horn')) row('horn', 'B', 'press the left stick', 'press the middle of the wheel', 'nothing on the dash', 'sounds', 'proposal')
    for (const [c, k, g, t, m, w] of def.behaviour || []) row(c, k, g, t, m, w, 'proposal')
    const lamps = d.stack.flatMap(s => pieces[s.piece].parts.flatMap(q => (q.lamps || []).map(l => [l.lamp, l.value.status, s.vehicles]))), names = { headlamps: 'headlamps', load: 'load on the bed', doors: 'cab doors', rollup: 'roll-up door', gate: 'gate', barn: 'barn doors', slide: 'side door', hood: 'hood', tilt: 'tilted cab', refuse: 'forks refused', aligned: 'trailer lined up', coupled: 'trailer coupled', refused: 'trailer refused', chill: 'chiller', tank: 'tank', tip: 'body up', crane: 'crane out', freight: 'freight door' }
    const say = (st, only) => lamps.filter(l => l[1] === st && !!l[2] === only).map(l => names[l[0]] || l[0]).join(', ')
    out.push(`## ${d.title}\n\nDash: \`${d.id}\`. Vehicles: ${d.vehicles.map(v => '`' + v.id + '`').join(', ')}.\n\n| Control | Keys | Gamepad | Touch or click | What moves | What she does | Status |\n|---|---|---|---|---|---|---|\n${rows.join('\n')}\n\nLamps the game can light today: ${say('live', false)}${say('live', true) ? '; on some of her builds also ' + say('live', true) : ''}.${say('proposal', false) || say('proposal', true) ? ' Lamps that need something new: ' + [say('proposal', false), say('proposal', true)].filter(Boolean).join(', ') + '.' : ''}${def.says ? ' ' + def.says : ''}\n`)
  }
  return out.join('\n')
}
