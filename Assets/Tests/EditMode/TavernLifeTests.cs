using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>Tavern life, pass 1, as data.</b> The listeners' beat-locked clips (a foot tap, a clap along) are switched on
    /// at modest weights in the seats and at the bar, keep the band's beat and hours, and are real beat-locked loops on
    /// the villagers' skins; the seats sit down and stand up on clips that land on the seated pose with the feet still,
    /// switched on for every rig 12 villager by the idempotent SeatSteps step; and at the band's hour somebody is in
    /// the audience to keep the beat.
    /// </summary>
    public sealed class TavernLifeTests
    {
        const string Activities = "Assets/_Project/Data/NPCs/Activities/";
        static readonly string[] SeatedListeners = { "RoundTableSeatActivity", "BoothSeatActivity", "BarStoolSeatActivity" };
        const string StandingListener = "BarCustomerActivity";
        /// <summary>The kit's beat-locked clips: 24 frames over the band's cycle.</summary>
        const int KitLoopFrames = 24;
        /// <summary>The most of a turn's draw the beat may take: listeners keep it now and then, and the long stillness
        /// and the other seated turns stay the bulk of the evening.</summary>
        const float ModestShare = 0.3f;

        static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(a, Is.Not.Null, path);
            return a;
        }

        static TavernBandDef Band() => StPetersTavern.LoadBand();

        static IEnumerable<(string name, NpcClipRotation rotation)> ListenerRotations()
        {
            foreach (string n in SeatedListeners) yield return (n, Load<NpcSeatedActivityDef>(Activities + n + ".asset").Rotation);
            yield return (StandingListener, Load<NpcStandingActivityDef>(Activities + StandingListener + ".asset").Rotation);
        }

        static IEnumerable<CharacterSkinDef> VillagerSkins() =>
            CharacterOutfits.Rig12VillagerKeys.Select(k =>
                Load<CharacterSkinDef>(CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig12, k)));

        [Test]
        public void TheListeners_KeepTheBandsBeat_AtModestWeights()
        {
            TavernBandDef band = Band();
            foreach ((string name, NpcClipRotation rotation) in ListenerRotations())
            {
                Assert.That(rotation.Band, Is.SameAs(band), name + " keeps the tavern band's beat");
                NpcClipChoice[] beat = rotation.Clips.Where(c => c.BeatLocked).ToArray();
                Assert.That(beat, Is.Not.Empty, name + " has a beat-locked choice");
                Assert.That(beat.All(c => c.Weight > 0f), Is.True, name + ": switched on");
                Assert.That(beat.All(c => c.HeldProp == null), Is.True, name + ": nothing in hand to tap");
                float share = beat.Sum(c => c.Weight) / rotation.Clips.Sum(c => c.Weight);
                Assert.That(share, Is.LessThanOrEqualTo(ModestShare), name + ": a modest share of the draw, " + share);
                Assert.That(rotation.Clips.Any(c => string.IsNullOrEmpty(c.StateKey) && c.Weight > 0f), Is.True,
                            name + " keeps its still turns");
                Assert.That(rotation.TurnSeconds, Is.GreaterThan(band.LoopSeconds), name + ": a whole band cycle fits a turn");
                foreach (NpcClipChoice c in rotation.Clips.Where(x => !x.BeatLocked && !string.IsNullOrEmpty(x.StateKey)))
                    Assert.That(c.StateKey, Is.Not.EqualTo("footTap").And.Not.EqualTo("clapAlongSeated").And.Not.EqualTo("clapAlong"),
                                name + ": a beat clip off the beat");
            }
            foreach (string n in SeatedListeners)
            {
                NpcClipRotation r = Load<NpcSeatedActivityDef>(Activities + n + ".asset").Rotation;
                Assert.That(r.Clips.Where(c => c.BeatLocked).Select(c => c.StateKey),
                            Is.EquivalentTo(new[] { "footTap", "clapAlongSeated", "sitClap", "sitTapFoot" }), n);
            }
            Assert.That(Load<NpcStandingActivityDef>(Activities + StandingListener + ".asset").Rotation.Clips
                            .Where(c => c.BeatLocked).Select(c => c.StateKey), Is.EquivalentTo(new[] { "clapAlong" }));
        }

        /// <summary>Every beat-locked clip a listener may pick is, on every rig 12 villager's skin that draws it, a loop of
        /// the kit's original 24 frames or a shorter keyed gesture scrubbed over one band cycle, so the beat is
        /// heard.</summary>
        [Test]
        public void EveryBeatClip_IsALoopOfOneBandCycle_OnTheVillagersSkins()
        {
            TavernBandDef band = Band();
            var keys = new HashSet<string>(ListenerRotations().SelectMany(r => r.rotation.Clips).Where(c => c.BeatLocked).Select(c => c.StateKey));
            int checkedClips = 0;
            foreach (CharacterSkinDef skin in VillagerSkins())
            foreach (string key in keys)
            {
                if (!skin.DrawsAsMesh(key)) continue;
                Assert.That(skin.TryGetClip(key, out CharacterSkinDef.SkinClip clip), Is.True, skin.name + " " + key);
                Assert.That(clip.Loop, Is.True, skin.name + " " + key);
                int frames = key == "sitClap" ? 12 : key == "sitTapFoot" ? 8 : KitLoopFrames;
                Assert.That(clip.FrameCount, Is.EqualTo(frames), skin.name + " " + key);
                if (frames == KitLoopFrames)
                    Assert.That(clip.FrameCount / clip.FramesPerSecond, Is.EqualTo(band.LoopSeconds).Within(0.01), skin.name + " " + key);
                else
                    Assert.AreEqual(frames / 2, TavernClipSchedule.FrameFromLoopPhase(0.5, frames));
                checkedClips++;
            }
            Assert.That(checkedClips, Is.GreaterThan(10), "the villagers' beat clips were read");
        }

        /// <summary>At the band's hour somebody is a listener: a villager in the tavern on a seat or at the bar whose
        /// activity keeps the beat (Marguerite, at the door table).</summary>
        [Test]
        public void AtTheBandsHour_SomebodyListens()
        {
            TavernBandDef band = Band();
            var listeners = new List<string>();
            foreach (RoutineDef r in StPetersRoutines.LoadRoutines())
            {
                float[] hours = r.Entries.Select(e => e.StartHour).ToArray();
                RoutineEntry e = r.Entries[RoutineSchedule.BlockIndexAt(22f, hours)];
                NpcClipRotation rotation = e.Doing is NpcSeatedActivityDef s ? s.Rotation
                                         : e.Doing is NpcStandingActivityDef st ? st.Rotation : null;
                if (rotation != null && rotation.BandPlaysAt(22f) && rotation.Clips.Any(c => c.BeatLocked && c.Weight > 0f))
                    listeners.Add(r.Id);
            }
            Assert.That(listeners, Does.Contain("routine.marguerite_leblanc"));
            Assert.That(band.PlaysAt(22f), Is.True);
        }

        // ---- sitting down and standing up -------------------------------------------------------------------

        [Test]
        public void TheSeats_SitDownAndStandUp_OnClipsThatLandOnTheSeatedPose_FeetStill()
        {
            foreach (string n in SeatedListeners)
            {
                var seat = Load<NpcSeatedActivityDef>(Activities + n + ".asset");
                Assert.That(seat.SitDownState, Is.EqualTo("sitDown"), n);
                Assert.That(seat.StandUpState, Is.EqualTo("standUp"), n);
                Assert.That(seat.PoseScrub01, Is.EqualTo(0f), n + ": the held pose is the seated clip's first frame");
            }
            var pose = Load<NpcSeatedActivityDef>(Activities + SeatedListeners[0] + ".asset");
            int skins = 0;
            foreach (CharacterSkinDef skin in VillagerSkins())
            {
                if (!pose.DrawsOn(skin)) continue;
                skins++;
                Assert.That(skin.DrawsAsMesh(pose.SitDownState) && skin.DrawsAsMesh(pose.StandUpState), Is.True,
                            skin.name + " draws the sit-down and stand-up (the SeatSteps step)");
                Assert.That(skin.TryGetClip(pose.PoseState, out CharacterSkinDef.SkinClip seated), Is.True);
                Assert.That(skin.TryGetClip(pose.SitDownState, out CharacterSkinDef.SkinClip down), Is.True);
                Assert.That(skin.TryGetClip(pose.StandUpState, out CharacterSkinDef.SkinClip up), Is.True);
                Assert.That(down.Loop || up.Loop, Is.False, skin.name + ": one-shots");
                int bones = skin.BoneCount;
                Assert.That(FrameDistance(down, down.FrameCount - 1, seated, 0, bones), Is.LessThan(1e-4f),
                            skin.name + ": the sit-down ends on the seated pose");
                Assert.That(FrameDistance(up, 0, seated, 0, bones), Is.LessThan(1e-4f),
                            skin.name + ": the stand-up starts on the seated pose");
                // Feet planted: the figure's ground (root) bone never moves, so nothing slides.
                foreach (CharacterSkinDef.SkinClip c in new[] { down, up })
                    for (int f = 0; f < c.FrameCount; f++)
                        Assert.That(c.Keys[f * bones].Position.sqrMagnitude, Is.LessThan(1e-8f), skin.name + " frame " + f);
            }
            Assert.That(skins, Is.GreaterThanOrEqualTo(10), "the villagers' seated skins were read");
        }

        static float FrameDistance(CharacterSkinDef.SkinClip a, int fa, CharacterSkinDef.SkinClip b, int fb, int bones)
        {
            float worst = 0f;
            for (int i = 0; i < bones; i++)
            {
                var ka = a.Keys[fa * bones + i];
                var kb = b.Keys[fb * bones + i];
                // Position in metres; rotation as 1 - |q.q'| (0 for the same turn).
                worst = Mathf.Max(worst, (ka.Position - kb.Position).magnitude,
                                  1f - Mathf.Abs(Quaternion.Dot(ka.Rotation, kb.Rotation)));
            }
            return worst;
        }

        [Test]
        public void TheSeatStepsStep_IsIdempotent_AndHasNothingLeftToDo()
        {
            string report = CharacterSkinAssetBaker.SwitchOnSeatSteps(dryRun: true);
            StringAssert.StartsWith("[seat-steps] dry run: 0 skin(s) to change", report, report);
        }
    }
}
