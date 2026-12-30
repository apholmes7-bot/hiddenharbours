using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Content validation for the villagers' own outfits: one <see cref="CharacterBuildDef"/> per character, written by
    /// <c>docs/art/rigs/villager-outfits-kit/data.cjs</c> from <c>outfits.json</c> (the audit and the near rule:
    /// <c>docs/art/villager-outfit-audit.md</c>).
    ///
    /// <para>They live in their own folder, not <c>Data/Characters/Builds</c>: that folder is the character creator's
    /// catalog, and the owner's rule is that no villager wears what the player can pick. Each build names the BODY the
    /// character stands on today (a preset the editor bakes) plus the colour keys of the outfit, so it draws now; the cut
    /// half of the outfit is a bake the editor still owes, after which Preset and Visual move on the same asset and the
    /// id never changes.</para>
    /// </summary>
    public class VillagerBuildContentTests
    {
        const string VillagerFolder = "Assets/_Project/Data/Characters/VillagerBuilds";
        const string CreatorFolder = "Assets/_Project/Data/Characters/Builds";
        const string RampsPath = "Assets/_Project/Data/Characters/CharacterRamps10.asset";
        const string CreatorPath = "Assets/_Project/Resources/CharacterBuilder10.asset";
        const string DataNpcs = "Assets/_Project/Data/NPCs";

        static CharacterBuildDef[] In(string folder) =>
            AssetDatabase.FindAssets("t:CharacterBuildDef", new[] { folder })
                         .Select(AssetDatabase.GUIDToAssetPath)
                         .Select(AssetDatabase.LoadAssetAtPath<CharacterBuildDef>)
                         .Where(b => b != null)
                         .OrderBy(b => b.Id, System.StringComparer.Ordinal)
                         .ToArray();

        static bool IsVillagerBuild(CharacterBuildDef b) =>
            b != null && AssetDatabase.GetAssetPath(b).StartsWith(VillagerFolder + "/", System.StringComparison.Ordinal);

        [Test]
        public void TheVillagerFolder_HoldsTheirBuilds()
        {
            // Append-only: 25 outfits landed with the audit (Hubert Gaudet keeps the outfit baked with the tavern,
            // char_build.hubert); more may follow, none may go.
            Assert.That(In(VillagerFolder).Length, Is.GreaterThanOrEqualTo(25),
                $"{VillagerFolder} lost builds. Ids are append-only; re-run the kit's bake.cjs.");
        }

        [Test]
        public void EveryVillagerBuildId_IsUnique_AndCorrectlyShaped_AcrossBothFolders()
        {
            var shape = new Regex(@"^char_build\.[a-z0-9]+(_[a-z0-9]+)*$");
            var seen = new Dictionary<string, string>(System.StringComparer.Ordinal);
            foreach (var b in In(CreatorFolder)) seen[b.Id] = AssetDatabase.GetAssetPath(b);

            foreach (var b in In(VillagerFolder))
            {
                string path = AssetDatabase.GetAssetPath(b);
                Assert.IsTrue(shape.IsMatch(b.Id ?? ""),
                    $"'{path}' has id '{b.Id}': build ids are char_build.snake_case and append-only.");
                Assert.IsFalse(seen.ContainsKey(b.Id),
                    $"Duplicate build id '{b.Id}': {path} collides with {(seen.TryGetValue(b.Id, out var other) ? other : "?")}.");
                seen[b.Id] = path;
            }
        }

        [Test]
        public void EveryVillagerBuild_StandsOnABakedBody_WithThatBodysSheets()
        {
            var baked = CharacterBuildsBuilder.Presets.Select(p => p.preset).ToArray();
            var core = In(CreatorFolder).ToDictionary(b => b.Id, System.StringComparer.Ordinal);

            foreach (var b in In(VillagerFolder))
            {
                // Baked: the build wears the villager's own outfit (CharacterOutfits), with that outfit's own visual and skin.
                var outfit = HiddenHarbours.Tools.RigBaking.CharacterOutfits.Find(
                    HiddenHarbours.Tools.RigBaking.CharacterRigKit.Rig10, b.Preset);
                if (outfit != null && !baked.Contains(b.Preset))
                {
                    Assert.AreEqual("char_build." + outfit.Key, b.Id, $"'{b.Id}' wears outfit '{outfit.Key}', which is another villager's.");
                    Assert.IsTrue(b.HasBakedBody, $"'{b.Id}' wears outfit '{outfit.Key}' with no baked body behind it.");
                    Assert.AreEqual(CharacterVisualLibraryBuilder.CastVisualId(outfit.Key), b.Visual.Id,
                        $"'{b.Id}' wears outfit '{outfit.Key}' but wires visual '{b.Visual.Id}': Preset and Visual move together.");
                    // A villager moved to rig 12 draws the same outfit's rig 12 skin; every other draws the rig 10 one.
                    string skinId = HiddenHarbours.Tools.RigBaking.CharacterSkinAssetBaker.VariantIdFor(
                        HiddenHarbours.Tools.RigBaking.CharacterRigKit.Rig13, outfit.Key);
                    Assert.AreEqual(skinId, b.Visual.Skin != null ? b.Visual.Skin.Id : null,
                        $"'{b.Id}': the outfit's visual does not draw the outfit's own skin.");
                    continue;
                }
                // Not baked: the build stands on the body the villager wore, with that body's visual.
                Assert.Contains(b.Preset, baked,
                    $"'{b.Id}' names preset '{b.Preset}', which is not one the bake produces " +
                    $"({string.Join(", ", baked)}). A build with no body behind it places an invisible person.");
                Assert.IsTrue(b.HasBakedBody, $"'{b.Id}' has no baked sheets behind it.");
                Assert.IsTrue(core.TryGetValue("char_build." + b.Preset, out var body),
                    $"No core build 'char_build.{b.Preset}' to compare '{b.Id}' with.");
                if (b.Id == "char_build.sam_landry" || b.Id == "char_build.lucie_landry")
                {
                    string key = b.Id.Substring("char_build.".Length);
                    Assert.AreEqual($"charskin.{key}_rig13", b.Visual.Skin.Id);
                    CollectionAssert.AreEqual(body.Visual.WalkSheet, b.Visual.WalkSheet);
                    foreach (var clip in b.Visual.Skin.Clips)
                        StringAssert.DoesNotMatch("(?i)ladder|bucket", clip.StateKey);
                    continue;
                }
                Assert.AreSame(body.Visual, b.Visual,
                    $"'{b.Id}' says it stands on '{b.Preset}' but wires a different visual: Preset and Visual move together.");
            }
        }

        [Test]
        public void EveryVillagerColourKey_ResolvesAgainstTheRamps()
        {
            var ramps = AssetDatabase.LoadAssetAtPath<CharacterRampsDef>(RampsPath);
            Assert.IsNotNull(ramps, $"No CharacterRampsDef at {RampsPath}.");

            foreach (var b in In(VillagerFolder))
            {
                Assert.That(b.ColourOverrides().Length, Is.GreaterThan(0),
                    $"'{b.Id}' carries no colour keys: it would draw as its bare body, which the creator offers.");
                foreach (var (axis, key) in b.ColourOverrides())
                {
                    Assert.IsNotNull(ramps.Axis(axis), $"'{b.Id}' sets colour axis '{axis}', which the ramps do not carry.");
                    Assert.IsNotNull(ramps.Ramp(axis, key),
                        $"'{b.Id}' sets {axis} = '{key}', which is not a ramp the rig ships. Legal values: " +
                        $"{string.Join(", ", ramps.Axis(axis).Ramps.Select(r => r.Key))}.");
                }
            }
        }

        [Test]
        public void NoVillagerBuild_IsOfferedByTheCharacterCreator()
        {
            var creator = AssetDatabase.LoadAssetAtPath<CharacterBuilderDef>(CreatorPath);
            Assert.IsNotNull(creator, $"No CharacterBuilderDef at {CreatorPath}.");
            foreach (var b in creator.Builds)
                Assert.IsFalse(IsVillagerBuild(b),
                    $"The creator offers '{b.Id}', a villager's own outfit: the player may not pick what a villager wears.");
        }

        [Test]
        public void EveryNpcWearingAVillagerBuild_WearsItsOwn_AndTheBuilderAgrees()
        {
            var mapped = CharacterBuildsBuilder.CastMapping.ToDictionary(m => m.npcAsset, m => m.preset, System.StringComparer.Ordinal);
            int wearing = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:NpcDef", new[] { DataNpcs }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var npc = AssetDatabase.LoadAssetAtPath<NpcDef>(path);
                if (npc == null || !IsVillagerBuild(npc.Build)) continue;
                wearing++;
                Assert.IsTrue(npc.Id.StartsWith("npc.", System.StringComparison.Ordinal), $"{path} has id '{npc.Id}'.");
                Assert.AreEqual("char_build." + npc.Id.Substring("npc.".Length), npc.Build.Id,
                    $"{npc.DisplayName} wears '{npc.Build.Id}': a villager build is one person's outfit, named for them.");
                // A builder-owned NPC wears a villager build only when the mapping names that build's outfit, so the
                // builder's next run writes the same build back.
                if (mapped.TryGetValue(System.IO.Path.GetFileNameWithoutExtension(path), out string preset))
                    Assert.AreEqual(preset, npc.Build.Preset,
                        $"{npc.DisplayName}'s Build is owned by CharacterBuildsBuilder.CastMapping ('{preset}'), which would overwrite '{npc.Build.Preset}' on its next run.");
                Assert.IsTrue(npc.HasBakedBody, $"{npc.DisplayName}'s build has no baked sheets behind it.");
            }
            Assert.That(wearing, Is.GreaterThanOrEqualTo(10), "the NPCs the audit dressed lost their own builds");
        }
    }
}
