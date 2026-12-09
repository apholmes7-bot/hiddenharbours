using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// An outfit is installed into a host's copy of the rig's BUILDS and nowhere else: the rig answers
    /// the outfit's fields as the table states them, keeps every other field of the base preset, and
    /// its own CAST10 is untouched, so every guard that walks the rig's presets walks what it did.
    /// </summary>
    public class CharacterOutfitsTests
    {
        // The person: every field an outfit must leave as its base's. 'bottom' is not here (2026-12-08):
        // it is clothes, not the person. The rig draws it as the lower garment of a top (BOTTOMS, read only
        // when GARMENTS[g].top), the character creator offers it as a clothes choice with the garment and
        // hat, and the clothing schema has a 'bottom' slot beside the garment's. So an outfit may change it; every
        // other field below stays the base's.
        static readonly string[] Structural =
        {
            "shape", "age", "height", "weight", "head", "skin", "hair", "hairStyle", "beard", "eyes",
            "eyeShape", "apronCol", "sex", "frame",
        };

        [Test]
        public void EveryOutfit_AnswersItsFields_AndKeepsItsBasesBody()
        {
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9(host, CharacterRigKit.Rig10);
            string g = CharacterRigKit.Rig10.GlobalName;
            foreach (CharacterOutfits.Outfit o in CharacterOutfits.All)
            {
                if (o.Kit != CharacterRigKit.Rig10) continue;
                foreach ((string field, string value) in o.Changes)
                    Assert.AreEqual(value, host.EvaluateString($"String({g}.normBuild('{o.Key}').{field})"),
                        $"{o.Key}.{field}");
                foreach (string field in Structural)
                    Assert.AreEqual(
                        host.EvaluateString($"String({g}.normBuild('{o.BasePreset}').{field})"),
                        host.EvaluateString($"String({g}.normBuild('{o.Key}').{field})"),
                        $"{o.Key} changes {field}; an outfit changes clothes, not the person");
                Assert.DoesNotThrow(() => CharacterSkinExtractor.AssertPreset9(host, o.Key));
            }
        }

        [Test]
        public void Install_LeavesTheRigsOwnCastAsItShips()
        {
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9(host, CharacterRigKit.Rig10);
            CharacterSkinExtractor.Load9(host, CharacterRigKit.Rig10); // idempotent
            string[] cast = CharacterSkinExtractor.Presets9(host);
            Assert.AreEqual(10, cast.Length, string.Join(",", cast));
            foreach (CharacterOutfits.Outfit o in CharacterOutfits.All)
                CollectionAssert.DoesNotContain(cast, o.Key);
        }

        [Test]
        public void CastRamps_PaintInTheHost_AndTheRigFileIsUntouched()
        {
            using var host = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9(host, CharacterRigKit.Rig10);
            CharacterSkinExtractor.Load9(host, CharacterRigKit.Rig10); // idempotent
            string g = CharacterRigKit.Rig10.GlobalName;
            foreach (CharacterOutfits.CastRamp r in CharacterOutfits.CastRamps)
            {
                Assert.AreEqual(1, (int)host.EvaluateNumber(
                    $"{g}.OPTIONS['{r.Axis}'].filter(function(k){{return k==='{r.Key}';}}).length"),
                    $"{r.Axis} '{r.Key}' is offered once by the host");
                Assert.AreEqual(string.Join(",", r.Ramp),
                    host.EvaluateString($"{g}.palettes['{r.Table}']['{r.Key}'].join(',')"), r.Key);
                CollectionAssert.Contains(CharacterBuilderContractBaker.CastOnly, (r.Axis, r.Key),
                    $"{r.Axis} '{r.Key}' is the cast's alone; the creator must refuse it");
            }
            StringAssert.DoesNotContain("drab", System.IO.File.ReadAllText(
                System.IO.Path.Combine(RigCatalog.RepoRoot, CharacterRigKit.Rig10.ScriptPath)),
                "the cast ramp lives in the host, never in the pinned rig");
        }

        [Test]
        public void KeptOffASeat_IsWhatTheBakeWroteOnTheSkin_AndNeverABaseBody()
        {
            int skins = 0;
            foreach (string file in System.IO.Directory.GetFiles("Assets/_Project/Data/Characters/Skin", "*.asset"))
            {
                var skin = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(file.Replace('\\', '/'));
                if (skin == null) continue;
                skins++;
                CharacterOutfits.Outfit o = CharacterOutfits.Find(CharacterRigKit.Rig10, skin.Preset);
                Assert.AreEqual(o != null && o.KeptOffTheTiller, skin.KeptOffTheTiller, $"{skin.Id}: kept off the tiller");
                Assert.AreEqual(o != null && o.KeptOffTheOars, skin.KeptOffTheOars, $"{skin.Id}: kept off the oars");
            }
            Assert.Greater(skins, 0, "harness: no skins");
            // Every key names a baked outfit: a base body (one the creator offers) is never kept off a seat.
            foreach (string key in CharacterOutfits.KeptOffTheTillerKeys)
                Assert.IsTrue(CharacterOutfits.Has(CharacterRigKit.Rig10, key), $"{key} is not an outfit");
            foreach (string key in CharacterOutfits.KeptOffTheOarsKeys)
                Assert.IsTrue(CharacterOutfits.Has(CharacterRigKit.Rig10, key), $"{key} is not an outfit");
        }

        [Test]
        public void Basil_WearsOutfitA()
        {
            CharacterOutfits.Outfit basil = CharacterOutfits.Find(CharacterRigKit.Rig10, "basil");
            Assert.IsNotNull(basil);
            Assert.AreEqual("skipper", basil.BasePreset);
            Assert.AreEqual("skipper", CharacterOutfits.SidecarPresetFor(CharacterRigKit.Rig10, "basil"));
            CollectionAssert.AreEquivalent(new[]
            {
                ("garment", "sweater"), ("shirt", "cream"), ("outfit", "char"), ("hat", "captain"), ("hatCol", "navy"),
            }, basil.Changes);
        }
    }
}
