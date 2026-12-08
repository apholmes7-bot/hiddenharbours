using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The shellfish pick's cue and the two-hand carry's clip choice: a kept pick at a bed publishes Core's
    /// <see cref="JuiceMoment.ShellPick"/> at the bed (a refusal publishes nothing, the catch lands as
    /// before), the pick's timing fits the baked clip, and one thing in both hands picks the two-hand idle,
    /// walk, lift and set-down from the carry table, keyed off the hands data alone.
    /// </summary>
    public sealed class CarryPickClipsTests
    {
        private const string FisherSkin = "Assets/_Project/Data/Characters/Skin/fisher.asset";
        private const string BedPath = "Assets/_Project/Data/PickingBeds/StPetersWestTrailMussels.asset";

        // ---- the pick cue ---------------------------------------------------------------------------

        private sealed class Clock : IGameClock
        {
            public double Seconds = 10000d;
            public double TotalSeconds => Seconds;
            public GameTime Now => new GameTime(Seconds);
            public Season Season => default;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 0f;
            public float DayFraction => 0f;
            public bool IsPaused { get; set; } = true;
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class Tide : IEnvironmentService
        {
            public int WorldSeed { get; set; } = 4242;
            public TideProfile ActiveTideProfile { get; set; }
            public float Level;
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => Level;
        }

        private sealed class Hands : ICatchHands
        {
            public readonly List<CatchItem> Held = new();
            public bool TryPutInHand(in CatchItem item) { Held.Add(item); return true; }
            public bool TryTakeFromHand(out CatchItem item) { item = default; return false; }
            public bool TryPeekHand(out CatchItem item) { item = default; return false; }
        }

        private sealed class Licences : ILicenseService
        {
            public bool IsLicensed(string licenseId) => true;
            public void Grant(string licenseId) { }
            public int Count => 1;
        }

        private readonly List<Object> _made = new();
        private readonly List<JuiceMomentCue> _cues = new();
        private readonly List<int> _heldAtCue = new();
        private Hands _hands;
        private Tide _tide;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            PickingBedRegistry.Reset();
            UnlicensedCatch.ResetCatalog();
            EventBus.Clear<JuiceMomentCue>();
            EventBus.Clear<DevNotice>();
            _hands = new Hands();
            _tide = new Tide();
            GameServices.Clock = new Clock();
            GameServices.Environment = _tide;
            GameServices.CatchHands = _hands;
            GameServices.Licenses = new Licences();
            _cues.Clear();
            _heldAtCue.Clear();
            EventBus.Subscribe<JuiceMomentCue>(OnCue);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<JuiceMomentCue>(OnCue);
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            PickingBedRegistry.Reset();
            GameServices.Reset();
            UnlicensedCatch.ResetCatalog();
            EventBus.Clear<JuiceMomentCue>();
            EventBus.Clear<DevNotice>();
        }

        private void OnCue(JuiceMomentCue cue)
        {
            _cues.Add(cue);
            _heldAtCue.Add(_hands.Held.Count);
        }

        private PickingBedSite NewSite(out PickingBedDef bed)
        {
            bed = AssetDatabase.LoadAssetAtPath<PickingBedDef>(BedPath);
            Assert.IsNotNull(bed, BedPath);
            var go = new GameObject("CarryPickClipsTestsHost");
            _made.Add(go);
            go.transform.position = new Vector3(40f, -12f, 0f);
            var host = go.AddComponent<PickingBedHost>();
            host.Configure(new[] { bed });
            Assert.AreEqual(1, host.Sites.Count);
            return host.Sites[0];
        }

        [Test]
        public void AKeptPick_PublishesOneShellPickAtTheBed_AfterTheCatchIsInHand()
        {
            PickingBedSite site = NewSite(out PickingBedDef bed);
            _tide.Level = bed.UncoveredBelowMetres - 0.5f;
            PickingBedCheck picked = site.TryPick(site.transform.position);
            Assert.AreEqual(PickingBedStatus.Picked, picked.Status);
            Assert.AreEqual(1, _hands.Held.Count, "the pick is instant: the shellfish is in his hand");
            Assert.AreEqual(1, _cues.Count, "one cue per kept pick");
            Assert.AreEqual(JuiceMoment.ShellPick, _cues[0].Kind);
            Assert.AreEqual((Vector2)site.transform.position, _cues[0].At, "the point is the bed he faces");
            Assert.AreEqual(0f, _cues[0].Strength);
            Assert.IsFalse(_cues[0].FromBlade);
            Assert.AreEqual(1, _heldAtCue[0], "the cue follows the catch; nothing waits on it");
        }

        [Test]
        public void ARefusedPick_PublishesNoCue()
        {
            PickingBedSite site = NewSite(out PickingBedDef bed);
            _tide.Level = bed.UncoveredBelowMetres;   // covered
            Assert.AreEqual(PickingBedStatus.Covered, site.TryPick(site.transform.position).Status);
            _tide.Level = bed.UncoveredBelowMetres - 0.5f;
            Assert.AreEqual(PickingBedStatus.OutOfReach,
                site.TryPick((Vector2)site.transform.position + new Vector2(bed.ReachMetres + 1f, 0f)).Status);
            Assert.IsEmpty(_cues);
            Assert.IsEmpty(_hands.Held);
        }

        [Test]
        public void TheShellPickKind_IsNewAndAppended_SoNoOtherPresenterDressesIt()
        {
            Assert.AreEqual(6, (int)JuiceMoment.ShellPick, "append-only: the earlier kinds keep their numbers");
            Assert.AreEqual(5, (int)JuiceMoment.DigToss);
        }

        // ---- the pick clip and its timing -----------------------------------------------------------

        [Test]
        public void ThePickTiming_IsShippedAndFitsThePlayersPickClip()
        {
            var timing = Resources.Load<ActionTimingDef>(PlayerFishingAnimMath.PickTimingResource);
            Assert.IsNotNull(timing, "Resources/" + PlayerFishingAnimMath.PickTimingResource);
            Assert.AreEqual("timing.pick", timing.Id);
            Assert.AreEqual(0f, timing.ImpactDelaySeconds, "nothing waits on a contact frame");

            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(FisherSkin);
            Assert.IsNotNull(skin, FisherSkin);
            Assert.IsTrue(skin.TryGetClip(PlayerFishingAnimMath.PickStateKey, out var clip), "the player carries pickShell");
            Assert.IsTrue(skin.DrawsAsMesh(PlayerFishingAnimMath.PickStateKey), "pickShell is switched on");
            Assert.IsFalse(clip.Loop, "the pick is a one-shot");
            float clipSeconds = clip.FrameCount / clip.FramesPerSecond;
            Assert.AreEqual(clipSeconds, timing.Timing.TotalSeconds, 1e-3f, "the timing runs the clip's own length");
            ActionTiming t = timing.Timing;
            Assert.AreEqual(clip.FrameCount - 1, ActionTimingMath.FrameFor(t.StrikeSeconds, in t, clip.FrameCount),
                "the last frame lands as the strike ends");
            Assert.Less(ActionTimingMath.FrameFor(t.StrikeSeconds * 0.5f, in t, clip.FrameCount), clip.FrameCount - 1);
        }

        // ---- the two-hand carry ---------------------------------------------------------------------

        private sealed class Box : ICarriable, IHandsNeeded
        {
            public int Needed = 2;
            public int HandsNeeded => Needed;
            public string DefId => "test.two_hand_box";
            public bool IsCarriable => true;
            public Transform Transform => null;
            public int BakedFacings => 0;
            public void ShowFacing(int facingIndex) { }
            public void RideSortingBand(int sortingLayerId, int sortingOrder) { }
            public void OnLifted(ICarrier carrier) { }
            public void OnPlaced() { }
        }

        private sealed class Fish : ICarriable, IHandLoad
        {
            public HandLoad HandLoad => HandLoad.Catch;
            public string DefId => "fish.atlantic_cod";
            public bool IsCarriable => true;
            public Transform Transform => null;
            public int BakedFacings => 0;
            public void ShowFacing(int facingIndex) { }
            public void RideSortingBand(int sortingLayerId, int sortingOrder) { }
            public void OnLifted(ICarrier carrier) { }
            public void OnPlaced() { }
        }

        private sealed class TwoHands : IHandsCarrier
        {
            public HandSlots Slots { get; } = new HandSlots();
            public ICarriable Carried => Slots.Right ?? Slots.Left;
            public bool IsCarrying => !Slots.IsEmpty;
        }

        private sealed class OneHand : ICarrier
        {
            public ICarriable Carried { get; set; }
            public bool IsCarrying => Carried != null;
        }

        [Test]
        public void OneThingNeedingBothHands_IsTheTwoHandCarry_KeyedOffTheHandsDataAlone()
        {
            var hands = new TwoHands();
            Assert.IsFalse(TwoHandCarryClips.OneThingInBothHands(hands), "empty hands");
            Assert.IsFalse(TwoHandCarryClips.OneThingInBothHands(null));

            var box = new Box();
            Assert.AreEqual(HandSlotRefusal.None, hands.Slots.TryTake(box, HandSlots.NeedsBothHands(box), CarryHandSide.Right, out _));
            Assert.IsTrue(hands.Slots.SpansBoth);
            Assert.IsTrue(TwoHandCarryClips.OneThingInBothHands(hands), "the box takes both hands");
            Assert.IsTrue(hands.Slots.Release(box));
            Assert.IsFalse(TwoHandCarryClips.OneThingInBothHands(hands));

            // A cradled fish spans the pair without asking for it: it keeps its cradle, not the box carry.
            var fish = new Fish();
            Assert.AreEqual(HandSlotRefusal.None, hands.Slots.TryTake(fish, true, CarryHandSide.Right, out _));
            Assert.IsTrue(hands.Slots.SpansBoth);
            Assert.IsFalse(TwoHandCarryClips.OneThingInBothHands(hands), "a cradle is not a two-handed item");
            hands.Slots.Release(fish);

            // A one-handed thing, and the single-slot carrier, are never two-handed.
            var oneHandedBox = new Box { Needed = 1 };
            Assert.AreEqual(HandSlotRefusal.None, hands.Slots.TryTake(oneHandedBox, HandSlots.NeedsBothHands(oneHandedBox), CarryHandSide.Right, out _));
            Assert.IsFalse(TwoHandCarryClips.OneThingInBothHands(hands));
            Assert.IsFalse(TwoHandCarryClips.OneThingInBothHands(new OneHand { Carried = box }));
        }

        [Test]
        public void TheClipNames_ComeFromTheCarryTable_AndThePlayerCarriesAndDrawsEachOne()
        {
            var table = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
            Assert.IsNotNull(table);
            Assert.AreEqual(table.TwoHandIdleState, TwoHandCarryClips.StateFor(table, TwoHandBeat.Hold, CharacterGait.Idle));
            Assert.AreEqual(table.TwoHandWalkState, TwoHandCarryClips.StateFor(table, TwoHandBeat.Hold, CharacterGait.Walk));
            Assert.AreEqual(table.TwoHandWalkState, TwoHandCarryClips.StateFor(table, TwoHandBeat.Hold, CharacterGait.Run),
                "the rig bakes no two-hand run: a run is the two-hand walk");
            Assert.AreEqual(table.TwoHandLiftState, TwoHandCarryClips.StateFor(table, TwoHandBeat.Lift, CharacterGait.Idle));
            Assert.AreEqual(table.TwoHandSetState, TwoHandCarryClips.StateFor(table, TwoHandBeat.Set, CharacterGait.Idle));
            Assert.IsNull(TwoHandCarryClips.StateFor(table, TwoHandBeat.None, CharacterGait.Walk));
            Assert.IsNull(TwoHandCarryClips.StateFor(null, TwoHandBeat.Hold, CharacterGait.Idle));

            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(FisherSkin);
            Assert.IsNotNull(skin);
            foreach (string key in new[] { table.TwoHandIdleState, table.TwoHandWalkState, table.TwoHandLiftState, table.TwoHandSetState })
            {
                Assert.IsTrue(skin.TryGetClip(key, out var clip), key);
                Assert.IsTrue(skin.DrawsAsMesh(key), key + " switched on");
                Assert.IsTrue(clip.KeysWellFormed(skin.BoneCount), key);
            }
            Assert.IsTrue(skin.TryGetClip(table.TwoHandLiftState, out var lift)); Assert.IsFalse(lift.Loop, "the lift is a one-shot");
            Assert.IsTrue(skin.TryGetClip(table.TwoHandSetState, out var set)); Assert.IsFalse(set.Loop, "the set-down is a one-shot");
            Assert.IsTrue(skin.TryGetClip(table.TwoHandIdleState, out var idle)); Assert.IsTrue(idle.Loop);
            Assert.IsTrue(skin.TryGetClip(table.TwoHandWalkState, out var walk)); Assert.IsTrue(walk.Loop);
        }

        [Test]
        public void TheBeat_LiftsOnceOnTaking_HoldsThenSetsOnceOnPuttingDown()
        {
            var beat = new TwoHandCarryClips();
            const double lift = 1.28d, set = 1.28d;
            Assert.AreEqual(TwoHandBeat.None, beat.Step(false, false, 100d, lift, set));
            Assert.AreEqual(TwoHandBeat.Lift, beat.Step(true, false, 101d, lift, set), "taken: the lift");
            Assert.AreEqual(101d, beat.OneShotStartSeconds);
            Assert.AreEqual(TwoHandBeat.Lift, beat.Step(true, false, 101d + lift - 0.01d, lift, set));
            Assert.AreEqual(TwoHandBeat.Hold, beat.Step(true, false, 101d + lift, lift, set), "the lift ran its length");
            Assert.AreEqual(TwoHandBeat.Hold, beat.Step(true, true, 110d, lift, set), "walking: the two-hand walk");
            Assert.AreEqual(TwoHandBeat.Set, beat.Step(false, false, 120d, lift, set), "put down: the set-down");
            Assert.AreEqual(TwoHandBeat.None, beat.Step(false, false, 120d + set, lift, set));
        }

        [Test]
        public void TheBeat_AStepCutsAOneShotShort_AMissingClipSkipsIt_AndTheFirstFrameNeverLifts()
        {
            var beat = new TwoHandCarryClips();
            Assert.AreEqual(TwoHandBeat.Hold, beat.Step(true, false, 5d, 1d, 1d), "first sight while holding (a load): no lift");
            Assert.AreEqual(TwoHandBeat.Set, beat.Step(false, false, 6d, 1d, 1d));
            Assert.AreEqual(TwoHandBeat.None, beat.Step(false, true, 6.1d, 1d, 1d), "a step cuts the set-down");
            Assert.AreEqual(TwoHandBeat.Hold, beat.Step(true, true, 7d, 1d, 1d), "taken mid-stride: straight to the walk");
            Assert.AreEqual(TwoHandBeat.None, beat.Step(false, false, 8d, 1d, 0d), "a skin with no set-down clip skips it");
            Assert.AreEqual(TwoHandBeat.Lift, beat.Step(true, false, 9d, 1d, 1d));
            Assert.AreEqual(TwoHandBeat.Hold, beat.Step(true, false, 8.5d, 1d, 1d), "a clock run backwards ends the one-shot");
            beat.Reset();
            Assert.AreEqual(TwoHandBeat.None, beat.Step(false, false, 20d, 1d, 1d));
        }

        // ---- the load between his hands (the carry table's TwoHandItem row) ----------------------------

        private const string FisherSidecar = "docs/art/rigs/character/rig10/gameplay/characterIsoRig10.fisher.gameplay.json";

        /// <summary>One clip's per-frame work pins from the rig's gameplay sidecar: holding, and the palms' midpoint.</summary>
        private static List<(bool holding, Vector3 mid)> SidecarFrames(string anim)
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "..", FisherSidecar));
            int at = json.IndexOf("\"anim\":\"" + anim + "\"", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(at, 0, anim + " in the sidecar");
            int end = json.IndexOf("\"anim\":\"", at + 8, System.StringComparison.Ordinal);
            string block = end > at ? json.Substring(at, end - at) : json.Substring(at);
            var frames = new List<(bool, Vector3)>();
            // Each frame's work block: its holding flag, then its own mid (the grip midpoint).
            var work = Regex.Matches(block,
                "\"holding\":(true|false)[^}]*?\"mid\":\\[(-?[0-9.]+),(-?[0-9.]+),(-?[0-9.]+)\\]");
            Assert.AreEqual(Regex.Matches(block, "\"frame\":").Count, work.Count, anim + ": one work block per frame");
            foreach (Match m in work)
                frames.Add((m.Groups[1].Value == "true",
                            new Vector3(float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture),
                                        float.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture),
                                        float.Parse(m.Groups[4].Value, System.Globalization.CultureInfo.InvariantCulture))));
            return frames;
        }

        [Test]
        public void TheTwoHandRow_AndTheGripAndReleaseFrames_AreTheRigsOwn()
        {
            var table = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
            Assert.IsNotNull(table);
            CharacterCarryPoseDef.Row row = table.TwoHandItem;
            Assert.IsTrue(row.BetweenHands, "the two-hand row holds the load between the hands");
            Assert.IsTrue(string.IsNullOrEmpty(row.CarriableDefId), "keyed off the hands data, not a DefId");

            var lift = SidecarFrames(table.TwoHandLiftState);
            var set = SidecarFrames(table.TwoHandSetState);
            Assert.AreEqual(lift.FindIndex(f => f.holding), table.TwoHandLiftGripFrame, "the lift's grip frame is the rig's first holding frame");
            Assert.AreEqual(set.FindIndex(f => !f.holding), table.TwoHandSetReleaseFrame, "the set-down's release frame is the rig's first frame without it");
            Vector3 restMid = lift[table.TwoHandLiftGripFrame].mid;
            Assert.AreEqual(restMid.y, row.RestGripMetres.y, 0.002f, "the rest grip is the rig's ground grip");
            Assert.AreEqual(restMid.z, row.RestGripMetres.z, 0.002f);
            Assert.AreEqual(row.RestGripMetres.z, row.GripAbovePivotMeters, 1e-4f,
                "resting, the load's pivot is on the ground: it is gripped as high as the rig's ground grip");

            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(FisherSkin);
            Assert.AreNotEqual(CharacterSkinDef.NoBone, skin.IndexOfBone(row.SocketLeft), row.SocketLeft);
            Assert.AreNotEqual(CharacterSkinDef.NoBone, skin.IndexOfBone(row.SocketRight), row.SocketRight);
            Assert.AreNotEqual(CharacterSkinDef.NoBone, skin.IndexOfBone(row.BodyBone), row.BodyBone);
        }

        [Test]
        public void TheLoadSitsBetweenHisHands_AtTheKeyFramesOfEveryTwoHandClip_AndRestsOnTheGroundBeforeTheGrip()
        {
            var table = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
            CharacterCarryPoseDef.Row row = table.TwoHandItem;
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(FisherSkin);
            var go = new GameObject("TwoHandLoadFigure");
            _made.Add(go);
            var figure = go.AddComponent<IsoCharacterFigureRenderer>();
            figure.Configure(skin);
            int l = skin.IndexOfBone(row.SocketLeft), r = skin.IndexOfBone(row.SocketRight);
            const float Tolerance = 0.04f;   // 1.3 px at 32 px/m

            foreach (string clip in new[] { table.TwoHandIdleState, table.TwoHandWalkState, table.TwoHandLiftState, table.TwoHandSetState })
            {
                var rig = SidecarFrames(clip);
                Assert.IsTrue(skin.TryGetClip(clip, out var baked));
                Assert.AreEqual(rig.Count, baked.FrameCount, clip);
                for (int f = 0; f < baked.FrameCount; f++)
                {
                    Assert.IsTrue(figure.SetPose(clip, f), $"{clip} f{f}");
                    Assert.IsTrue(figure.TryBonePoint(l, out Vector3 left));
                    Assert.IsTrue(figure.TryBonePoint(r, out Vector3 right));
                    Vector3 grip = TwoHandCarryClips.GripInFigure(left, right, in row, resting: false);
                    if (rig[f].holding)
                        Assert.Less(Vector3.Distance(grip, rig[f].mid), Tolerance,
                            $"{clip} f{f}: the grip {grip} is between the rig's palms {rig[f].mid}");
                    Vector3 pivot = TwoHandCarryClips.PivotInFigure(left, right, in row, resting: false);
                    Assert.AreEqual(grip.z - row.GripAbovePivotMeters, pivot.z, 1e-5f, "the pivot hangs under the grip");
                    Assert.AreEqual(grip.x, pivot.x, 1e-5f); Assert.AreEqual(grip.y, pivot.y, 1e-5f);
                }
            }

            // The lift: on the ground until the grip frame, then in his hands from the very spot it lay.
            Assert.IsTrue(figure.SetPose(table.TwoHandLiftState, table.TwoHandLiftGripFrame));
            figure.TryBonePoint(l, out Vector3 gl); figure.TryBonePoint(r, out Vector3 gr);
            Vector3 held = TwoHandCarryClips.PivotInFigure(gl, gr, in row, resting: false);
            Vector3 lying = TwoHandCarryClips.PivotInFigure(gl, gr, in row, resting: true);
            Assert.AreEqual(0f, lying.z, 1e-5f, "resting, its pivot is on the ground");
            Assert.Less(Vector3.Distance(held, lying), Tolerance, "no jump at the grip frame");
        }

        [Test]
        public void TheLiftRestsUntilTheGripFrame_AndTheSetDownHoldsUntilTheReleaseFrame_AndNothingElseDoes()
        {
            var table = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
            string lift = table.TwoHandLiftState, set = table.TwoHandSetState;
            for (int f = 0; f < 16; f++)
            {
                Assert.AreEqual(f < table.TwoHandLiftGripFrame, TwoHandCarryClips.RestsOnGround(table, TwoHandBeat.Lift, lift, f), $"lift f{f}");
                Assert.AreEqual(f < table.TwoHandSetReleaseFrame, TwoHandCarryClips.StillInHands(table, TwoHandBeat.Set, set, f), $"set f{f}");
            }
            Assert.IsFalse(TwoHandCarryClips.RestsOnGround(table, TwoHandBeat.Hold, lift, 0), "the lift cut short: in his hands");
            Assert.IsFalse(TwoHandCarryClips.RestsOnGround(table, TwoHandBeat.Lift, "idle", 0), "another picture: in his hands");
            Assert.IsFalse(TwoHandCarryClips.StillInHands(table, TwoHandBeat.None, set, 0), "a step cut the set-down: let go at once");
            Assert.IsFalse(TwoHandCarryClips.StillInHands(table, TwoHandBeat.Set, "walk", 0), "another picture: let go at once");
            Assert.IsFalse(TwoHandCarryClips.StillInHands(table, TwoHandBeat.Set, set, -1), "nothing drawn: let go");
            Assert.IsFalse(TwoHandCarryClips.StillInHands(null, TwoHandBeat.Set, set, 0));
        }    }
}
