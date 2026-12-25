# Helm dashes: a dash of her own for each vessel

Thirty-five dashes, drawn from each boat's own hull and cabin. Paints of one hull share one dash, and its
trim takes the paint. This is art and data; no scene, prefab or C# file was changed. What the game side has
to do is in [`docs/art/helm-dashes-1-intake.md`](../../../helm-dashes-1-intake.md).

**Look first at** `contact/fleet_day.png` (every dash beside her hull or cabin), then `fleet_grey.png` (the
same without colour), `fleet_night.png`, and `page/index.html`, which opens from disk with no network.

## Make it

```
node tools/build.cjs        every sheet and record, about ten seconds
node tools/build.cjs 3,4    only these dashes, on the pieces already made
node tools/contact.cjs      the pictures
node tools/page.cjs         the page's data
node tools/check.cjs        every rule; the last line is RESULT: PASS or FAIL
node tools/check.cjs --prove   breaks each rule once and shows the check sees it
```

Node only, nothing to install. The shared instruments are read from `docs/art/helm-instruments`
(`git lfs pull` first: a PNG of about 130 bytes is a pointer).

| Path | What it is |
|---|---|
| `dashes/*.cjs` | the drawing of each dash, her places, her paints, her damage |
| `lib/px.cjs` | the pixel canvas, the closed palette, PNG in and out |
| `lib/mat.cjs`, `house.cjs`, `open.cjs` | boards, steel, moulding; the parts of a wheelhouse; the side of an open boat |
| `lib/wheels.cjs`, `pieces.cjs` | the wheels, levers, bare instruments, phone keys and proposals |
| `lib/dash.cjs` | states, trim, plates, tiles, caps: from a drawing to its sheets |
| `sheets/dashes`, `data/dashes` | one dash's sheets, and its record |
| `sheets/pieces`, `data/pieces` | the loose pieces, in the form `hh.helm-piece/1` |
| `data/palette.json` | every ramp, shared and added, and each paint's colours |
| `page/compose.js` | the one drawing order, used by the page, the pictures and the checks |
| `reference/` | the ferry's cabin and paints, kept because her rig is on another branch |

## The parts of a dash

Drawn back to front:

1. **`panel`** 1280 x 144, states stacked downward: `day, night, off, broken`, and on open boats `wet, wet_night`.
   Open boats are clear above the rail, so the sea shows. Windows wider than 1280 repeat the 64 wide
   **`tile`** (left cell to port, right cell to starboard).
2. **`sill`**, lobster boats and cargo ships only: 1280 x 8 over the panel's top rows, one for each house.
3. **`trim`**, cropped, placed at its `at`. It wears the default paint. For another, swap the four colours of
   each row for hers from the table: `day`, `night`, and the near and far reach of the panel lamp.
4. **`line`**, lobster boats: greys to multiply by the hull's own stripe colour (`ramp` = its place in the hull's paint table). Left out where the paint is not known.
5. **`ledge`**, and **`owned`** in its place on that owner's boat: what stands on the ledge, lit in flat steps by night.
6. **`caps`**, 16 wide, at the screen's edges.
7. In each place a **plate**: `seat_<w>` under an instrument whose place says `seat`, or `blank_<w>` where
   nothing is fitted. Plates are 64, 88, 112 and 120 wide and sit centred in the place.
8. The **instrument**, `_bare`: the shared piece without its plate, same cells, frames, parts and ids plus `_bare`.
9. The **wheel**, 256 wide, always in the middle.

Tiller boats have a `stern` instead, 384 x 96, behind the arm. Its record gives the 384 x 256 card it sits on
and the pivot for the clamp. The water scooter and the small sloop are cards, both proposals.

Each record has three lists. `now` uses only kinds the game places today, in widths it accepts. `full` is a
proposal. `phone` is at most 1120 wide; `phone_drops` says what goes first.

## The wheels

| Id | Spokes | Frames | Full turn | On |
|---|---|---|---|---|
| `wheel_bare` (the shared one) | 8 | 24 | 192 | 5 |
| `wheel_steel3` | 3 | 32 | 96 | 3 |
| `wheel_knob3`, wooden knob on the king spoke | 3 | 32 | 96 | 4 |
| `wheel_brown3` | 3 | 32 | 96 | 10, 13 to 18, 33, 34 |
| `wheel_ship3` | 3 | 32 | 96 | 19, 20, 32 |
| `wheel_sport3`, drilled | 3 | 32 | 96 | 6, 23, 25, 27 |
| `wheel_sport6` | 6 | 16 | 96 | 7 |
| `wheel_grip3` | 3 | 32 | 96 | 8, 9, 22 |
| `wheel_yacht3` | 3 | 32 | 96 | 21, 26, 28, 29 |
| `wheel_ring6` | 6 | 16 | 96 | 30 |
| `wheel_schooner8` | 8 | 24 | 192 | 35 |

A plain rim looks the same at every angle, so it stands in the body and only the spokes turn.

## The dashes

| No | Dash | What tells her |
|---|---|---|
| 1 | Outboard dory | bare weathered planks, a narrow tombstone transom, an oak cap worn pale; nothing else |
| 2 | Punt | a wide square painted transom with its own motor board, square knees and a bench; the upgraded one varnished, with a chrome handle |
| 2 b | Punt, upgraded | the same transom, varnished and trued, a chrome handle and a cleat pad |
| 3.01 to 3.19 | Lobster boats, a dash each | one table, `B` in `dashes/03-lobster.cjs`: panel stuff, wheel, lever and its side, gauge order, trim, ledge. Inshore fewer dials, offshore the fuller set. The base comes from the boat: the cabins' plywood, the house's off-white, wood or her trim; her strong colour is an accent |
| 4 | Cape boat | a cork board in a dark wood frame, red breakers, a worn steel wheel with a wooden knob, the lever hard by it, a patch where something was taken out |
| 5 | Console skiff | a plain white box standing on bare boards in the open, a stripe across it, a low screen, one lever on its side |
| 6 | Sport skiff | one smooth grey face, leaning in at the shoulders, chrome legs at each side, a drilled chrome wheel; two levers on the twin |
| 7 | Second sport skiff | a screen that wraps right round her with glass wings down each side, a black panel in a white shell, a radar pod, a six-spoke wheel |
| 8 | Inflatables | a narrow pod between two great soft tubes, a small fat-gripped wheel, the lever to starboard |
| 9 | Mussel boat | the console jammed in the starboard corner, a blue-cushioned bench running away to port, a teal screen beside a small wheel |
| 10 | Side dragger | green tongue-and-groove and tired brown boards, three wide panes, the oldest gear in the fleet, the stair to port, a chart always out |
| 11 | Oyster skiff | straight wall sides under a wide flat rail, a slatted crate at one hand, tongs at the other |
| 12 | Lease scow | painted steel with a bare alloy cap, a steel helm box to port, a red tank, the foot of the davit |
| 13 | Purse seiner | three wide panes, a bright varnished front, the fish-finding gear given the room: the sonar has the whole starboard end |
| 14 | Scallop dragger | the same room as the seiner in chipped blue-grey steel: welded seams, primer showing, the winch controls hard by the wheel |
| 15 | Stern trawler | every gauge in its own square wooden box along a deep joinery shelf, a radio rack at the starboard end, a broad stair to port |
| 16 | Second stern trawler | one flush dark dash, its ends leaning out with the house, posts that flare, no boxes at all |
| 17 | Harbour tug | bright varnish and brass, five tall panes, the radar in the biggest box, the winch and hook controls in ochre by the levers |
| 18 | Lifeboat | a thick grey sealed top rounded over at every edge, orange hand rails to hold in a seaway, a round radar, an orange radio |
| 18 b | Lifeboat, upper station (proposal) | a bare white box on the roof: wheel, compass, levers, nothing that a sea could wreck |
| 19 | Coastal packet and her small sisters | one long pale oak console with lit panels let into it, brass engine lever, carpet beyond, signal rods on the wall |
| 20 | Tanker and her large sisters | the widest console of all, steel-topped from wall to wall, seven panes over it, a bank of cargo lamps |
| 21 | Expedition yacht | one curve of glass, a black console with leather ends curving round the helm, a teak chart table to port |
| 21 b | Expedition yacht, fly station (proposal) | a small black pod under the hard top, off to starboard: compass, levers, a repeater |
| 22 | Yacht tender | a neat small white pod with almost nothing on it, a dark glass, clean grey tubes curving close round |
| 23 | Bowrider | a black pod hard over to starboard under a visor, its gauges behind one long lens; to port the way through to the bow and the other seat's locker |
| 24 | Water scooter (proposal) | handlebars over a bright cowl, one round dial in the pad |
| 25 | Go-fast | a low black panel sweeping from seat to seat, a lens before each, four tall sticks to port of the wheel, her own deck colour at each shoulder |
| 26 | Express cruiser | two screens side by side to port of the wheel, the helm hard over to starboard, the wet bar's stone edge and tap at the left |
| 27 | Sport fisher, open bridge | a white pod high in the open, one wide flush screen across the whole of it, a seat rail each side |
| 28 | Sport fisher, closed bridge | glass wrapping right round to her elbows, dark teak and a deep roll of tan leather |
| 29 | Motor yacht | near-black teak from wall to wall, two screens in a single bezel straight ahead, one stout post in the middle of the glass, bright leather cheeks |
| 30 | Large sloop | a great thin leather wheel on its own pedestal, her twin beyond it to port, a slim pod with the wind first, teak underfoot |
| 31 | Small sloop (proposal) | a white pedestal with the compass in its head and the rim of a thin wheel in front |
| 32 | Car ferry | the wheel dead centre with a post right behind it, a radar at each end, three red levers to port, everything even-handed |
| 33 | Landing craft | bolted grey plate with the corners cut, levers to port, the chart table at the port hand and the stair at the other, an ochre ramp control |
| 34 | Lobster collector | a tidy cream-panelled dash with red-brown edges, the slip table and its cash box to port, a lamp for each live tank, the companion to starboard |
| 35 | Schooner | no panel at all: a great oak wheel before its box, a wooden binnacle with a brass hood, a coil on the pin rail, open deck |

None, on purpose: the rowing dory, canoe, kayak, sailing dinghy and deck barge.

## Where the brief and the rigs differ

- **The fleet's three-spoke wheel is not evenly spaced.** Its rig spokes stand at 0, 180 and 270 degrees, a T,
  so one gap does not repeat. They are drawn evenly here, as the brief's 32 and 96 frames need. The count matches.
- **The second sport skiff's rig has six spokes.** Her wheel follows it.
- **The interior rig draws a four-spoke wheel** in the lobster and Cape cabins. The older dashes have three, and
  the brief says to follow those.
- **The scallop dragger's rig has the seiner's sonar box.** Her `now` list keeps a blank there; her full one
  gives the room to the winch.
- **The sister ships have panes of their own.** Counted from inside: the fuel and island coasters show two and the
  reefer five, so they share 19. The cargo, container and oil ships show six and share the tanker's 20.
- **Some rigs draw no wheel, or no spokes:** the mussel boat, the tender, both sport fishers and the schooner.
  Their wheels are proposals, and so is the mussel boat's lever.

## Checks

The palette is closed: the shared ramps, the added ones, and for each colour a night tone and two lamp tones.
Alpha is 0 or 255, there are no lone pixels or keylines, and no sheet is over 2048. Any two dashes differ in at
least 15% of the strip when each is reduced to flat part classes; the nearest pair is printed. The check also
fails on a repainted copy and on today's one strip used for boats 3 and 4.

Panes are counted from the rig where it publishes them, by eye elsewhere; the check prints which.
Memory is 6 to 11 MB for most strips, under 4 for the cards and tillers. The go-fast (12.1) and the schooner (13.9) are over the aim of 12.
