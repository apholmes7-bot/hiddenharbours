using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The owner's ruling of 2026-12-05: no dots of any kind on any art (no ordered dither, no weathering
    /// speckle, no scattered single pixels) and no dark outlines on interiors and props. The room and
    /// prop rigs read it from their own <c>FLAT_TONES</c>; <c>{flat:false}</c> is the A/B and still
    /// draws the dithered, keylined look.
    /// </summary>
    public sealed class BuildingFlatTonesTests
    {
        const int KeyR = 0x1a, KeyG = 0x1c, KeyB = 0x22;   // the retired keyline, #1a1c22

        static IRigScriptHost Host(params string[] rigKeys)
        {
            IRigScriptHost host = RigScriptHostFactory.Create();
            foreach (string key in rigKeys) RigCatalog.Install(host, RigCatalog.Get(key));
            return host;
        }

        [TestCase("bed", "{wood:'walnut',fabric:'sage',fabric2:'cream',weather:0.2}")]
        [TestCase("dresser", "{weather:0.2}")]
        public void PropRig_DrawsFlatByDefault_AndKeepsTheDitherAsTheAB(string prop, string opts)
        {
            using IRigScriptHost host = Host("interiorProp");
            int w = (int)host.EvaluateNumber("PropIso.W"), h = (int)host.EvaluateNumber("PropIso.H");
            string withFlat = opts.Insert(opts.Length - 1, ",flat:false");
            for (int dir = 0; dir < 8; dir += 3)
            {
                byte[] flat = host.EvaluateBytes($"PropIso.render('{prop}',{dir},{opts})");
                byte[] dither = host.EvaluateBytes($"PropIso.render('{prop}',{dir},{withFlat})");
                AssertFlat(flat, dither, w, h, $"{prop} dir {dir}");
            }
        }

        [Test]
        public void RoomRig_DrawsFlatByDefault_AndKeepsTheDitherAsTheAB()
        {
            using IRigScriptHost host = Host("interiorProp", "interior");
            int w = (int)host.EvaluateNumber("InteriorIso.W"), h = (int)host.EvaluateNumber("InteriorIso.H");
            byte[] flat = host.EvaluateBytes("InteriorIso.render(1,{preset:'seasideParlor'})");
            byte[] dither = host.EvaluateBytes("InteriorIso.render(1,{preset:'seasideParlor',flat:false})");
            AssertFlat(flat, dither, w, h, "seasideParlor");
        }

        /// <summary>The wharf rig (water-side wharf, marina floats, the St Peters landing deck): no speckle, no
        /// scattered single pixels, the same silhouette as the A/B arm, and no keyline either way.</summary>
        [TestCase("timberDolphin", 1)]
        [TestCase("concreteFloat", 6)]
        public void WharfRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string preset, int dir)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get("wharfRig2"));
            int w = (int)host.EvaluateNumber($"(globalThis.__fr=WharfRig2.frame('{preset}',{{dir:{dir}}})).w");
            int h = (int)host.EvaluateNumber("__fr.h");
            byte[] flat = host.EvaluateBytes("WharfRig2.relight(__fr,WharfRig2.REF_SKY)");
            host.EvaluateNumber($"(globalThis.__fo=WharfRig2.frame('{preset}',{{dir:{dir},flat:false}})).w");
            byte[] old = host.EvaluateBytes("WharfRig2.relight(__fo,WharfRig2.REF_SKY)");
            Assert.That(host.EvaluateNumber("WharfRig2.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            Assert.That(old.Length, Is.EqualTo(flat.Length), $"{preset}: the cell never changes size");
            Assert.That(Isolated(old, w, h), Is.GreaterThan(0), $"{preset}: the A/B arm still speckles");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"{preset}: no pixel unlike all eight of its neighbours");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(old[i] > 0), $"{preset}: flat tones never move the silhouette");
        }

        /// <summary>The house rig's live look (village houses, Ginny's cottage): every roof and wall texture is
        /// drawn in shapes of at least <c>FLAT_TEX.speck</c> pixels on its face after projection, at any
        /// weathering and facing, and the silhouette is the A/B arm's. The lit picture's light (sky visibility,
        /// sun map) belongs to the coastal pass, so this reads the frame's texture tones directly.</summary>
        [TestCase("{era:'plain',shape:'gable',siding:'clapboard',body:'sage',roof:'asphaltBrown',size:0.25,porch:'front',weather:0.55}", 1)]
        [TestCase("{era:'gothic',shape:'gable',siding:'shingle',body:'teal',roof:'metalRed',size:0.3,crossGable:1,gableFull:true,weather:0.45}", 2)]
        [TestCase("{era:'colonial',shape:'gable',siding:'clapboard',body:'white',roof:'asphaltGrey',size:0.15,weather:1}", 7)]
        [TestCase("{era:'seaside',shape:'cape',siding:'shingle',body:'greyShingle',roof:'slate',weather:0}", 4)]
        [TestCase("{era:'gothic',shape:'gable',siding:'fishscale',body:'cream',roof:'asphaltBrown',roofPatches:5,weather:0.9}", 5)]
        public void HouseRig_TexturesCarryNoSpeck_AtAnyWeathering(string opts, int dir)
        {
            using IRigScriptHost host = Host("house");
            string old = opts.Insert(opts.Length - 1, ",flat:false");
            Assert.That(host.EvaluateNumber("HouseIso.FLAT_TEX.speck"), Is.GreaterThanOrEqualTo(4), "a speck is anything under four pixels");
            Assert.That(host.EvaluateNumber(SmallPatches(dir, opts)), Is.EqualTo(0),
                $"dir {dir}: a texture patch under FLAT_TEX.speck px survives projection");
            Assert.That(host.EvaluateNumber(SmallPatches(dir, old)), Is.GreaterThan(100),
                $"dir {dir}: the A/B arm still draws its fine joints");
            byte[] flat = host.EvaluateBytes($"HouseIso.render({dir},{opts})");
            byte[] before = host.EvaluateBytes($"HouseIso.render({dir},{old})");
            Assert.That(before.Length, Is.EqualTo(flat.Length), "the cell never changes size");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(before[i] > 0), $"dir {dir}: flat textures never move the silhouette");
        }

        /// <summary>The coastal light pass on the house rig's live look: the sky visibility and the sun's shadow land
        /// as shapes, so no lit patch under <c>FLAT_LIGHT.minShape</c> pixels survives anywhere inside the picture
        /// (textured or plain faces), no pixel is unlike all eight neighbours, and the silhouette is the arm's
        /// with the light's cleanup off. The cleanup-off arm and the <c>{flat:false}</c> arm still speckle; the
        /// unlit channel is untouched by the cleanup.</summary>
        [TestCase("{era:'plain',shape:'gable',siding:'clapboard',body:'sage',roof:'asphaltBrown',size:0.25,porch:'front',weather:0.55}", 1)]
        [TestCase("{era:'seaside',shape:'cape',siding:'shingle',body:'greyShingle',roof:'slate',weather:0}", 4)]
        [TestCase("{era:'gothic',shape:'gable',siding:'fishscale',body:'cream',roof:'asphaltBrown',roofPatches:5,weather:0.9}", 5)]
        public void CoastalLight_LightsTheHouseInFlatSteps_AndKeepsTheOldLightAsTheAB(string opts, int dir)
        {
            using IRigScriptHost host = Host("house");
            int w = (int)host.EvaluateNumber("HouseIso.W"), h = (int)host.EvaluateNumber("HouseIso.H");
            int minShape = (int)host.EvaluateNumber("CoastalPass.light.FLAT_LIGHT.minShape");
            Assert.That(host.EvaluateNumber("CoastalPass.light.FLAT_LIGHT.on?1:0"), Is.EqualTo(1), "flat light is the default");
            Assert.That(minShape, Is.GreaterThanOrEqualTo(4), "a speck is anything under four pixels");
            byte[] flat = host.EvaluateBytes($"HouseIso.render({dir},{opts})");
            byte[] unlitFlat = host.EvaluateBytes($"HouseIso.view(HouseIso.frame({dir},{opts}),'unlit')");
            host.EvaluateNumber("(CoastalPass.light.FLAT_LIGHT.on=false,0)");
            byte[] off = host.EvaluateBytes($"HouseIso.render({dir},{opts})");
            byte[] unlitOff = host.EvaluateBytes($"HouseIso.view(HouseIso.frame({dir},{opts}),'unlit')");
            host.EvaluateNumber("(CoastalPass.light.FLAT_LIGHT.on=true,0)");
            byte[] old = host.EvaluateBytes($"HouseIso.render({dir},{opts.Insert(opts.Length - 1, ",flat:false")})");

            Assert.That(SmallLitPatches(flat, w, h, minShape), Is.EqualTo(0), $"dir {dir}: a lit patch under FLAT_LIGHT.minShape px survives");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"dir {dir}: no pixel unlike all eight of its neighbours");
            Assert.That(SmallLitPatches(off, w, h, minShape), Is.GreaterThan(300), $"dir {dir}: the cleanup-off arm still speckles");
            Assert.That(SmallLitPatches(old, w, h, minShape), Is.GreaterThan(1000), $"dir {dir}: the {{flat:false}} arm still speckles");
            Assert.That(off.Length, Is.EqualTo(flat.Length), "the cell never changes size");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i], Is.EqualTo(off[i]), $"dir {dir}: flat light never moves the silhouette");
            Assert.That(unlitFlat, Is.EqualTo(unlitOff), $"dir {dir}: the unlit channel is not the light's to clean");
        }

        /// <summary>The wharf building rig (the St Peters wharf buildings, Ginny's outbuildings, the Nine Mile Creek
        /// sheds): roof and wall textures land as shapes of at least <c>FLAT_TEX.speck</c> px on their face, the
        /// light is flat (no pixel unlike all eight neighbours, no closed lit patch under FLAT_LIGHT.minShape), and
        /// the silhouette is the <c>{flat:false}</c> arm's, which still draws its fine joints and speckle.</summary>
        [TestCase("redShed", "{weather:0.55}", 2)]
        [TestCase("tealShack", "{sign:true}", 6)]
        [TestCase("gambrelBarn", "{weather:1}", 5)]
        [TestCase("fishPlant", "{weather:0.35}", 7)]
        public void WharfBuildingRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string preset, string extra, int dir)
        {
            using IRigScriptHost host = Host("wharfBuilding2");
            int w = (int)host.EvaluateNumber("WharfBuilding2.W"), h = (int)host.EvaluateNumber("WharfBuilding2.H");
            int minShape = (int)host.EvaluateNumber("CoastalPass.light.FLAT_LIGHT.minShape");
            string opts = $"Object.assign({{}},WharfBuilding2.PRESETS['{preset}'],{extra})";
            string old = $"Object.assign({{}},{opts},{{flat:false}})";
            Assert.That(host.EvaluateNumber("WharfBuilding2.FLAT_TEX.speck"), Is.GreaterThanOrEqualTo(4), "a speck is anything under four pixels");
            Assert.That(host.EvaluateNumber(SmallPatches(dir, opts, "WharfBuilding2")), Is.EqualTo(0),
                $"{preset} dir {dir}: a texture patch under FLAT_TEX.speck px survives projection");
            Assert.That(host.EvaluateNumber(SmallPatches(dir, old, "WharfBuilding2")), Is.GreaterThan(100),
                $"{preset} dir {dir}: the A/B arm still draws its fine joints");
            byte[] flat = host.EvaluateBytes($"WharfBuilding2.render({dir},{opts})");
            byte[] before = host.EvaluateBytes($"WharfBuilding2.render({dir},{old})");
            Assert.That(before.Length, Is.EqualTo(flat.Length), "the cell never changes size");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"{preset} dir {dir}: no pixel unlike all eight of its neighbours");
            Assert.That(Isolated(before, w, h), Is.GreaterThan(100), $"{preset} dir {dir}: the A/B arm still speckles");
            Assert.That(SmallLitPatches(flat, w, h, minShape), Is.EqualTo(0), $"{preset} dir {dir}: a lit patch under FLAT_LIGHT.minShape px survives");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(before[i] > 0), $"{preset} dir {dir}: flat tones never move the silhouette");
        }

        /// <summary>The St Peters set pieces (boiler stack, trolley stage, net shed landing and the rest): brick, rib and
        /// board patterns land as shapes of at least <c>FLAT_TEX.speck</c> px, the light is flat (no pixel unlike all
        /// eight neighbours), and the silhouette is the <c>{flat:false}</c> arm's, which still speckles.</summary>
        [TestCase("boilerStack", "{decay:'derelict',stackH:14}", 1, true)]
        [TestCase("boilerStack", "{decay:'derelict',stackH:14}", 5, true)]
        [TestCase("shedLanding", "{}", 0, false)]
        [TestCase("trolleyStage", "{}", 3, false)]
        public void StPetersSetPieces_DrawFlatByDefault_AndKeepTheOldPictureAsTheAB(string piece, string opts, int dir, bool textured)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            StPetersSetPieceKit.Install(host);
            string old = $"Object.assign({{}},{opts},{{flat:false}})";
            Assert.That(host.EvaluateNumber("StPetersSetPieces.FLAT_TEX.speck"), Is.GreaterThanOrEqualTo(4), "a speck is anything under four pixels");
            if (textured)
            {
                Assert.That(host.EvaluateNumber(SetPiecePatches(piece, dir, opts)), Is.EqualTo(0),
                    $"{piece} dir {dir}: a texture patch under FLAT_TEX.speck px survives projection");
                Assert.That(host.EvaluateNumber(SetPiecePatches(piece, dir, old)), Is.GreaterThan(100),
                    $"{piece} dir {dir}: the A/B arm still draws its fine joints");
            }
            int w = (int)host.EvaluateNumber($"(globalThis.__sp=StPetersSetPieces.render('{piece}',{dir},{opts})).w");
            int h = (int)host.EvaluateNumber("__sp.h");
            byte[] flat = host.EvaluateBytes("__sp.rgba");
            Assert.That((int)host.EvaluateNumber($"(globalThis.__so=StPetersSetPieces.render('{piece}',{dir},{old})).w"), Is.EqualTo(w), "the cell never changes size");
            byte[] before = host.EvaluateBytes("__so.rgba");
            Assert.That(before.Length, Is.EqualTo(flat.Length), "the cell never changes size");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"{piece} dir {dir}: no pixel unlike all eight of its neighbours");
            Assert.That(Isolated(before, w, h), Is.GreaterThan(50), $"{piece} dir {dir}: the A/B arm still speckles");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(before[i] > 0), $"{piece} dir {dir}: flat tones never move the silhouette");
        }

        /// <summary>The shopfront rig (the shop shells: general store, post office, restaurant, fish market and the rest):
        /// siding, roof, plank, stone, brick and board textures land as shapes of at least <c>FLAT_TEX.speck</c> px on
        /// their face, the light is flat (no pixel unlike all eight neighbours, no closed lit patch under
        /// FLAT_LIGHT.minShape), and the silhouette is the <c>{flatTex:false}</c> arm's, which still speckles. The option
        /// is flatTex because the rig's <c>flat</c> already means the flat above the shop. (A muntin closed in by glowing
        /// panes is an emitter's neighbour, which the light pass never retones; the cases below hold none.)</summary>
        [TestCase("harbourStore", 7)]
        [TestCase("villagePost", 5)]
        [TestCase("wharfDiner", 4)]
        [TestCase("coopFishHouse", 6)]
        [TestCase("theAnchorInn", 5)]
        public void ShopfrontRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string preset, int dir)
        {
            using IRigScriptHost host = Host("shopfront");
            int w = (int)host.EvaluateNumber("Shopfront.W"), h = (int)host.EvaluateNumber("Shopfront.H");
            int minShape = (int)host.EvaluateNumber("CoastalPass.light.FLAT_LIGHT.minShape");
            string opts = $"Object.assign({{}},Shopfront.PRESETS['{preset}'])";
            string old = $"Object.assign({{}},{opts},{{flatTex:false}})";
            Assert.That(host.EvaluateNumber("Shopfront.FLAT_TEX.speck"), Is.GreaterThanOrEqualTo(4), "a speck is anything under four pixels");
            Assert.That(host.EvaluateNumber(SmallPatches(dir, opts, "Shopfront")), Is.EqualTo(0),
                $"{preset} dir {dir}: a texture patch under FLAT_TEX.speck px survives projection");
            Assert.That(host.EvaluateNumber(SmallPatches(dir, old, "Shopfront")), Is.GreaterThan(100),
                $"{preset} dir {dir}: the A/B arm still draws its fine joints");
            byte[] flat = host.EvaluateBytes($"Shopfront.render({dir},{opts})");
            byte[] before = host.EvaluateBytes($"Shopfront.render({dir},{old})");
            Assert.That(before.Length, Is.EqualTo(flat.Length), "the cell never changes size");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"{preset} dir {dir}: no pixel unlike all eight of its neighbours");
            Assert.That(Isolated(before, w, h), Is.GreaterThan(100), $"{preset} dir {dir}: the A/B arm still speckles");
            Assert.That(SmallLitPatches(flat, w, h, minShape), Is.EqualTo(0), $"{preset} dir {dir}: a lit patch under FLAT_LIGHT.minShape px survives");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(before[i] > 0), $"{preset} dir {dir}: flat tones never move the silhouette");
        }

        /// <summary>The yard props (the 25 Yard_* sheets: walls, fences, benches, beds and the rest): plank, grain, stone,
        /// gravel, soil, leaf and weave textures land as shapes of at least <c>FLAT_TEX.speck</c> px on their face, the
        /// light is flat (no pixel unlike all eight neighbours, no closed lit patch under FLAT_LIGHT.minShape), and the
        /// silhouette is the <c>{flat:false}</c> arm's, which still speckles. A prop is small, so the A/B arm's floor is
        /// low; it must still draw fine joints and single pixels.</summary>
        [TestCase("stoneWall", 1)]
        [TestCase("farmStand", 5)]
        [TestCase("trapBench", 3)]
        [TestCase("postRail", 6)]
        [TestCase("clothesline", 6)]
        public void YardProps_DrawFlatByDefault_AndKeepTheOldPictureAsTheAB(string piece, int dir)
        {
            using IRigScriptHost host = Host("yardIso");
            int w = (int)host.EvaluateNumber("YardIso.W"), h = (int)host.EvaluateNumber("YardIso.H");
            int minShape = (int)host.EvaluateNumber("CoastalPass.light.FLAT_LIGHT.minShape");
            const string opts = "({weather:0.4,compose:false,seed:53})";
            const string old = "({weather:0.4,compose:false,seed:53,flat:false})";
            Assert.That(host.EvaluateNumber("YardIso.FLAT_TEX.speck"), Is.GreaterThanOrEqualTo(4), "a speck is anything under four pixels");
            Assert.That(host.EvaluateNumber(YardPatches(piece, dir, opts)), Is.EqualTo(0),
                $"{piece} dir {dir}: a texture patch under FLAT_TEX.speck px survives projection");
            Assert.That(host.EvaluateNumber(YardPatches(piece, dir, old)), Is.GreaterThan(5),
                $"{piece} dir {dir}: the A/B arm still draws its fine joints");
            byte[] flat = host.EvaluateBytes($"YardIso.render('{piece}',{dir},{opts})");
            byte[] before = host.EvaluateBytes($"YardIso.render('{piece}',{dir},{old})");
            Assert.That(before.Length, Is.EqualTo(flat.Length), "the cell never changes size");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"{piece} dir {dir}: no pixel unlike all eight of its neighbours");
            Assert.That(Isolated(before, w, h), Is.GreaterThan(5), $"{piece} dir {dir}: the A/B arm still speckles");
            Assert.That(SmallLitPatches(flat, w, h, minShape), Is.EqualTo(0), $"{piece} dir {dir}: a lit patch under FLAT_LIGHT.minShape px survives");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(before[i] > 0), $"{piece} dir {dir}: flat tones never move the silhouette");
        }

        /// <summary>The shop interior levels (the ShopLevel_* sheets, shopBuildingRig on the shop room rig): the room
        /// rig's flat tones, so no dither, no grime speckle, no pixel unlike all eight neighbours and no near-black
        /// keyline (the ring is a tone step, so the silhouette is the <c>{flat:false}</c> arm's, which still dithers
        /// and keylines).</summary>
        [TestCase("{type:'generalStore',level:'ground',size:0.35}", 1)]
        [TestCase("{type:'restaurant',level:'ground',size:0.5}", 6)]
        [TestCase("{type:'fishMarket',level:'ground',size:0.4}", 3)]
        public void ShopLevels_DrawFlatByDefault_AndKeepTheDitherAsTheAB(string opts, int dir)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get("shopBuilding"));
            int w = (int)host.EvaluateNumber($"ShopBuilding.sheet({opts}).W"), h = (int)host.EvaluateNumber($"ShopBuilding.sheet({opts}).H");
            Assert.That(host.EvaluateNumber("ShopInterior._i.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            byte[] flat = host.EvaluateBytes($"ShopBuilding.render({dir},{opts}).rgba");
            byte[] dither = host.EvaluateBytes($"ShopBuilding.render({dir},Object.assign({{}},{opts},{{flat:false}})).rgba");
            Assert.That(dither.Length, Is.EqualTo(flat.Length), "the cell never changes size");
            AssertFlat(flat, dither, w, h, $"{opts} dir {dir}");
        }

        /// <summary>The shipyard kit (the 25 Shipyard/Iso sheets: five sites and twenty parts): no dither, no
        /// weathering speckle, no pixel unlike all eight neighbours and no closed patch of one tone under
        /// <c>FLAT_TONES.speck</c> px; the buffer and silhouette are the <c>{flat:false}</c> arm's, which still
        /// speckles.</summary>
        [TestCase("cradle", 3, "{}")]
        [TestCase("shed", 6, "{}")]
        [TestCase("smallYard", 1, "{pxPerM:32}")]
        [TestCase("timberStack", 5, "{}")]
        public void ShipyardKit_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string key, int dir, string opts)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get("shipyardIso"));
            int speck = (int)host.EvaluateNumber("ShipyardIso.FLAT_TONES.speck");
            Assert.That(host.EvaluateNumber("ShipyardIso.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            Assert.That(speck, Is.GreaterThanOrEqualTo(4), "a speck is anything under four pixels");
            host.Execute($"globalThis.__sf=ShipyardIso.render('{key}',{dir},{opts});");
            host.Execute($"globalThis.__so=ShipyardIso.render('{key}',{dir},Object.assign({opts},{{flat:false}}));");
            int w = (int)host.EvaluateNumber("__sf.w"), h = (int)host.EvaluateNumber("__sf.h");
            Assert.That(host.EvaluateNumber("__so.w"), Is.EqualTo(w), $"{key}: the buffer never changes size");
            Assert.That(host.EvaluateNumber("__so.h"), Is.EqualTo(h), $"{key}: the buffer never changes size");
            byte[] flat = host.EvaluateBytes("__sf.data"), old = host.EvaluateBytes("__so.data");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0), $"{key} dir {dir}: no pixel unlike all eight of its neighbours");
            Assert.That(SmallLitPatches(flat, w, h, speck), Is.EqualTo(0), $"{key} dir {dir}: a closed patch under FLAT_TONES.speck px survives");
            Assert.That(Isolated(old, w, h), Is.GreaterThan(100), $"{key} dir {dir}: the A/B arm still speckles");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(old[i] > 0), $"{key} dir {dir}: flat tones never move the silhouette");
        }

        /// <summary>The pass-2 fish (the Fish_* sheets): no ordered dither, the depth tint in steps, and a pixel unlike
        /// all eight neighbours only where an eye is drawn (pupil and iris, both eyes when both show: at most six a facing), against the
        /// <c>{flat:false}</c> arm's scatter. Alpha (the water's coverage) is the old arm's at every pixel.</summary>
        [TestCase("cod", "anim", "swim", "1.2")]
        [TestCase("flounder", "rest", "deck", "1.5")]
        [TestCase("mackerel", "anim", "swim", "1.2")]
        [TestCase("bass", "rest", "gill", "1.5")]
        [TestCase("haddock", "rest", "deck", "1.3")]
        public void FishRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string species, string pose, string state, string scale)
        {
            using IRigScriptHost host = Host("fish2");
            int w = (int)host.EvaluateNumber("FishIso2.W"), h = (int)host.EvaluateNumber("FishIso2.H");
            Assert.That(host.EvaluateNumber("FishIso2.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            int flatIso = 0, oldIso = 0;
            for (int dir = 0; dir < 8; dir++)
            {
                string opts = $"{{species:'{species}',{pose}:'{state}',frame:0,scale:{scale}}}";
                byte[] flat = host.EvaluateBytes($"FishIso2.render({dir},{opts})");
                byte[] old = host.EvaluateBytes($"FishIso2.render({dir},Object.assign({opts},{{flat:false}}))");
                Assert.That(old.Length, Is.EqualTo(flat.Length), "the cell never changes size");
                int n = Isolated(flat, w, h);
                Assert.That(n, Is.LessThanOrEqualTo(6), $"{species} {state} dir {dir}: only the eyes may stand alone");
                flatIso += n; oldIso += Isolated(old, w, h);
                for (int i = 3; i < flat.Length; i += 4)
                    Assert.That(flat[i], Is.EqualTo(old[i]), $"{species} {state} dir {dir}: flat tones never move coverage");
            }
            Assert.That(flatIso * 2, Is.LessThan(oldIso), $"{species} {state}: {flatIso} lone pixels flat against {oldIso} in the old arm");
        }

        /// <summary>The shop fixtures (<c>ShopInterior.renderItem</c>, the ShopFixture_* sheets): the room rig's flat
        /// tones, so no dither, no grime speckle, no pixel unlike all eight neighbours and no near-black keyline (the
        /// ring is a tone step, so the silhouette is the <c>{flat:false}</c> arm's, which still dithers and keylines).</summary>
        [TestCase("counter", 1, "{type:'generalStore',size:0.35,stock:0.95,weather:0.3,seed:7,elev:40}")]
        [TestCase("stockShelf", 3, "{type:'generalStore',size:0.35,weather:0.3,seed:7}")]
        [TestCase("displayCase", 5, "{type:'fishMarket',size:0.4,weather:0.3}")]
        [TestCase("booth", 2, "{type:'restaurant',size:0.5,weather:0.3}")]
        public void ShopFixtures_DrawFlatByDefault_AndKeepTheDitherAsTheAB(string fixture, int dir, string opts)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get("shopInterior"));
            int w = (int)host.EvaluateNumber("ShopInterior.W"), h = (int)host.EvaluateNumber("ShopInterior.H");
            Assert.That(host.EvaluateNumber("ShopInterior._i.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            byte[] flat = host.EvaluateBytes($"ShopInterior.renderItem('{fixture}',{dir},{opts})");
            byte[] dither = host.EvaluateBytes($"ShopInterior.renderItem('{fixture}',{dir},Object.assign({{}},{opts},{{flat:false}}))");
            Assert.That(dither.Length, Is.EqualTo(flat.Length), "the cell never changes size");
            AssertFlat(flat, dither, w, h, $"{fixture} dir {dir}");
        }

        /// <summary>The coast species (smelt, tomcod, cunner: coastSpeciesRig.js over the pass-2 fish rig): what the coast rig
        /// paints itself follows the fish rig's flat tones, so the extra fins take the nearer step (no dither, rays two pixels
        /// wide) and the mottling is whole blocks, never a crumb. A lone pixel only where an eye is drawn (at most six a
        /// facing), fewer than the <c>{flat:false}</c> arm, and coverage is the old arm's at every pixel.</summary>
        [TestCase("cunner", "rest", "deck", "1.41")]
        [TestCase("cunner", "rest", "gill", "1.41")]
        [TestCase("cunner", "anim", "thrash", "1.41")]
        [TestCase("tomcod", "rest", "deck", "1.35")]
        [TestCase("smelt", "anim", "swim", "1.3")]
        public void CoastSpeciesRig_DrawsFlatByDefault_AndKeepsTheOldPictureAsTheAB(string species, string pose, string state, string scale)
        {
            using IRigScriptHost host = Host("fish2");
            RigCatalog.InstallModule(host, RigCatalog.Get("coastSpecies"));
            int w = (int)host.EvaluateNumber("FishIso2.W"), h = (int)host.EvaluateNumber("FishIso2.H");
            Assert.That(host.EvaluateNumber("FishIso2.FLAT_TONES.on?1:0"), Is.EqualTo(1), "flat tones are the default");
            int flatIso = 0, oldIso = 0, flatChk = 0, oldChk = 0;
            for (int dir = 0; dir < 8; dir++)
            {
                string opts = $"{{species:'{species}',{pose}:'{state}',frame:0,scale:{scale}}}";
                byte[] flat = host.EvaluateBytes($"FishIso2.render({dir},{opts})");
                byte[] old = host.EvaluateBytes($"FishIso2.render({dir},Object.assign({opts},{{flat:false}}))");
                Assert.That(old.Length, Is.EqualTo(flat.Length), "the cell never changes size");
                int n = Isolated(flat, w, h);
                Assert.That(n, Is.LessThanOrEqualTo(6), $"{species} {state} dir {dir}: only the eyes may stand alone");
                flatIso += n; oldIso += Isolated(old, w, h);
                flatChk += Checkerboards(flat, w, h); oldChk += Checkerboards(old, w, h);
                for (int i = 3; i < flat.Length; i += 4)
                    Assert.That(flat[i], Is.EqualTo(old[i]), $"{species} {state} dir {dir}: flat tones never move coverage");
            }
            Assert.That(flatIso, Is.LessThanOrEqualTo(oldIso), $"{species} {state}: {flatIso} lone pixels flat against {oldIso} in the old arm");
            Assert.That(flatChk, Is.LessThanOrEqualTo(oldChk), $"{species} {state}: {flatChk} checker cells flat against {oldChk} in the old arm");
        }

        /// <summary>The coast species' icon cells (the catch card's picture): fewer lone pixels and checker cells than the
        /// <c>{flat:false}</c> arm, and the same coverage.</summary>
        [TestCase("smelt")]
        [TestCase("tomcod")]
        [TestCase("cunner")]
        public void CoastSpeciesIconCells_DrawFlatByDefault_AndKeepTheOldPictureAsTheAB(string species)
        {
            using IRigScriptHost host = Host("fish2");
            RigCatalog.InstallModule(host, RigCatalog.Get("coastSpecies"));
            int w = (int)host.EvaluateNumber("FishIso2.W"), h = (int)host.EvaluateNumber("FishIso2.H");
            byte[] flat = host.EvaluateBytes($"CoastSpecies.iconCell('{species}')");
            byte[] old = host.EvaluateBytes($"CoastSpecies.iconCell('{species}',{{flat:false}})");
            Assert.That(old, Is.Not.EqualTo(flat), $"{species}: the A/B arm is the old picture");
            Assert.That(Isolated(flat, w, h), Is.LessThan(Isolated(old, w, h)), $"{species}: fewer lone pixels than the old arm");
            Assert.That(Checkerboards(flat, w, h), Is.LessThanOrEqualTo(Checkerboards(old, w, h)), $"{species}: no more checker cells than the old arm");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i], Is.EqualTo(old[i]), $"{species}: flat tones never move coverage");
        }

        static string YardPatches(string piece, int dir, string opts) =>
            SmallPatches(dir, opts, "YardIso").Replace("YardIso.frame(" + dir + ",", "YardIso.frame('" + piece + "'," + dir + ",");

        static string SetPiecePatches(string piece, int dir, string opts) =>
            SmallPatches(dir, opts, "StPetersSetPieces").Replace("StPetersSetPieces.frame(" + dir + ",", "StPetersSetPieces.frame('" + piece + "'," + dir + ",");

        /// <summary>Eight-connected patches of one colour under <paramref name="minShape"/> px with no transparent
        /// pixel beside them (the silhouette's own pixels are counted only when the whole patch is inside).</summary>
        static int SmallLitPatches(byte[] rgba, int w, int h, int minShape)
        {
            int n = 0, count = w * h;
            var seen = new bool[count];
            var stack = new System.Collections.Generic.Stack<int>();
            int Col(int i) => rgba[i * 4 + 3] == 0 ? 0 : (rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]) + 1;
            for (int s = 0; s < count; s++)
            {
                if (seen[s] || rgba[s * 4 + 3] == 0) continue;
                int v = Col(s), size = 0; bool open = false;
                seen[s] = true; stack.Push(s);
                while (stack.Count > 0)
                {
                    int i = stack.Pop(), x = i % w, y = i / w; size++;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= w || yy >= h) { open = true; continue; }
                            int j = yy * w + xx, c = Col(j);
                            if (c == 0) { if (dx == 0 || dy == 0) open = true; continue; }
                            if (c == v && !seen[j]) { seen[j] = true; stack.Push(j); }
                        }
                }
                if (size < minShape && !open) n++;
            }
            return n;
        }

        /// <summary>Patches of one texture tone on one textured face, smaller than FLAT_TEX.speck and bordered by
        /// another tone of the same face (a face too small to hold a patch is not counted).</summary>
        static string SmallPatches(int dir, string opts, string rig = "HouseIso") =>
            "(function(){const fr=" + rig + ".frame(" + dir + "," + opts + "),gb=fr.gb,W=fr.W,H=fr.H,F=fr.mdl.faces," +
            "S=" + rig + ".FLAT_TEX.speck,seen=new Uint8Array(W*H);let small=0;" +
            "for(let i=0;i<W*H;i++){if(!gb.a[i]||seen[i])continue;const f=gb.fid[i];if(f<0||!F[f].tex||gb.em[i]){seen[i]=1;continue;}" +
            "const s=gb.sb[i],st=[i];seen[i]=1;let n=0,edge=false;while(st.length){const j=st.pop();n++;const x=j%W,y=(j-x)/W;" +
            "for(const k of [x>0?j-1:-1,x<W-1?j+1:-1,y>0?j-W:-1,y<H-1?j+W:-1]){if(k<0||!gb.a[k]||gb.fid[k]!==f)continue;" +
            "if(gb.sb[k]!==s){edge=true;continue;}if(seen[k])continue;seen[k]=1;st.push(k);}}" +
            "if(n<S&&edge)small++;}return small;})()";

        static void AssertFlat(byte[] flat, byte[] dither, int w, int h, string what)
        {
            // The dither's mark is the 2x2 checker; stepped geometry can make a few by itself, so the flat
            // render must sit far below the A/B arm rather than at zero.
            int flatCells = Checkerboards(flat, w, h), ditherCells = Checkerboards(dither, w, h);
            Assert.That(ditherCells, Is.GreaterThan(20), $"{what}: the A/B arm still dithers");
            Assert.That(flatCells * 4, Is.LessThan(ditherCells),
                $"{what}: a flat-toned render carries no dither ({flatCells} checker cells vs {ditherCells} dithered)");
            Assert.That(Isolated(flat, w, h), Is.EqualTo(0),
                $"{what}: a flat-toned render carries no pixel unlike all eight of its neighbours");
            Assert.That(Keyline(dither), Is.GreaterThan(0), $"{what}: the A/B arm still keylines");
            Assert.That(Keyline(flat), Is.EqualTo(0), $"{what}: no near-black keyline; the ring is a tone step");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(dither[i] > 0), $"{what}: flat tones never move the silhouette");
        }

        /// <summary>Opaque pixels whose colour differs from all eight (opaque) neighbours.</summary>
        static int Isolated(byte[] rgba, int w, int h)
        {
            int n = 0;
            uint At(int x, int y) { int i = (y * w + x) * 4; return rgba[i + 3] == 0 ? 0u : (uint)(rgba[i] | rgba[i + 1] << 8 | rgba[i + 2] << 16 | 0xFF000000); }
            for (int y = 1; y + 1 < h; y++)
                for (int x = 1; x + 1 < w; x++)
                {
                    uint c = At(x, y);
                    if (c == 0) continue;
                    bool alone = true;
                    for (int dy = -1; dy <= 1 && alone; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            uint o = At(x + dx, y + dy);
                            if (o == 0 || o == c) { alone = false; break; }
                        }
                    if (alone) n++;
                }
            return n;
        }

        /// <summary>2x2 cells of the form a b / b a with a != b, all opaque: the ordered dither's mark.</summary>
        static int Checkerboards(byte[] rgba, int w, int h)
        {
            int n = 0;
            uint At(int x, int y) { int i = (y * w + x) * 4; return rgba[i + 3] == 0 ? 0u : (uint)(rgba[i] | rgba[i + 1] << 8 | rgba[i + 2] << 16 | 0xFF000000); }
            for (int y = 0; y + 1 < h; y++)
                for (int x = 0; x + 1 < w; x++)
                {
                    uint a = At(x, y), b = At(x + 1, y), c = At(x, y + 1), d = At(x + 1, y + 1);
                    if (a != 0 && b != 0 && a == d && b == c && a != b) n++;
                }
            return n;
        }

        static int Keyline(byte[] rgba)
        {
            int n = 0;
            for (int i = 0; i < rgba.Length; i += 4)
                if (rgba[i + 3] != 0 && rgba[i] == KeyR && rgba[i + 1] == KeyG && rgba[i + 2] == KeyB) n++;
            return n;
        }
    }
}
