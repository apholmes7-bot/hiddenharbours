# Villager outfits kit

The owner's rule: **every non-player character wears an outfit unique from every other character AND from everything the
player can choose in character creation.** This kit audits who is dressed how today, gives every clashing character an
outfit of their own (a cut, a colour and one signature item), writes the result as game data, and renders the review
sheets. Everything comes from the repository's own data and the live character rig; nothing is typed in by hand except
the outfits themselves (`outfits.json`).

- The audit (every character, every match, the near rule): [`../../villager-outfit-audit.md`](../../villager-outfit-audit.md)
- The line-up and the creator's offer: [`review/contact-sheet.png`](review/contact-sheet.png)
- Before and after, per character: [`review/before-after.png`](review/before-after.png)

## Run it

Node 18 or later, built-ins only. No network, no Unity.

```
node docs/art/rigs/villager-outfits-kit/bake.cjs                    # data, audit, sheets, sources.json, in that order
node docs/art/rigs/villager-outfits-kit/checks/check-outfits.cjs    # the gate: PASS/FAIL per check, exit 1 on any FAIL
node docs/art/rigs/villager-outfits-kit/checks/check-outfits.cjs --strict   # also fails on any owner decision left open (none now)
```

Each step also runs alone (`data.cjs`, `audit.cjs`, `review/contact-sheet.cjs`), and each takes `--check` to write nothing
and fail if its outputs are out of date. To change an outfit: edit `outfits.json`, run `bake.cjs`, run the check.

| File | What it is |
|---|---|
| `outfits.json` | The design: 37 characters (key, name, where, role, where the look is read from, status, body, outfit, signature item, why), the owner's colour rulings, the cast-only colour ramps, and the people not dressed. The only hand-written input. |
| `lib/rig.cjs` | Loads rig 10.3 (`docs/art/rigs/character/rig10/Art/characterIsoRig10.js` + `.poses.js`) into a V8 context and refuses any other version (sha256 `d4137d83...`, the hash `CharacterContract10` pins). |
| `lib/repo.cjs` | Reads the NPCs, builds, visuals, boat owners, the creator (`CharacterBuilder10`, `CharacterContract10`, the wardrobe), `CharacterOutfits.cs` and `CharacterBuildsBuilder.cs`. Read-only. |
| `lib/colour.cjs` | The near rule's one number: mean CIE76 delta E over two ramps' aligned steps (and, for ramps of different lengths, at their closest alignment). |
| `lib/cast.cjs` | Every character before and after, as full rig builds, with structure and shown colours; the match, creator-reach, watch-list, colour-ruling and cast-only-ramp rules; registers the cast-only ramps in the kit's in-memory rig. |
| `lib/ids.cjs` | Stable names and GUIDs (md5 of a fixed string per key): a re-run always writes the same files. |
| `lib/png.cjs`, `lib/font.cjs` | A deterministic PNG writer/reader and a 5 x 7 label font. |
| `data.cjs` | Writes the `CharacterBuildDef` assets, their identity fixtures and the `NpcDef.Build` rewires. |
| `audit.cjs` | Writes the audit, `review/audit.json` and `owed/CharacterOutfits.entries.cs.txt`. |
| `review/contact-sheet.cjs` | Writes the two review sheets. |
| `checks/check-outfits.cjs` | The gate (below). |
| `bake.cjs` | All of the above in order, then `sources.json`: the sha256 of every input and output. |

## The near rule

- **Outfit** = structure + colours. **Structure** = garment, its bottom when the garment is a top, and hat.
  **Colours** = the ramp key of every garment axis visible on the front view: outfit, shirt, hat, trim (apron, stripes,
  life vest, scarf).
- Two colours are **near** when the mean CIE76 delta E (Lab, D65) over their aligned ramp steps is **at most 15**.
  Measured on the rig's ramps: slate-char 6.0, char-black 11.8, ochre-yellow 11.4, moss-slate 12.6, navy-denim 13.4,
  denim-sky 13.7 read as one colour at 32 px/m and fall inside; rust-orange 15.6, navy-plum 16.1, khaki-cream 17.0 read as
  two and fall outside.
- Two outfits **match or nearly match** when the structure is the same AND every shown colour is near.
- **The creator** lets the player pick any of its 8 bodies and then ANY key on every colour axis
  (`CharacterCreatorModel.ColourOptions`). So a character is within the creator's reach whenever a creator body has the
  same structure, whatever the colours: only a different cut takes a character out of reach.

Result: **before**, 32 matching pairs (all exact) and 33 of the 36 drawn characters within the creator's reach.
**After**, no matching pair, and no character within the creator's reach but one: Aunt Ginny and Hector Bernard are
out of it (owner, 2026-12-05); Hubert Gaudet keeps the outfit main baked for him, whose cut only the creator's cutter body
shares (open for the owner; it clears when the women's bodies go). The count still takes all 8 bodies of the committed creator; the owner is removing the four women's
bodies (`ginny`, `nan`, `packer`, `cutter`) locally, which only widens the margin.

**The owner's colour rulings** (outfits.json `rulings`): Yvette Doiron's bibs, Ione Merrow's cardigan and Hector
Bernard's oilskins must not read as the creator's Oilskins. Each colour they show is more than 15 from the Oilskins colour
on the same axis (the starter outfit Oilskins: outfit `oil`, shirt `navy`; the skipper's sou'wester: hat `oil`): Yvette
wine 71.1, red 77.4, navy 94.9; Ione orange 40.6, white 60.9; Hector drab 46.1, cream 71.0, char 75.9.

**Cast-only colours** (outfits.json `castRamps`): the creator offers every rig ramp, so Hector's oilskins are a new ramp
the creator must never offer: outfit `drab`, olive drab, `#2d3400 #3b450f #4b581c #5a6b2a #697f39` (shadow to light). It
is more than 15 from every option of every creator colour field, skin and hair included: the nearest are skin `olive`
22.3, outfit `moss` 22.3 and outfit `khaki` 23.3; the nearest villager on the outfit axis is Lucie Landry (`moss`) at
22.3. A brown tarred set was tried first and fell within 15 of the skin `deep` and hair `brown` ramps. The kit registers
the ramp in its own in-memory copy of the rig (the rig file and its pinned sha are untouched); the game gets it with owed
item 8.

## Every character and its pieces

Body = the baked preset the build stands on today (sex, age, face, hair style). Pieces = garment (+ bottom), hat.
Colours are rig ramp keys (`CharacterRamps10`), except Hector's cast-only `drab`. Every piece is already drawn by rig
10.3: **no new garment art was needed**, so `docs/art/rigs/villager-outfits-kit/` holds no art source, only that one
five-step colour ramp.

| # | Character | Where | Status | Body | Pieces | Colours | Signature item | Data |
|---|---|---|---|---|---|---|---|---|
| 1 | Aunt Ginny | St Peters | changed | ginny | pinafore, hood | outfit rust, shirt moss, hat navy | the navy hood, over a rust pinafore | `char_build.aunt_ginny` |
| 2 | Basil Samson | St Peters | kept | basil | sweater + trousers, captain | outfit char, shirt cream, hat navy | the navy captain's cap | kept |
| 3 | Hector Bernard | Nine Mile Creek | changed | skipper | oilskins, flatcap | outfit drab, shirt cream, hat char | olive drab oilskins with a cream collar and a charcoal flat cap | `char_build.hector_bernard` |
| 4 | Sam Landry | St Peters | kept | boy | sweater + trousers, watchcap | outfit navy, shirt red, hat navy | the navy toque | kept |
| 5 | Lucie Landry | St Peters | kept | girl | workshirt + trousers, no hat | outfit moss, shirt cream | the bare head and the moss work shirt | kept |
| 6 | Rose MacIsaac | St Peters | changed | cutter | pinafore, no hat | outfit wine, shirt cream | a wine pinafore over a cream blouse | `char_build.rose_macisaac` |
| 7 | Marguerite LeBlanc | St Peters | changed | packer | apron + longskirt, kerchief | outfit plum, shirt cream, hat oat, trim white | a white shop apron over a long plum skirt | `char_build.marguerite_leblanc` |
| 8 | Eileen Doiron | St Peters | changed | nan | skirt, beret | outfit moss, shirt white, hat navy | a navy beret | `char_build.eileen_doiron` |
| 9 | Junior Poirier | St Peters | changed | hand | waders, watchcap | outfit khaki, shirt red, hat char | chest waders for the flats | `char_build.junior_poirier` |
| 10 | Monique Landry | St Peters | new | cutter | oilskins, watchcap | outfit orange, shirt navy, hat teal | orange oilskins and a teal toque | `char_build.monique_landry` |
| 11 | Angus Gillis | St Peters | new | fisher | lifevest + trousers, watchcap | outfit denim, shirt slate, hat rust, trim yellow, hair ginger | a yellow life vest | `char_build.angus_gillis` |
| 12 | Theresa Gillis | St Peters | changed | packer | coveralls, kerchief | outfit sky, hat white | a white kerchief over pale blue coveralls | `char_build.theresa_gillis` |
| 13 | Dougie MacNeil | St Peters | changed | hand | apron + trousers, ballcap | outfit char, shirt red, hat teal, trim orange | an orange rubber gutting apron | `char_build.dougie_macneil` |
| 14 | Rene Chiasson | St Peters | changed | deckboss | breton + trousers, flatcap | outfit navy, shirt cream, hat char, trim red | a red-striped breton top | `char_build.rene_chiasson` |
| 15 | Paul Landry | St Peters | changed | deckboss (was skipper; moved 2026-12-19, families Q7) | workshirt + trousers, flatcap | outfit khaki, shirt sky, hat oat | an oat flat cap | `char_build.paul_landry` |
| 16 | Alban Doucet | St Peters | changed | fisher | greatcoat, watchcap | outfit navy, shirt white, hat black, trim red, hair salt | a red scarf on a navy greatcoat | `char_build.alban_doucet` |
| 17 | Odile Marchand | St Peters (the Whelps cottage) | changed | packer | cardigan + longskirt, sunhat | outfit teal, shirt cream, hat straw | a straw sun hat | `char_build.odile_marchand` |
| 18 | Hubert Gaudet | St Peters (The Dory & Lantern) | kept | hubert (skipper body) | apron + trousers, no hat | outfit char, shirt white, trim canvas | bareheaded, a canvas bar apron over a white shirt | kept (`char_build.hubert`, baked with the tavern) |
| 19 | Wendell Arsenault | Nine Mile Creek | changed | deckboss | peacoat + trousers, flatcap | outfit char, shirt white, hat rust | a rust flat cap with a charcoal pea jacket | `char_build.wendell_arsenault` |
| 20 | Claudette Boudreau | Nine Mile Creek | changed | packer | vest + skirt, no hat | outfit moss, shirt white | a moss-green quilted vest and skirt | `char_build.claudette_boudreau` |
| 21 | Lionel Cormier | Nine Mile Creek | changed | fisher | coveralls, ballcap | outfit slate, hat rust, hair brown | a rust ball cap on slate coveralls | `char_build.lionel_cormier` |
| 22 | Bernadette Pitre | Nine Mile Creek | changed | cutter | longsleeve + trousers, bucket | outfit denim, shirt ochre, hat navy | a navy bucket hat | `char_build.bernadette_pitre` |
| 23 | Leo Arsenault | Nine Mile Creek | new | skipper | oilskins, ballcap | outfit navy, shirt red, hat rust | navy oilskins and a rust ball cap | `char_build.leo_arsenault` |
| 24 | Yvette Doiron | Nine Mile Creek | new | cutter | overalls, watchcap | outfit wine, shirt red, hat navy | wine fishing bibs and a navy toque | `char_build.yvette_doiron` |
| 25 | Marie Gallant | Nine Mile Creek | new | packer | oilskins, bucket | outfit teal, shirt white, hat char | a charcoal bucket rain hat on teal oilskins | `char_build.marie_gallant` |
| 26 | Celeste Bernard | Nine Mile Creek | changed | packer | lifevest + shorts, sunhat | outfit khaki, shirt white, hat straw, trim red | a red life vest and a straw sun hat | `char_build.celeste_bernard` |
| 27 | Alma Boudreau | Nine Mile Creek | changed | nan | sweater + longskirt, kerchief | outfit char, shirt red, hat navy | a red knit jumper | `char_build.alma_boudreau` |
| 28 | Ross MacDonald | Nine Mile Creek | changed | hand | hoodie + trousers, ballcap | outfit black, shirt moss, hat oil | a yellow ball cap | `char_build.ross_macdonald` |
| 29 | Dan Peters | Nine Mile Creek | changed | fisher | tee + cropped, bucket | outfit slate, shirt ochre, hat oat, hair black | an oat bucket hat and rolled trouser cuffs | `char_build.dan_peters` |
| 30 | Mara Fenwick | Heron View golf | proposal | hand | sweater + trousers, no hat | outfit cream, shirt moss, hair grey | a moss pullover | proposal only |
| 31 | Tobin Rell | Heron View golf | proposal | hand | tee + trousers, no hat | outfit slate, shirt red, hair black | a rust polo | proposal only |
| 32 | Elsi Brindle | Heron View golf | proposal | cutter | cardigan + trousers, no hat | outfit denim, shirt cream, hair ginger | a blue cardigan | proposal only |
| 33 | Orrin Vale | Heron View golf | proposal | skipper | sweater + trousers, ballcap | outfit navy, shirt navy, hat oat, hair grey | an ochre cap | proposal only |
| 34 | Nella Tarn | Heron View golf | proposal | ginny | peacoat + trousers, no hat | outfit plum, shirt cream, hair black | a plum jacket | proposal only |
| 35 | Vey Corren | Heron View golf | proposal | hand | tee + trousers, no hat | outfit char, shirt moss, hair black | a green polo | proposal only |
| 36 | Ione Merrow | Heron View golf | proposal | nan | cardigan + trousers, no hat | outfit orange, shirt white, hair white | an amber cardigan | proposal only |
| 37 | Pell Wickett | Heron View golf | proposal | hand | sweater + trousers, ballcap | outfit cream, shirt cream, hat navy, hair sand | a blue cap | proposal only |
| 39 | Fernand Comeau | St Peters | new (2026-12-19, families batch 1) | fisher | cardigan + trousers, flatcap | outfit char, shirt sky, hat navy, hair grey | a charcoal cardigan over a blue check shirt, under a navy flat cap | `char_build.fernand_comeau` |
| 40 | Raymond Poirier | St Peters | new (2026-12-19, families batch 1) | deckboss | overalls, ballcap | outfit denim, shirt red, hat teal | denim bib overalls over a red shirt, under a teal ball cap | `char_build.raymond_poirier` |
| 41 | Gisèle Poirier | St Peters | new (2026-12-19, families batch 1) | packer | cardigan + longskirt, kerchief | outfit moss, shirt cream, hat rust | a rust kerchief over a moss cardigan and long skirt | `char_build.gisele_poirier` |

The golf visitors' proposals follow the approved look sentences in `docs/design/heron-view-golf.md`; their builds are not
changed here (see Owed 6).

## Sizes and anchors

Every figure is the rig's own cell, unscaled: **80 x 104 px = 2.5 m x 3.25 m at 32 px/m**, scale 1, ¾ view at 40°
elevation, front (dir 4), idle frame 0, day. The **pivot is (40, 90)**, the ground point between the feet; every figure
of the cast lies inside x 30..49, y 43..94 of the cell. Alpha is 0 or 255 only; no pixel is dithered (`DITHER.used` is
false); no silhouette pixel is a keyline colour (#1a1c22, #101d21). The review sheets crop each cell to x 8..71, y 40..95
(the pivot lands at (32, 50) of the crop) and add one flat label colour on mid-green #6b8f55 and mid-grey #808080.

## The data

- **25 `CharacterBuildDef` assets** in `Assets/_Project/Data/Characters/VillagerBuilds/` (one per changed or new
  character, id `char_build.<key>`, a stable GUID), each with its identity fixture in
  `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/`. Not in `Data/Characters/Builds`: that folder is the creator's
  catalog (and `HeronViewCatalogTests` pins it at 19).
- Each build names the character's **body** (`Preset` + `Visual`: a preset the editor already bakes, the same one the
  character stands on today) and the outfit's **colour keys**. The cut is baked art (ADR 0029), so the garment and hat
  are baked art (Owed 1); a baked outfit's build names the outfit's own `Preset` and `Visual` on the same asset, so the id never changed.
  `HectorBernardBuild` names the cast-only `drab` ramp (item 8).
- **10 `NpcDef.Build` rewires** (Monique Landry, Angus Gillis, Theresa Gillis, Dougie MacNeil, Rene Chiasson, Paul Landry,
  Alban Doucet, Odile Marchand, Lionel Cormier, Bernadette Pitre). Each wears its own outfit once that outfit is
  baked (Owed 1).
- A new EditMode test, `Assets/Tests/EditMode/VillagerBuildContentTests.cs`: ids, bodies, ramps, the creator never offers
  a villager build, and every NPC wearing one wears its own.

## What already existed

- Rig 10.3 draws every garment, bottom, hat and colour used here (pinafore, overalls, skirt, longskirt, waders, oilskins, lifevest,
  coveralls, breton, greatcoat, cardigan, peacoat, vest, longsleeve, hoodie, tee, cropped, shorts, sweater, workshirt;
  kerchief, beret, watchcap, ballcap, flatcap, sunhat, bowler, bucket, hood, captain).
- The way to bake a new cut: Basil's outfit A (`CharacterOutfits.All` + `CharacterOutfitsBuilder`, menu
  `Hidden Harbours > Art > Import (after a new drop) > Build Character Outfits (skin + build)`).
- `CharacterBuildDef`, `CharacterRamps10`, the identity ledger and its additions folder, `CharacterBuildsBuilder` (its
  presets and cast mapping).
- Angus Gillis is Monique Landry's deckhand: her sternman (`limited-licences-and-crewing`; the St Peters living economy
  Q1 ruled yes).

## Owed

1. **The cut (baked).** `CharacterOutfits.All` carries the clothes half of all 25 outfits `lib/bakeplan.cjs` plans
   (garment, bottom, hat, outfit, shirt, hatCol); the person stays the base preset's, so `CharacterOutfitsTests` holds. The
   outfits bake made each visual (`<Stem>Iso`) and skin (`charskin.<key>`); `CharacterBuildsBuilder.VillagerOutfitBuilds`
   links the existing `VillagerBuilds/<Name>Build.asset` (same id, never a second asset), and `data.cjs` moved its `Preset`
   and `Visual` to the outfit. Where a build keeps a person colour the base does not have (Angus Gillis' ginger hair and
   yellow trim, Dougie MacNeil's orange trim, Rene Chiasson's and Alban Doucet's red trim, Alban's salt hair, Lionel
   Cormier's brown hair), `CastFigureColours` paints it over the outfit at run time (`CharacterBuilder.TryRepaint`).
   `bottom` is clothes (2026-12-08): the rig draws it as the lower garment of a top, the creator offers it with the
   garment and hat, and the clothing schema has a slot for it, so `CharacterOutfitsTests` no longer holds it to the base
   and the six outfits that change it (Marguerite LeBlanc, Odile Marchand, Claudette Boudreau, Celeste Bernard, Alma
   Boudreau, Dan Peters) are baked; Marguerite, Celeste and Dan keep a person colour of their own (white trim, red trim,
   black hair) painted at run time. Hector Bernard is baked with the cast-only `drab` ramp (item 8).
   **The scenes.** St Peters and Nine Mile Creek hold each placed villager's visual themselves, so the outfits reach them
   through the named layer-refresh step `VillagerOutfits` (`VillagerOutfitsRefresh`, menu `Hidden Harbours > World >
   Villager Outfits (dry run)`), which re-points `_visual` and the first cell and places `CastFigureColours` where needed.
2. **Tests that pin today's counts.** The villager outfits stay out of `CharacterBuildsBuilder.Presets` and
   `Data/Characters/Builds`, so `HeronViewCatalogTests` is untouched; the skin-count pins were re-counted from the data.
3. **NPC rows.** Hubert Gaudet came to main with the tavern, his `NpcDef` and his own baked outfit (`char_build.hubert`,
   `charskin.hubert`); he keeps it. Its cut (apron over trousers, bare head) is also the creator's cutter body, one of
   the four women's bodies being removed, so the check lists him as an open decision, not a failure. The retired Nine Mile Creek fisher who sells his licence has no name yet, so his row is left out (owner, 2026-12-05):
   outfit, build and `NpcDef` follow once he is named.
4. **Builder-owned NPCs.** `CharacterBuildsBuilder.CastMapping` names the outfit key for Aunt Ginny, Rose MacIsaac,
   Marguerite LeBlanc, Eileen Doiron, Junior Poirier, Wendell Arsenault, Hector Bernard and Claudette Boudreau.
5. **Skippers on deck.** `data.cjs` points Leo Arsenault, Yvette Doiron, Marie Gallant, Celeste Bernard, Alma Boudreau,
   Ross MacDonald and Dan Peters at their outfit visuals.
6. **Golf visitors.** The eight proposals are a golf-lane change (`HeronViewGolferColours` needs a core preset).
7. **The creator's women's bodies** are being removed locally by the owner; nothing here depends on it.
8. **The cast-only ramp `drab` (done).** The rig file is pinned, so it is not edited: `CharacterOutfits.CastRamps`
   installs the ramp into the editor's own copy of the rig (its `OUTFITS` table and `OPTIONS.outfit`), as `lib/cast.cjs`
   does for this kit, the builder tables were re-baked so `CharacterRamps10` carries `ramp.outfit.drab`, and
   `CharacterBuilderContractBaker.CastOnly` lists `("outfit", "drab")`, so the creator refuses it and the cast may wear it.
   `data.cjs` writes `Outfit: drab` on `HectorBernardBuild`.

## Known limits

- At 32 px/m some cuts differ by little more than a collar and a hem: work shirt, tee and sweater in the same colours read
  close (Pell Wickett's cream pullover and cap against the creator's deckhand body; Basil Samson and Pell share a cream
  sweater under different hats, listed on the audit's watch list).
- The rig draws each material's darkest shading step and the boot sole on the silhouette's edge (at most 11% of any
  figure's edge); that is tone, not a ring, and the check fails a figure at 25%.
- The rig has no teal or plum shirt ramp, and a jacket's legs take the jacket's colour, so two golf sentences are drawn
  with the nearest ramp (Vey: moss for teal; Nella: plum legs under the plum jacket).
