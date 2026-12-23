using System;
using System.Collections.Generic;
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
        [Test]
        public void Rig13VillagersHaveTheirOwnClipFidgets()
        {
            var library = HiddenHarbours.Core.IdleFidgetLibraryDef.Shipped;
            int personal = 0;
            foreach (var o in CharacterOutfits.Rig13Villagers)
            {
                var expected = CharacterOutfits.PersonalIdles(o.Key);
                if (expected.Length == 0) continue;
                var skin = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(
                    CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig13, o.Key));
                var available = new System.Collections.Generic.List<string>();
                foreach (var f in library.Fidgets)
                    if (!string.IsNullOrEmpty(f.ClipKey) && f.AvailableFor(skin)) available.Add(f.ClipKey);
                CollectionAssert.AreEquivalent(expected, available, o.Key);
                personal++;
            }
            Assert.AreEqual(37, personal);
        }

        [Test]
        public void Rig13UsesIndividualFacesButKeepsClothesAndSkinRamps()
        {
            using var old = RigScriptHostFactory.Create();
            using var current = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9(old, CharacterRigKit.Rig10);
            CharacterSkinExtractor.Load9ForSkins(current, CharacterRigKit.Rig13);
            var problems = new List<string>();
            foreach (var person in CharacterOutfits.Rig13Villagers)
            {
                string key = person.Key;
                string prior = CharacterOutfits.Has(CharacterRigKit.Rig10, key) ? key : person.BasePreset;
                string before = $"CharacterIso10.normBuild('{prior}')";
                string after = $"CharacterIso13.normBuild('{key}')";
                foreach (string field in new[] { "garment", "bottom", "hat", "outfit", "shirt", "hatCol", "apronCol", "skin" })
                    if (old.EvaluateString($"{before}.{field}") != current.EvaluateString($"{after}.{field}"))
                        problems.Add($"{key}.{field}");
                if (!current.EvaluateBool($"CharacterIso13.PERSON_FIELDS.every(k=>{after}[k]===__hhPeople.find(r=>r.key==='{key}').person[k])"))
                    problems.Add($"{key} person");
                Assert.AreEqual(old.EvaluateString($"CharacterIso10.palettes.SKINS[{before}.skin].join(',')"),
                    current.EvaluateString($"CharacterIso13.palettes.SKINS[{after}.skin].join(',')"), key);
            }
            Assert.IsEmpty(problems, string.Join(", ", problems));
        }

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
                    // The original deep ramp has a distinct id on rig 12. Check all six steps too.
                    if (field == "skin" && a == "deep")
                    {
                        Assert.AreEqual("deep10", b, key);
                        Assert.AreEqual(host10.EvaluateString($"{g10}.palettes.SKINS.deep.join(',')"),
                                        host12.EvaluateString($"{g12}.palettes.SKINS.deep10.join(',')"), key);
                        continue;
                    }
                    Assert.AreEqual(a, b, $"{key}.{field} is '{a}' on rig 10 and '{b}' on rig 12");
                }

                var visual = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterVisualDef>(
                    $"Assets/_Project/Data/Characters/{o10.Stem}Iso.asset");
                Assert.IsNotNull(visual, key + "'s visual def");
                Assert.AreEqual(CharacterSkinAssetBaker.VariantIdFor(CharacterRigKit.Rig13, key), visual.Skin != null ? visual.Skin.Id : null,
                    key + "'s visual does not name its rig 13 skin");
                Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(
                    $"{CharacterSkinAssetBaker.AssetFolder}/{key}.asset"), key + "'s rig 10 skin is gone");
            }
        }

        /// <summary>
        /// <b>Nobody's colours change when they move to rig 12.</b> For every villager moved: every material the
        /// rig 10 and rig 12 skins share resolves to the same colours (skin, hair and clothes; a ramp id that means
        /// another colour on rig 12, as black did to jet, fails here), every skin and hair material of the old skin
        /// is in the new one, and every skin face keeps its rig 10 tone offset, part by part. No allowance: 12.4's
        /// skin fix (<c>LONE_SKIN</c>) leaves skin facets as rig 10 lights them, and before it a one-tone-down on
        /// the hands, neck, nose and ears read as a darker person on bronze skin.
        /// <para>The only allowances are the named ones in <see cref="Rig12ColourExceptions"/>, each accepted on review
        /// with its reason and allowing exactly its stated difference; one that is no longer needed fails here.</para>
        /// </summary>
        [Test]
        public void EveryVillagerMovedToRig12_KeepsItsColours()
        {
            using var host10 = RigScriptHostFactory.Create();
            using var host12 = RigScriptHostFactory.Create();
            CharacterSkinExtractor.Load9(host10, CharacterRigKit.Rig10);
            CharacterSkinExtractor.Load9(host12, CharacterRigKit.Rig12);
            var problems = new List<string>();
            var used = new HashSet<Rig12ColourException>();
            foreach (Rig12ColourException x in Rig12ColourExceptions)
                if (Array.IndexOf(CharacterOutfits.Rig12VillagerKeys, x.Key) < 0)
                    problems.Add($"{x.Key}: a colour exception is listed for a villager not moved to rig 12");
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
            {
                Rig12ColourException allow = Array.Find(Rig12ColourExceptions, x => x.Key == key);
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
                    if (same) continue;
                    // A named exception: this material is drawn in one flat colour on rig 12, and in exactly that colour.
                    if (allow != null && allow.FlatMaterial == m.Name && n.Colors.Length == m.Colors.Length &&
                        Array.TrueForAll(n.Colors, c => c.r == allow.FlatColour.r && c.g == allow.FlatColour.g &&
                                                        c.b == allow.FlatColour.b && c.a == allow.FlatColour.a))
                    {
                        used.Add(allow);
                        continue;
                    }
                    problems.Add($"{key}: '{m.Name}' resolves to other colours on rig 12");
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
                string Show(Dictionary<string, int> d)
                {
                    var keys = new List<string>(d.Keys); keys.Sort(StringComparer.Ordinal);
                    return string.Join(" ", keys.ConvertAll(k => k + "=" + d[k]));
                }
                Dictionary<string, int> d10 = Tones(host10, CharacterRigKit.Rig10.GlobalName);
                Dictionary<string, int> d12 = Tones(host12, CharacterRigKit.Rig12.GlobalName);
                string t10 = Show(d10), t12 = Show(d12);
                if (t10 == t12) continue;
                // A named exception: exactly ExtraFaces more faces of one part:material:tone on rig 12, all else equal.
                if (allow != null && allow.ExtraFacesAt != null && d10.TryGetValue(allow.ExtraFacesAt, out int was) &&
                    d12.TryGetValue(allow.ExtraFacesAt, out int now12) && now12 == was + allow.ExtraFaces)
                {
                    var expected = new Dictionary<string, int>(d10, StringComparer.Ordinal) { [allow.ExtraFacesAt] = was + allow.ExtraFaces };
                    if (Show(expected) == t12) { used.Add(allow); continue; }
                }
                problems.Add($"{key}: its skin faces do not keep their rig 10 tones: rig 10 [{t10}], rig 12 [{t12}]");
            }
            foreach (Rig12ColourException x in Rig12ColourExceptions)
                if (Array.IndexOf(CharacterOutfits.Rig12VillagerKeys, x.Key) >= 0 && !used.Contains(x))
                    problems.Add($"{x.Key}: its colour exception is no longer needed (rig 12 matches rig 10 there); remove it");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>One accepted colour difference between a villager's rig 10 and rig 12 skins: either one material
        /// drawn in a single flat colour on rig 12 (<see cref="FlatMaterial"/>, <see cref="FlatColour"/>), or a stated
        /// number of extra skin faces at one part, material and tone (<see cref="ExtraFacesAt"/>, <see cref="ExtraFaces"/>).
        /// Nothing else about the villager may differ.</summary>
        public sealed class Rig12ColourException
        {
            public string Key, Reason, FlatMaterial, ExtraFacesAt;
            public UnityEngine.Color32 FlatColour;
            public int ExtraFaces;
        }

        /// <summary>
        /// <b>The accepted colour differences of villagers moved to rig 12</b> (2026-12-14, accepted on review for batches 3 and 4).
        /// Each allows exactly what it states; <see cref="EveryVillagerMovedToRig12_KeepsItsColours"/> fails
        /// on any other difference, and on an exception the villager no longer needs.
        /// </summary>
        public static readonly Rig12ColourException[] Rig12ColourExceptions =
        {
            new Rig12ColourException
            {
                Key = "marguerite_leblanc", ExtraFacesAt = "head:skin:0", ExtraFaces = 1,
                Reason = "under her kerchief rig 12's head shows one skin face more (29 against 28), at the same tone",
            },
            new Rig12ColourException
            {
                Key = "lionel_cormier", FlatMaterial = "stub", FlatColour = new UnityEngine.Color32(138, 86, 54, 255),
                Reason = "rig 12 draws the fisher body's stubble in one flat colour where rig 10 shades it over six",
            },
            new Rig12ColourException
            {
                Key = "alban_doucet", FlatMaterial = "stub", FlatColour = new UnityEngine.Color32(138, 86, 54, 255),
                Reason = "rig 12 draws the fisher body's stubble in one flat colour where rig 10 shades it over six (accepted for batch 4)",
            },
        };

        /// <summary>
        /// <b>The run-time paint lands the same on rig 12.</b> A villager whose build carries its own hair or trim colour
        /// (Marguerite's white apron, Lionel's brown hair) is painted over at run time (<c>CastFigureColours</c>) from
        /// the builder contract, which is still rig 10's. For every villager moved to rig 12 with such a build, the paint
        /// must succeed on the rig 12 skin and give, material by material, the colours it gives on the rig 10 skin.
        /// </summary>
        [Test]
        public void RunTimePaint_GivesTheSameColours_OnRig12AsOnRig10()
        {
            var builder = HiddenHarbours.Core.CharacterBuilderDef.LoadShipped();
            Assert.IsNotNull(builder, "the shipped builder def");
            var problems = new List<string>();
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
            {
                CharacterOutfits.Outfit o = CharacterOutfits.Find(CharacterRigKit.Rig10, key);
                var build = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterBuildDef>(
                    $"Assets/_Project/Data/Characters/VillagerBuilds/{o.Stem}Build.asset");
                if (build == null || build.ColourOverrides().Length == 0) continue;
                var old = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(
                    $"{CharacterSkinAssetBaker.AssetFolder}/{key}.asset");
                var now = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(
                    CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig12, key));
                Assert.IsNotNull(old, key + " rig 10 skin");
                Assert.IsNotNull(now, key + " rig 12 skin");
                Assert.IsTrue(HiddenHarbours.Core.CharacterBuilder.TryRepaint(builder, old, o.BasePreset, build,
                    out UnityEngine.Color32[][] c10, out string why10), $"{key} on rig 10: {why10}");
                if (!HiddenHarbours.Core.CharacterBuilder.TryRepaint(builder, now, o.BasePreset, build,
                        out UnityEngine.Color32[][] c12, out string why12))
                {
                    problems.Add($"{key}: the run-time paint refuses its rig 12 skin: {why12}");
                    continue;
                }
                Rig12ColourException allow = Array.Find(Rig12ColourExceptions, x => x.Key == key);
                for (int m = 0; m < now.Materials.Length; m++)
                {
                    string name = now.Materials[m].Name;
                    int om = Array.FindIndex(old.Materials, x => x.Name == name);
                    if (om < 0) continue;
                    // The one accepted difference (Lionel's flat stubble) is the baked colour, which paint leaves alone.
                    if (allow != null && allow.FlatMaterial == name && SameColours(c12[m], now.Materials[m].Colors)) continue;
                    if (!SameColours(c10[om], c12[m]))
                        problems.Add($"{key}: '{name}' is painted other colours on rig 12 than on rig 10");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        static bool SameColours(UnityEngine.Color32[] a, UnityEngine.Color32[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return a == b;
            for (int i = 0; i < a.Length; i++)
                if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b || a[i].a != b[i].a) return false;
            return true;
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

        /// <summary>The cast's own ramps (Hector's drab) are installed into the rig 10 and the rig 12 host alike, with the
        /// same steps from the one definition, and never written into either rig's file.</summary>
        [Test]
        public void CastRamps_PaintInTheHost_AndTheRigFileIsUntouched()
        {
            foreach (CharacterRigKit kit in new[] { CharacterRigKit.Rig10, CharacterRigKit.Rig12, CharacterRigKit.Rig13 })
            {
                using var host = RigScriptHostFactory.Create();
                CharacterSkinExtractor.Load9(host, kit);
                CharacterSkinExtractor.Load9(host, kit); // idempotent
                string g = kit.GlobalName;
                foreach (CharacterOutfits.CastRamp r in CharacterOutfits.CastRamps)
                {
                    Assert.AreEqual(1, (int)host.EvaluateNumber(
                        $"{g}.OPTIONS['{r.Axis}'].filter(function(k){{return k==='{r.Key}';}}).length"),
                        $"{kit}: {r.Axis} '{r.Key}' is offered once by the host");
                    Assert.AreEqual(string.Join(",", r.Ramp),
                        host.EvaluateString($"{g}.palettes['{r.Table}']['{r.Key}'].join(',')"), $"{kit}: {r.Key}");
                    CollectionAssert.Contains(CharacterBuilderContractBaker.CastOnly, (r.Axis, r.Key),
                        $"{r.Axis} '{r.Key}' is the cast's alone; the creator must refuse it");
                }
                StringAssert.DoesNotContain("drab", System.IO.File.ReadAllText(
                    System.IO.Path.Combine(RigCatalog.RepoRoot, kit.ScriptPath)),
                    $"{kit}: the cast ramp lives in the host, never in the pinned rig");
            }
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
