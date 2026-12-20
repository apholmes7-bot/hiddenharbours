# Midwinter at St Peters

GameCalendar offsets elapsed days from HighSummer 1. EarlySpring, HighSummer, TheTurn and HardWinter each last 28 days with one-based days and a seven-day week. There is no Christmas marker. Use HardWinter 10 through 18 inclusive, a week around the middle plus a weekend, leaving both shoulders plain.

HouseIsoRig projects wall, door and pane anchors into eight 32 px/m views. The village-return kit and shops have separate shells and cutaway rooms. BuildingInterior switches renderers and ground/upper prop roots. TavernFurniture uses the same 40-degree projection, wall hooks or floor pivots and separate lamp points. Use the placed facing and its projected sockets for trim, and foot Y for freestanding pieces.

SpriteLightBinder binds the aligned emitter map. SpriteLitDecor uses the packed source and intensity with the darkness gate and room stagger. TavernLamps keeps its own source gains and room lamp overlays. LampPoolSystem handles larger pools. Keep decorative points separate from the pane gains and pool budget.

StPetersLayerRefresh only patches a named layer with preconditions. Never rebuild. Seasonal presentation can follow the existing runtime renderers without changing scene text.