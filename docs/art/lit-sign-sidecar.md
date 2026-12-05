# Night lighting sidecar: lit signs, typed lamps, strings of bulbs

An art kit that draws signs that light up, lamp fittings, or strings of bulbs ships one JSON sidecar beside its
pictures. Lamps and light pools are never painted into the art: the game draws the glow and casts the light.

Read by `LitSignSidecar` (`Assets/_Project/Code/Art/LitSignSidecar.cs`). Each sign becomes one `LitSignDef`
(one file per sign). Colours of lamp kinds live in `Assets/_Project/Resources/LampPalette.asset`.

## Rules for the glow picture

- Same size, rect and pivot as the day picture (a test checks it).
- Transparent except what burns: tubes, letters, a lit face. Flat full-bright colours, every pixel fully opaque or
  fully clear. No halo, no soft edge, no dots, no outline. Letters at native pixel size.

## Shape

```json
{
  "version": 1,
  "litSigns": [ {
    "id": "sign.example_coffee_board",
    "style": "neon",
    "era": "contemporary",
    "daySprite": "coffeeBoard.png",
    "glowSprite": "coffeeBoard_glow.png",
    "colours": ["#ff3048", "#40e8ff"],
    "castColour": "#009eff",
    "radiusM": 0.6,
    "strength": 0.22,
    "castOffsetM": [0, -0.5],
    "castHeightM": 0.9,
    "schedule": "openingHours",
    "open": 6,
    "close": 23
  } ],
  "lamps": [ { "id": "lamp.example_canopy", "type": "metalHalide", "atM": [1.5, 2.0] } ],
  "stringLights": [ {
    "id": "lights.example_patio",
    "fromM": [0, 0, 2.4], "toM": [6, 0, 2.4], "sagM": 0.3,
    "bulbs": 12, "colours": ["#ff4040", "#40ff60", "#4080ff", "#ffd040"]
  } ]
}
```

| Field | Meaning |
|---|---|
| `id` | Stable, append-only. `sign.`, `lamp.`, `lights.` then snake_case. |
| `style` | `neon` (tubes), `backlitBox` (a face lit from inside), `lampLitBoard` (a board lit by lamps over it). The glow brightness and the default cast differ by style. |
| `era` | The building's era: `rustic`, `mid` or `contemporary` (default). A rustic sign must be `lampLitBoard`; a mid sign may not be `neon`. A mismatch is refused. |
| `colours` | The glow's main colours, `#rrggbb`. |
| `castColour` | The light the sign throws round it. Leave out: a neon sign casts its first tube colour, other styles their lamp kind. |
| `radiusM`, `strength` | The cast light's reach in metres and its strength. Left out = 0.6 m and 0.25, a faint tint (not the lamp kind's pool). |
| `castOffsetM`, `castHeightM` | Where the cast light hangs from the sign's pivot, and how high, in metres. |
| `schedule` | `always`, `night`, or `openingHours` (lit at night between `open` and `close`; a close at or before the open runs past midnight). |
| `type` (lamps) | `sodium`, `metalHalide`, `led`, `fluorescent`, `incandescent`, `neon`, `navigation`. |
| `fromM`, `toM` (string lights) | End points in metres: x, y on the ground, z height. `sagM` is the droop at the middle. Bulbs repeat `colours` in order. |

A string of bulbs is drawn by the game at native pixel size: a one-pixel wire in one flat dark tone between the two
ends, and each bulb a 2x2 block of art pixels hanging just under it. The string casts ONE soft warm-white pool under
its middle (the ground pools are a small budget near the camera; a pool per bulb would take the real lamps' slots).
By day the wire sorts with the world's decor by the ground line under its middle (a thin overhead prop, behind
anything nearer the camera); at night it takes the top draw order, after the ground pools. Bulb size, wire tone, day
order, pool colour and pool strength are fields on the string's record with those defaults; the
sidecar does not need to name them.

## Signs follow the building's era

Rustic and old places (the island store, the fish shed, the cottages) keep a painted board lit by one warm lamp:
`era: rustic`, `style: lampLitBoard`. Neon, backlit boxes, LED and metal-halide light are for contemporary places:
the plaza, a gas station, a vehicle dealer. Strings of bulbs may hang anywhere, any era.

## Recommended cast values

A sign's cast light is a faint tint on the wall and planks right beside and below it, so the eye goes to the letters,
not the wash. The ground light MULTIPLIES what is under it, so a pale cast colour over warm planks turns mint or grey:
use a saturated colour, and for cyan lean it toward blue (`#009eff` rather than `#40e8ff`) so the planks read
cyan, not green.

| Style | `strength` | `radiusM` | `castOffsetM` y | `castHeightM` |
|---|---|---|---|---|
| `neon` | 0.15 to 0.3 | 0.5 to 0.8 (about the board's width) | -0.4 to -0.6 (below the board) | 0.8 to 1.2 |
| `backlitBox` | 0.2 to 0.4 | 0.6 to 1.0 | -0.4 to -0.8 | 0.8 to 1.5 |
| `lampLitBoard` | 0.3 to 0.6 | 0.8 to 1.5 | -0.3 to -0.6 | 1.5 to 2.5 |

Keep the sign wall-mounted (the record's wall facing) so none of its light falls back onto the letters. Above about
0.4 a sign's wash reads as a spotlight.

An unknown word is refused with the record's id, never guessed.
