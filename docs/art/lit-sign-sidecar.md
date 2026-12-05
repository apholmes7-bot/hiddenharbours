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
    "daySprite": "coffeeBoard.png",
    "glowSprite": "coffeeBoard_glow.png",
    "colours": ["#ff3048", "#40e8ff"],
    "castColour": "#40e8ff",
    "radiusM": 2.5,
    "strength": 0.8,
    "castOffsetM": [0, 0.4],
    "castHeightM": 2.2,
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
| `colours` | The glow's main colours, `#rrggbb`. |
| `castColour` | The light the sign throws round it. Leave out to use the style's lamp kind. |
| `radiusM`, `strength` | The cast light's reach in metres and its strength. 0 or left out = the lamp kind's default. |
| `castOffsetM`, `castHeightM` | Where the cast light hangs from the sign's pivot, and how high, in metres. |
| `schedule` | `always`, `night`, or `openingHours` (lit at night between `open` and `close`; a close at or before the open runs past midnight). |
| `type` (lamps) | `sodium`, `metalHalide`, `led`, `fluorescent`, `incandescent`, `neon`, `navigation`. |
| `fromM`, `toM` (string lights) | End points in metres: x, y on the ground, z height. `sagM` is the droop at the middle. Bulbs repeat `colours` in order. |

A string of bulbs is drawn by the game at native pixel size: a one-pixel wire in one flat dark tone between the two
ends, and each bulb a 2x2 block of art pixels hanging just under it. The string casts ONE soft warm-white pool under
its middle (the ground pools are a small budget near the camera; a pool per bulb would take the real lamps' slots).
Bulb size, wire tone, pool colour and pool strength are fields on the string's record with those defaults; the
sidecar does not need to name them.

A neon sign's cast light is meant as a small wash in the sign's colour on the wall and ground just below it, within
about a metre: a short reach, a low hang, an offset below the board, and wall-mounted so none of it falls back onto
the letters.

An unknown word is refused with the record's id, never guessed.
