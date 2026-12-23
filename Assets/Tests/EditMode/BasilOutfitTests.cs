using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Basil Samson wears his own outfit (owner, 2026-11-25: outfit A, a cream knit jumper, charcoal
    /// trousers and a navy peaked cap) as a skin of his own, and Hector Bernard wears his own (owner, 2026-12-05). Both ends of the chain are held: the data (NpcDef, build, visual, skin) and the one
    /// reference the St Peters scene draws Basil with, since a scene placed before the outfit existed
    /// would otherwise keep drawing the skipper.
    /// </summary>
    public class BasilOutfitTests
    {
        const string Npcs = "Assets/_Project/Data/NPCs";
        const string BasilVisualPath = "Assets/_Project/Data/Characters/BasilIso.asset";
        const string SkipperVisualPath = "Assets/_Project/Data/Characters/SkipperIso.asset";
        const string StPetersScene = "Assets/_Project/Scenes/StPeters.unity";
        const string BasilRig10SkinPath = "Assets/_Project/Data/Characters/Skin/basil.asset";
        static string Rig12SkinId => CharacterSkinAssetBaker.VariantIdFor(CharacterRigKit.Rig12, "basil");

        // The seated boat states the rig 12 skins do not bake yet (the intake doc: "stay ashore").
        static readonly string[] SeatedBoatStatesRig12LacksYet =
        {
            "drive_helm_bowrider", "drive_helm_express_cruiser", "drive_helm_go_fast", "astride_helm_jet_ski", "row_oars",
        };

        static NpcDef Npc(string asset)
        {
            var npc = AssetDatabase.LoadAssetAtPath<NpcDef>($"{Npcs}/{asset}.asset");
            Assert.IsNotNull(npc, $"no NpcDef at {Npcs}/{asset}.asset");
            return npc;
        }

        static IEnumerable<string> ActivityClips(NpcActivityDef activity)
        {
            NpcClipRotation rotation;
            switch (activity)
            {
                case NpcAnglingActivityDef angling:
                    yield return angling.Script.LandClipKey;
                    var show = angling.Script.ShowCatch;
                    yield return show.TurnClipKey;
                    yield return show.ClipKey;
                    yield return show.StowClipKey;
                    foreach (var key in show.StowClipKeysByFacing ?? Array.Empty<string>()) yield return key;
                    yield break;
                case NpcChoreographyActivityDef job:
                    yield return job.CarryWalkState;
                    foreach (var step in job.Opening.Concat(job.Loop).Concat(job.Closing)) yield return step.State;
                    yield break;
                case NpcBeatLoopActivityDef part:
                    yield return part.StateKey;
                    yield break;
                case NpcStoreBoardActivityDef board:
                    yield return board.ReachState;
                    yield break;
                case NpcBarKeeperActivityDef bar:
                    foreach (var task in bar.Tasks)
                    {
                        yield return task.PickUp;
                        yield return task.Loop;
                        yield return task.PutDown;
                    }
                    yield break;
                case NpcSeatedActivityDef seat:
                    yield return seat.PoseState;
                    yield return seat.SitDownState;
                    yield return seat.StandUpState;
                    yield return seat.DrinkRestState;
                    rotation = seat.Rotation;
                    break;
                case NpcStandingActivityDef standing:
                    yield return standing.DrinkRestState;
                    rotation = standing.Rotation;
                    break;
                default:
                    throw new NotSupportedException(activity.GetType().Name);
            }
            if (rotation == null) yield break;
            yield return rotation.SipState;
            foreach (var choice in rotation.Clips) yield return choice.StateKey;
        }

        [Test]
        public void EveryVillagerDrawsTheClipsNamedByTheirActivities()
        {
            int checkedClips = 0;
            foreach (var (npc, activity) in CharacterSkinAssetBaker.RoutineActivities())
            {
                var skin = npc.Build.Visual.Skin;
                foreach (string key in ActivityClips(activity).Where(k => !string.IsNullOrEmpty(k)))
                {
                    // The counter rotation skips unavailable fidgets. Marguerite has her own pair.
                    if (npc.Id == "npc.marguerite_leblanc" && activity.Id == "npc_activity.store_counter_tending"
                        && key == "idleScratch") continue;
                    Assert.IsTrue(skin.TryGetClip(key, out _) && skin.DrawsAsMesh(key),
                        $"{npc.Id} / {activity.Id} needs {key} on {skin.Id}");
                    checkedClips++;
                }
            }
            Assert.Positive(checkedClips);
        }

        [Test]
        public void BasilsFigure_ResolvesToHisOwnSkin()
        {
            NpcDef basil = Npc("BasilSamson");
            Assert.IsNotNull(basil.Build, "Basil has no build");
            Assert.AreEqual("char_build.basil", basil.Build.Id);
            Assert.AreEqual("basil", basil.Build.Preset);
            Assert.IsNotNull(basil.Build.Visual, "Basil's build has no visual def");
            Assert.AreEqual("visual.basil_iso", basil.Build.Visual.Id);
            Assert.IsNotNull(basil.Build.Visual.Skin, "Basil's visual def links no skin, so he would draw as sprites");
            // Basil moved to rig 12 in villager batch 2 (2026-12-11): his visual names his own outfit's rig 12 skin,
            // and the rig 10 skin he wore until then stays in place.
            Assert.AreEqual(Rig12SkinId, basil.Build.Visual.Skin.Id);
            Assert.AreEqual("basil", basil.Build.Visual.Skin.Preset);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(BasilRig10SkinPath), "Basil's rig 10 skin is gone");
            Assert.IsTrue(basil.Build.Visual.Skin.IsUsable(), "Basil's skin does not read as usable");
            Assert.IsTrue(basil.HasBakedBody, "Basil's build reads as no baked body");
        }

        // Owner, 2026-12-05: Hector leaves the skipper's oilskins for his own outfit (olive drab oilskins,
        // a cream collar, a charcoal flat cap), so neither he nor Basil wears the bare skipper skin.
        [Test]
        public void HectorsFigure_WearsHisOwnOutfit_NotTheSkippersNorBasils()
        {
            NpcDef hector = Npc("HectorBernard");
            Assert.IsNotNull(hector.Build, "Hector has no build");
            Assert.AreEqual("char_build.hector_bernard", hector.Build.Id);
            Assert.AreEqual("hector_bernard", hector.Build.Preset);
            Assert.IsNotNull(hector.Build.Visual?.Skin, "Hector's visual def links no skin");
            // Hector moved to rig 12 (2026-12-15): his visual names his own outfit's rig 12 skin, and the rig 10 skin
            // he wore until then stays in place.
            Assert.AreEqual(CharacterSkinAssetBaker.VariantIdFor(CharacterRigKit.Rig12, "hector_bernard"), hector.Build.Visual.Skin.Id);
            Assert.AreEqual("hector_bernard", hector.Build.Visual.Skin.Preset);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<CharacterSkinDef>("Assets/_Project/Data/Characters/Skin/hector_bernard.asset"),
                "Hector's rig 10 skin is gone");
            Assert.AreNotEqual("charskin.skipper", hector.Build.Visual.Skin.Id);
            Assert.AreNotEqual("charskin.basil", hector.Build.Visual.Skin.Id);
        }

        /// <summary>
        /// Basil draws as a mesh in every state the skipper does and every state his own rig 10 skin did, so he
        /// never drops to sprites mid-routine. The one exception is the seated boat states rig 12 does not bake
        /// yet (the three drive helms, the jet ski and the oars): allowed missing only while Basil skippers no
        /// boat, which is held here too. Any other missing state fails.
        /// </summary>
        [Test]
        public void BasilsSkin_IsNotTheSkippersAndDrawsTheSameStates()
        {
            CharacterSkinDef basil = Npc("BasilSamson").Build.Visual.Skin;
            CharacterSkinDef skipper = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(SkipperVisualPath)?.Skin;
            CharacterSkinDef rig10 = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(BasilRig10SkinPath);
            Assert.IsNotNull(skipper, "the skipper's visual links no skin");
            Assert.IsNotNull(rig10, "Basil's rig 10 skin is gone");
            Assert.AreNotSame(skipper, basil);
            Assert.AreNotEqual(skipper.Id, basil.Id);

            foreach (var (name, other) in new[] { ("the skipper", skipper), ("his rig 10 skin", rig10) })
            {
                var missing = other.MeshStates.Except(basil.MeshStates).OrderBy(s => s, StringComparer.Ordinal).ToList();
                var unexpected = missing.Where(s => Array.IndexOf(SeatedBoatStatesRig12LacksYet, s) < 0).ToList();
                CollectionAssert.IsEmpty(unexpected,
                    $"Basil's skin drops states {name} draws: {string.Join(", ", unexpected)}. He would fall to sprites " +
                    "mid-routine");
            }

            string basilVisual = AssetDatabase.GetAssetPath(Npc("BasilSamson").Build.Visual);
            foreach (string guid in AssetDatabase.FindAssets("t:BoatOwnerDef"))
            {
                var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsFalse(owner != null && owner.Skipper != null && AssetDatabase.GetAssetPath(owner.Skipper) == basilVisual,
                    $"{owner?.name} has Basil skipper a boat, but his skin has no seated helm or oars states");
            }
        }

        [Test]
        public void StPetersScene_DrawsBasilWithHisOwnVisual()
        {
            string basilGuid = AssetDatabase.AssetPathToGUID(BasilVisualPath);
            string skipperGuid = AssetDatabase.AssetPathToGUID(SkipperVisualPath);
            Assert.IsNotEmpty(basilGuid, $"{BasilVisualPath} is not in the asset database");

            string scene = File.ReadAllText(StPetersScene);
            // The BasilSamson GameObject's id, then the IsoCharacterSprite on that GameObject.
            Match go = Regex.Match(scene, @"--- !u!1 &(\d+)\r?\nGameObject:(?:(?!\n--- ).)*?m_Name: BasilSamson\r?\n",
                                   RegexOptions.Singleline);
            Assert.IsTrue(go.Success, "St Peters has no BasilSamson GameObject");
            string id = go.Groups[1].Value;
            Match sprite = Regex.Match(scene,
                @"m_GameObject: \{fileID: " + id + @"\}(?:(?!\n--- ).)*?IsoCharacterSprite\r?\n\s*_visual: \{fileID: \d+, guid: ([0-9a-f]{32})",
                RegexOptions.Singleline);
            Assert.IsTrue(sprite.Success, "Basil's GameObject in St Peters carries no IsoCharacterSprite");
            Assert.AreEqual(basilGuid, sprite.Groups[1].Value,
                sprite.Groups[1].Value == skipperGuid
                    ? "St Peters still draws Basil with the skipper's visual def (oilskins)"
                    : "St Peters draws Basil with a visual def that is not his");
        }
    }
}
