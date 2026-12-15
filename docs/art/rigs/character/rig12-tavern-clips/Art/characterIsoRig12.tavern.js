/* RIG 12 ADD-ON: TAVERN LIFE (globalThis.CharacterIso12.TAVERN).

   WHAT IT IS. Clips for an evening in the tavern: opening a door, drinking, the keeper at work behind the bar, a small band,
   talking and laughing, a step dance and a few small extras. Added to character rig 12 as an add-on, the way the stow add-on is:
   rig 12's skeleton, proportions, skins, shading and existing clips are untouched; this file adds clip names to its tables and
   poses to its pose library, nothing else.

   LOAD ORDER. characterIsoRig12.js, THEN this file, THEN characterIsoRig12.poses.js. The pose library is private to the rig once
   registered, so this file wraps CharacterIso12.definePoses: when the library registers, its POSES and POST tables gain the tavern
   clips (nothing in them is changed or removed). Loaded after the poses it refuses (a thrown error) rather than half-install. Rig 12's
   own checks compare ANIMS with its frozen ANIMS_SHIPPED string, so run them on rig 12 alone; this add-on's gates are in its own
   tools/check.cjs. tavernProps.js (the hand props) is a separate file and is NOT needed to pose or bake a clip: every size a clip
   needs from a prop is in TUNABLES.props here, and the checker gates that the two agree.

   THE CLIPS. CLIPS below: frames, ms, one-shot or loop, the group, the base (standing or seated), the props each holds, and for the
   band and the dance the beats per loop. Every clip is mount 'free' in the rig's table. Every frame writes pins.tavern:
     props    the pieces in play this frame: { piece, hand ('R', 'L' or null when it rests on a surface), held, p, R }: p is the
              piece's grip point and R its attitude (3 x 3, row-major), both in the figure frame (x right, y ahead, z up, metres).
              The game draws tavernProps.js's piece there. While held, p is the solved palm (POST).
     contact  the hands touching something this frame: { L, R } each null or { on: 'latch' | 'mug' | 'bar' | ..., at: [x, y, z] }.
     surface  the surfaces the clip assumes, figure frame: a seat, a table top, the bar top, the door.
     door     (door clips) the leaf: hinge point, width, angle_deg this frame (0 shut, positive open), latch point, inContact.
     beat     (band, dance, clap) { bpm, meter, beatsPerLoop, beat (0-based beat this frame), phase (0..1 within the beat) }.
     phase, progress  the part of the clip this frame is in, and t from 0 on frame 0 to 1 on the last frame (one-shots) or u (loops).

   SEATED CLIPS stand on rig 12's sitIdle (the seat 0.44 m up, pins.seat): they start and end on sitIdle frame 0 unless they are
   loops of their own. STANDING CLIPS start and end on idle frame 0 unless they are loops of their own. The door clips end on walk
   frame 0, moved forward (root motion in pins.tavern.travel_m), so the walk can take over through the doorway.

   TEMPO. The band, the dance and the clap play a slow waltz: 66 beats a minute in 3/4, two bars (six beats) a loop, four frames a
   beat. 66 bpm is 909.09 ms a beat, which is not a whole number of ms per frame, so ANIMS carries 227 ms (the nearest whole ms;
   a loop of 5.448 s against the music's 5.4545 s). The game must drive these clips from the music's clock, not from ms:
   frame = floor((beatsSinceDownbeat mod beatsPerLoop) x framesPerBeat). pins.tavern.beat says which beat each frame is on.

   BODIES. Every clip is made for the ten core bodies and any rig 12 build, except where TUNABLES.notFor leaves an age out (the bar
   clips and the fiddle are not made for children: the reasons are there). fits(clip, build) says which. Places in the room ahead of
   or beside the figure are written for the Fisher's arm and brought in for a shorter one (TUNABLES.reachRef); heights are not.

   EXPORTS (append-only): CharacterIso12.TAVERN = { VERSION, of, CLIPS, clips, groups, TUNABLES, props(clip, k, build), fits(clip,
   build), seatOf(build), mat3, BEAT_MS, BEAT_FRAMES }. No number below is used anywhere but through TUNABLES. */
(function (root) {
  'use strict';
  const C = root.CharacterIso12;
  if (!C) throw new Error('characterIsoRig12.tavern.js: load characterIsoRig12.js first');
  if (C.posesLoaded) throw new Error('characterIsoRig12.tavern.js: load it BEFORE characterIsoRig12.poses.js (rig, then tavern, then poses)');
  if (!/^12\./.test(C.revision)) throw new Error('characterIsoRig12.tavern.js: written for rig 12, found ' + C.revision);
  if (C.TAVERN) return;
  const VERSION = '1.2.0', OF = 'characterIsoRig12 ' + C.revision;

  /* ---- every number the clips are made from (metres, degrees; heights of things in the room are metres and do not scale) ---- */
  const TUNABLES = {
    tempo: { bpm: 66, meter: '3/4', beatsPerBar: 3, bars: 2, framesPerBeat: 4 },
    /* the tavern's furniture as placed (tavern-flat-and-bar-kit, st-peters-tavern): the bar counter 0.90 m (0.62 deep), the keeper's
       back-bar worktop 0.96, the tables 0.75 to 0.76, the stools, benches and chairs 0.46 to 0.48 (sitIdle's seat is 0.44: the game
       lifts a seated figure by the difference, one pixel) */
    room: { counterZ: 0.90, counterDepth: 0.62, tableZ: 0.76, seats: [0.46, 0.48], sitSeat: 0.44, backBarZ: 0.96, stoveTopZ: 0.82 },
    /* the hand props' sizes this file needs (tavernProps.js DIMS; the checker gates that they agree) */
    props: { mug: { gripUp: 0.060, out: 0.062, h: 0.120 }, glass: { gripUp: 0.035, out: 0.030, h: 0.080 }, pint: { gripUp: 0.070, out: 0.040, h: 0.150 },
      cloth: { t: 0.014 }, jug: { gripUp: 0.11, out: 0.086, h: 0.21 }, fiddle: { chin: 0.53, top: 0.040, bridge: 0.40 }, bow: { len: 0.74 },
      accordion: { endW: 0.075, tall: 0.27, deep: 0.16, open: { w05: 0.05, w09: 0.09, w13: 0.13, w17: 0.17, w21: 0.21 } }, guitar: { fret: 0.42, top: 0.045 }, whistle: { mouth: -0.195, gripL: -0.085 },
      bodhran: { skin: 0.045 }, tipper: { len: 0.19 }, cards: { h: 0.089 } },
    /* seated at a table: the mug's grip point on the table, from the seat point (x right, y ahead of the seat point), the table top */
    seatTable: { mug: [0.15, 0.56], lean: 8, toast: { dir: [0.45, 0.80, 0.30], reach: 0.86 } },
    /* standing at the bar as a customer: the counter's near edge ahead of the pivot; the mug's grip point; the left palm's rest on the edge */
    barSide: { edge: 0.27, mug: [0.12, 0.42], palmL: [-0.20, 0.31], lean: 6 },
    /* behind the bar as the keeper: the counter's near edge ahead of his pivot; the wipe's stroke (x from, x to, y); the tap; the serve */
    keeper: { edge: 0.24, wipe: [0.05, 0.30, 0.36], palmL: [-0.24, 0.29], tap: { base: [0.08, 0.44], len: 0.22, pull: 48 },
      glassUnderTap: [0.02, 0.33, 1.02], polish: [0.0, 0.27, 1.12], serve: { set: [0.08, 0.30], slide: 0.15, lean: 14 }, pour: { mug: [-0.02, 0.40], jugAt: [0.12, 0.36, 1.16], tilt: 62 },
      /* the pieces' places on the counter between the loops (each piece's grip point, x and y; it stands on the counter) and their attitude
         there (yaw, pitch, roll, as the loop holds it); the pick-up's clock (shares of the clip: the hand to the piece, the carry to the loop's
         frame 0, the other hand to its place, the body into the loop's stance) and how far each piece lifts clear of the counter on the way */
      rest: { cloth: [0.26, 0.30], jug: [0.30, 0.32], glass_pint: [-0.20, 0.31], glass_pint_full: [-0.20, 0.31] },
      restAtt: { cloth: [0, 0, 0], jug: [-90, 0, 0], glass_pint: [90, 0, 0], glass_pint_full: [90, 0, 0] },
      take: { reach: [0.0, 0.36], carry: [0.46, 1.0], other: [0.30, 0.92], body: [0.0, 0.90], lift: { cloth: 0.02, jug: 0.03, glass_pint: 0.04, glass_pint_full: 0.04 } } },
    /* the door: the leaf's hinge on his left, the plane ahead of the pivot, the leaf's width, the latch's height and its inset from the free edge */
    door: { push: { plane: 0.30, hinge: -0.42, width: 0.80, latchIn: 0.06, latchZ: 1.00, release: 30, openTo: 90, slideIn: 0.10 },
            pull: { plane: 0.40, hinge: -0.92, width: 0.80, latchIn: 0.06, latchZ: 1.00, release: 52, openTo: 90, slideIn: 0.0 },
            /* shares of the clip: the reach to the latch, the hand on it while the leaf opens, the step, the hand back to the walk's swing */
            clock: { push: { reach: [0.0, 0.30], open: [0.30, 0.62], step: [0.48, 1.0], back: [0.62, 0.94] },
                     pull: { reach: [0.0, 0.26], open: [0.26, 0.64], step: [0.60, 1.0], back: [0.64, 0.94] } } },
    walk: { T: 0.88, v: 0.727, beta: 0.55, lift: 0.075, strike: 12, toeOff: 22, width: 0.092, toeOut: 5 },   // rig 12's WALK, read back at install
    mouth: [0, 0.098, 0.050],          // the mouth in the head bone's frame (a hair ahead of and under headMid)
    /* the band: each instrument's place (seated ones from the seat point, scaled to the arm), its attitude, the hands' elbow poles; sway (deg),
       dip (m per unit leg) and nod (deg) are how the body keeps time; toe is the seated foot tap's lift (deg) */
    band: {
      fiddle: { sway: 2, dip: 0.004, nod: 2, head: [-16, 10, -8], chestYaw: -6, jaw: [-0.05, 0.03, -0.02], dir: [0.45, -0.85, -0.22], up: [0.25, 0.10, 1.0], contactIn: 0.03, bow: [0.10, 0.50], elL: [-0.6, -0.3, -0.7], elR: [0.7, -0.3, -0.6] },
      whistle: { sway: 1.5, dip: 0.003, nod: 1.5, headPitch: 6, angle: 48, lift: 6, lips: 0.012, elR: [0.6, -0.4, -0.7], elL: [-0.6, -0.4, -0.7] },
      accordion: { sway: 2, dip: 0, nod: 2, headPitch: 6, headRoll: -4, open: [0.05, 0.21], yaw: 0, roll: 0, at: [0.16, 0.22, 0.28], palmR: [0.015, 0.03, 0.02], keys: 0.02, elR: [0.7, -0.4, -0.5], elL: [-0.7, -0.4, -0.5], toe: 14 },
      guitar: { sway: 1.5, dip: 0, nod: 1.5, headPitch: 10, headYaw: -10, neck: [-0.92, 0.10, 0.38], face: [0, 1, 0.15], at: [0.07, 0.30, 0.26], strum: 0.06, clear: 0.025, elR: [0.7, -0.5, -0.5], elL: [-0.6, -0.5, -0.6], toe: 14 },
      bodhran: { sway: 1.5, dip: 0, nod: 1.5, headPitch: 8, skin: [0.85, 0.40, 0], at: [-0.08, 0.24, 0.37], hit: [0.05, 0.06], slope: 0.6, back: 0.06, rise: 0.04, elR: [0.7, -0.5, -0.5], elL: [-0.7, -0.6, -0.3], toe: 14 },
      listen: { sway: 1, dip: 0, nod: 2, toe: 16 },
    },
    /* talk, laugh, listen: degrees, and places from the chest (scaled to the arm); mouth is the talk's open (1) or shut (0) per frame */
    social: {
      laugh: { back: 10, fold: 14, head: 12, shakes: 3, shake: 2.5, slap: [0.40, 0.48], raise: 0.10, belly: [-0.06, 0.16, -0.26] },
      talk: { hand: [0.14, 0.28, -0.14], wave: 0.05, lift: 0.03, yaw: 10, nod: 3, mouth: [1, 0, 1, 1, 0, 0, 1, 0, 1, 0, 1, 1, 0, 1, 0, 0] },
      listen: { nod: 7, tilt: 4, yaw: 0, blink: 11 },
    },
    /* the dance: the solo box step's sizes (scaled to the arm), the couple's balance (not scaled: both partners travel alike), the moving
       foot's lift and the fall at each downbeat (per unit leg), the solo hands from the chest, the couple's spacing and joined hands' height */
    dance: { box: { fwd: 0.26, side: 0.22 }, balance: { fwd: 0.20 }, lift: 0.022, follow: 1, fall: 0.010, rise: 0, sway: 3, soloHand: [0.30, 0.12, -0.20], handSway: 0.03,
      couple: { gap: 0.56, ahead: 0.12, handZ: 1.00 },
      /* the closed hold, face to face. offset: the follow's pivot from the lead's in his own frame (to his right, ahead of him); she faces the
         other way, so his pivot is at the same offset in hers. box: the pair's box step (not scaled: both must travel alike), centred on the
         spots. turn: the pair's turn at each step (deg, clockwise seen from above), times turnSteps on the beat the step lands; back to none by
         the loop's end. The hands are places of the pair, at rest, in the lead's frame (heights are metres off the floor and do not scale, so a
         short and a tall partner meet): joined, his left and her right, out to his left side; back, his right palm on her left shoulder
         blade; arm, her left palm on his right upper arm. el: each hand's elbow pole (chest frame). look: the head's turn to the dancer's own
         left, lean: the follow's lean back (deg). step: the step-in's clock (shares of the clip; the step-out is the step-in played back):
         the hands up into the hold, the first foot to its place, the second foot's step onto the loop's frame 0. place: the lead's facing
         (deg, 0 = N, clockwise; the follow faces the other way) each hold is made to be seen at: there the follow's spot is 10 px across
         and 3 px down the screen from the lead's (whole pixels, which is why the offset has five places), she is the southern of the two
         and draws in front, and the two sprites cover each other least wrongly of the eight facings */
      hold: { offset: [0.11784, 0.32411], place: { normal: 225, mirrored: 135 }, box: { fwd: 0.22, side: 0.20 }, turn: 11, turnSteps: [0, 1, 2, 2, 1, 0], sway: 2,
        joined: [-0.44, 0.18, 1.40], back: [0.19, 0.43, 1.10], arm: [0.25, 0.07, 1.24],
        el: { lead: { L: [-0.35, -0.20, -0.90], R: [0.85, -0.10, -0.50] }, follow: { L: [-0.55, -0.45, -0.70], R: [0.70, -0.25, -0.65] } },
        look: { lead: 14, follow: 22 }, lean: { follow: 4 }, step: { hands: [0.0, 0.55], first: [0.12, 0.42], second: [0.58, 0.96], body: [0.05, 1.0] } } },
    /* the extras */
    extras: {
      clap: { sway: 1, dip: 0, nod: 1.5, at: [0, 0.30, -0.12], palm: 0.03, open: 0.14, rise: 0.03 },
      lean: { lean: 12, hip: 0.03, hipRoll: 3, look: 14, palmL: [-0.18, 0.40], mug: [0.14, 0.44], turn: 6, elL: [-0.3, -0.4, -0.9] },
      stove: { lean: 6, at: [0, 0.36, -0.08], apart: 0.20, palm: 0.03, rub: 0.02, stoveAhead: 0.70 },
      cards: { look: 14, lean: 6, fan: [-0.04, 0.26, -0.14], fanYaw: 0, fanTilt: -20, thumb: [0.03, 0.07], tap: [0.12, 0.50], slide: -0.04 },
    },
    /* places in the room ahead of or beside the figure (not heights) are written for the Fisher's arm, shoulder to palm; a shorter arm
       has them brought in by its ratio (never pushed out), and pins.tavern says where they were for that body */
    reachRef: 0.635,
    /* the ages a clip is not made for, and why (rig 12 builds carry age): the bar's 0.90 m top is at a child's chin */
    notFor: { bar: { ages: ['child'], why: 'the bar top (0.90 m) is at a child\'s chin: a child at the bar needs clips of its own, arms raised' },
      fiddle: { ages: ['child'], why: 'a full-size fiddle (0.60 m) is longer than a child\'s arm (0.48 m): the neck is out of the left hand\'s reach; a child needs a half-size fiddle piece' },
      hold: { ages: ['child'], why: 'the closed hold is set at grown-up heights (the joined hands at 1.40 m, the hand on the back at 1.10 m, above a child\'s shoulder): a child in hold needs clips of its own' } },
  };

  /* ---- the clip table ---- */
  const T0 = TUNABLES.tempo, BEAT_MS = Math.round(60000 / T0.bpm / T0.framesPerBeat), BEAT_FRAMES = T0.beatsPerBar * T0.bars * T0.framesPerBeat, BPL0 = T0.beatsPerBar * T0.bars, BAR_FRAMES = T0.beatsPerBar * T0.framesPerBeat;
  const CLIPS = {
    doorOpenPush:   { frames: 16, ms: 90,  oneShot: true, group: 'door', base: 'stand', props: [], ends: ['idle f0', 'walk f0'] },
    doorOpenPull:   { frames: 18, ms: 90,  oneShot: true, group: 'door', base: 'stand', props: [], ends: ['idle f0', 'walk f0'] },
    drinkSeated:    { frames: 24, ms: 110, oneShot: true, group: 'drink', base: 'seat', props: ['mug_pewter'], ends: ['sitIdle f0', 'sitIdle f0'] },
    drinkStanding:  { frames: 24, ms: 110, oneShot: true, group: 'drink', base: 'stand', props: ['mug_stoneware'], ends: ['idle f0', 'idle f0'], notFor: 'bar' },
    toast:          { frames: 26, ms: 100, oneShot: true, group: 'drink', base: 'seat', props: ['mug_pewter'], ends: ['sitIdle f0', 'sitIdle f0'] },
    barWipe:        { frames: 16, ms: 110, group: 'bar', base: 'stand', props: ['cloth'], notFor: 'bar' },
    barPour:        { frames: 16, ms: 120, group: 'bar', base: 'stand', props: ['jug', 'mug_stoneware'], notFor: 'bar' },
    barPullPint:    { frames: 16, ms: 120, group: 'bar', base: 'stand', props: ['glass_pint_full'], notFor: 'bar' },
    barPolishGlass: { frames: 12, ms: 140, group: 'bar', base: 'stand', props: ['glass_pint', 'cloth'], notFor: 'bar' },
    barServe:       { frames: 16, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['mug_stoneware'], ends: ['idle f0', 'idle f0'], notFor: 'bar' },
    barPickUpCloth: { frames: 10, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['cloth'], ends: ['idle f0', 'barWipe f0'], notFor: 'bar' },
    barPutDownCloth:{ frames: 10, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['cloth'], ends: ['barWipe f0', 'idle f0'], notFor: 'bar' },
    barPickUpJug:   { frames: 14, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['jug', 'mug_stoneware'], ends: ['idle f0', 'barPour f0'], notFor: 'bar' },
    barPutDownJug:  { frames: 14, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['jug', 'mug_stoneware'], ends: ['barPour f0', 'idle f0'], notFor: 'bar' },
    barPickUpGlass: { frames: 12, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['glass_pint_full'], ends: ['idle f0', 'barPullPint f0'], notFor: 'bar' },
    barPutDownGlass:{ frames: 12, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['glass_pint_full'], ends: ['barPullPint f0', 'idle f0'], notFor: 'bar' },
    barPickUpGlassAndCloth:  { frames: 14, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['glass_pint', 'cloth'], ends: ['idle f0', 'barPolishGlass f0'], notFor: 'bar' },
    barPutDownGlassAndCloth: { frames: 14, ms: 100, oneShot: true, group: 'bar', base: 'stand', props: ['glass_pint', 'cloth'], ends: ['barPolishGlass f0', 'idle f0'], notFor: 'bar' },
    playFiddle:     { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'band', base: 'stand', props: ['fiddle', 'bow'], beats: BPL0, notFor: 'fiddle' },
    playWhistle:    { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'band', base: 'stand', props: ['whistle'], beats: BPL0 },
    playAccordion:  { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'band', base: 'seat', props: Object.keys(TUNABLES.props.accordion.open).map((k) => 'accordion_' + k), beats: BPL0 },
    playGuitar:     { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'band', base: 'seat', props: ['guitar'], beats: BPL0 },
    playBodhran:    { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'band', base: 'seat', props: ['bodhran', 'tipper'], beats: BPL0 },
    footTap:        { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'band', base: 'seat', props: [], beats: BPL0 },
    laughSeated:    { frames: 20, ms: 90,  oneShot: true, group: 'talk', base: 'seat', props: [], ends: ['sitIdle f0', 'sitIdle f0'] },
    laughStanding:  { frames: 20, ms: 90,  oneShot: true, group: 'talk', base: 'stand', props: [], ends: ['idle f0', 'idle f0'] },
    talkSeated:     { frames: 16, ms: 140, group: 'talk', base: 'seat', props: [] },
    talkStanding:   { frames: 16, ms: 140, group: 'talk', base: 'stand', props: [] },
    listenNod:      { frames: 16, ms: 140, group: 'talk', base: 'stand', props: [] },
    listenNodSeated:{ frames: 16, ms: 140, group: 'talk', base: 'seat', props: [] },
    danceStep:      { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, dance: 'waltz box step, on the spot' },
    danceLead:      { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, dance: 'waltz balance, side by side, inside hands joined', partner: 'danceFollow' },
    danceFollow:    { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, dance: 'waltz balance, side by side, inside hands joined', partner: 'danceLead' },
    danceHoldLead:  { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, notFor: 'hold', dance: 'waltz in closed hold, face to face, a turning box step', role: 'lead', partner: 'danceHoldFollow' },
    danceHoldFollow:{ frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, notFor: 'hold', dance: 'waltz in closed hold, face to face, a turning box step', role: 'follow', partner: 'danceHoldLead' },
    danceHoldInLead:   { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['idle f0', 'danceHoldLead f0'], notFor: 'hold', dance: 'takes the hold', role: 'lead', partner: 'danceHoldInFollow' },
    danceHoldInFollow: { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['idle f0', 'danceHoldFollow f0'], notFor: 'hold', dance: 'takes the hold', role: 'follow', partner: 'danceHoldInLead' },
    danceHoldOutLead:  { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['danceHoldLead f0', 'idle f0'], notFor: 'hold', dance: 'lets go of the hold', role: 'lead', partner: 'danceHoldOutFollow' },
    danceHoldOutFollow:{ frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['danceHoldFollow f0', 'idle f0'], notFor: 'hold', dance: 'lets go of the hold', role: 'follow', partner: 'danceHoldOutLead' },
    danceHoldLeadMirrored:  { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, notFor: 'hold', dance: 'waltz in closed hold, mirrored (the joined hands out to his right, the follow to his left)', role: 'lead', partner: 'danceHoldFollowMirrored' },
    danceHoldFollowMirrored:{ frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, notFor: 'hold', dance: 'waltz in closed hold, mirrored (the joined hands out to his right, the follow to his left)', role: 'follow', partner: 'danceHoldLeadMirrored' },
    danceHoldInLeadMirrored:   { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['idle f0', 'danceHoldLeadMirrored f0'], notFor: 'hold', dance: 'takes the mirrored hold', role: 'lead', partner: 'danceHoldInFollowMirrored' },
    danceHoldInFollowMirrored: { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['idle f0', 'danceHoldFollowMirrored f0'], notFor: 'hold', dance: 'takes the mirrored hold', role: 'follow', partner: 'danceHoldInLeadMirrored' },
    danceHoldOutLeadMirrored:  { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['danceHoldLeadMirrored f0', 'idle f0'], notFor: 'hold', dance: 'lets go of the mirrored hold', role: 'lead', partner: 'danceHoldOutFollowMirrored' },
    danceHoldOutFollowMirrored:{ frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['danceHoldFollowMirrored f0', 'idle f0'], notFor: 'hold', dance: 'lets go of the mirrored hold', role: 'follow', partner: 'danceHoldOutLeadMirrored' },
    clapAlong:      { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'extras', base: 'stand', props: [], beats: BPL0 },
    clapAlongSeated:{ frames: BEAT_FRAMES, ms: BEAT_MS, group: 'extras', base: 'seat', props: [], beats: BPL0 },
    leanOnBar:      { frames: 16, ms: 160, group: 'extras', base: 'stand', props: ['mug_stoneware'], notFor: 'bar' },
    warmHandsAtStove: { frames: 16, ms: 140, group: 'extras', base: 'stand', props: [] },
    cardsSeated:    { frames: 16, ms: 150, group: 'extras', base: 'seat', props: ['cards_hand'] },
  };
  const CLIP_NAMES = Object.keys(CLIPS);
  /* whether a clip is made for a build (a preset name, a build object, or the rig's built body) */
  const fits = (clip, build) => { const c = CLIPS[clip]; if (!c) throw new Error('characterIsoRig12.tavern.js: no clip ' + clip); if (!c.notFor) return true;
    const B = C.buildOf(build), age = B.b && B.b.age; return TUNABLES.notFor[c.notFor].ages.indexOf(age) < 0; };
  const groups = {}; for (const n of CLIP_NAMES) (groups[CLIPS[n].group] = groups[CLIPS[n].group] || []).push(n);

  // ---- install: the names in the rig's tables now, the poses when the library registers ----
  for (const n of CLIP_NAMES) { if (C.ANIMS[n]) throw new Error('characterIsoRig12.tavern.js: rig 12 already has ' + n);
    const c = CLIPS[n]; C.ANIMS[n] = c.oneShot ? { frames: c.frames, ms: c.ms, oneShot: true } : { frames: c.frames, ms: c.ms }; C.ANIM_MOUNT[n] = 'free'; }
  let L = null, BASE = null;
  const define = C.definePoses;
  C.definePoses = function (fn) {
    return define.call(C, function (lib) {
      const out = fn(lib); L = lib; BASE = out.POSES;
      for (const b of ['idle', 'sitIdle', 'walk']) if (!BASE[b]) throw new Error('characterIsoRig12.tavern.js: the pose library has no ' + b);
      out.POST = out.POST || {};
      for (const n of CLIP_NAMES) {
        if (out.POSES[n] || out.POST[n]) throw new Error('characterIsoRig12.tavern.js: the pose library already has ' + n);
        out.POSES[n] = (u, I, K) => POSE[n](u, I, K); out.POST[n] = (S, P, H) => post(n, S, P, H);
      }
      return out;
    });
  };

  // ---- small maths: row-major 3 x 3 for the props (the rig's own matrices are its business) ----
  const DEG = Math.PI / 180;
  const mat3 = {
    I: () => [1, 0, 0, 0, 1, 0, 0, 0, 1],
    Rz: (a) => { const c = Math.cos(a * DEG), s = Math.sin(a * DEG); return [c, -s, 0, s, c, 0, 0, 0, 1]; },
    Rx: (a) => { const c = Math.cos(a * DEG), s = Math.sin(a * DEG); return [1, 0, 0, 0, c, -s, 0, s, c]; },
    Ry: (a) => { const c = Math.cos(a * DEG), s = Math.sin(a * DEG); return [c, 0, s, 0, 1, 0, -s, 0, c]; },
    mul: (A, B) => { const o = new Array(9); for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) o[3 * i + j] = A[3 * i] * B[j] + A[3 * i + 1] * B[3 + j] + A[3 * i + 2] * B[6 + j]; return o; },
    ap: (R, v) => [R[0] * v[0] + R[1] * v[1] + R[2] * v[2], R[3] * v[0] + R[4] * v[1] + R[5] * v[2], R[6] * v[0] + R[7] * v[1] + R[8] * v[2]],
    /* yaw turns the piece's +y toward the figure's +x (clockwise seen from above), then pitch lifts its +y, then roll turns it about its own +y */
    att: (yaw, pitch, roll) => mat3.mul(mat3.mul(mat3.Rz(-(yaw || 0)), mat3.Rx(pitch || 0)), mat3.Ry(roll || 0)),
    r4: (R) => R.map((x) => +x.toFixed(5)),
  };
  const A3 = mat3.ap, add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const mulv = (a, s) => [a[0] * s, a[1] * s, a[2] * s], len = (a) => Math.hypot(a[0], a[1], a[2]), lerp3 = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
  const lerp = (a, b, t) => a + (b - a) * t, clamp01 = (x) => Math.max(0, Math.min(1, x)), sm = (x) => { x = clamp01(x); return x * x * (3 - 2 * x); };
  const seg = (t, a, b) => sm((t - a) / (b - a)), r4 = (v) => v.map((x) => +x.toFixed(4)), G = (s) => s === 'L' ? -1 : 1;
  const bell = (t, a, b) => (t <= a || t >= b) ? 0 : Math.sin(Math.PI * (t - a) / (b - a));

  // ---- the library's helpers this file needs, as rig 12's poses write them ----
  const cp = (o) => JSON.parse(JSON.stringify(o));
  function copyIntent(I, J) { for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head', 'legs', 'arms', 'face', 'pins']) I[k] = cp(J[k]);
    for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head']) for (const a of ['yaw', 'pitch', 'roll']) if (typeof I[k][a] !== 'number') I[k][a] = 0;
    I.plant = { L: true, R: true }; }
  const base = (K, name, u) => { const J = L.baseIntent(K.D); BASE[name](u || 0, J, K); for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head']) for (const a of ['yaw', 'pitch', 'roll']) if (typeof J[k][a] !== 'number') J[k][a] = 0; return J; };
  /* the trunk as the solver will see it: the elder's stoop is added after the pose, so a reach worked out here adds it too */
  const stooped = (I, K) => { const so = K.stoop || 0; if (!so) return I; const o = {};
    for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head']) o[k] = Object.assign({}, I[k]);
    o.spine.pitch = (o.spine.pitch || 0) + so * 0.5; o.chest.pitch = (o.chest.pitch || 0) + so * 0.5; o.neck.pitch = (o.neck.pitch || 0) - so * 0.6; o.head.pitch = (o.head.pitch || 0) - so * 0.25; return o; };
  const chestW = (I, K) => L.bodyOf(stooped(I, K), K.B).Wc;
  function headW(I, K) { const J = stooped(I, K), sk = K.B.sk, Wc = L.bodyOf(J, K.B).Wc;
    const Wn = L.fk(Wc, { p: sk.rest[sk.ix.neck], R: L.eul(J.neck) }); return L.fk(Wn, { p: sk.rest[sk.ix.head], R: L.eul(J.head) }); }
  const mouthOf = (I, K) => L.fkp(headW(I, K), TUNABLES.mouth);
  const shoulderOf = (I, K, s) => { const sk = K.B.sk; return L.fkp(chestW(I, K), sk.rest[sk.ix['shoulder_' + s]]); };
  const armLen = (K) => K.D.upper + K.D.fore + K.D.palmLen, sc = (K) => Math.min(1, armLen(K) / TUNABLES.reachRef);
  function inReach(I, K, s, w, margin) { const sh = shoulderOf(I, K, s), arm = armLen(K) - (margin == null ? 0.004 : margin), d = sub(w, sh), dl = len(d);
    return dl > arm ? add(sh, mulv(d, arm / dl)) : w.slice(); }
  /* a palm to a figure-frame point w, the elbow's pole el (figure-ish: x out, y, z), kept in reach */
  const reach = (I, K, s, w, el) => { I.arms[s] = { w: inReach(I, K, s, w), el: el || [G(s) * 0.5, -0.9, -0.3] }; I.want = I.want || {}; I.want[s] = w.slice(); };
  /* a palm from where it hangs (the base's chest-frame point) toward w by k */
  const elOf = (A, s) => A.el || [G(s) * 0.12, -1, -0.1];
  /* a palm from the base's arm (J) toward w by k, its elbow pole easing from the base's to el: at k = 0 it is the base's arm exactly */
  const blendTo = (I, K, s, J, w, k, el) => { if (!(k > 0)) { I.arms[s] = cp(J.arms[s]); return; }
    const from = J.arms[s].c ? L.fkp(chestW(I, K), J.arms[s].c) : J.arms[s].w, e0 = elOf(J.arms[s], s);
    reach(I, K, s, lerp3(from, w, clamp01(k)), lerp3(e0, el || e0, clamp01(k))); };
  function footPivot(p, pitch, h, fk) { if (!pitch) return p.slice(); fk = fk || 1; const t = Math.abs(pitch) * DEG, c = Math.cos(t), s = Math.sin(t);
    if (pitch > 0) { const toe = 0.178 * fk; return [p[0], p[1] + toe - toe * c + h * s, p[2] - h + toe * s + h * c]; }
    const heel = 0.083 * fk; return [p[0], p[1] - heel + heel * c - h * s, p[2] - h + heel * s + h * c]; }
  const face = (I, e, b, m) => { I.face = { eyes: e || 'open', brows: b || 'flat', mouth: m || 'flat' }; };
  const tOf = (u, n) => clamp01(u * n / Math.max(1, n - 1));     // one-shot clock: 0 on frame 0, 1 on the last frame
  const seatOf = (K) => { const J = base(K, 'sitIdle', 0); return J.pins.seat; };
  /* the pins every frame writes */
  function pin(I, extra) { I.pins.tavern = Object.assign({ props: [], contact: { L: null, R: null } }, extra || {}); return I.pins.tavern; }
  const propAt = (I, piece, hand, p, R, held) => { const o = { piece, hand: hand || null, held: !!held, p: r4(p), R: mat3.r4(R) }; I.pins.tavern.props.push(o); return o; };
  /* a piece's grip point that puts its anchor a (piece frame) at the world point w under attitude R */
  const gripFor = (w, R, a) => sub(w, A3(R, a));
  const PR = TUNABLES.props;

  // ---- the poses ----
  const POSE = {};

  /* ---------------- 1. the door: reach, the hand to the latch, push (or pull) the leaf open, let go, and take the first step ---------------- */
  /* the walk's frame 0, moved forward by d (as rig 12's walk has it: the left foot just down ahead, the right behind) */
  const walkAt = (K, d) => { const J = base(K, 'walk', 0); J.pelvis.p[1] += d; for (const s of ['L', 'R']) J.legs[s].p[1] += d; return J; };
  function door(u, I, K, kind) {
    const n = CLIPS[kind === 'push' ? 'doorOpenPush' : 'doorOpenPull'].frames, t = tOf(u, n), D = TUNABLES.door[kind], W = TUNABLES.walk, k = K.k;
    const J0 = base(K, 'idle', 0); copyIntent(I, J0);
    const sgnOpen = kind === 'push' ? 1 : -1, rad = D.width - D.latchIn, s = sc(K), hinge = [(D.hinge + rad) * s - rad, D.plane * s, D.latchZ];
    /* the clock: reach, contact, open with the hand on the latch, let go (the leaf keeps swinging), step */
    const at = TUNABLES.door.clock[kind];
    const open = seg(t, at.open[0], at.open[1]), ang = sgnOpen * D.release * open, onLeaf = (a, r) => [hinge[0] + r * Math.cos(a * DEG), hinge[1] + r * Math.sin(a * DEG), D.latchZ], latch = (a) => onLeaf(a, rad);
    /* the hand meets the latch, then rides the leaf as it swings, sliding in toward the hinge by slideIn as the arm runs out */
    const rHand = rad - D.slideIn * open, handAt = (a) => onLeaf(a, rHand);
    /* after the hand lets go the leaf keeps going to openTo, eased, by the last frame */
    const after = seg(t, at.open[1], 1), leaf = t <= at.open[1] ? ang : sgnOpen * lerp(D.release, D.openTo, after);
    /* the body: lean in to reach; on the push, the weight goes forward with the leaf; on the pull, back and to the right */
    const r = seg(t, at.reach[0], at.reach[1]), lean = kind === 'push' ? 6 * r + 6 * open : 6 * r - 4 * open;
    I.spine.pitch += lean * 0.6; I.chest.pitch += lean * 0.4;
    if (kind === 'push') I.pelvis.p[1] += 0.06 * k.l * open; else { I.pelvis.p[1] -= 0.04 * k.l * open; I.pelvis.p[0] += 0.03 * open; I.chest.yaw = (I.chest.yaw || 0) - 8 * open; }
    /* the step, as rig 12's carry walk-start makes it: the right foot stays on its spot in the room (it slides back in the figure frame by the
       figure's travel), the left swings through onto walk f0's place, and the body blends onto walk f0; the game moves the figure by travel_m */
    const v = W.v * k.l, Dst = v * W.beta * W.T, yR1 = Dst / 2 - Dst * (0.5 / W.beta), st = seg(t, at.step[0], at.step[1]);
    const R0 = J0.legs.R, L0 = J0.legs.L, travel = (R0.p[1] - yR1) * st * st, J1 = base(K, 'walk', 0);
    L.blendIntent(I, J1, sm(st));
    const pR = W.toeOff * sm((0.5 / W.beta - 0.6) / 0.4) * seg(st, 0.35, 1);
    I.legs.R = { p: footPivot([R0.p[0], R0.p[1] - travel, K.D.ankle], pR, K.D.ankle, K.D.footK), yaw: lerp(R0.yaw, W.toeOut, sm(st)), pitch: pR };
    const a = sm(clamp01((st - 0.10) / 0.90)), pL = -W.strike * seg(st, 0.55, 1), w = W.width * k.f;
    I.legs.L = { p: footPivot([lerp(L0.p[0], -w, a), lerp(L0.p[1], Dst / 2, a), K.D.ankle + W.lift * k.l * Math.sin(Math.PI * a)], pL, K.D.ankle, K.D.footK), yaw: lerp(L0.yaw, -W.toeOut, a), pitch: pL };
    I.plant = { L: a <= 0 || st >= 1, R: true };
    /* the door is fixed in the room: in the figure frame it comes back by the travel */
    const back = [0, -travel, 0];
    /* the hand: from the hang to the latch, on it while the leaf opens, then back to the walk's swing */
    const hand = kind === 'push' ? 'R' : 'L', L0w = latch(0), Lw = handAt(ang), el = [G(hand) * 0.6, -0.6, -0.4];
    const onLatch = t >= at.reach[1] && t <= at.open[1];
    if (t < at.reach[1]) blendTo(I, K, hand, J0, L0w, seg(t, at.reach[0], at.reach[1]), el);
    else if (onLatch) reach(I, K, hand, add(Lw, back), el);
    else { const b = seg(t, at.back[0], at.back[1]), from = add(onLeaf(sgnOpen * D.release, rad - D.slideIn), back), to = L.fkp(chestW(I, K), J1.arms[hand].c);
      reach(I, K, hand, lerp3(from, to, b), lerp3(el, elOf(J1.arms[hand], hand), b)); }
    /* the other arm goes to the walk's swing with the step */
    const free = hand === 'R' ? 'L' : 'R'; blendTo(I, K, free, J0, L.fkp(chestW(I, K), J1.arms[free].c), sm(st), elOf(J1.arms[free], free));
    face(I, 'open', 'flat', 'flat');
    const P = pin(I, { phase: t < at.reach[1] ? 'reach' : onLatch ? (kind === 'push' ? 'push' : 'pull') : t < at.step[0] ? 'release' : 'step', progress: +t.toFixed(3),
      door: { hinge: r4(hinge), width: D.width, plane: +hinge[1].toFixed(4), latchIn: D.latchIn, latchZ: D.latchZ, swing: kind === 'push' ? 'away' : 'toward', angle_deg: +leaf.toFixed(2),
        latch: r4(latch(leaf)), inContact: onLatch, handFromHinge_m: onLatch ? +rHand.toFixed(4) : null }, travel_m: +travel.toFixed(4), walk_mps: +v.toFixed(3), surface: { door: { plane: +hinge[1].toFixed(4), hinge: +hinge[0].toFixed(4) } } });
    if (onLatch) P.contact[hand] = { on: rHand < rad ? 'leaf' : 'latch', at: r4(add(Lw, back)) };
    I.meta.handoff = { from: 'idle f0', to: 'walk f0 (the figure moved on by travel_m)' };
  }
  POSE.doorOpenPush = (u, I, K) => door(u, I, K, 'push');
  POSE.doorOpenPull = (u, I, K) => door(u, I, K, 'pull');

  /* ---------------- 2. drinking ---------------- */
  /* the mug held by the handle in the right hand, its body toward the figure's centre: upright on the table, tipped toward the mouth to drink */
  const mugR = (tip, yaw) => mat3.mul(mat3.Rx(tip || 0), mat3.att(yaw == null ? -90 : yaw, 0, 0));
  /* where the grip must be for the mug's rim to be at the mouth, tipped by tip */
  const mugToMouth = (I, K, tip, ahead) => { const m = mouthOf(I, K), R = mugR(tip), rim = [0, PR.mug.out, PR.mug.h - PR.mug.gripUp];
    return { p: gripFor(add(m, [0, ahead == null ? 0.035 : ahead, -0.012]), R, rim), R }; };
  function drink(u, I, K, o) {
    const t = tOf(u, CLIPS[o.clip].frames), J0 = base(K, o.base, 0); copyIntent(I, J0);
    const seat = o.base === 'sitIdle' ? J0.pins.seat : null;
    const rest = o.rest(K, seat), restR = mugR(0), at = o.at;
    const reachK = seg(t, at.reach[0], at.reach[1]), up = seg(t, at.up[0], at.up[1]), down = seg(t, at.down[0], at.down[1]), home = seg(t, at.home[0], at.home[1]);
    const sip = bell(t, at.sip[0], at.sip[1]), lift = up * (1 - down);
    /* the body: lean in to the mug, sit back and tip the head to drink */
    const lean = o.lean * (reachK * (1 - up) + down * (1 - home)) - 4 * lift;
    I.spine.pitch += lean * 0.6; I.chest.pitch += lean * 0.4; I.head.pitch -= 9 * sip + 3 * lift; I.neck.pitch -= 3 * sip;
    if (o.toast) { const tz = bell(t, at.toast[0], at.toast[1]); I.chest.yaw += 10 * tz; I.head.yaw += 22 * tz; I.spine.yaw += 6 * tz; }
    /* the mug: on the table, to the mouth (or out toward the neighbour, then to the mouth), tipped as it drinks, back down */
    const tip = 18 * lift + 40 * sip;
    let mp, mR;
    const M = mugToMouth(I, K, tip);
    if (o.toast) { const tz = seg(t, at.toast[0], at.toast[0] + 0.12) * (1 - seg(t, at.toast[1] - 0.12, at.toast[1])), clink = bell(t, at.clink[0], at.clink[1]);
      const out = add(o.toastAt(I, K), [0.03 * clink, 0.05 * clink, -0.02 * clink]), toMouth = lerp3(M.p, out, tz);
      mp = lerp3(rest, toMouth, lift); mR = mugR(lerp(tip, 6, tz)); }
    else { mp = lerp3(rest, M.p, lift); mR = mugR(tip); }
    const held = t >= at.reach[1] - 1e-9 && t <= at.home[0] + 1e-9;
    /* the elbow pole eases from out-and-back (at the table) to out-and-down (at the mouth), so the elbow never flips across the arm */
    const elT = [0.55, -0.85, -0.35], el = lerp3(elT, [0.75, 0.15, -0.65], lift);
    if (!held) { const k = t < at.reach[1] ? reachK : 1 - home; blendTo(I, K, 'R', J0, rest, k, elT); }
    else reach(I, K, 'R', mp, el);
    if (o.palmL) { const pl = o.palmL(K, seat), kl = seg(t, 0, 0.18) * (1 - seg(t, 0.84, 1)); blendTo(I, K, 'L', J0, pl, kl, [-0.5, -0.9, -0.3]); }
    if (sip > 0.3) face(I, 'half', 'flat', 'flat'); else if (o.toast && bell(t, at.toast[0], at.toast[1]) > 0.4) face(I, 'open', 'up', 'smile'); else face(I, 'open', 'flat', 'flat');
    const P = pin(I, { phase: t < at.reach[1] ? 'reach' : t < at.up[1] ? 'lift' : sip > 0 ? 'sip' : t < at.home[0] ? 'lower' : 'release', progress: +t.toFixed(3), surface: o.surface(K, seat) });
    propAt(I, o.piece, held ? 'R' : null, held ? mp : rest, held ? mR : restR, held);
    if (held) P.contact.R = { on: 'mug', at: r4(mp) };
    if (o.palmL && seg(t, 0, 0.18) * (1 - seg(t, 0.84, 1)) >= 0.999) P.contact.L = { on: 'bar', at: r4(o.palmL(K, seat)) };
    I.meta.handoff = { from: o.ends[0], to: o.ends[1] };
  }
  const seatMug = (K, seat) => { const m = TUNABLES.seatTable.mug, s = sc(K); return [m[0] * s, seat.at[1] + m[1] * s, TUNABLES.room.tableZ + PR.mug.gripUp]; };
  const seatSurface = (K, seat) => ({ seat: { z: seat.seatZ, at: seat.at }, table: { z: TUNABLES.room.tableZ, mugAt: r4(seatMug(K, seat)) } });
  POSE.drinkSeated = (u, I, K) => drink(u, I, K, { clip: 'drinkSeated', base: 'sitIdle', piece: 'mug_pewter', lean: TUNABLES.seatTable.lean, rest: seatMug, surface: seatSurface,
    at: { reach: [0.0, 0.20], up: [0.20, 0.44], sip: [0.40, 0.64], down: [0.60, 0.80], home: [0.80, 1.0] }, ends: CLIPS.drinkSeated.ends });
  POSE.toast = (u, I, K) => drink(u, I, K, { clip: 'toast', base: 'sitIdle', piece: 'mug_pewter', lean: TUNABLES.seatTable.lean, rest: seatMug, surface: seatSurface, toast: true,
    toastAt: (I, K) => { const o = TUNABLES.seatTable.toast, d = o.dir, l = len(d); return add(shoulderOf(I, K, 'R'), mulv(d, armLen(K) * o.reach / l)); },
    at: { reach: [0.0, 0.16], up: [0.16, 0.34], toast: [0.18, 0.58], clink: [0.36, 0.46], sip: [0.58, 0.74], down: [0.72, 0.86], home: [0.86, 1.0] }, ends: CLIPS.toast.ends });
  const barMug = (K) => { const B2 = TUNABLES.barSide; return [B2.mug[0], B2.mug[1], TUNABLES.room.counterZ + PR.mug.gripUp]; };
  POSE.drinkStanding = (u, I, K) => drink(u, I, K, { clip: 'drinkStanding', base: 'idle', piece: 'mug_stoneware', lean: TUNABLES.barSide.lean, rest: barMug,
    palmL: () => { const B2 = TUNABLES.barSide; return [B2.palmL[0], B2.palmL[1], TUNABLES.room.counterZ + 0.012]; },
    surface: () => ({ bar: { z: TUNABLES.room.counterZ, edge: TUNABLES.barSide.edge, depth: TUNABLES.room.counterDepth, mugAt: r4(barMug()) } }),
    at: { reach: [0.0, 0.20], up: [0.20, 0.44], sip: [0.40, 0.64], down: [0.60, 0.80], home: [0.80, 1.0] }, ends: CLIPS.drinkStanding.ends });

  /* ---------------- 3. the keeper behind the bar ---------------- */
  const KP = TUNABLES.keeper, barZ = TUNABLES.room.counterZ;
  const keeperSurface = () => ({ bar: { z: barZ, edge: KP.edge, depth: TUNABLES.room.counterDepth, side: 'keeper' } });
  /* the keeper's stance at the bar: the idle's feet, leaning in a little, the left palm on the counter's edge */
  function keeperBase(I, K, u, lean) { copyIntent(I, base(K, 'idle', 0)); I.spine.pitch += (lean || 8) * 0.6; I.chest.pitch += (lean || 8) * 0.4;
    I.chest.pitch -= 0.8 * Math.sin(2 * Math.PI * u); I.pelvis.p[2] += 0.002 * Math.sin(2 * Math.PI * u); }
  const palmOnBar = (x, y) => [x, y, barZ + 0.012];
  POSE.barWipe = (u, I, K) => { keeperBase(I, K, u, 10);
    const W = KP.wipe, x = lerp(W[0], W[1], 0.5 - 0.5 * Math.cos(2 * Math.PI * u)), y = W[2] + 0.04 * Math.sin(2 * Math.PI * u), under = [x, y, barZ];
    const R = mat3.att(-8 * Math.sin(2 * Math.PI * u), 0, 0), grip = add(under, [0, 0, PR.cloth.t]);
    reach(I, K, 'R', add(grip, [0, 0, 0.012]), [0.6, -0.7, -0.3]); reach(I, K, 'L', palmOnBar(KP.palmL[0], KP.palmL[1]), [-0.6, -0.7, -0.3]);
    I.chest.yaw += 6 * (0.5 - 0.5 * Math.cos(2 * Math.PI * u)) - 3; I.head.yaw += 4 * Math.sin(2 * Math.PI * u); I.head.pitch += 8;
    const P = pin(I, { phase: 'wipe', progress: +u.toFixed(3), surface: keeperSurface() }); propAt(I, 'cloth', 'R', grip, R, true);
    P.contact.R = { on: 'cloth on bar', at: r4(under) }; P.contact.L = { on: 'bar', at: r4(palmOnBar(KP.palmL[0], KP.palmL[1])) }; };
  POSE.barPour = (u, I, K) => { keeperBase(I, K, u, 6);
    const PO = KP.pour, mug = [PO.mug[0], PO.mug[1], barZ + PR.mug.gripUp], tilt = PO.tilt * bell(u, 0.12, 0.88) / 1, tip = Math.min(PO.tilt, tilt * 1.2);
    /* the jug held by its handle in the right hand, its body toward his left; tipped about its own forward axis so the spout comes down over the mug */
    const R = mat3.mul(mat3.Ry(-tip), mat3.att(-90, 0, 0)), jugGrip = lerp3(PO.jugAt, add(PO.jugAt, [0.02, 0, -0.03]), bell(u, 0.12, 0.88));
    reach(I, K, 'R', jugGrip, [0.6, -0.6, -0.5]);
    /* the left hand steadies the mug on the bar by its handle */
    const mugR0 = mat3.att(90, 0, 0), mugGrip = [PO.mug[0] - PR.mug.out, PO.mug[1], barZ + PR.mug.gripUp];
    reach(I, K, 'L', mugGrip, [-0.6, -0.7, -0.3]); I.head.pitch += 10; I.head.yaw -= 6;
    const P = pin(I, { phase: tilt > 1 ? 'pour' : 'hold', progress: +u.toFixed(3), surface: keeperSurface() });
    propAt(I, 'jug', 'R', jugGrip, R, true); propAt(I, 'mug_stoneware', 'L', mugGrip, mugR0, true);
    P.contact.L = { on: 'mug on bar', at: r4(mugGrip) }; P.contact.R = { on: 'jug', at: r4(jugGrip) }; };
  POSE.barPullPint = (u, I, K) => { keeperBase(I, K, u, 6);
    const TP = KP.tap, pull = TP.pull * (0.5 - 0.5 * Math.cos(2 * Math.PI * frac2(u))), a = pull * DEG;
    /* the beer engine's handle pivots on the bar top and comes toward him; his palm on its knob */
    const knob = [TP.base[0], TP.base[1] - TP.len * Math.sin(a), barZ + TP.len * Math.cos(a)];
    reach(I, K, 'R', add(knob, [0, -0.01, 0.0]), [0.6, -0.7, -0.4]);
    const g = KP.glassUnderTap, gR = mat3.mul(mat3.Rx(-28), mat3.att(90, 0, 0)), gp = gripFor(g, gR, [0, PR.pint.out, 0]);
    reach(I, K, 'L', gp, [-0.6, -0.7, -0.4]); I.head.pitch += 12; I.head.yaw += 4;
    const P = pin(I, { phase: 'pull', progress: +u.toFixed(3), surface: keeperSurface(), tap: { base: r4([TP.base[0], TP.base[1], barZ]), len: TP.len, angle_deg: +pull.toFixed(2), knob: r4(knob) } });
    propAt(I, 'glass_pint_full', 'L', gp, gR, true); P.contact.R = { on: 'tap handle', at: r4(knob) }; };
  const frac2 = (u) => (u * 2) % 1;     // two pulls a loop
  POSE.barPolishGlass = (u, I, K) => { keeperBase(I, K, u, 3);
    const c = KP.polish, ang = 2 * Math.PI * u, gR = mat3.mul(mat3.att(90 + 20 * Math.sin(ang), 0, 0), mat3.I()), gp = gripFor(c, gR, [0, PR.pint.out, 0]);
    reach(I, K, 'L', gp, [-0.7, -0.6, -0.3]);
    const rim = add(c, [0.012 * Math.cos(ang * 2), 0.012 * Math.sin(ang * 2), PR.pint.h - PR.pint.gripUp - 0.03]);
    reach(I, K, 'R', add(rim, [0.0, 0.0, 0.02]), [0.6, -0.7, -0.3]);
    I.head.pitch += 16; I.neck.pitch += 4;
    const P = pin(I, { phase: 'polish', progress: +u.toFixed(3), surface: keeperSurface() });
    propAt(I, 'glass_pint', 'L', gp, gR, true); propAt(I, 'cloth', 'R', add(rim, [0, 0, 0.02]), mat3.att(0, 90, 0), true);
    P.contact.R = { on: 'cloth in glass', at: r4(rim) }; };
  POSE.barServe = (u, I, K) => { const t = tOf(u, CLIPS.barServe.frames), J0 = base(K, 'idle', 0); copyIntent(I, J0);
    const S2 = KP.serve, set = [S2.set[0], S2.set[1], barZ + PR.mug.gripUp], far = add(set, [0, S2.slide, 0]);
    const lift = seg(t, 0.0, 0.30), slide = seg(t, 0.34, 0.66), home = seg(t, 0.72, 1.0), lean = KP.serve.lean * seg(t, 0.1, 0.4) * (1 - home);
    I.spine.pitch += lean * 0.6; I.chest.pitch += lean * 0.4; I.head.pitch += 6 * seg(t, 0.0, 0.3) * (1 - home);
    const hang = L.fkp(chestW(I, K), J0.arms.R.c), held = t <= 0.70;
    const R = mat3.att(-90, 0, 0), mp = t < 0.32 ? lerp3(add(hang, [0, 0, 0]), set, lift) : lerp3(set, far, slide);
    if (t < 0.32) blendTo(I, K, 'R', J0, set, lift, [0.6, -0.8, -0.3]); else if (held) reach(I, K, 'R', mp, [0.6, -0.8, -0.3]); else blendTo(I, K, 'R', J0, far, 1 - home, [0.6, -0.8, -0.3]);
    const P = pin(I, { phase: t < 0.32 ? 'set' : t < 0.70 ? 'slide' : 'release', progress: +t.toFixed(3), surface: keeperSurface() });
    propAt(I, 'mug_stoneware', held ? 'R' : null, held ? mp : far, R, held); if (held && t >= 0.30) P.contact.R = { on: 'mug on bar', at: r4(mp) };
    I.meta.handoff = { from: 'idle f0', to: 'idle f0' }; };

  /* ---------------- 3b. into and out of the bar loops: a piece off the counter into the hand, and back ----------------
     A pick-up starts on idle f0 with its pieces standing on the counter (KP.rest) and ends exactly on the loop's frame 0, the pieces in hand
     where the loop holds them. The hand that takes a piece reaches to it, grips, and carries it (lifted clear of the counter) to the loop's
     place, turning it to the loop's attitude; the other hand goes to its own place in the loop (the counter's edge, the tap's handle, the mug
     it steadies). The body leans into the loop's stance. A put-down is the same clip played backward: from the loop's frame 0, the pieces
     set down on the counter, to idle f0. */
  const loopAt = (K, name) => { const J = L.baseIntent(K.D); POSE[name](0, J, K); return J; };
  const trn = (M) => [M[0], M[3], M[6], M[1], M[4], M[7], M[2], M[5], M[8]];
  const axisR = (a, th) => { const c = Math.cos(th), s = Math.sin(th), t = 1 - c, x = a[0], y = a[1], z = a[2];
    return [t * x * x + c, t * x * y - s * z, t * x * z + s * y, t * x * y + s * z, t * y * y + c, t * y * z - s * x, t * x * z - s * y, t * y * z + s * x, t * z * z + c]; };
  /* the attitude a share a of the way from R0 to R1, about the one axis that turns R0 onto R1 */
  function slerpR(R0, R1, a) { if (a <= 0) return R0.slice(); if (a >= 1) return R1.slice();
    const D = mat3.mul(R1, trn(R0)), th = Math.acos(Math.max(-1, Math.min(1, (D[0] + D[4] + D[8] - 1) / 2))), s2 = 2 * Math.sin(th);
    if (th < 1e-9 || Math.abs(s2) < 1e-9) return a < 0.5 ? R0.slice() : R1.slice();
    return mat3.mul(axisR([(D[7] - D[5]) / s2, (D[2] - D[6]) / s2, (D[3] - D[1]) / s2], th * a), R0); }
  const upOf = { cloth: PR.cloth.t, jug: PR.jug.gripUp, glass_pint: PR.pint.gripUp, glass_pint_full: PR.pint.gripUp };
  function pickUp(u, I, K, o, back) {
    const TK = KP.take; let t = tOf(u, CLIPS[o.clip].frames); if (back) t = 1 - t;
    const J0 = base(K, 'idle', 0), J1 = loopAt(K, o.loop), T1 = J1.pins.tavern, takes = {};
    for (const v of o.take) { const r = KP.rest[v]; takes[v] = { p: [r[0], r[1], barZ + upOf[v]], R: mat3.att(KP.restAtt[v][0], KP.restAtt[v][1], KP.restAtt[v][2]) }; }
    const phase = t < TK.reach[1] ? (back ? 'release' : 'reach') : t < TK.carry[0] ? (back ? 'let go' : 'grip') : (back ? 'set down' : 'lift');
    const surface = keeperSurface(); surface.bar.rests = {}; for (const v of o.take) surface.bar.rests[v] = r4(takes[v].p);
    const extra = { phase, progress: +(back ? 1 - t : t).toFixed(3), surface }; if (T1.tap) extra.tap = cp(T1.tap);
    I.meta.handoff = back ? { from: o.loop + ' f0', to: 'idle f0' } : { from: 'idle f0', to: o.loop + ' f0' };
    /* the loop's frame 0, exactly */
    if (t >= 1) { copyIntent(I, J1); I.want = cp(J1.want || {}); const P = pin(I, extra); P.props = cp(T1.props); P.contact = cp(T1.contact); return; }
    copyIntent(I, J0); L.blendIntent(I, J1, seg(t, TK.body[0], TK.body[1])); I.want = {};
    const P = pin(I, extra), handOf = {};
    for (const j of T1.props) if (takes[j.piece]) handOf[j.hand] = j;
    for (const s of ['L', 'R']) {
      const j = handOf[s];
      if (j) { const tk = takes[j.piece], off = sub(J1.want[s], j.p), restH = add(tk.p, off), held = t >= TK.reach[1];
        if (!held) blendTo(I, K, s, J0, restH, seg(t, TK.reach[0], TK.reach[1]), J1.arms[s].el);
        else { const c = seg(t, TK.carry[0], TK.carry[1]), h = add(lerp3(restH, J1.want[s], c), [0, 0, TK.lift[j.piece] * Math.sin(Math.PI * c)]);
          reach(I, K, s, h, J1.arms[s].el); tk.now = { hand: s, p: sub(h, off), R: slerpR(tk.R, j.R, c) }; P.contact[s] = { on: j.piece, at: r4(h) }; } }
      else { const k = seg(t, TK.other[0], TK.other[1]); blendTo(I, K, s, J0, J1.want[s], k, J1.arms[s].el);
        if (k >= 1 && T1.contact[s]) P.contact[s] = cp(T1.contact[s]);
        for (const q of T1.props) if (q.hand === s && !takes[q.piece]) q.now = k >= 1 ? { hand: s, p: q.p, R: q.R } : { hand: null, p: q.p, R: q.R }; } }
    /* the pieces, in the loop's order: a taken piece on the counter until gripped, then in the hand; a piece the loop's other hand holds where it stands until that hand arrives */
    for (const q of T1.props) { const tk = takes[q.piece], now = tk ? (tk.now || { hand: null, p: tk.p, R: tk.R }) : q.now; propAt(I, q.piece, now.hand, now.p, now.R, !!now.hand); }
  }
  POSE.barPickUpCloth = (u, I, K) => pickUp(u, I, K, { clip: 'barPickUpCloth', loop: 'barWipe', take: ['cloth'] });
  POSE.barPutDownCloth = (u, I, K) => pickUp(u, I, K, { clip: 'barPutDownCloth', loop: 'barWipe', take: ['cloth'] }, true);
  POSE.barPickUpJug = (u, I, K) => pickUp(u, I, K, { clip: 'barPickUpJug', loop: 'barPour', take: ['jug'] });
  POSE.barPutDownJug = (u, I, K) => pickUp(u, I, K, { clip: 'barPutDownJug', loop: 'barPour', take: ['jug'] }, true);
  POSE.barPickUpGlass = (u, I, K) => pickUp(u, I, K, { clip: 'barPickUpGlass', loop: 'barPullPint', take: ['glass_pint_full'] });
  POSE.barPutDownGlass = (u, I, K) => pickUp(u, I, K, { clip: 'barPutDownGlass', loop: 'barPullPint', take: ['glass_pint_full'] }, true);
  POSE.barPickUpGlassAndCloth = (u, I, K) => pickUp(u, I, K, { clip: 'barPickUpGlassAndCloth', loop: 'barPolishGlass', take: ['glass_pint', 'cloth'] });
  POSE.barPutDownGlassAndCloth = (u, I, K) => pickUp(u, I, K, { clip: 'barPutDownGlassAndCloth', loop: 'barPolishGlass', take: ['glass_pint', 'cloth'] }, true);

  /* ---------------- 4. the band: the slow waltz (TUNABLES.tempo), two bars a loop, four frames a beat ---------------- */
  const TPO = TUNABLES.tempo, BPL = TPO.beatsPerBar * TPO.bars, BD = TUNABLES.band;
  const beatOf = (u) => { const x = u * BPL + 1e-9, b = Math.floor(x) % BPL; return { b, ph: Math.max(0, x - Math.floor(x) - 1e-9), inBar: b % TPO.beatsPerBar }; };
  const beatPin = (u) => { const q = beatOf(u); return { bpm: TPO.bpm, meter: TPO.meter, beatsPerLoop: BPL, framesPerBeat: TPO.framesPerBeat, beat: q.b, phase: +q.ph.toFixed(3), downbeat: q.inBar === 0 && q.ph < 0.01 }; };
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], nrm = (a) => mulv(a, 1 / len(a));
  /* a piece's attitude from where its +y points and roughly where its +z points (row-major, columns x, y, z) */
  const frameR = (y, zHint) => { const Y = nrm(y), X = nrm(cross(Y, zHint)), Z = cross(X, Y); return [X[0], Y[0], Z[0], X[1], Y[1], Z[1], X[2], Y[2], Z[2]]; };
  const colOf = (R, i) => [R[i], R[3 + i], R[6 + i]];
  const at3 = (R, p, a) => add(p, A3(R, a));
  /* the body keeps time: a sway once a bar (the weight from foot to foot), and a dip at each bar's downbeat */
  function keepTime(I, K, u, o) { const x = u * TPO.bars, sw = Math.sin(2 * Math.PI * x), dip = 0.5 + 0.5 * Math.cos(2 * Math.PI * x);
    I.pelvis.p[0] += (o.sway || 0) * 0.01 * sw; I.spine.roll += (o.sway || 0) * sw; I.chest.roll += (o.sway || 0) * 0.5 * sw; I.head.roll -= (o.sway || 0) * 0.6 * sw;
    I.pelvis.p[2] -= (o.dip || 0) * K.k.l * dip; I.head.pitch += (o.nod || 0) * dip; }
  const seated = (K) => { const J = base(K, 'sitIdle', 0); return J; };
  /* a seated place, from the seat point: x right, y ahead, z up off the seat, scaled to the arm */
  const offSeat = (K, seat, v) => { const s = sc(K); return [v[0] * s, seat.at[1] + v[1] * s, seat.seatZ + v[2] * s]; };
  /* the seated foot tap: the toe comes up off the floor between beats and down on the beat (the heel stays) */
  function footTapOn(I, K, u, s, toe) { const q = beatOf(u), pR = -toe * Math.sin(Math.PI * q.ph), F = I.legs[s];
    I.legs[s] = Object.assign({}, F, { p: footPivot(F.p, pR, K.D.ankle, K.D.footK), pitch: pR }); I.plant[s] = pR === 0; return pR; }

  POSE.playFiddle = (u, I, K) => { copyIntent(I, base(K, 'idle', 0)); const F = BD.fiddle, q = beatOf(u);
    keepTime(I, K, u, F);
    I.head.yaw += F.head[0]; I.head.pitch += F.head[1]; I.head.roll += F.head[2]; I.neck.pitch += F.head[1] * 0.4; I.chest.yaw += F.chestYaw;
    /* the chin rest under the jaw's left side; the fiddle out along dir to the left hand on the neck */
    const jaw = L.fkp(headW(I, K), F.jaw), R = frameR(F.dir, F.up), p = gripFor(jaw, R, [0, PR.fiddle.chin, PR.fiddle.top]);
    reach(I, K, 'L', p, F.elL);
    /* the bow across the strings at the bridge, square to them: down-bow on the even beats, up-bow on the odd, the hand at the frog */
    const B = at3(R, p, [0, PR.fiddle.bridge - F.contactIn, PR.fiddle.top + 0.012]), X = colOf(R, 0), Z = colOf(R, 2);
    const sd = q.b % 2 === 0 ? sm(q.ph) : 1 - sm(q.ph), s = lerp(F.bow[0], F.bow[1], sd), frog = sub(B, mulv(X, s)), bR = frameR(X, Z);
    reach(I, K, 'R', frog, F.elR);
    face(I, q.inBar === 0 && q.ph < 0.3 ? 'half' : 'open', 'flat', 'flat');
    const P = pin(I, { phase: q.b % 2 === 0 ? 'down-bow' : 'up-bow', progress: +u.toFixed(3), beat: beatPin(u) });
    propAt(I, 'fiddle', 'L', p, R, true); propAt(I, 'bow', 'R', frog, bR, true);
    P.contact.L = { on: 'fiddle neck', at: r4(p) }; P.contact.R = { on: 'bow frog', at: r4(frog), bowOnString: r4(B) }; P.chin = r4(jaw); };

  POSE.playWhistle = (u, I, K) => { copyIntent(I, base(K, 'idle', 0)); const W = BD.whistle, q = beatOf(u), x = u * TPO.bars;
    keepTime(I, K, u, W); I.head.pitch += W.headPitch;
    /* the whistle down and out from the lips; its foot lifts a little with each bar */
    const a = (W.angle + W.lift * Math.sin(2 * Math.PI * x)) * DEG, d = [0, Math.cos(a), -Math.sin(a)], R = frameR(d, [1, 0, 0]);
    const m = add(mouthOf(I, K), [0, W.lips, 0]), p = gripFor(m, R, [0, PR.whistle.mouth, 0]), gL = at3(R, p, [0, PR.whistle.gripL, 0]);
    /* both hands on the pipe (the fingers are not drawn at this size: the whistle's foot lifting with the bar carries the playing) */
    reach(I, K, 'R', p, W.elR); reach(I, K, 'L', gL, W.elL);
    face(I, 'half', 'flat', 'flat');
    const P = pin(I, { phase: 'play', progress: +u.toFixed(3), beat: beatPin(u) });
    propAt(I, 'whistle', 'R', p, R, true);
    P.contact.R = { on: 'whistle', at: r4(p) }; P.contact.L = { on: 'whistle', at: r4(gL) }; P.mouthpiece = r4(m); };

  /* the accordion on the lap: the bellows open through the first bar and close through the second; the opening is one of the
     piece's five states each frame, and the left hand is on the bass end of the state drawn */
  const ACC = Object.keys(PR.accordion.open).sort((a, b) => PR.accordion.open[a] - PR.accordion.open[b]);
  POSE.playAccordion = (u, I, K) => { copyIntent(I, seated(K)); const A = BD.accordion, seat = I.pins.seat, q = beatOf(u), x = u * TPO.bars;
    keepTime(I, K, u, A); I.head.pitch += A.headPitch; I.head.roll += A.headRoll;
    const o = x < 1 ? sm(x) : 1 - sm(x - 1), want = lerp(A.open[0], A.open[1], o);
    let st = ACC[0]; for (const k of ACC) if (Math.abs(PR.accordion.open[k] - want) < Math.abs(PR.accordion.open[st] - want)) st = k;
    const w = PR.accordion.open[st], e = PR.accordion.endW, R = mat3.att(A.yaw, 0, A.roll), p = offSeat(K, seat, A.at);
    const gL = at3(R, p, [-(2 * e + w), 0, 0]), key = q.ph < 0.5 ? 0.5 + 0.5 * Math.cos(2 * Math.PI * q.ph) : 0, keyZ = A.keys * ((q.b % 3) - 1);
    const gR = at3(R, p, [A.palmR[0], A.palmR[1] - 0.006 * key, A.palmR[2] + keyZ]);
    reach(I, K, 'R', gR, A.elR); reach(I, K, 'L', gL, A.elL);
    footTapOn(I, K, u, 'R', A.toe);
    face(I, 'open', 'flat', q.inBar === 0 ? 'smile' : 'flat');
    const P = pin(I, { phase: x < 1 ? 'draw' : 'press', progress: +u.toFixed(3), beat: beatPin(u), bellows: { state: st, open_m: w }, surface: { seat: { z: seat.seatZ, at: seat.at } } });
    propAt(I, 'accordion_' + st, null, p, R, false).on = 'lap';
    P.contact.R = { on: 'treble keys', at: r4(gR) }; P.contact.L = { on: 'bass strap', at: r4(gL) }; };

  POSE.playGuitar = (u, I, K) => { copyIntent(I, seated(K)); const Gt = BD.guitar, seat = I.pins.seat, q = beatOf(u);
    keepTime(I, K, u, Gt); I.head.pitch += Gt.headPitch; I.head.yaw += Gt.headYaw;
    const R = frameR(Gt.neck, Gt.face), p = offSeat(K, seat, Gt.at), gL = at3(R, p, [0, PR.guitar.fret, PR.guitar.top - 0.02]);
    /* boom (the bass string, a short stroke) on each bar's first beat, chuck (a full strum down) on the second and third; the hand comes
       back up off the strings in the second half of the beat */
    const X = colOf(R, 0), Z = colOf(R, 2), span = q.inBar === 0 ? Gt.strum * 0.4 : Gt.strum, down = sm(Math.min(1, q.ph * 2)), up = q.ph < 0.5 ? 0 : sm((q.ph - 0.5) * 2);
    const across = span * (0.5 - down) + span * up, off = q.ph < 0.5 ? 0 : Gt.clear * Math.sin(Math.PI * (q.ph - 0.5) * 2);
    const hR = add(add(p, mulv(X, across + (q.inBar === 0 ? span * 0.3 : 0))), mulv(Z, PR.guitar.top + off));
    reach(I, K, 'R', hR, Gt.elR); reach(I, K, 'L', gL, Gt.elL);
    footTapOn(I, K, u, 'R', Gt.toe);
    face(I, 'open', 'flat', 'flat');
    const P = pin(I, { phase: q.inBar === 0 ? 'bass' : 'strum', progress: +u.toFixed(3), beat: beatPin(u), surface: { seat: { z: seat.seatZ, at: seat.at } } });
    propAt(I, 'guitar', null, p, R, false).on = 'lap';
    P.contact.L = { on: 'guitar neck', at: r4(gL) }; if (q.ph < 0.5) P.contact.R = { on: 'strings', at: r4(hR) }; };

  POSE.playBodhran = (u, I, K) => { copyIntent(I, seated(K)); const Bd = BD.bodhran, seat = I.pins.seat, q = beatOf(u);
    keepTime(I, K, u, Bd); I.head.pitch += Bd.headPitch;
    /* the drum upright on the left thigh, the skin turned toward the right hand; the left hand behind the skin */
    const R = frameR(Bd.skin, [0, 0, 1]), p = offSeat(K, seat, Bd.at), N = colOf(R, 1), Xd = colOf(R, 0), Zd = colOf(R, 2);
    const hit = at3(R, p, [Bd.hit[0], PR.bodhran.skin, Bd.hit[1]]);
    /* the tipper: its head on the skin on each beat (a down-stroke), lifted off and back in the beat; the hand holds it at the middle */
    const away = Math.sin(Math.PI * q.ph), aw = q.inBar === 0 ? 1 : 0.7, tip = nrm(add(mulv(N, -1), mulv(Zd, -Bd.slope))), head = add(hit, add(mulv(N, Bd.back * away * aw), mulv(Zd, Bd.rise * away * aw)));
    const grip = sub(head, mulv(tip, PR.tipper.len / 2)), tR = frameR(tip, Xd);
    reach(I, K, 'R', grip, Bd.elR); reach(I, K, 'L', p, Bd.elL);
    footTapOn(I, K, u, 'R', Bd.toe);
    face(I, 'open', 'flat', 'flat');
    const P = pin(I, { phase: q.ph < 0.01 ? 'strike' : 'lift', progress: +u.toFixed(3), beat: beatPin(u), surface: { seat: { z: seat.seatZ, at: seat.at } } });
    propAt(I, 'bodhran', 'L', p, R, true); propAt(I, 'tipper', 'R', grip, tR, true);
    P.contact.L = { on: 'bodhran frame', at: r4(p) }; if (q.ph < 0.01) P.contact.R = { on: 'skin (tipper)', at: r4(hit) }; };

  POSE.footTap = (u, I, K) => { copyIntent(I, seated(K)); const q = beatOf(u), seat = I.pins.seat;
    keepTime(I, K, u, BD.listen); footTapOn(I, K, u, 'R', BD.listen.toe); face(I, 'open', 'flat', q.inBar === 0 ? 'smile' : 'flat');
    pin(I, { phase: q.ph < 0.01 ? 'tap' : 'lift', progress: +u.toFixed(3), beat: beatPin(u), surface: { seat: { z: seat.seatZ, at: seat.at } } }); };

  /* ---------------- 5. talk, laugh and listen ---------------- */
  const SO = TUNABLES.social;
  /* a palm out in front at chest height for the talker's gesture: from the chest, scaled to the arm */
  const chestPt = (I, K, v) => L.fkp(chestW(I, K), mulv(v, sc(K)));
  function laugh(u, I, K, seatedLaugh) { const n = CLIPS[seatedLaugh ? 'laughSeated' : 'laughStanding'].frames, t = tOf(u, n), Lg = SO.laugh;
    const J0 = seatedLaugh ? seated(K) : base(K, 'idle', 0); copyIntent(I, J0);
    const up = seg(t, 0, 0.25) * (1 - seg(t, 0.72, 1)), shake = Math.sin(2 * Math.PI * Lg.shakes * seg(t, 0.2, 0.75)) * up;
    const back = seatedLaugh ? Lg.back : Lg.back * (1 - seg(t, 0.35, 0.6)) - Lg.fold * seg(t, 0.35, 0.6) * (1 - seg(t, 0.72, 1));
    I.chest.pitch -= back * up + Lg.shake * shake; I.spine.pitch -= back * 0.4 * up; I.head.pitch -= (Lg.head * up + Lg.shake * 0.6 * shake);
    /* the slap: the right hand up off its rest and down onto the thigh (seated) or the side of the thigh (standing) at the peak */
    const sl = seg(t, Lg.slap[0], Lg.slap[1]) * (1 - seg(t, Lg.slap[1], Lg.slap[1] + 0.15)), rest = J0.arms.R.c ? L.fkp(chestW(I, K), J0.arms.R.c) : J0.arms.R.w;
    const hit = add(rest, seatedLaugh ? [0, 0.02, 0] : [0.01, 0.03, 0.04]), raise = Math.sin(Math.PI * sl) * Lg.raise;
    const slapK = seg(t, 0.25, Lg.slap[0]) * (1 - seg(t, Lg.slap[1] + 0.05, 0.9));
    blendTo(I, K, 'R', J0, add(hit, [0, 0, raise]), slapK, seatedLaugh ? [0.5, -0.9, -0.3] : elOf(J0.arms.R, 'R'));
    if (!seatedLaugh) blendTo(I, K, 'L', J0, chestPt(I, K, Lg.belly), seg(t, 0.15, 0.4) * (1 - seg(t, 0.75, 1)), [-0.6, -0.8, -0.3]);
    const peak = up > 0.5;
    face(I, peak ? (shake > 0 ? 'shut' : 'half') : 'open', peak ? 'up' : 'flat', peak ? 'open' : up > 0.1 ? 'smile' : 'flat');
    const P = pin(I, { phase: t < 0.25 ? 'build' : t < 0.72 ? 'laugh' : 'settle', progress: +t.toFixed(3) });
    if (slapK >= 0.999 && Math.abs(raise) < 1e-6 && sl > 0.5) P.contact.R = { on: 'thigh', at: r4(hit) };
    I.meta.handoff = { from: seatedLaugh ? 'sitIdle f0' : 'idle f0', to: seatedLaugh ? 'sitIdle f0' : 'idle f0' }; }
  POSE.laughSeated = (u, I, K) => laugh(u, I, K, true);
  POSE.laughStanding = (u, I, K) => laugh(u, I, K, false);

  function talk(u, I, K, seatedTalk) { const Tk = SO.talk, J0 = seatedTalk ? seated(K) : base(K, 'idle', 0); copyIntent(I, J0);
    const g = 0.5 - 0.5 * Math.cos(2 * Math.PI * u), side = Math.sin(2 * Math.PI * u * 2);
    /* the right hand comes up to make the point, the palm moves with the phrase, and goes back to rest at the loop's start */
    const pt = add(chestPt(I, K, Tk.hand), [Tk.wave * side * sc(K), 0, Tk.lift * Math.abs(side) * sc(K)]);
    blendTo(I, K, 'R', J0, pt, g, [0.6, -0.8, -0.4]);
    I.head.yaw += Tk.yaw * Math.sin(2 * Math.PI * u); I.head.pitch += Tk.nod * Math.sin(2 * Math.PI * u * 3) * g; I.chest.yaw += Tk.yaw * 0.3 * Math.sin(2 * Math.PI * u);
    const k = Math.floor(u * CLIPS[seatedTalk ? 'talkSeated' : 'talkStanding'].frames + 1e-6);
    face(I, 'open', g > 0.6 ? 'up' : 'flat', Tk.mouth[k % Tk.mouth.length] ? 'open' : 'flat');
    pin(I, { phase: 'talk', progress: +u.toFixed(3) }); }
  POSE.talkSeated = (u, I, K) => talk(u, I, K, true);
  POSE.talkStanding = (u, I, K) => talk(u, I, K, false);

  function listen(u, I, K, seatedListen) { const Ls = SO.listen; copyIntent(I, seatedListen ? seated(K) : base(K, 'idle', 0));
    const nod = Math.max(0, Math.sin(2 * Math.PI * u * 2)) ** 2;
    I.head.pitch += Ls.nod * nod; I.neck.pitch += Ls.nod * 0.3 * nod; I.head.roll += Ls.tilt; I.head.yaw += Ls.yaw;
    const k = Math.floor(u * CLIPS[seatedListen ? 'listenNodSeated' : 'listenNod'].frames + 1e-6);
    face(I, k === Ls.blink ? 'shut' : 'open', nod > 0.5 ? 'up' : 'flat', 'smile');
    pin(I, { phase: nod > 0.5 ? 'nod' : 'listen', progress: +u.toFixed(3) }); }
  POSE.listenNod = (u, I, K) => listen(u, I, K, false);
  POSE.listenNodSeated = (u, I, K) => listen(u, I, K, true);

  /* ---------------- 6. the dance ---------------- */
  const DN = TUNABLES.dance;
  /* the feet at each beat: the solo box step (L forward, R side, L close; R back, L side, R close), back where it began after two bars */
  function boxFeet(K) { const s = sc(K), w = WALKW(K), S = DN.box.fwd * s, D = DN.box.side * s;
    return [{ L: [-w, S], R: [w, 0] }, { L: [-w, S], R: [w + D, S] }, { L: [-w + D, S], R: [w + D, S] }, { L: [-w + D, S], R: [w + D, 0] }, { L: [-w, 0], R: [w + D, 0] }, { L: [-w, 0], R: [w, 0] }]; }
  /* the couple's balance: forward and close (rise), back and close (rise), side by side; both partners the same feet */
  function balanceFeet(K) { const w = WALKW(K), S = DN.balance.fwd;   // not scaled: both partners must travel alike
    return [{ L: [-w, S], R: [w, 0] }, { L: [-w, S], R: [w, S] }, { L: [-w, S], R: [w, S] }, { L: [-w, S], R: [w, 0] }, { L: [-w, 0], R: [w, 0] }, { L: [-w, 0], R: [w, 0] }]; }
  const WALKW = (K) => TUNABLES.walk.width * K.k.f;
  /* which foot moves to land on beat b, and when: in the half beat before it */
  function feetAt(FT, u, K) { const x = u * BPL, P = { L: null, R: null }, moving = { L: 0, R: 0 }, ankle = K.D.ankle;
    const b1 = Math.ceil(x - 1e-9) % BPL, b0 = (b1 + BPL - 1) % BPL, frac = 1 - (Math.ceil(x - 1e-9) - x), A = FT[b0], B = FT[b1];
    for (const s of ['L', 'R']) { const a = A[s], b = B[s], mv = Math.hypot(b[0] - a[0], b[1] - a[1]) > 1e-6, k = mv ? seg(frac, 0.5, 1) : 0;
      if (Math.abs(x - Math.round(x)) < 1e-9) { const c = FT[Math.round(x) % BPL][s]; P[s] = [c[0], c[1], ankle]; continue; }
      P[s] = [lerp(a[0], b[0], k), lerp(a[1], b[1], k), ankle + (mv ? DN.lift * K.k.l * Math.sin(Math.PI * k) : 0)]; moving[s] = mv && k > 0 && k < 1 ? 1 : 0; }
    return { P, moving, frac, b0, b1 }; }
  function dance(u, I, K, FT, o) { copyIntent(I, base(K, 'idle', 0)); const q = beatOf(u), F = feetAt(FT, u, K), x = u * TPO.bars;
    for (const s of ['L', 'R']) { I.legs[s] = Object.assign({}, I.legs[s], { p: F.P[s], pitch: 0 }); I.plant[s] = !F.moving[s]; }
    /* the weight over the feet, more over the one just landed; down on the first beat of a bar, rising through the second and third */
    const c = [lerp(F.P.L[0], F.P.R[0], 0.5), lerp(F.P.L[1], F.P.R[1], 0.5)];
    I.pelvis.p[0] = c[0] * DN.follow; I.pelvis.p[1] = c[1] * DN.follow;
    I.pelvis.p[2] += -DN.fall * K.k.l * (0.5 + 0.5 * Math.cos(2 * Math.PI * x)) + DN.rise * K.k.l * (0.5 - 0.5 * Math.cos(2 * Math.PI * x));
    I.spine.roll += DN.sway * Math.sin(2 * Math.PI * x); I.head.roll -= DN.sway * 0.5 * Math.sin(2 * Math.PI * x);
    o.arms(I, K, u, x); face(I, 'open', 'up', 'smile');
    const P = pin(I, { phase: 'step', progress: +u.toFixed(3), beat: beatPin(u), feet: { L: r4(F.P.L), R: r4(F.P.R) } }); return P; }
  POSE.danceStep = (u, I, K) => dance(u, I, K, boxFeet(K), { arms: (I, K, u, x) => {
    for (const s of ['L', 'R']) { const g = G(s), v = DN.soloHand; reach(I, K, s, chestPt(I, K, [g * v[0], v[1], v[2] + DN.handSway * g * Math.sin(2 * Math.PI * x)]), [g * 0.6, -0.7, -0.4]); I.want[s] = null; } } });
  /* the couple, side by side and facing the same way, the lead on the left: the inside hands joined between them at a fixed height */
  function couple(u, I, K, lead) { const C2 = DN.couple, inside = lead ? 'R' : 'L', outside = lead ? 'L' : 'R';
    const P = dance(u, I, K, balanceFeet(K), { arms: (I, K, u, x) => {
      const c = [lead ? C2.gap / 2 : -C2.gap / 2, I.pelvis.p[1] + C2.ahead, C2.handZ];
      reach(I, K, inside, c, [G(inside) * 0.4, -0.8, -0.5]);
      const v = DN.soloHand, g = G(outside); reach(I, K, outside, chestPt(I, K, [g * v[0], v[1] * 0.6, v[2] - 0.08]), [g * 0.6, -0.8, -0.3]); I.want[outside] = null; } });
    const c = [lead ? C2.gap / 2 : -C2.gap / 2, I.pelvis.p[1] + C2.ahead, C2.handZ];
    P.contact[inside] = { on: 'partner\'s hand', at: r4(c) }; P.partner = { role: lead ? 'follow' : 'lead', at: [lead ? C2.gap : -C2.gap, 0, 0], facing: 'same', clip: lead ? 'danceFollow' : 'danceLead' }; }
  POSE.danceLead = (u, I, K) => couple(u, I, K, true);
  POSE.danceFollow = (u, I, K) => couple(u, I, K, false);

  /* ---------------- 6b. the closed hold: face to face, his right hand at her back, the joined hands out to his left ----------------
     One pair frame, the lead's own: his pivot at the origin, hers at H.offset, she faces the other way (so his pivot is at H.offset in her
     frame too). He steps the box forward (L forward, R side, L close; R back, L side, R close) and she the same box backward, foot for foot
     (his left forward is her right back), so the pair moves as one body. It turns clockwise by H.turn x turnSteps as each step lands, about
     the pair's middle (half way between the two pelvises, wherever the box has taken them), and is back where it began, unturned, by the
     loop's end: each dancer stays on a fixed spot. A foot takes the pair's turn, about the pair's middle, of the beat it lands on and keeps it
     while it is down, so no planted foot slides; the body turns with the moving foot. Every hand target is a place of the pair at rest, in
     the lead's frame (the follow takes the same place in hers), carried with the pair, so the joined hands meet and the palms rest where the
     partner is on every frame. The mirrored hold is the whole of it seen in a mirror (x for -x, left for right, the turn the other way):
     the joined hands out to his right, his left hand at her back, the follow to his left. */
  const H = DN.hold, OTHER = { L: 'R', R: 'L' };
  /* the pair as one side or the other: mx -1 for the mirrored hold */
  const sideOf = (mir) => { const mx = mir ? -1 : 1, off = [mx * H.offset[0], H.offset[1]]; return { mir: !!mir, mx, off, hc: [off[0] / 2, off[1] / 2] }; };
  const turnAt = (X, b) => X.mx * H.turn * H.turnSteps[((b % BPL) + BPL) % BPL];
  /* a point of the pair in the dancer's own frame, unturned, where it is once the pair, moved by its box (m, the dancer's own), has turned by
     th (deg, clockwise from above) about its middle */
  const turnPt = (X, p, th, m) => { const a = th * DEG, c = Math.cos(a), s = Math.sin(a), o = [X.hc[0] + m[0], X.hc[1] + m[1]], x = p[0] - o[0], y = p[1] - o[1];
    const q = [o[0] + x * c + y * s, o[1] - x * s + y * c]; return p.length > 2 ? q.concat([p[2]]) : q; };
  const midOf = (f) => [(f.L[0] + f.R[0]) / 2, (f.L[1] + f.R[1]) / 2];
  /* the feet on each beat: the box centred on the spot (mirrored: x for -x, left for right); the follow's is his, point for point through
     her pivot, left for right */
  function holdFeet(K, lead, X) { const w = WALKW(K), S = H.box.fwd, D = H.box.side, m = [D / 2, S / 2];
    let box = [{ L: [-w, S], R: [w, 0] }, { L: [-w, S], R: [w + D, S] }, { L: [-w + D, S], R: [w + D, S] }, { L: [-w + D, S], R: [w + D, 0] }, { L: [-w, 0], R: [w + D, 0] }, { L: [-w, 0], R: [w, 0] }]
      .map((f) => ({ L: [f.L[0] - m[0], f.L[1] - m[1]], R: [f.R[0] - m[0], f.R[1] - m[1]] }));
    if (X.mir) box = box.map((f) => ({ L: [-f.R[0], f.R[1]], R: [-f.L[0], f.L[1]] }));
    return lead ? box : box.map((f) => ({ L: [-f.R[0], -f.R[1]], R: [-f.L[0], -f.L[1]] })); }
  /* the beat a foot landed on, standing where it is on beat b */
  function landedOn(FT, b, s) { for (let i = 0; i < BPL; i++) { const c = ((b - i) % BPL + BPL) % BPL, p = (c + BPL - 1) % BPL;
      if (Math.hypot(FT[c][s][0] - FT[p][s][0], FT[c][s][1] - FT[p][s][1]) > 1e-9) return c; } return b; }
  /* the feet at u (the moving foot in the half beat before it lands, lifted), each turned with the pair as it landed; Q the feet unturned,
     th the body's turn */
  function holdStep(FT, u, K, X) { const x = u * BPL, n = Math.ceil(x - 1e-9), b1 = n % BPL, b0 = (b1 + BPL - 1) % BPL, frac = 1 - (n - x);
    const P = {}, Q = {}, yaw = {}, moving = { L: 0, R: 0 };
    for (const s of ['L', 'R']) { const a = FT[b0][s], b = FT[b1][s], mv = Math.hypot(b[0] - a[0], b[1] - a[1]) > 1e-6, k = mv ? seg(frac, 0.5, 1) : 0;
      const la = landedOn(FT, b0, s), lb = landedOn(FT, b1, s), ta = turnAt(X, la), tb = turnAt(X, lb), pa = turnPt(X, a, ta, midOf(FT[la])), pb = turnPt(X, b, tb, midOf(FT[lb]));
      Q[s] = [lerp(a[0], b[0], k), lerp(a[1], b[1], k)];
      P[s] = [lerp(pa[0], pb[0], k), lerp(pa[1], pb[1], k), K.D.ankle + (mv ? DN.lift * K.k.l * Math.sin(Math.PI * k) : 0)];
      yaw[s] = lerp(ta, tb, k); moving[s] = mv && k > 0 && k < 1 ? 1 : 0; }
    return { P, Q, yaw, moving, th: lerp(turnAt(X, b0), turnAt(X, b1), seg(frac, 0.5, 1)) }; }
  /* which place of the pair each hand goes to (mirrored: the other hand), and what it is on */
  const HOLD_HANDS = { lead: { L: 'joined', R: 'back' }, follow: { L: 'arm', R: 'joined' } };
  const HOLD_ON = { joined: 'partner\'s hand', back: 'partner\'s back', arm: 'partner\'s arm' };
  const handPlace = (lead, s, X) => HOLD_HANDS[lead ? 'lead' : 'follow'][X.mir ? OTHER[s] : s];
  const handEl = (lead, s, X) => { const e = H.el[lead ? 'lead' : 'follow'][X.mir ? OTHER[s] : s]; return X.mir ? [-e[0], e[1], e[2]] : e.slice(); };
  /* the hold's hands: each palm to its place of the pair, the pair moved by c (the dancer's own box, unturned) and turned by th */
  const holdTarget = (lead, s, c, th, X) => { const v = H[handPlace(lead, s, X)], p = lead ? [X.mx * v[0], v[1], v[2]] : [X.off[0] - X.mx * v[0], X.off[1] - v[1], v[2]];
    return turnPt(X, [p[0] + c[0], p[1] + c[1], p[2]], th, c); };
  /* the trunk in hold: the follow leans back a little; both look over the partner's right shoulder (to their own left; mirrored, right) */
  function holdTrunk(I, lead, X) { const role = lead ? 'lead' : 'follow';
    I.head.yaw -= X.mx * H.look[role]; I.neck.yaw -= X.mx * H.look[role] * 0.3;
    if (!lead) { I.spine.pitch -= H.lean.follow * 0.6; I.chest.pitch -= H.lean.follow * 0.4; I.head.pitch -= H.lean.follow * 0.5; } }
  const holdName = (lead, X, kind) => 'danceHold' + (kind || '') + (lead ? 'Lead' : 'Follow') + (X.mir ? 'Mirrored' : '');
  function holdPin(I, lead, X, extra) { const P = pin(I, extra);
    P.partner = { role: lead ? 'follow' : 'lead', facing: 'opposite', offset_m: r4(X.off), mirrored: X.mir, clip: holdName(!lead, X),
      note: 'the partner\'s pivot is offset_m from this one in this dancer\'s own frame (x right, y ahead); the partner faces the other way' };
    return P; }
  function hold(u, I, K, lead, mir) {
    const X = sideOf(mir); copyIntent(I, base(K, 'idle', 0)); const FT = holdFeet(K, lead, X), F = holdStep(FT, u, K, X), x = u * TPO.bars;
    for (const s of ['L', 'R']) { I.legs[s] = Object.assign({}, I.legs[s], { p: F.P[s], pitch: 0, yaw: (I.legs[s].yaw || 0) + F.yaw[s] }); I.plant[s] = !F.moving[s]; }
    /* the pair's own box, unturned: the middle of the feet; the pelvis is that, turned with the pair, and turns with it */
    const c = [lerp(F.Q.L[0], F.Q.R[0], 0.5), lerp(F.Q.L[1], F.Q.R[1], 0.5)], pc = turnPt(X, c, F.th, c);
    I.pelvis.p[0] = pc[0]; I.pelvis.p[1] = pc[1]; I.pelvis.yaw += F.th;
    I.pelvis.p[2] += -DN.fall * K.k.l * (0.5 + 0.5 * Math.cos(2 * Math.PI * x));
    I.spine.roll += X.mx * H.sway * Math.sin(2 * Math.PI * x); I.head.roll -= X.mx * H.sway * 0.5 * Math.sin(2 * Math.PI * x);
    holdTrunk(I, lead, X);
    I.want = {}; for (const s of ['L', 'R']) reach(I, K, s, holdTarget(lead, s, c, F.th, X), handEl(lead, s, X));
    face(I, 'open', 'up', 'smile');
    const P = holdPin(I, lead, X, { phase: 'hold', progress: +u.toFixed(3), beat: beatPin(u), feet: { L: r4(F.P.L), R: r4(F.P.R) }, turn_deg: +F.th.toFixed(3) });
    for (const s of ['L', 'R']) P.contact[s] = { on: HOLD_ON[handPlace(lead, s, X)], at: r4(I.want[s]) };
    I.meta.handoff = { from: 'idle f0 (by ' + holdName(lead, X, 'In') + ')', to: 'idle f0 (by ' + holdName(lead, X, 'Out') + ')' };
  }
  /* into the hold from idle f0, ending on the loop's frame 0 exactly: the hands come up into the hold, the first foot goes to its place, then the
     second steps onto the loop's downbeat (his left forward, her right back; mirrored, his right and her left); the step-out is the same clip
     played backward. Both partners run the same clock, and the hands' places are the pair's (moved by the pair's own box, which both share),
     so the joined hands meet as one. */
  function holdIn(u, I, K, lead, mir, back) {
    const X = sideOf(mir), name = holdName(lead, X, back ? 'Out' : 'In'), loop = holdName(lead, X);
    const St = H.step; let t = tOf(u, CLIPS[name].frames); if (back) t = 1 - t;
    const J0 = base(K, 'idle', 0), J1 = loopAt(K, loop), T1 = J1.pins.tavern;
    const extra = { phase: t <= 0 ? 'stand' : t >= 1 ? 'hold' : (back ? 'let go' : 'take hold'), progress: +(back ? 1 - t : t).toFixed(3) };
    I.meta.handoff = back ? { from: loop + ' f0', to: 'idle f0' } : { from: 'idle f0', to: loop + ' f0' };
    if (t >= 1) { copyIntent(I, J1); I.want = cp(J1.want || {}); const P = holdPin(I, lead, X, extra); P.contact = cp(T1.contact); P.feet = cp(T1.feet); P.turn_deg = 0; return; }
    copyIntent(I, J0); L.blendIntent(I, J1, seg(t, St.body[0], St.body[1]));
    /* the feet: the first (his right, her left; mirrored, the other) to its place, then the second steps (lifted) */
    const first = (lead !== X.mir) ? 'R' : 'L', ks = { [first]: seg(t, St.first[0], St.first[1]), [OTHER[first]]: seg(t, St.second[0], St.second[1]) };
    for (const s of ['L', 'R']) { const a = J0.legs[s], b = J1.legs[s], k = ks[s];
      I.legs[s] = Object.assign({}, a, { p: [lerp(a.p[0], b.p[0], k), lerp(a.p[1], b.p[1], k), lerp(a.p[2], b.p[2], k) + DN.lift * K.k.l * Math.sin(Math.PI * k)], yaw: lerp(a.yaw || 0, b.yaw || 0, k), pitch: 0 });
      I.plant[s] = k <= 0 || k >= 1; }
    const kf = (ks.L + ks.R) / 2; I.pelvis.p[0] = lerp(J0.pelvis.p[0], J1.pelvis.p[0], kf); I.pelvis.p[1] = lerp(J0.pelvis.p[1], J1.pelvis.p[1], kf);
    /* the hands: from the hang toward the hold's places, the pair's box taken as far as the feet have gone */
    const kh = seg(t, St.hands[0], St.hands[1]), c1 = midOf(holdFeet(K, lead, X)[0]), c = [c1[0] * kf, c1[1] * kf];
    I.want = {}; for (const s of ['L', 'R']) { blendTo(I, K, s, J0, holdTarget(lead, s, c, 0, X), kh, handEl(lead, s, X)); if (kh < 1) I.want[s] = null; }
    face(I, t < 0.5 ? J0.face.eyes : 'open', t < 0.5 ? J0.face.brows : 'up', t < 0.5 ? J0.face.mouth : 'smile');
    const P = holdPin(I, lead, X, extra);
    if (kh >= 1) for (const s of ['L', 'R']) P.contact[s] = { on: HOLD_ON[handPlace(lead, s, X)], at: r4(I.want[s]) };
  }
  /* where the follow's spot is from the lead's, for a lead facing f (deg, 0 = N, clockwise; the follow faces f + 180): ground metres east and
     north, the offset the game adds to the lead's spot (x east, y north at the ground's depth scale, sin ELEV), screen pixels (x right, y
     down), and which of the two is the southern (it draws in front: two sprites, the nearer one over) */
  function holdPlace(f, mirrored) { const off = sideOf(mirrored).off, a = f * DEG, se = Math.sin(C.ELEV * DEG);
    const east = off[0] * Math.cos(a) + off[1] * Math.sin(a), north = -off[0] * Math.sin(a) + off[1] * Math.cos(a);
    return { leadFacing_deg: f, followFacing_deg: (f + 180) % 360, ground_m: r4([east, north]), world: [+east.toFixed(5), +(north * se).toFixed(5)],
      px: [+(east * C.PX).toFixed(3), +(-north * se * C.PX).toFixed(3)], front: north < 0 ? 'follow' : 'lead' }; }
  for (const mir of [false, true]) for (const lead of [true, false]) { const X = sideOf(mir);
    POSE[holdName(lead, X)] = (u, I, K) => hold(u, I, K, lead, mir);
    POSE[holdName(lead, X, 'In')] = (u, I, K) => holdIn(u, I, K, lead, mir, false);
    POSE[holdName(lead, X, 'Out')] = (u, I, K) => holdIn(u, I, K, lead, mir, true); }

  /* ---------------- 7. extras ---------------- */
  const EX = TUNABLES.extras;
  function clap(u, I, K, seatedClap) { copyIntent(I, seatedClap ? seated(K) : base(K, 'idle', 0)); const q = beatOf(u), Cl = EX.clap;
    keepTime(I, K, u, Cl);
    /* the palms meet on the beat (frame 0 of each beat) in front of the chest, apart in between */
    const c = chestPt(I, K, Cl.at), gap = Cl.palm + Cl.open * sc(K) * Math.sin(Math.PI * q.ph), up = Cl.rise * sc(K) * Math.sin(Math.PI * q.ph);
    reach(I, K, 'R', add(c, [gap / 2, 0, up]), [0.7, -0.6, -0.5]); reach(I, K, 'L', add(c, [-gap / 2, 0, up]), [-0.7, -0.6, -0.5]);
    face(I, 'open', 'up', 'smile');
    const P = pin(I, { phase: q.ph < 0.01 ? 'clap' : 'apart', progress: +u.toFixed(3), beat: beatPin(u) });
    if (q.ph < 0.01) { P.contact.L = { on: 'palm', at: r4(c) }; P.contact.R = { on: 'palm', at: r4(c) }; } }
  POSE.clapAlong = (u, I, K) => clap(u, I, K, false);
  POSE.clapAlongSeated = (u, I, K) => clap(u, I, K, true);

  POSE.leanOnBar = (u, I, K) => { copyIntent(I, base(K, 'idle', 0)); const Lb = EX.lean, a = 2 * Math.PI * u;
    I.spine.pitch += Lb.lean * 0.6; I.chest.pitch += Lb.lean * 0.4 - 0.8 * Math.sin(a); I.pelvis.p[0] += Lb.hip; I.pelvis.roll += Lb.hipRoll;
    I.head.yaw += Lb.look * Math.sin(a); I.head.pitch -= Lb.lean * 0.5;
    const fore = [Lb.palmL[0], Lb.palmL[1], barZ + 0.012], mug = [Lb.mug[0], Lb.mug[1], barZ + PR.mug.gripUp], R = mat3.att(-90 + Lb.turn * Math.sin(a), 0, 0);
    reach(I, K, 'L', fore, Lb.elL); reach(I, K, 'R', mug, [0.6, -0.8, -0.3]);
    const P = pin(I, { phase: 'lean', progress: +u.toFixed(3), surface: { bar: { z: barZ, edge: TUNABLES.barSide.edge, depth: TUNABLES.room.counterDepth } } });
    propAt(I, 'mug_stoneware', 'R', mug, R, true); P.contact.L = { on: 'bar', at: r4(fore) }; P.contact.R = { on: 'mug on bar', at: r4(mug) }; };

  POSE.warmHandsAtStove = (u, I, K) => { copyIntent(I, base(K, 'idle', 0)); const St = EX.stove, a = 2 * Math.PI * u;
    I.spine.pitch += St.lean * 0.6; I.chest.pitch += St.lean * 0.4; I.head.pitch += St.lean * 0.3;
    /* both hands out to the stove's warmth; in the first half they come together and rub, in the second they hold out apart */
    const rub = u < 0.5 ? Math.sin(Math.PI * u * 2) : 0, c = chestPt(I, K, St.at), gap = lerp(St.apart * sc(K), St.palm, rub), r = St.rub * sc(K) * Math.sin(a * 4) * rub;
    reach(I, K, 'R', add(c, [gap / 2, 0, r]), [0.6, -0.7, -0.5]); reach(I, K, 'L', add(c, [-gap / 2, 0, -r]), [-0.6, -0.7, -0.5]);
    face(I, rub > 0.5 ? 'half' : 'open', 'flat', 'flat');
    const P = pin(I, { phase: rub > 0 ? 'rub' : 'hold out', progress: +u.toFixed(3), surface: { stove: { ahead: St.stoveAhead, topZ: TUNABLES.room.stoveTopZ } } });
    if (rub > 0.98) { P.contact.L = { on: 'palm', at: r4(c) }; P.contact.R = { on: 'palm', at: r4(c) }; } };

  POSE.cardsSeated = (u, I, K) => { copyIntent(I, seated(K)); const Cd = EX.cards, seat = I.pins.seat, a = 2 * Math.PI * u;
    I.head.pitch += Cd.look; I.spine.pitch += Cd.lean * 0.6; I.chest.pitch += Cd.lean * 0.4;
    /* the fan in the left hand before the chest, the faces toward him; the right hand thumbs a card along, then taps the table */
    const fan = chestPt(I, K, Cd.fan), R = mat3.att(Cd.fanYaw, Cd.fanTilt, 0);
    reach(I, K, 'L', fan, [-0.6, -0.8, -0.4]);
    const top = at3(R, fan, [Cd.thumb[0], 0, Cd.thumb[1]]), table = [Cd.tap[0] * sc(K), seat.at[1] + Cd.tap[1] * sc(K), TUNABLES.room.tableZ + 0.012];
    const out = seg(u, 0.05, 0.2) * (1 - seg(u, 0.80, 0.95)), toTable = seg(u, 0.5, 0.62), slide = Cd.slide * sc(K) * Math.sin(Math.PI * seg(u, 0.2, 0.45));
    const handR = lerp3(add(top, [slide, 0, 0]), table, toTable), onFan = out > 0.999 && toTable === 0, onTable = out > 0.999 && toTable === 1;
    blendTo(I, K, 'R', seated(K), handR, out, [0.6, -0.8, -0.3]);
    face(I, 'half', 'knit', 'flat');
    const P = pin(I, { phase: onTable ? 'tap' : onFan ? 'sort' : 'look', progress: +u.toFixed(3), surface: seatSurface(K, seat) });
    propAt(I, 'cards_hand', 'L', fan, R, true); P.contact.L = { on: 'cards', at: r4(fan) };
    if (onFan) P.contact.R = { on: 'cards', at: r4(handR) }; if (onTable) P.contact.R = { on: 'table', at: r4(table) }; };

  /* ---- after the solve: a held piece rides the solved palm; the miss between the palm and where the clip wanted it is recorded ---- */
  function post(n, S, P, H) { const T = P.tavern; if (!T) return;
    const palm = { L: P.handL, R: P.handR }, want = S.I.want || {};
    T.miss_m = {}; for (const s of ['L', 'R']) if (want[s]) T.miss_m[s] = +len(sub(palm[s], want[s])).toFixed(4);
    for (const pr of T.props) if (pr.held && pr.hand) { const d = sub(palm[pr.hand], pr.p); pr.solvedOffset_m = +len(d).toFixed(4); pr.p = r4(palm[pr.hand]); } }

  /* ---- the props a frame draws, for sheets and checks: [{ piece, p, R }] ---- */
  function props(clip, k, build) { const B = C.buildOf(build), A = C.ANIMS[clip], u = C.uOf(clip, k), S = C.evalClip(clip, u, B), P = C.pinsOf(S);
    return (P.tavern && P.tavern.props) || []; }

  C.TAVERN = { VERSION, of: OF, CLIPS, clips: CLIP_NAMES.slice(), groups, TUNABLES, props, fits, seatOf: (b) => C.pinsOf(C.evalClip('sitIdle', 0, C.buildOf(b))).seat, mat3, BEAT_MS, BEAT_FRAMES,
    hold: { offset_m: H.offset.slice(), mirroredOffset_m: sideOf(true).off, place: holdPlace, made: { normal: holdPlace(H.place.normal, false), mirrored: holdPlace(H.place.mirrored, true) },
      clips: { normal: ['danceHoldLead', 'danceHoldFollow', 'danceHoldInLead', 'danceHoldInFollow', 'danceHoldOutLead', 'danceHoldOutFollow'],
        mirrored: ['danceHoldLeadMirrored', 'danceHoldFollowMirrored', 'danceHoldInLeadMirrored', 'danceHoldInFollowMirrored', 'danceHoldOutLeadMirrored', 'danceHoldOutFollowMirrored'] },
      joined: { normal: { lead: 'L', follow: 'R' }, mirrored: { lead: 'R', follow: 'L' } }, barFrames: BAR_FRAMES } };
})(typeof globalThis !== 'undefined' ? globalThis : window);
