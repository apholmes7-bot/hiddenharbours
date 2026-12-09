using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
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

        /// <summary>
        /// A villager moved to rig 12 wears exactly its rig 10 outfit (same base, same changes in the same order),
        /// rig 12 answers every one of those fields as rig 10 does for the outfit, its visual names the rig 12
        /// skin, and the rig 10 skin it replaced is still in place (deleting it is a later, separate decision).
        /// </summary>
        [Test]
        public void EveryVillagerMovedToRig12_KeepsItsRig10Outfit_AndItsOldSkin()
        {
            using var host10 = RigScriptHostFactory.Create();
            using var host12 = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9(host10, CharacterRigKit.Rig10);
            CharacterSkinExtractor.Load9(host12, CharacterRigKit.Rig12);
            string g10 = CharacterRigKit.Rig10.GlobalName, g12 = CharacterRigKit.Rig12.GlobalName;
            Assert.IsNotEmpty(CharacterOutfits.Rig12VillagerKeys);
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
            {
                CharacterOutfits.Outfit o10 = CharacterOutfits.Find(CharacterRigKit.Rig10, key);
                CharacterOutfits.Outfit o12 = CharacterOutfits.Find(CharacterRigKit.Rig12, key);
                Assert.IsNotNull(o10, key + " has no rig 10 outfit");
                Assert.IsNotNull(o12, key + " has no rig 12 outfit");
                Assert.AreEqual(o10.BasePreset, o12.BasePreset, key);
                Assert.AreEqual(o10.Changes, o12.Changes, key + ": the rig 12 outfit restates the clothes");
                foreach (string field in new[] { "garment", "bottom", "outfit", "shirt", "hat", "hatCol", "apronCol",
                                                 "skin", "hair", "hairStyle", "beard", "eyes", "sex", "frame" })
                {
                    string a = host10.EvaluateString($"String({g10}.normBuild('{key}')['{field}'])");
                    string b = host12.EvaluateString($"String({g12}.normBuild('{key}')['{field}'])");
                    Assert.AreEqual(a, b, $"{key}.{field} is '{a}' on rig 10 and '{b}' on rig 12");
                }

                var visual = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterVisualDef>(
                    $"Assets/_Project/Data/Characters/{o10.Stem}Iso.asset");
                Assert.IsNotNull(visual, key + "'s visual def");
                Assert.AreEqual(CharacterSkinAssetBaker.VariantIdFor(CharacterRigKit.Rig12, key), visual.Skin != null ? visual.Skin.Id : null,
                    key + "'s visual does not name its rig 12 skin");
                Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(
                    $"{CharacterSkinAssetBaker.AssetFolder}/{key}.asset"), key + "'s rig 10 skin is gone");
            }
        }

        /// <summary>
        /// The villagers whose plates were looked at with rig 12's skin shading accepted: rig 12 draws the hands,
        /// neck, nose and ears a tone down for every figure (its facet rules), which on a light skin keeps the
        /// person and on a dark one can read as a darker person (Junior Poirier, taken out of batch 1). A villager
        /// moved to rig 12 whose skin takes that tone-down must be on this list, after its plate is reviewed.
        /// </summary>
        static readonly string[] SkinToneDownReviewed = { "eileen_doiron", "rose_macisaac" };

        /// <summary>
        /// <b>Nobody's colours change when they move to rig 12.</b> For every villager moved: every material the
        /// rig 10 and rig 12 skins share resolves to the same colours (skin, hair and clothes; a ramp id that means
        /// another colour on rig 12, as black did to jet, fails here), every skin and hair material of the old skin
        /// is in the new one, and every skin face keeps its tone offset, except rig 12's own one-tone-down on the
        /// hands, neck, nose and ears, which only a villager on <see cref="SkinToneDownReviewed"/> may take.
        /// </summary>
        [Test]
        public void EveryVillagerMovedToRig12_KeepsItsColours()
        {
            using var host10 = RigScriptHostFactory.Create();
            using var host12 = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9(host10, CharacterRigKit.Rig10);
            CharacterSkinExtractor.Load9(host12, CharacterRigKit.Rig12);
            var problems = new List<string>();
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
            {
                var old = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(
                    $"{CharacterSkinAssetBaker.AssetFolder}/{key}.asset");
                var now = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(
                    CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig12, key));
                Assert.IsNotNull(old, key + " rig 10 skin");
                Assert.IsNotNull(now, key + " rig 12 skin");

                // Resolved colours, material by material.
                foreach (var m in old.Materials)
                {
                    int ni = Array.FindIndex(now.Materials, x => x.Name == m.Name);
                    if (ni < 0)
                    {
                        if (m.Name.StartsWith("skin", StringComparison.Ordinal) || m.Name.StartsWith("hair", StringComparison.Ordinal) ||
                            m.Name == "stub" || m.Name == "lip")
                            problems.Add($"{key}: the rig 12 skin has no '{m.Name}'");
                        continue;
                    }
                    var n = now.Materials[ni];
                    bool same = m.Colors.Length == n.Colors.Length;
                    for (int i = 0; same && i < m.Colors.Length; i++)
                        same = m.Colors[i].r == n.Colors[i].r && m.Colors[i].g == n.Colors[i].g &&
                               m.Colors[i].b == n.Colors[i].b && m.Colors[i].a == n.Colors[i].a;
                    if (!same) problems.Add($"{key}: '{m.Name}' resolves to other colours on rig 12");
                }

                // Every skin face's tone offset by body part on each rig, as "part:material:offset" -> faces.
                Dictionary<string, int> Tones(IRigScriptHost host, string g)
                {
                    string rows = host.EvaluateString(
                        "(function(){var B=" + g + ".buildOf('" + key + "'),h={};" +
                        "B.mesh.faces.forEach(function(f){if(!/^skin/.test(f.mat))return;var k=f.part+':'+f.mat+':'+(f.b||0);h[k]=(h[k]||0)+1;});" +
                        "return Object.keys(h).map(function(k){return k+'='+h[k];}).join(' ');})()");
                    var d = new Dictionary<string, int>(StringComparer.Ordinal);
                    foreach (string row in rows.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        d[row.Split('=')[0]] = int.Parse(row.Split('=')[1]);
                    return d;
                }
                // Rig 12's own rule, folded back: on these parts a skin face one tone down counts as its old self.
                Dictionary<string, int> Fold(Dictionary<string, int> tones)
                {
                    var d = new Dictionary<string, int>(StringComparer.Ordinal);
                    foreach (var kv in tones)
                    {
                        string[] p = kv.Key.Split(':');
                        bool rule = Regex.IsMatch(p[0], "^(hand_|neck|nose|ear)") && p[2] == "-1";
                        string k = rule ? p[0] + ":" + p[1] + ":0" : kv.Key;
                        d[k] = (d.TryGetValue(k, out int c) ? c : 0) + kv.Value;
                    }
                    return d;
                }
                string Show(Dictionary<string, int> d)
                {
                    var keys = new List<string>(d.Keys); keys.Sort(StringComparer.Ordinal);
                    return string.Join(" ", keys.ConvertAll(k => k + "=" + d[k]));
                }
                var t10 = Tones(host10, CharacterRigKit.Rig10.GlobalName);
                var t12 = Tones(host12, CharacterRigKit.Rig12.GlobalName);
                if (Show(t10) == Show(t12)) continue;
                if (Show(Fold(t10)) != Show(Fold(t12)))
                    problems.Add($"{key}: its skin tones change beyond rig 12's hand, neck, nose and ear rule: " +
                                 $"rig 10 [{Show(t10)}], rig 12 [{Show(t12)}]");
                else if (Array.IndexOf(SkinToneDownReviewed, key) < 0)
                    problems.Add($"{key}: rig 12 draws its hands, neck, nose and ears a tone down. Look at its plate (on a " +
                                 "dark skin it reads as a darker person) and add it to SkinToneDownReviewed, or keep it on rig 10.");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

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
