# Home furniture, pass 1

What the houses of St Peters, the hall, the school and the surgery are furnished with. It extends the tavern's furniture kit: the same builders,
ramps, 40 degree camera and look pass, so a piece from either stands beside the other. Kitchen and washroom fixtures are the appliance kit's own,
and beside its sink and stove stand two more of each (`sinkApron`, `sinkPump`, `stoveEnamel`, `stoveLittle`) on the same footprints.

![Sitting and eating](review/sheet-1-sitting-eating.png)
![Every piece at its eight facings](review/sheet-8-eight-facings.png)

## Run it (Node 18 or newer, no packages)

```
node docs/art/rigs/home-furniture-1/bake.cjs [--all] [--out folder]   # sheets/ and manifest.json; --all bakes every colourway
node docs/art/rigs/home-furniture-1/review/sheet.cjs                  # review/sheet-*.png
node docs/art/rigs/st-peters-rooms-1/checks/check.cjs                 # the checks of both kits
```

## The frame

- Plan metres: e east, n north, z up; the show face looks **south**. 32 px a metre.
- **Ground point:** the centre of the footprint on the floor. A **wall piece** hangs on the plane n = 0 and its point is on the floor under it. A piece
  that stands **on another piece** has its point at its own foot: raise it by the height of what it stands on.
- **Sheets:** `Home_<piece>_<colourway>.png`, eight equal cells in a row, frame k at rig dir (8 - k) % 8, as the tavern's sheets are. Frame 4 shows the
  show face to the south, 2 to the east, 6 to the west, 0 to the north. One pivot for all eight, in `manifest.json`.
- **Sorting line:** the near edge of the footprint. Rugs and mats go with the floor. A wall piece goes with the wall, before everything that stands.
- **Places** (seat, lie, stand, wash, cook, top) turn with the piece.
- **Lamps** are drawn dark. The colourway `lit` changes the glass alone; the light is the game's, at the lamp point. Fires are drawn out.
- Some wall pieces are only paint on a wall: seen from behind or edge on, their cell is empty.

## Against the brief

- The guide was forty to sixty pieces. There are more, because the pictures are pieces of their own and the hall, school and surgery each asked for
  theirs. **Every piece but one stands in a room.** The folding screen does not: the surgery is too small to walk round it.
- **Told apart** is measured from the front and on the diagonal, and the larger difference counts.
- The kit's look pass has one step the tavern's has not (`lib/draw.cjs`, `clean`): thin rails at a slant lose their stray pixels.

## Every piece

<!-- pieces -->
| piece | group | footprint (m) | high | stands | places (e, n, z) | lamp | colourways (bold: baked) |
|---|---|---|---:|---|---|---|---|
| `sofaCamel` Good sofa, camel back | sitting | 1.9 x 0.84 | 0.98 | back to a wall | seat -0.45, -0.1, 0.44 / 0.45, -0.1, 0.44 |  | **teal**, **rose** |
| `sofaMended` Old sofa, mended | sitting | 1.96 x 0.9 | 0.80 | free | seat -0.45, -0.1, 0.42 / 0.45, -0.1, 0.42; lie 0, -0.08, 0.44 |  | **brown**, **green** |
| `settle` High-backed settle | sitting | 1.7 x 0.56 | 1.30 | back to a wall | seat -0.4, -0.05, 0.44 / 0.4, -0.05, 0.44 |  | **oak**, blue |
| `daybed` Daybed | sitting | 1.96 x 0.84 | 0.78 | free | seat -0.4, -0.1, 0.48; lie 0, 0, 0.5 |  | **stripe**, **wool** |
| `armchair` Armchair | sitting | 0.84 x 0.84 | 0.96 | free | seat 0, -0.08, 0.44 |  | **rust**, **moss**, **navy**, **rose** |
| `rockingChair` Rocking chair | sitting | 0.64 x 0.9 | 1.12 | free | seat 0, -0.05, 0.42 |  | **walnut**, **green**, **white** |
| `kitchenChair` Kitchen chair | sitting | 0.44 x 0.44 | 0.90 | free | seat 0, 0, 0.45 |  | **oak**, **green**, **blue**, **cream**, **red** |
| `bench` Long bench | sitting | 1.6 x 0.32 | 0.45 | free | seat -0.45, 0, 0.45 / 0.45, 0, 0.45 |  | **pine**, **grey** |
| `stool` Three-legged stool | sitting | 0.34 x 0.34 | 0.42 | free | seat 0, 0, 0.42 |  | **pine**, **red** |
| `childChair` Child’s chair | sitting | 0.32 x 0.32 | 0.60 | free | seat 0, 0, 0.28 |  | **red**, **yellow** |
| `tableSquare` Square table | eating | 0.9 x 0.9 | 0.75 | free | top 0, 0, 0.75 |  | **cloth**, **bare**, **oil** |
| `tableRound` Round table | eating | 1.1 x 1.1 | 0.75 | free | top 0, 0, 0.75 |  | **walnut**, **oak**, **laid** |
| `tableFarm` Family table | eating | 1.9 x 0.84 | 0.76 | free | top 0, 0, 0.76 |  | pine, **laid**, **dark** |
| `dropLeaf` Drop-leaf table | eating | 0.84 x 0.56 | 0.74 | free | top 0, 0, 0.74 |  | **oak**, **green** |
| `sideTable` Little side table | eating | 0.48 x 0.48 | 0.58 | free | top 0, 0, 0.58 |  | **walnut**, blue |
| `bookcase` Bookcase, crammed | living | 1.2 x 0.32 | 1.72 | back to a wall |  |  | **white**, walnut |
| `bookShelfLow` Low bookshelf | living | 0.9 x 0.3 | 0.84 | free | top 0, 0, 0.84 |  | **blue**, **pine** |
| `writingDesk` Writing desk with a hutch | living | 1.1 x 0.6 | 1.22 | back to a wall | stand 0, -0.7, 0; top 0, -0.1, 0.76 |  | **oak**, green |
| `sewingMachine` Treadle sewing machine | living | 0.9 x 0.48 | 1.04 | free | stand 0, -0.6, 0 |  | **red**, **sky** |
| `radio` Wireless set on its stand | living | 0.6 x 0.36 | 1.00 | back to a wall |  |  | **walnut**, **cream** |
| `longClock` Standing clock | living | 0.48 x 0.3 | 2.05 | back to a wall |  |  | **walnut**, **oak** |
| `organ` Parlour organ | living | 1.24 x 0.6 | 1.42 | back to a wall | stand 0, -0.7, 0 |  | **walnut** |
| `parlourStove` Parlour stove | living | 0.6 x 0.56 | 0.95 | back to a wall | cook 0, -0.6, 0; fire 0, -0.28, 0.42 |  | **iron**, **green** |
| `floorLamp` Standing lamp | lamps | 0.4 x 0.4 | 1.55 | free |  | 0, 0, 1.36 | **green**, **rose**, **lit** |
| `oilLamp` Oil lamp | lamps | 0.18 x 0.18 | 0.42 | on another piece |  | 0, 0, 0.26 | **blue**, **red**, **lit** |
| `tableLamp` Table lamp | lamps | 0.26 x 0.26 | 0.48 | on another piece |  | 0, 0, 0.36 | **cream**, **rose**, **lit** |
| `hangingLamp` Lamp over the table | lamps | 0.4 x 0.4 | 2.30 | on another piece |  | 0, 0, 1.08 | **green**, **white**, **lit** |
| `rugWoven` Woven rug | rugs | 1.9 x 1.3 | 0.01 | floor, walked on |  |  | **red**, **blue**, **moss** |
| `rugHooked` Hooked rug: a boat | rugs | 1.4 x 1 | 0.01 | floor, walked on |  |  | **boat**, **night** |
| `rugBraided` Braided oval rug | rugs | 1.7 x 1.1 | 0.01 | floor, walked on |  |  | **warm**, **cool**, **moss** |
| `hallRunner` Runner | rugs | 0.64 x 2.2 | 0.01 | floor, walked on |  |  | red, **blue**, **green** |
| `doorMat` Rope mat | rugs | 0.9 x 0.56 | 0.01 | floor, walked on |  |  | **rope** |
| `potPlant` Pot plant | living | 0.36 x 0.36 | 0.75 | free |  |  | **green**, **bloom** |
| `plantStand` Plant stand, three shelves | living | 0.9 x 0.5 | 1.15 | back to a wall |  |  | **white**, **green** |
| `vaseFlowers` Jug of flowers | living | 0.2 x 0.2 | 0.36 | on another piece |  |  | **mixed**, **white** |
| `woolBasket` Basket of wool | living | 0.44 x 0.36 | 0.38 | free |  |  | **mixed** |
| `toyBox` Toy box, open | living | 0.76 x 0.54 | 0.66 | free |  |  | **red**, **blue** |
| `dogBed` Dog’s bed | living | 0.84 x 0.6 | 0.20 | floor, walked on | lie 0, 0, 0.1 |  | **plaid**, sack |
| `bedIronSingle` Iron bed, single | sleeping | 0.96 x 2 | 1.05 | back to a wall | lie 0, 0, 0.55; stand 0.88, 0, 0 |  | **patch**, **stripe**, **star**, wool, **rose**, **grey**, **white** |
| `bedIronDouble` Iron bed, double | sleeping | 1.44 x 2.06 | 1.05 | back to a wall | lie 0, 0, 0.55; stand 1.12, 0, 0 |  | patch, **stripe**, star, **wool**, rose, grey, white |
| `bedWoodSingle` Wooden bed, single | sleeping | 1 x 2.04 | 1.06 | back to a wall | lie 0, 0, 0.55; stand 0.9, 0, 0 |  | **patch**, stripe, star, wool, **rose**, **grey**, white |
| `bedWoodDouble` Wooden bed, double | sleeping | 1.5 x 2.1 | 1.06 | back to a wall | lie 0, 0, 0.55; stand 1.15, 0, 0 |  | **patch**, stripe, **star**, wool, **rose**, grey, white |
| `bunk` Boat hand’s bunk | sleeping | 2.04 x 0.84 | 0.86 | back to a wall | lie 0, 0, 0.6; stand 0, -0.75, 0 |  | **wool**, **navy** |
| `cot` Child’s cot | sleeping | 0.72 x 1.36 | 0.86 | free | lie 0, 0, 0.45; stand 0.75, 0, 0 |  | **white**, blue |
| `nightTable` Bedside table | sleeping | 0.44 x 0.4 | 0.62 | free | top 0, 0, 0.62 |  | **walnut**, **white**, **crate** |
| `chestDrawers` Chest of drawers | sleeping | 0.96 x 0.48 | 0.94 | back to a wall | top 0, 0, 0.94; stand 0, -0.6, 0 |  | **pine**, **blue**, **cream**, **walnut** |
| `wardrobe` Wardrobe | sleeping | 1.04 x 0.56 | 1.95 | back to a wall | stand 0, -0.7, 0 |  | **blue**, **pine**, **walnut**, **mirror** |
| `blanketBox` Blanket box | sleeping | 1 x 0.48 | 0.50 | free | seat 0, 0, 0.5 |  | **green**, **pine**, **red** |
| `washstand` Washstand, jug and bowl | sleeping | 0.76 x 0.44 | 1.10 | back to a wall | stand 0, -0.6, 0; wash 0, -0.6, 0 |  | **white**, **pine** |
| `plateDresser` Dresser with plates | kitchen | 1.24 x 0.48 | 1.98 | back to a wall | stand 0, -0.6, 0 |  | **green**, **cream**, **pine** |
| `jarShelf` Preserve shelves | kitchen | 1 x 0.34 | 1.75 | back to a wall | stand 0, -0.55, 0 |  | **full**, **low** |
| `breadTable` Bread table | kitchen | 1 x 0.6 | 0.92 | free | stand 0, -0.65, 0; cook 0, -0.65, 0 |  | **pine**, **green** |
| `flourBin` Flour bin | kitchen | 0.48 x 0.44 | 0.72 | free |  |  | **cream**, **white** |
| `kitchenDresserLow` Kitchen cupboard and board | kitchen | 1.2 x 0.54 | 0.92 | back to a wall | stand 0, -0.62, 0; top 0, 0, 0.88 |  | white, **blue**, sage, red |
| `icebox` Ice box | kitchen | 0.64 x 0.54 | 1.20 | back to a wall | stand 0, -0.62, 0 |  | **oak**, **white** |
| `sinkApron` Deep white sink with a curtain under it | kitchen | 1 x 0.6 | 1.17 | back to a wall | stand 0, -0.62, 0; wash 0, -0.62, 0 |  | **blue**, **red**, **sage** |
| `sinkPump` Zinc sink with a hand pump | kitchen | 1 x 0.6 | 1.17 | back to a wall | stand 0, -0.62, 0; wash 0, -0.62, 0 |  | **green**, **grey**, **red** |
| `stoveEnamel` Enamel range with a warming shelf | kitchen | 0.74 x 0.58 | 2.06 | back to a wall | stand 0, -0.61, 0; cook 0, -0.61, 0; fire -0.2, -0.29, 0.5 |  | **cream**, **green**, **white** |
| `stoveLittle` Little two-lid stove | kitchen | 0.74 x 0.58 | 2.06 | back to a wall | stand 0, -0.61, 0; cook 0, -0.61, 0; fire 0, -0.24, 0.42 |  | **iron**, **kettle** |
| `bootTray` Boot tray | hall | 0.84 x 0.36 | 0.36 | free |  |  | **two**, **small**, **one** |
| `umbrellaCrock` Crock of sticks and brollies | hall | 0.3 x 0.3 | 0.95 | free |  |  | **blue** |
| `broom` Broom and pan | hall | 0.4 x 0.24 | 1.35 | back to a wall |  |  | **corn** |
| `clothesHorse` Clothes horse | hall | 1.1 x 0.52 | 1.10 | free |  |  | **family**, **work** |
| `washTub` Wash tub and board | hall | 0.64 x 0.56 | 0.66 | free |  |  | **tin** |
| `pic_dory` Picture: a yellow dory | walls | 0.5 x 0.12 | 1.91 | hangs |  |  | **plain** |
| `pic_islet` Picture: an islet | walls | 0.563 x 0.12 | 1.91 | hangs |  |  | **plain** |
| `pic_trawl` Picture: a red boat | walls | 0.625 x 0.12 | 1.95 | hangs |  |  | **plain** |
| `pic_flowers` Picture: flowers | walls | 0.344 x 0.12 | 2.03 | hangs |  |  | **plain** |
| `pic_couple` Picture: a wedding pair | walls | 0.375 x 0.12 | 2.03 | hangs |  |  | **plain** |
| `pic_codfish` Picture: a fish, stuffed or drawn | walls | 0.594 x 0.12 | 1.87 | hangs |  |  | **plain** |
| `pic_child` A child’s drawing | walls | 0.375 x 0.12 | 1.95 | hangs |  |  | **plain** |
| `mirror` Looking glass | walls | 0.38 x 0.12 | 1.85 | hangs |  |  | gilt, **white**, driftwood |
| `wallShelf` Shelf of odds and ends | walls | 0.8 x 0.12 | 1.75 | hangs |  |  | boats, books, **tins**, medicine |
| `coatHooks` Coat hooks | walls | 0.95 x 0.12 | 1.70 | hangs |  |  | oilskins, **family**, coat, **lone** |
| `wallClock` Shelf clock | walls | 0.34 x 0.12 | 1.95 | hangs |  |  | **oak**, blue |
| `calendar` Calendar, no year on it | walls | 0.28 x 0.12 | 1.80 | hangs |  |  | **boat** |
| `mugRow` A row of mugs | walls | 0.8 x 0.12 | 1.62 | hangs |  |  | five, **two** |
| `panRow` Pans on hooks | walls | 0.8 x 0.12 | 1.70 | hangs |  |  | iron, **copper** |
| `barometer` Barometer | walls | 0.24 x 0.12 | 1.90 | hangs |  |  | **walnut** |
| `netFloats` Net and glass floats | walls | 0.9 x 0.12 | 1.80 | hangs |  |  | **green**, **cork** |
| `crochet` Crocheted hanging | walls | 0.5 x 0.12 | 1.80 | hangs |  |  | **cream**, blue |
| `oars` A pair of oars | walls | 1.7 x 0.12 | 1.85 | hangs |  |  | **red**, **blue** |
| `curtains` Curtains, a common sash | walls | 1.1 x 0.12 | 2.30 | hangs |  |  | red, **linen**, **sage**, blue, **butter**, **rose**, plaid |
| `curtainsCafe` Half curtains, a kitchen sash | walls | 1 x 0.12 | 2.30 | hangs |  |  | **red**, linen, **sage**, blue, **butter**, rose, **plaid** |
| `curtainsTall` Curtains, the hall’s tall sash | walls | 1.3 x 0.12 | 3.10 | hangs |  |  | **red**, linen, sage, blue, butter, rose, plaid |
| `netFrame` Net-mending frame | work | 1.6 x 0.56 | 1.60 | free | stand 0, -0.65, 0 |  | **twine**, **green** |
| `trapHalf` Half-built trap | work | 0.9 x 0.54 | 0.50 | free |  |  | **lath** |
| `trapStack` Two finished traps | work | 0.9 x 0.54 | 0.95 | back to a wall |  |  | **lath** |
| `buoyString` Painted buoys on a line | work | 1 x 0.12 | 1.70 | hangs |  |  | **own**, **blue** |
| `toolBoard` Tool board | work | 1.1 x 0.12 | 1.80 | hangs |  |  | **full** |
| `workBench` Work bench | work | 1.6 x 0.64 | 0.92 | back to a wall | stand 0, -0.7, 0; top 0, 0, 0.88 |  | **boat**, **plain** |
| `boatRibs` Skiff on the stocks | work | 1.4 x 3.2 | 0.95 | free | stand -1.05, 0, 0 |  | **ribs** |
| `barrelRope` Barrel of rope | work | 0.52 x 0.52 | 0.82 | free |  |  | **oak** |
| `fishCrates` Stacked fish boxes | work | 0.8 x 0.54 | 0.72 | back to a wall |  |  | **grey** |
| `cardTable` Card table, a hand laid | work | 0.84 x 0.84 | 0.72 | free | top 0, 0, 0.72 |  | **baize** |
| `chartStand` Eye chart on its stand | nurse | 0.48 x 0.32 | 1.65 | back to a wall |  |  | **marks** |
| `oilDrum` Oil drum on a cradle | work | 0.9 x 0.64 | 0.92 | free |  |  | **red**, **blue** |
| `iceBlocks` Ice in sawdust | work | 1.5 x 0.9 | 0.95 | back to a wall |  |  | **full**, **low** |
| `potatoBin` Potato bin | work | 1.1 x 0.64 | 0.70 | back to a wall |  |  | **potatoes**, **cabbages** |
| `fiddle` Fiddle on its nail | work | 0.3 x 0.12 | 1.75 | hangs |  |  | **amber** |
| `nurseCabinet` Glass-fronted cabinet | nurse | 0.84 x 0.4 | 1.75 | back to a wall | stand 0, -0.6, 0 |  | **white** |
| `couch` Examination couch | nurse | 1.84 x 0.68 | 0.92 | back to a wall | lie 0, 0, 0.7; stand 0, -0.7, 0 |  | **green** |
| `scales` Standing scales | nurse | 0.4 x 0.56 | 1.42 | free |  |  | **white** |
| `screen` Folding screen | nurse | 1.5 x 0.28 | 1.60 | free |  |  | sky, rose |
| `nurseDesk` Surgery desk | nurse | 1 x 0.56 | 0.86 | free | stand 0, -0.65, 0; top 0, 0, 0.75 |  | **white** |
| `teacherDesk` Teacher’s desk | school | 1.4 x 0.7 | 0.98 | free | stand 0, 0.65, 0; top 0, 0, 0.78 |  | **oak** |
| `pupilDesk` Pupils’ double desk | school | 1.1 x 0.84 | 0.78 | free | seat -0.27, -0.24, 0.4 / 0.27, -0.24, 0.4 |  | **oak**, **two** |
| `blackboard` Blackboard | school | 1.5 x 0.12 | 1.95 | hangs |  |  | **sums**, clean |
| `globe` Globe on a stand | school | 0.4 x 0.4 | 1.05 | free |  |  | **blue** |
| `wallMap` Map, no names on it | school | 1.1 x 0.12 | 1.85 | hangs |  |  | **island** |
| `mapRack` Rack of rolled maps | school | 0.56 x 0.36 | 1.10 | free |  |  | **oak** |
| `bookPress` Book press | school | 1 x 0.4 | 1.60 | back to a wall |  |  | **green** |
| `hallChair` Hall chair | hall | 0.44 x 0.44 | 0.86 | free | seat 0, 0, 0.45 |  | **green** |
| `chairStack` Folded chairs in a stack | hall | 0.48 x 0.84 | 1.00 | back to a wall |  |  | **green** |
| `trestle` Trestle table | hall | 2.2 x 0.76 | 0.76 | free | top 0, 0, 0.76 |  | **bare**, **supper** |
| `trestleFolded` Trestle tops, stacked | hall | 2.2 x 0.4 | 0.80 | back to a wall |  |  | **pine** |
| `lectern` Lectern | hall | 0.56 x 0.44 | 1.20 | free | stand 0, 0.5, 0 |  | **oak** |
| `urn` Tea urn | hall | 0.34 x 0.34 | 0.56 | on another piece |  |  | **steel** |
| `cupTray` Tray of cups | hall | 0.52 x 0.34 | 0.14 | on another piece |  |  | **white** |
| `bunting` Bunting | hall | 2.2 x 0.12 | 2.35 | hangs |  |  | **flags** |
| `noticeBoard` Notice board | hall | 1 x 0.12 | 1.75 | hangs |  |  | **cork** |
| `hatCounter` Serving counter | hall | 2 x 0.6 | 0.95 | free | stand 0, 0.65, 0; top 0, 0, 0.95 |  | **green** |
| `stackStove` Big hall stove | hall | 0.84 x 0.72 | 1.20 | free | fire 0, -0.36, 0.5 |  | **iron** |
| `festiveTree` Tree in a bucket | festive | 0.84 x 0.84 | 1.85 | free |  | 0, 0, 1.1 | **dressed** |
| `garlandWall` Garland | festive | 1.4 x 0.12 | 2.30 | hangs |  |  | **fir** |
| `garlandRail` Garland for a stair rail | festive | 0.12 x 2 | 0.20 | on another piece |  |  | **fir** |
| `stockings` Stockings | festive | 0.9 x 0.12 | 1.60 | hangs |  |  | **four**, **one** |
| `windowCandle` Candle for a sill | festive | 0.16 x 0.12 | 0.30 | on another piece |  | 0, 0, 0.26 | out, **lit** |
<!-- /pieces -->
