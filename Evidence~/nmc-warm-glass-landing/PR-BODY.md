## What & why
Warm-glass night windows for the Nine Mile Creek buildings, drawn by script. Each of the 17 buildings gets its own `_glow` overlay beside its day picture, holding window glass only. Each also gets a `_lamps.json` record that lists every lamp for the game to light (the overlays paint no lamps). The buildings are the fish plant, the community hall, the office trailer, the restaurant, the fish market, the eleven wharf buildings and the shipyard boat shed. None of them is a house, so no vacant house is lit. Each building is a separate overlay, so its night windows can be switched on and off on their own.

The branch is brought up to date with main. Two fixes came with the merge:
- **A file clash.** Main now has `SetPiece_restaurant_glow.png`, the glow for the restaurant's OPEN sign, which `LitSign_nmc_restaurant_open` uses. This branch used the same name for the restaurant's window overlay. Main's sign glow is kept unchanged. The window overlay is now `SetPiece_restaurant_windows_glow.png`, with sprites `SetPiece_restaurant_windows_<n>_glow` (the `glowAs` field in `lib/buildings.cjs`). It keeps this branch's GUID. A new check, `kit.noSignClash`, stops any overlay from taking the name of a lit sign's glow.
- **The restaurant's era.** The restaurant, The Sandbar, is ruled contemporary, and the set pieces kit says the same, so its era changes from mid to contemporary. Main's re-bake of the restaurant removed its patio string lights and added the neon OPEN sign. Its lamp record now holds 3 LED lamps and the sign's 4 neon tubes, and no strings.

**Backlog item:** Nine Mile Creek night pictures (warm-glass windows)
**Pillar(s) served:** P1 Sea Has Moods (night) · P3 Living Coast
**Owning role:** art-pipeline

## How I tested
- `node docs/art/rigs/nmc-warm-glass/bake.cjs` was run against main's day pictures. Every day picture re-renders byte-identical through its own kit.
  - 16 overlays came out byte-identical to this branch's.
  - Only the restaurant's overlay and lamp record changed, because main re-baked that picture.
- `node docs/art/rigs/nmc-warm-glass/checks/check-kit.cjs --rebake`: PASS 370/370, including the re-bake of every overlay and lamp record byte for byte, the script pins and `kit.noSignClash`.
- `review/contact-sheet.cjs` was re-run in place.
- Every PNG is Git LFS. Every overlay .meta has PPU 32, point filter, no compression, no mipmaps, and one sprite per day sprite with the same rect and pivot.
- No scene, prefab or C# is touched. No `Data/` asset is touched.
- Contact picture at 2x on grey: `Evidence~/nmc-warm-glass-landing/warm-glass-2x.png` shows the restaurant, Leo's shed and the cold store, by day and by night.
- Not run: the EditMode and PlayMode suites (no editor was used). CI must be green before merging.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria (art and lamp records; the wiring is listed below)
- [x] Obeys the ten project rules
- [ ] Tests pass locally (EditMode and PlayMode not run here; CI to confirm)
- [x] If `Data/` changed: content-validation test passes (no `Data/` change)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README: the restaurant's name, its era, the lamp counts)
- [ ] Leaves a working, playable build (CI to confirm)

## Notes for reviewers
- **Nothing is wired yet.** Nothing references a `_glow` sprite or a `_lamps.json`. The per-building night switch is still owed. It must keep a house for sale dark until the player owns it, but no house is in this set.
- **The OPEN sign appears in two places.** The restaurant's lamp record lists the OPEN sign's four tubes as `neon` lamps (`fitting: sign.neon`). The sign is already lit by its lit-sign row. Whoever wires the lamp records should skip those four, or the sign will be lit twice.
- The shipyard shed's loose glass panels (a fault in the shipyard kit) stay unlit, as before.
