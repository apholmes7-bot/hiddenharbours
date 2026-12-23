# Rig 13: every clip rig 12 has not

Written by `tools/clips.cjs` from the rig itself; the same table for the game side is `data/clips.v13.json`. Frames count from 0. Places are metres in the
figure's own frame: x to the right hand, y ahead, z up from the floor (the fisher; the boy for the children's clips). `!` plays once and stops on its last frame; `~` loops.

84 clips, 1025 frames: 742 new, 243 from the drafts taken in, 40 carried over from rig 10. **Common set** (every body carries it): 226 frames. **Job sets**: 799.

## Turning (common set, 20 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `turnRight` | 10! × 85 | every body | – | free | free | heading by frame: 0, 3.1, 7.9, 26.6, 44.9, 50, 62.6, 78.8, 89.3, 90; from idle f0 to idle f0, facing 90 degrees further to the right |
| `turnLeft` | 10! × 85 | every body | – | free | free | heading by frame: 0, -3.1, -7.9, -26.6, -44.9, -50, -62.6, -78.8, -89.3, -90; from idle f0 to idle f0, facing 90 degrees further to the left |

## Waiting (common set, 94 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `leanWallIn` | 8! × 95 | every body | – | free | free | from idle f0 to leanWall f0 |
| `leanWall` | 12~ × 210 | every body | – | own pocket f0–11 at -0.103, -0.078, 0.714 | own pocket f0–11 at 0.138, -0.082, 0.71 | – |
| `leanWallOut` | 8! × 90 | every body | – | free | free | from leanWall f0 to idle f0 |
| `sitWait` | 18! × 140 | every body | – | free | free | from sitIdle f0 to sitIdle f0 |
| `lookSea` | 18! × 130 | every body | – | free | own brow f7–10 at -0.016, 0.235, 1.725 → 0.159, 0.196, 1.723 | from idle f0 to idle f0 |
| `warmHands` | 18! × 120 | every body | – | other hand f5–14 at -0.018, 0.249, 1.497 → -0.019, 0.369, 1.234 | other hand f5–14 at 0.026, 0.249, 1.497 → 0.025, 0.344, 1.216 | from idle f0 to idle f0 |
| `nudgeStone` | 12! × 105 | every body | – | free | free | frame 5, the toe meets the stone; from idle f0 to idle f0 |

## Talking (common set, 40 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `wave` | 14! × 95 | every body | – | free | free | from idle f0 to idle f0 |
| `walkNod` | 8~ × 110 | every body | 1.195 | free | free | – |
| `pointWay` | 18! × 115 | every body | – | free | free | from idle f0 to idle f0; points 35 degrees to the right of his facing |

## Hungry and tired (common set, 64 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `peckish` | 16! × 120 | every body | – | free | own stomach f4–11 at 0.041, 0.142, 1.105 | from idle f0 to idle f0 |
| `yawn` | 16! × 130 | every body | – | over the mouth f6–9 at -0.01, 0.056, 1.589 | free | from idle f0 to idle f0 |
| `hungryIdle` | 8~ × 230 | every body | – | free | own stomach f0–7 at 0.053, 0.133, 1.107 | – |
| `hungryWalk` | 8~ × 122 | every body | 1.077 | free | own stomach f0–7 at 0.012, 0.139, 1.058 | – |
| `wornIdle` | 8~ × 260 | every body | – | free | free | – |
| `wornWalk` | 8~ × 122 | every body | 1.077 | free | free | – |

## At the helm (job set, 60 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `drive_helm_go_fast` | 6~ × 170 | the player, and whoever drives that boat | – | wheel or bars f0–5 at -0.139, 0.354, 0.866 | wheel or bars f0–5 at 0.139, 0.354, 0.866 | carried over from rig 10 |
| `drive_helm_bowrider` | 6~ × 170 | the player, and whoever drives that boat | – | wheel or bars f0–5 at -0.139, 0.334, 0.746 | wheel or bars f0–5 at 0.139, 0.334, 0.746 | carried over from rig 10 |
| `drive_helm_express_cruiser` | 6~ × 170 | the player, and whoever drives that boat | – | wheel or bars f0–5 at -0.139, 0.354, 0.876 | wheel or bars f0–5 at 0.139, 0.354, 0.876 | carried over from rig 10 |
| `astride_helm_jet_ski` | 6~ × 170 | the player, and whoever drives that boat | – | wheel or bars f0–5 at -0.27, 0.392, 0.688 | wheel or bars f0–5 at 0.27, 0.392, 0.688 | carried over from rig 10 |
| `row_oars` | 16~ × 55 | the player, and whoever rows | – | oar grip f0–15 at -0.251, 0.473, 0.841 → -0.249, 0.464, 0.886 | oar grip f0–15 at 0.249, 0.472, 0.839 → 0.251, 0.465, 0.89 | carried over from rig 10 |
| `tiller_helm_dory` | 6~ × 170 | whoever runs an outboard | – | tiller f0–5 at -0.3, -0.135, 0.717 | own knee f0–5 at -0.237, 0.357, 0.547 | – |
| `tiller_helm_dory_back` | 6~ × 170 | whoever runs an outboard | – | tiller f0–5 at -0.3, -0.135, 0.717 | own knee f0–5 at -0.237, 0.357, 0.547 | – |
| `tiller_swing_dory` | 8! × 90 | whoever runs an outboard | – | tiller f0–7 at -0.115, -0.164, 0.717 → -0.544, -0.187, 0.717 | own knee f0–7 at -0.237, 0.357, 0.547 | from the engine at -18 degrees to the engine at +24 degrees; held by the engine's angle: frame k is steer -18 + 6k degrees |

## Dancing (job set, 360 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `danceHoldLead` | 24~ × 227 | grown-ups who dance | – | partner's hand f0–23 at -0.54, 0.18, 1.4 → -0.54, 0.125, 1.4 | partner's back f0–23 at 0.09, 0.43, 1.1 → 0.09, 0.375, 1.1 | with `danceHoldFollow`; from a draft, unchanged |
| `danceHoldFollow` | 24~ × 227 | grown-ups who dance | – | partner's arm f0–23 at -0.032, 0.254, 1.24 → -0.032, 0.309, 1.24 | partner's hand f0–23 at 0.658, 0.144, 1.4 → 0.658, 0.199, 1.4 | with `danceHoldLead`; from a draft, unchanged |
| `danceHoldInLead` | 12! × 227 | grown-ups who dance | – | partner's hand f7–11 at -0.493, 0.18, 1.4 → -0.54, 0.18, 1.4 | partner's back f7–11 at 0.137, 0.43, 1.1 → 0.09, 0.43, 1.1 | with `danceHoldInFollow`; from a draft, unchanged |
| `danceHoldInFollow` | 12! × 227 | grown-ups who dance | – | partner's arm f7–11 at -0.079, 0.254, 1.24 → -0.032, 0.254, 1.24 | partner's hand f7–11 at 0.611, 0.144, 1.4 → 0.658, 0.144, 1.4 | with `danceHoldInLead`; from a draft, unchanged |
| `danceHoldOutLead` | 12! × 227 | grown-ups who dance | – | partner's hand f0–4 at -0.54, 0.18, 1.4 → -0.493, 0.18, 1.4 | partner's back f0–4 at 0.09, 0.43, 1.1 → 0.137, 0.43, 1.1 | with `danceHoldOutFollow`; from a draft, unchanged |
| `danceHoldOutFollow` | 12! × 227 | grown-ups who dance | – | partner's arm f0–4 at -0.032, 0.254, 1.24 → -0.079, 0.254, 1.24 | partner's hand f0–4 at 0.658, 0.144, 1.4 → 0.611, 0.144, 1.4 | with `danceHoldOutLead`; from a draft, unchanged |
| `danceHoldLeadMirrored` | 24~ × 227 | grown-ups who dance | – | partner's back f0–23 at -0.09, 0.43, 1.1 → -0.09, 0.375, 1.1 | partner's hand f0–23 at 0.54, 0.18, 1.4 → 0.54, 0.125, 1.4 | with `danceHoldFollowMirrored`; from a draft, unchanged |
| `danceHoldFollowMirrored` | 24~ × 227 | grown-ups who dance | – | partner's hand f0–23 at -0.658, 0.144, 1.4 → -0.658, 0.199, 1.4 | partner's arm f0–23 at 0.032, 0.254, 1.24 → 0.032, 0.309, 1.24 | with `danceHoldLeadMirrored`; from a draft, unchanged |
| `danceHoldInLeadMirrored` | 12! × 227 | grown-ups who dance | – | partner's back f7–11 at -0.137, 0.43, 1.1 → -0.09, 0.43, 1.1 | partner's hand f7–11 at 0.493, 0.18, 1.4 → 0.54, 0.18, 1.4 | with `danceHoldInFollowMirrored`; from a draft, unchanged |
| `danceHoldInFollowMirrored` | 12! × 227 | grown-ups who dance | – | partner's hand f7–11 at -0.611, 0.144, 1.4 → -0.658, 0.144, 1.4 | partner's arm f7–11 at 0.079, 0.254, 1.24 → 0.032, 0.254, 1.24 | with `danceHoldInLeadMirrored`; from a draft, unchanged |
| `danceHoldOutLeadMirrored` | 12! × 227 | grown-ups who dance | – | partner's back f0–4 at -0.09, 0.43, 1.1 → -0.137, 0.43, 1.1 | partner's hand f0–4 at 0.54, 0.18, 1.4 → 0.493, 0.18, 1.4 | with `danceHoldOutFollowMirrored`; from a draft, unchanged |
| `danceHoldOutFollowMirrored` | 12! × 227 | grown-ups who dance | – | partner's hand f0–4 at -0.658, 0.144, 1.4 → -0.611, 0.144, 1.4 | partner's arm f0–4 at 0.032, 0.254, 1.24 → 0.079, 0.254, 1.24 | with `danceHoldOutLeadMirrored`; from a draft, unchanged |
| `waltzLead` | 48~ × 227 | whoever dances; grown-ups | – | her right hand f0–47 at -0.405, -0.007, 1.33 → 0.049, -0.402, 1.33 | her left side f0–47 at 0.222, 0.181, 1.169 → -0.208, 0.208, 1.169 | with `waltzFollow`; 12 beats |
| `waltzStartLead` | 8! × 227 | whoever dances; grown-ups | – | her right hand f5–7 at -0.405, -0.007, 1.33 | her left side f5–7 at 0.222, 0.181, 1.169 | from idle f0, at his or her own place to waltzLead f0; with `waltzStartFollow`; 2 beats |
| `waltzEndLead` | 8! × 227 | whoever dances; grown-ups | – | her right hand f0 at -0.405, -0.007, 1.33 | her left side f0 at 0.222, 0.181, 1.169 | from waltzLead f0 to idle f0, at his or her own place; with `waltzEndFollow`; 2 beats |
| `waltzFollow` | 48~ × 227 | whoever dances; grown-ups | – | his right arm f0–47 at 0.158, -0.182, 1.25 → 0.16, 0.173, 1.25 | his left hand f0–47 at -0.405, 0.017, 1.33 → 0.025, -0.405, 1.33 | with `waltzLead`; 12 beats |
| `waltzStartFollow` | 8! × 227 | whoever dances; grown-ups | – | his right arm f5–7 at 0.158, -0.182, 1.25 | his left hand f5–7 at -0.405, 0.017, 1.33 | from idle f0, at his or her own place to waltzFollow f0; with `waltzStartLead`; 2 beats |
| `waltzEndFollow` | 8! × 227 | whoever dances; grown-ups | – | his right arm f0 at 0.158, -0.182, 1.25 | his left hand f0 at -0.405, 0.017, 1.33 | from waltzFollow f0 to idle f0, at his or her own place; with `waltzEndLead`; 2 beats |
| `twoHandTurn` | 24~ × 227 | whoever dances; grown-ups | – | partner's right hand f0–23 at -0.273, -0.012, 1.019 → 0.27, -0.024, 1.006 | partner's left hand f0–23 at 0.273, -0.012, 1.019 → -0.267, 0.047, 1.006 | heading by frame: 0, -7.5, -15, -22.5, -30, -37.5, -45, -52.5, -60, -67.5, -75, -82.5, -90, -97.5, -105, -112.5, -120, -127.5, -135, -142.5, -150, -157.5, -165, -172.5; with `twoHandTurn, facing the other way`; 6 beats |
| `twoHandTurnStart` | 8! × 227 | whoever dances; grown-ups | – | partner's right hand f5–7 at -0.273, -0.012, 1.019 | partner's left hand f5–7 at 0.273, -0.012, 1.019 | from idle f0, at the dancer's own place to twoHandTurn f0; with `twoHandTurnStart, facing the other way`; 2 beats |
| `twoHandTurnEnd` | 8! × 227 | whoever dances; grown-ups | – | partner's right hand f0 at -0.273, -0.012, 1.019 | partner's left hand f0 at 0.273, -0.012, 1.019 | from twoHandTurn f0 to idle f0, at the dancer's own place; with `twoHandTurnEnd, facing the other way`; 2 beats |

## Wharf and side deck (job set, 76 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `crateUpToWharf` | 16! × 90 | whoever works a boat | – | crate f0–9 at -0.275, 0.324, 0.992 → -0.275, 0.35, 1.267 | crate f0–9 at 0.271, 0.324, 0.992 → 0.275, 0.35, 1.267 | in both pairs of hands f7–9; from carryCrateIdle f0 to idle f0 |
| `crateTakeFromBoat` | 16! × 90 | whoever works a boat | – | crate f7–15 at -0.275, 0.35, 0.017 → -0.275, 0.324, 0.992 | crate f7–15 at 0.275, 0.35, 0.017 → 0.271, 0.324, 0.992 | in both pairs of hands f7–9; from idle f0 to carryCrateIdle f0 |
| `lineCatch` | 12! × 90 | whoever works a boat or a wharf | – | line f5–11 at -0.113, 0.469, 1.525 → -0.056, 0.319, 1.006 | line f5–11 at 0.141, 0.52, 1.615 → 0.065, 0.363, 0.957 | frame 5, the line is in his hands; from idle f0 to lineMakeFast f0 |
| `lineMakeFast` | 16! × 95 | whoever works a boat or a wharf | – | line f0–11 at -0.056, 0.319, 1.006 → -0.142, 0.35, 0.16 | line f0–11 at 0.065, 0.363, 0.957 → -0.091, 0.451, 0.13 | frames 4 to 11, the line on the cleat; from lineCatch f11 to idle f0 |
| `lineLetGo` | 16! × 95 | whoever works a boat or a wharf | – | line f4–8 at -0.11, 0.36, 0.17 | line f4–12 at -0.091, 0.451, 0.13 → 0.275, 0.56, 1.171 | frames 4 to 8 at the cleat; the line leaves his hand after frame 12; from idle f0 to idle f0 |

## Shop and shore (job set, 89 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `displayLift` | 16! × 80 | whoever keeps a stall | – | display f0–15 at -0.211, 0.014, 0.799 → -0.25, 0.3, 0.905 | display f0–15 at 0.201, 0.022, 0.795 → 0.25, 0.3, 0.905 | from idle f0 to displayIdle f0; from a draft, unchanged |
| `displayIdle` | 6~ × 170 | whoever keeps a stall | – | display f0–5 at -0.25, 0.3, 0.905 | display f0–5 at 0.25, 0.3, 0.905 | from a draft, unchanged |
| `displayStart` | 5! × 90 | whoever keeps a stall | – | display f0–4 at -0.25, 0.3, 0.905 → -0.295, 0.29, 0.849 | display f0–4 at 0.25, 0.3, 0.905 → 0.205, 0.29, 0.849 | from displayIdle f0 to displayCarryWalk f0; from a draft, unchanged |
| `displayCarryWalk` | 8~ × 110 | whoever keeps a stall | 1.195 | display f0–7 at -0.295, 0.29, 0.849 | display f0–7 at 0.205, 0.29, 0.849 | from a draft, unchanged |
| `displaySet` | 16! × 80 | whoever keeps a stall | – | display f0–15 at -0.25, 0.3, 0.905 → -0.211, 0.014, 0.799 | display f0–15 at 0.25, 0.3, 0.905 → 0.201, 0.022, 0.795 | from displayIdle f0 to idle f0; from a draft, unchanged |
| `sweep` | 10~ × 115 | shop, tavern and house people | – | broom f0–9 at -0.061, 0.305, 1.144 | broom f0–9 at -0.082, 0.396, 0.883 → -0.05, 0.391, 0.88 | – |
| `turnSign` | 14! × 95 | whoever keeps a shop | – | free | sign f4–9 at 0.21, 0.44, 1.39 → -0.09, 0.44, 1.39 | frames 4 to 9, the hand on the card; from idle f0 to idle f0 |
| `stackShelf` | 14! × 100 | shop and store people | – | box f0–8 at -0.157, 0.337, 1.099 → -0.158, 0.48, 1.46 | box f0–8 at 0.159, 0.334, 1.096 → 0.158, 0.48, 1.46 | frame 8, the box is down on the shelf; from twoHandIdle f0 to idle f0 |

## Two people (job set, 108 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `fishPass` | 12! × 95 | anyone who handles fish; the player | – | fish, by the gills f0–7 at -0.211, 0.014, 0.799 → -0.165, 0.47, 1.02 | fish, under the tail f5–7 at 0.065, 0.47, 1.02 | in both pairs of hands f5–7; from idle f0, the fish hanging from his left hand by the gills to idle f0 |
| `fishTake` | 12! × 95 | anyone who handles fish; the player | – | fish, under the tail f5–7 at -0.145, 0.47, 1.02 | fish, by the gills f5–11 at 0.085, 0.47, 1.02 → 0.201, 0.022, 0.795 | in both pairs of hands f5–7; from idle f0 to idle f0, the fish hanging from his right hand by the gills |
| `bucketPass` | 12! × 95 | anyone who carries; the player | – | free | the bail f0–7 at 0.323, 0.014, 0.739 → 0.04, 0.48, 0.84 | in both pairs of hands f5–7; from carryBucketIdle f0 to idle f0 |
| `bucketTake` | 12! × 95 | anyone who carries; the player | – | free | the bail f5–11 at 0.04, 0.48, 0.84 → 0.323, 0.014, 0.739 | in both pairs of hands f5–7; from idle f0 to carryBucketIdle f0 |
| `swapLoads` | 14! × 95 | anyone who carries | – | his own load f0–1 at -0.157, 0.337, 1.099; the other's load f5–13 at -0.19, 0.415, 0.898 → -0.157, 0.337, 1.099 | his own load f0–8 at 0.159, 0.334, 1.096 → 0.19, 0.415, 0.898; the other's load f12–13 at 0.141, 0.348, 1.091 | in both pairs of hands f5–8; from twoHandIdle f0, with his own load to twoHandIdle f0, with the other's; with `swapLoads, facing the other way` |
| `crewLift` | 12! × 95 | whoever works a boat or a wharf, in twos | – | crate f4–11 at -0.24, 0.37, 0.3 → -0.24, 0.37, 0.74 | crate f4–11 at 0.24, 0.37, 0.3 → 0.24, 0.37, 0.74 | in both pairs of hands f4–11; from idle f0 to crewCarryIdle f0; with `crewLift, facing the other way` |
| `crewCarryIdle` | 6~ × 180 | whoever works a boat or a wharf, in twos | – | crate f0–5 at -0.24, 0.37, 0.74 | crate f0–5 at 0.24, 0.37, 0.74 | in both pairs of hands f0–5; with `crewCarryIdle, facing the other way` |
| `crewCarryWalk` | 8~ × 125 | whoever works a boat or a wharf, in twos | 0.5 | crate f0–7 at -0.24, 0.37, 0.74 | crate f0–7 at 0.24, 0.37, 0.74 | in both pairs of hands f0–7; with `crewCarryBack, facing the other way` |
| `crewCarryBack` | 8~ × 125 | whoever works a boat or a wharf, in twos | 0.5 (backward) | crate f0–7 at -0.24, 0.37, 0.74 | crate f0–7 at 0.24, 0.37, 0.74 | in both pairs of hands f0–7; with `crewCarryWalk, facing the other way` |
| `crewSet` | 12! × 95 | whoever works a boat or a wharf, in twos | – | crate f0–7 at -0.24, 0.37, 0.74 → -0.24, 0.37, 0.3 | crate f0–7 at 0.24, 0.37, 0.74 → 0.24, 0.37, 0.3 | in both pairs of hands f0–7; from crewCarryIdle f0 to idle f0; with `crewSet, facing the other way` |

## Children (job set, 106 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `skip` | 10~ × 80 | the children | 1.25 | free | free | – |
| `poolDown` | 6! × 95 | the children | – | the rock f5 at -0.125, 0.235, 0.045 | the water f5 at 0.06, 0.25, 0.035 | from idle f0 to poolLook f0 |
| `poolLook` | 12~ × 170 | the children | – | the rock f0–11 at -0.125, 0.235, 0.045 | the water f0–11 at 0.06, 0.25, 0.035 | – |
| `poolUp` | 6! × 95 | the children | – | the rock f0 at -0.125, 0.235, 0.045 | the water f0 at 0.06, 0.25, 0.035 | from poolLook f0 to idle f0 |
| `throwStone` | 14! × 75 | the children | – | free | stone f0–7 at 0.184, 0.022, 0.475 → -0.003, 0.442, 0.917 | the stone leaves the hand after frame 7; from idle f0, the stone in his right hand to idle f0 |
| `chaseRun` | 6~ × 80 | the children | 1.675 | free | free | with `chaseFlee` |
| `chaseFlee` | 6~ × 80 | the children | 1.675 | free | free | with `chaseRun` |
| `chaseTag` | 6! × 80 | the children | 1.675 | free | the other's back f3 at 0.02, 0.535, 0.8 | frame 3, the hand on the other's back; from chaseRun f0 to then chaseRun f0; with `chaseCaught` |
| `chaseCaught` | 6! × 80 | the children | 1.675 | free | free | from chaseFlee f0 to then chaseFlee f0; with `chaseTag` |
| `schoolWalk` | 8~ × 110 | the children | 0.609 | the bag's strap f0–7 at -0.105, 0.166, 0.669 | free | – |
| `deskRead` | 8~ × 230 | the children | – | book f0–7 at -0.125, 0.19, 0.57 | book f0–4 at 0.125, 0.19, 0.57; the page f5–7 at 0.096, 0.204, 0.596 → 0.051, 0.213, 0.572 | – |
| `deskWrite` | 8~ × 140 | the children | – | the page f0–7 at -0.115, 0.205, 0.562 | pencil f0–7 at 0.015, 0.225, 0.58 → 0.065, 0.225, 0.608 | – |
| `deskHandUp` | 10! × 100 | the children | – | book f0–9 at -0.125, 0.19, 0.57 | book f0 at 0.125, 0.19, 0.57; book f9 at 0.125, 0.19, 0.57 | frames 4 and 5 alternate for as long as the hand stays up; from deskRead f0 to deskRead f0 |

## Walking (common set, 8 frames)

| Clip | Frames × ms | Bodies | Speed, m/s | Left hand | Right hand | Contact, ends, partner |
|---|---|---|---|---|---|---|
| `walkSlow` | 8~ × 150 | everyone | 0.657 | free | free | – |

## Two-person clips: where to stand

Both clips of a pair start on the same frame of one clock. B stands at `at` from A, in A's own frame, turned by `facing` from A's heading.

| Pair | A | B | B stands at, m | B faces | Hand-over |
|---|---|---|---|---|---|
| the chase | `chaseRun` | `chaseFlee` | 0, 0.66, 0 | 0° | – |
| the tag | `chaseTag` | `chaseCaught` | 0, 0.66, 0 | 0° | f3 |
| waltzStart | `waltzStartLead` | `waltzStartFollow` | 0, 0, 0 | 0° | – |
| twoHandTurnStart | `twoHandTurnStart` | `twoHandTurnStart` | 0, 0, 0 | A (180°) | – |
| waltz | `waltzLead` | `waltzFollow` | 0, 0, 0 | 0° | – |
| twoHandTurn | `twoHandTurn` | `twoHandTurn` | 0, 0, 0 | A (180°) | – |
| waltzEnd | `waltzEndLead` | `waltzEndFollow` | 0, 0, 0 | 0° | – |
| twoHandTurnEnd | `twoHandTurnEnd` | `twoHandTurnEnd` | 0, 0, 0 | A (180°) | – |
| crate up to the wharf | `crateUpToWharf` | `crateTakeFromBoat` | 0, 0.84, 1.25 | A (180°) | both hold it f7–9 |
| a fish | `fishPass` | `fishTake` | 0, 0.94, 0 | A (180°) | both hold it f5–7 |
| a bucket | `bucketPass` | `bucketTake` | 0, 0.96, 0 | A (180°) | both hold it f5–7 |
| two loads | `swapLoads` | `swapLoads` | 0, 0.94, 0 | A (180°) | both hold it f5–8 |
| one crate, two people: up | `crewLift` | `crewLift` | 0, 1.69, 0 | A (180°) | – |
| one crate, two people: held | `crewCarryIdle` | `crewCarryIdle` | 0, 1.69, 0 | A (180°) | – |
| one crate, two people: walked | `crewCarryWalk` | `crewCarryBack` | 0, 1.69, 0 | A (180°) | – |
| one crate, two people: down | `crewSet` | `crewSet` | 0, 1.69, 0 | A (180°) | – |
