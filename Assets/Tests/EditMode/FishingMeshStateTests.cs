using System;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public sealed class FishingMeshStateTests
    {
        static readonly string[] Presets =
            { "fisher", "ginny", "skipper", "nan", "hand", "cutter", "packer", "deckboss", "boy", "girl" };
        static readonly string[] Required =
            { "hold", "cast", "bite", "strike", "reel", "land", "castBack", "castRelease", "dig" };

        [TestCaseSource(nameof(Presets))]
        public void EveryRig103SkinCarriesAndEnablesEveryFishingAndDigClip(string preset)
        {
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(
                $"Assets/_Project/Data/Characters/Skin/{preset}.asset");
            Assert.IsNotNull(skin, preset);
            Assert.AreEqual("10.3", skin.SourceRigRevision, preset);
            Assert.IsTrue(skin.IsUsable(), preset);
            Assert.AreEqual(69, skin.MeshStates.Length,
                "31 adopted states plus the nine fishing/dig states plus the one-stroke rowing clip row_oars " +
                "plus the three idle fidget one-shots plus the show and stow catch clips plus the villager's land-beside clip plus the carry walk " +
                "plus the three later idle fidgets (look, pockets, sky) plus the shellfish pick and the four two-hand carry clips plus five ladder/deck states and the eight per-facing stows (carryStow_N..NW)");
            Assert.AreEqual(69, skin.MeshStates.Distinct(StringComparer.Ordinal).Count());
            Assert.Contains("row_oars", skin.MeshStates, preset + ": row_oars");
            foreach (string fidget in new[] { "idleShift", "idleScratch", "idleHips", "showCatch", "stowCatch", "landBeside", "walkCarry", "idleLook", "idlePockets", "idleSky", "pickShell", "twoHandLift", "twoHandIdle", "twoHandWalk", "twoHandSet", "carryStow_N", "carryStow_NE", "carryStow_E", "carryStow_SE", "carryStow_S", "carryStow_SW", "carryStow_W", "carryStow_NW" })
                Assert.Contains(fidget, skin.MeshStates, preset + ": " + fidget);
            CheckWorkClips(skin, preset);
        }

        [TestCaseSource(nameof(Presets))]
        public void EveryLinkedBodyDrawsTheFishingAndDigClips(string preset)
        {
            var skin = ShippedCharacterSkin.For(preset);
            Assert.AreEqual("13.0", skin.SourceRigRevision, preset);
            Assert.IsTrue(skin.IsUsable(), preset);
            CheckWorkClips(skin, preset);
            if (preset is "boy" or "girl") return; // Cast-only, no seated or landing jobs.
            var original = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(
                $"Assets/_Project/Data/Characters/Skin/{preset}.asset");
            CollectionAssert.IsSubsetOf(original.MeshStates, skin.MeshStates, preset);
            CollectionAssert.AllItemsAreUnique(skin.MeshStates, preset);
        }

        static void CheckWorkClips(CharacterSkinDef skin, string preset)
        {
            foreach (string key in Required)
            {
                Assert.IsTrue(skin.DrawsAsMesh(key), preset + ": " + key);
                Assert.IsTrue(skin.TryGetClip(key, out var clip), preset + ": " + key);
                Assert.IsTrue(clip.KeysWellFormed(skin.BoneCount), preset + ": " + key);
            }
            foreach (FishingPose pose in Enum.GetValues(typeof(FishingPose)))
                if (pose != FishingPose.None)
                    Assert.Contains(PlayerFishingAnimMath.StateKeyFor(pose), Required);
            Assert.AreEqual("dig", PlayerFishingAnimMath.DigStateKey);
        }

        [TestCase(FishingPhase.WindBack, 0f, "castBack")]
        [TestCase(FishingPhase.Cast, 0f, "castRelease")]
        [TestCase(FishingPhase.Waiting, 0f, "hold")]
        [TestCase(FishingPhase.Sinking, 0f, "hold")]
        [TestCase(FishingPhase.BiteNibble, 0f, "bite")]
        [TestCase(FishingPhase.Bite, 0f, "bite")]
        [TestCase(FishingPhase.Fighting, 0f, "strike")]
        [TestCase(FishingPhase.FightDeep, 0f, "strike")]
        [TestCase(FishingPhase.FightSurface, 0f, "strike")]
        [TestCase(FishingPhase.Fighting, 1f, "reel")]
        [TestCase(FishingPhase.FightDeep, 1f, "reel")]
        [TestCase(FishingPhase.FightSurface, 1f, "reel")]
        [TestCase(FishingPhase.Landed, 0f, "land")]
        [TestCase(FishingPhase.Idle, 0f, null)]
        [TestCase(FishingPhase.Tending, 0f, null)]
        public void TheExistingSpritePhaseMappingNamesTheMeshClip(FishingPhase phase, float seconds, string expected)
        {
            var pose = PlayerFishingAnimMath.PoseFor(phase, seconds, 0.5f, stationary: true);
            Assert.AreEqual(expected, PlayerFishingAnimMath.StateKeyFor(pose));
        }

        [Test]
        public void TheOneSwitchShipsOnInCodeAndData()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                Assert.IsTrue(config.MeshFishingAndDig);
                var shipped = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
                Assert.IsNotNull(shipped);
                Assert.IsTrue(shipped.MeshFishingAndDig);
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }
    }
}
