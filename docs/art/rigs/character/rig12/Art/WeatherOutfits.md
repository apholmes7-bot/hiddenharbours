# Weather outfits on rig 12

CharacterOutfits.All defines the rig 10 clothes. Rig12Villagers copies the 17 migrated keys over their original body presets. Install adds cast ramps and host-local BUILDS. CharacterSkinAssetBaker.BakeRig12VillagersCli uses Load9ForSkins with add-ons and ComposeV9 for the weighted mesh, ramps, skeleton and clips in Data/Characters/SkinNext. The corresponding CharacterVisualDef (*Iso) links Skin, drawn by CharacterFigurePresenter ashore and aboard. CastFigureColours can repaint hair and trim. The boy, nan and fisher rig 12 proposals have no live Iso links.

The kit already draws peacoat, greatcoat with apron-colour scarf, cardigan, sweater, hoodie, oilskins, waders, coveralls, life vest and boots. Hats include watchcap, hood, souwester, flatcap, ballcap, captain, kerchief, bucket and beret. Bare hands need mitts. Extend the knit crown, cuffed boots and coat for cold weather and give the wet-weather coat its own cut. Keep CAST10 and the pinned source unchanged.

## Refreshing the wardrobe

1. When a villager moves to Rig12VillagerKeys, set their coat, knit, scarf and work flag in the wool table in characterIsoRig12.weather.js. Use the rig's own palette names. Set the olive list for a drab work slicker. Set winterColours only for people who change colours in the cold. The scarf colour also picks out the mitts, folded brim and pom-pom. Both cuts use the greatcoat's weighted rings, with a shorter hem for work. The new scarf tail follows the chest and the pom-pom follows the head. Insert these faces before the expression groups and offset the group indices together.
2. Bake the ordinary rig 12 villager skins first. Run HiddenHarbours.Tools.RigBaking.CharacterSkinAssetBaker.BakeWinter and BakeRain separately with Unity batchmode -executeMethod and -quit. Each opens its own skin host. To refresh both sets for selected wearers use CharacterSkinAssetBaker.BakeWeatherCli with -outfitKeys ross_macdonald,hubert. Always reference the attire asset, since a refresh replaces its mesh subasset. The add-on dresses the host before the standard weighted bind and material bake. Only the mesh and ramps go into each Weather asset. Animation, face data, tools and carry tracks come from Wearer.
3. On the villager's CharacterVisualDef keep Skin as the ordinary skin and link the matching WinterOutfit and RainOutfit. Run WeatherOutfitTests. The face groups, bind poses and clip keys must agree. WeatherOutfitPlates is opt-in with HH_ATTIRE_PATH as its output directory and a redirected test save.

The presenter warms both bindings when the figure is built. At the door the routine's shelter determines which side she is on, including while held for conversation. An aboard figure is outside. Hard Winter and VisibleRain (including local squalls) supply the default reading. Rain wins over cold. A stand can implement the Core interface IAttireWeather to supply a local reading for its figure. There is no wardrobe state to restore.

## Player choice

The player picks an outfit in CharacterCreatorModel.SelectOutfit and can reopen the picker through InteriorWardrobe. CharacterWardrobe.asset supplies the choices, including Oilskins. On commit the creator calls OutfitLocker.Wear, which owns SaveData.WornOutfitId. Even an empty id means the baked choice. Leave that choice in place through changes of season, weather and room. The weather links here belong only to the cast.

## People still on older rigs

On base 20ef4c771654b5d7e2d86ea91a73d4425f481928 only the 17 entries of CharacterOutfits.Rig12VillagerKeys use rig 12 in live visual Defs. The other 24 visuals still reference 10.3 binds. Weather geometry requires a matching rig 12 wearer, face groups and rest transforms. Migrate each ordinary outfit, check the person's colours and any boat poses, then bake both weather meshes. The five rig 10 seated helm and rowing states already omitted from the rig 12 migration retain their existing fallbacks.

- Sam Landry and Lucie Landry use BoyIso and GirlIso. The boy in SkinNext is a proposal with no live link. There is no migrated girl skin.
- Named rig 10 visuals cover Alma Boudreau, Angus Gillis, Armand Chiasson, Celeste Bernard, Claudette Boudreau, Dan Peters, Dougie MacNeil, Fernand Comeau, Gisele Poirier, Paul Landry, Raymond Poirier, Rene Chiasson, Theresa Gillis and Wendell Arsenault. Raymond's teal toque and Wendell's charcoal coat are palette rows ready for their migration. The deck boss skin and hair ramp check failed for Wendell in the original migration. Recheck it after the palette work lands.
- Visitors using shared 10.3 visuals are Elsi Brindle (cutter), Ione Merrow (nan), Mara Fenwick, Pell Wickett, Tobin Rell and Vey Corren (hand), Nella Tarn (ginny) and Orrin Vale (skipper). The ginny preset is distinct from Aunt Ginny's named visual.
- Other shared 10.3 visuals are DeckBossIso, FisherIso and PackerIso. The fisher and nan in SkinNext are also unlinked proposals. NedLetter, RicePointWreck, NmcHarbourmaster and NmcYard have no build reference in their NPC Def on this base.
