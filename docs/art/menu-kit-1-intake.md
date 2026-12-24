# Menu kit 1: intake note

Source: `docs/art/rigs/ui/menu-kit-1/`. The title page and its "Start again?" card are in the game (`Assets/_Project/Art/UI/Resources/Title`, dawn only); the hour, the slide and its speed are in `Data/Resources/Title/TitlePicture.asset`. The other pages, dusk and rain are still only here.

## What replaces what

| In the game today (`Assets/_Project/Code/UI/`) | From the kit |
|---|---|
| `Shell/TitleScreen.cs`: plain column of words | `title/` four layers, `title_words_4` (3 on the phone), `title_wave_4`, `paper_slip` with `mark_point`, `paper_tag` for the saved day |
| `Shell/PauseMenu.cs` | `paper_page`, `tape_30`, `paper_slip`, `mark_point` |
| `Shell/SettingsSheet.cs` | `paper_page`, `mark_float` on a drawn line, `icon_sound`, `icon_picture`, `tick_on` / `tick_off` |
| "Start again?" in `Shell/TitleScreen.cs` | `paper_card`, `paper_warnIdle`, `paper_warn`, `mark_cross` |
| `Shell/DemoClosingCard.cs` | `paper_card`, `paper_frame`, `tape_24`, a picture cut from the dusk layers, `mark_tick` |
| `WardrobePicker.cs`, `WardrobePickerLayout.cs` | `paper_page`, `paper_card`, `paper_slip`, `paper_tag`, `folded_*`, the figure in a `paper_frame` |
| `Shell/PaperUi.cs`: flat coloured rectangles | `paper_*` as tiled nine-part sprites; border sizes in `parts/parts.json` |
| Key hints | `paper_key`, `pad_A`, `pad_B`, `pad_X`, `pad_Y`, `pad_dpad` |

`layout.json` gives each page's rectangles at 1280 x 720, 1920 x 1080, 3440 x 1440 and 844 x 390, and which edge each holds to.

## Import

- Point filter, no compression, no mipmaps, 32 pixels to the unit. `paper_*`: border from `parts.json`, mesh Full Rect, image type Tiled for edges and centre.
- `paper_warnIdle` and `paper_page` are opaque in the middle; torn edges and shadows are whole pixels without soft alpha.
- Draw the title picture at the whole scale in `layout.json` under `screens.title.sizes.*.window`: 1 at 1280 x 720 and on the phone, 2 at 1920 x 1080, 3 at 3440 x 1440. It is centred on the safe middle. On a 4:3 screen the left of the sea is cut, never the light or the wharf.
- Order back to front: 0 sea, 1 far, 2 point, 3 near. A slow slide of up to 8 picture pixels uncovers nothing.

## Picture memory

- One title layer: 1296 x 736 x 4 bytes = 3.6 MiB. Four layers, one hour: 14.6 MiB. Load only the hour shown and let it go when play begins. All three hours at once would be 43.7 MiB.
- All parts together are under 1 MiB on one sheet.
- The painting has more colours than one 256-colour palette allows; it is not a palette picture.

## Before wiring

1. The phone needs letters at 2. `Core/Art/PixelSnappedCanvasScaler.cs` would choose 1 at 844 x 390; the pages were measured at 2.
2. There is no text size setting in the game. The kit has the icon and every page measured at the larger letters, but no line for it on the settings page.
3. "Quit to desktop" on the end card is the pause page's line; the end card offers only one choice today.
4. The five week lines are proposed words. Their numbers come from the save: `DayIndex`, `CaughtSpecies` (sum of `Count`, and rows), `Photos` (rows), `Money`. Hours at sea, money earned in all and tides seen are not kept.
5. The figure on the clothes panel is drawn with character rig 13. If the game shows another rig, use the live figure in the same frame.
6. The hour of the title (dawn, dusk, rain) has no rule yet: it may follow the save's clock and weather, or stay at one.
7. The lighthouse, houses, boats and gear are drawn through the existing rigs. The workboat's dotted shading is turned flat in memory only; its rig file is untouched.

Not part of this kit: the credits page, the character creator, the demo's ending rules and the notebook's pages.
