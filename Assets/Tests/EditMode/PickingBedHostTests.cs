using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The host that makes mussel and oyster picking playable: the bed site (tide gate, hand-over, bucket
    /// fallback, hand availability), the world-session registry (regrowth survives a region exit, a load or a
    /// rewound clock refills), the placed bed Defs, and the St Peters patch step that places the host.
    /// The rule itself is <see cref="PickingBedSession"/>, pinned by <c>PickingBedTests</c>.
    /// </summary>
    public class PickingBedHostTests
    {
        private const string BedRoot = "Assets/_Project/Data/PickingBeds/";
        private static readonly string[] PlacedFiles =
            { "StPetersLedgeBenchMussels", "StPetersWestLedgeMussels", "StPetersWestTrailMussels", "StPetersWestTrailOysters" };

        private readonly List<Object> _made = new();
        private Clock _clock;
        private Tide _tide;
        private Hands _hands;
        private Licences _licences;
        private readonly List<string> _notices = new();
        private int _fishCaught;

        private sealed class Clock : IGameClock
        {
            public double Seconds;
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

        private sealed class Bucket : IHold
        {
            private readonly List<CatchItem> _items = new();
            public int CapacityUnits => 20;
            public int UsedUnits => _items.Count;
            public IReadOnlyList<CatchItem> Items => _items;
            public bool TryAdd(CatchItem item) { if (_items.Count >= CapacityUnits) return false; _items.Add(item); return true; }
            public void Clear() => _items.Clear();
        }

        private sealed class HeldCatch : ICarriable, IHandLoad
        {
            public HandLoad HandLoad => HandLoad.Catch;
            public string DefId => "fish.blue_mussel";
            public bool IsCarriable => true;
            public Transform Transform => null;
            public int BakedFacings => 0;
            public void ShowFacing(int facingIndex) { }
            public void RideSortingBand(int sortingLayerId, int sortingOrder) { }
            public void OnLifted(ICarrier carrier) { }
            public void OnPlaced() { }
        }

        private sealed class OneHand : ICarrier
        {
            public ICarriable Carried { get; set; }
            public bool IsCarrying => Carried != null;
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            PickingBedRegistry.Reset();
            UnlicensedCatch.ResetCatalog();
            EventBus.Clear<CatchLanded>();
            EventBus.Clear<FishCaught>();
            EventBus.Clear<DevNotice>();
            _clock = new Clock { Seconds = 10000d };
            _tide = new Tide();
            _hands = new Hands();
            _licences = new Licences();
            GameServices.Clock = _clock;
            GameServices.Environment = _tide;
            GameServices.CatchHands = _hands;
            GameServices.Licenses = _licences;
            _notices.Clear();
            _fishCaught = 0;
            EventBus.Subscribe<DevNotice>(OnNotice);
            EventBus.Subscribe<FishCaught>(OnFishCaught);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<DevNotice>(OnNotice);
            EventBus.Unsubscribe<FishCaught>(OnFishCaught);
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            PickingBedRegistry.Reset();
            GameServices.Reset();
            UnlicensedCatch.ResetCatalog();
            EventBus.Clear<CatchLanded>();
            EventBus.Clear<FishCaught>();
            EventBus.Clear<DevNotice>();
        }

        private void OnNotice(DevNotice n) => _notices.Add(n.Text);
        private void OnFishCaught(FishCaught _) => _fishCaught++;

        private static PickingBedDef Load(string file)
        {
            var bed = AssetDatabase.LoadAssetAtPath<PickingBedDef>(BedRoot + file + ".asset");
            Assert.IsNotNull(bed, file);
            return bed;
        }

        private PickingBedHost NewHost(params PickingBedDef[] beds)
        {
            var go = new GameObject("PickingBedHostTest");
            _made.Add(go);
            var host = go.AddComponent<PickingBedHost>();
            host.Configure(beds);
            return host;
        }

        private static Vector2 WorldOf(PickingBedSite site) => site.transform.position;

        private void Bare(PickingBedDef bed) => _tide.Level = bed.UncoveredBelowMetres - 0.5f;
        private void Cover(PickingBedDef bed) => _tide.Level = bed.UncoveredBelowMetres;

        // ---- the data --------------------------------------------------------------------------------

        [Test]
        public void PlacedBeds_AreValidStPetersContentWithShellfishBedArt()
        {
            const string bedArt = "Assets/_Project/Art/Sprites/Shore/ShellfishBeds/";
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>(StPetersLayerRefresh.StPetersRegionPath);
            Assert.IsNotNull(region);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string file in PlacedFiles)
            {
                PickingBedDef bed = Load(file);
                Assert.IsTrue(bed.HasValidTuning, bed.Id);
                Assert.IsTrue(bed.HasMarker, bed.Id);
                Assert.IsTrue(bed.HasStateLook, bed.Id + " draws its own bed art, not the stand-in");
                Assert.IsTrue(bed.HasValidLookTuning, bed.Id);
                Assert.IsTrue(ids.Add(bed.Id), bed.Id);
                Assert.AreEqual(region.Id, bed.RegionId, bed.Id);
                string kind = bed.Id.EndsWith("_oysters", StringComparison.Ordinal) ? "OysterBed_" : "MusselBed_";
                // The bare pictures are held back (their spat and litter read as dots); a bare bed shows the part-picked one.
                Assert.AreSame(bed.LookSpriteFor(PickingBedLookState.PartPicked), bed.LookSpriteFor(PickingBedLookState.Bare), bed.Id);
                foreach (var (sprite, state) in new[] { (bed.FullSprite, "Full"), (bed.PartPickedSprite, "Part") })
                {
                    Assert.IsNotNull(sprite, bed.Id + " " + state);
                    string path = AssetDatabase.GetAssetPath(sprite);
                    StringAssert.StartsWith(bedArt + kind + state + "_", path, bed.Id + " " + state);
                    Assert.AreEqual(32f, sprite.pixelsPerUnit, path);
                    Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode, path);
                }
                Assert.AreEqual(1f, bed.MarkerScale, bed.Id + " the 2 m piece is drawn at its own size");
                Assert.Less(bed.MarkerSortingOrderCovered, bed.MarkerSortingOrderUncovered, bed.Id);
            }
        }

        [Test]
        public void PlacedBeds_StandWellAwayFromTheBarHeadFlats()
        {
            var beach = AssetDatabase.LoadAssetAtPath<BeachDef>("Assets/_Project/Data/Beaches/StPetersBarHead.asset");
            Assert.IsNotNull(beach);
            Assert.IsNotEmpty(beach.Flats);
            const float minimumMetres = 30f;
            foreach (string file in PlacedFiles)
            {
                PickingBedDef bed = Load(file);
                foreach (var flat in beach.Flats)
                    Assert.Greater(Vector2.Distance(flat.Toe, bed.Position), minimumMetres, bed.Id);
            }
        }

        [Test]
        public void PatchStep_PlacesOnlyBedsWithMarkers_InIdOrder()
        {
            var placed = StPetersLayerRefresh.PlacedPickingBeds();
            CollectionAssert.AreEqual(PlacedFiles.Select(Load).Select(b => b.Id).OrderBy(i => i, StringComparer.Ordinal).ToArray(),
                placed.Select(b => b.Id).ToArray());
            CollectionAssert.DoesNotContain(placed.Select(b => b.Id).ToArray(), Load("StPetersMussels").Id,
                "the bar-head beds have no marker and stay unplaced");
        }

        // ---- the host --------------------------------------------------------------------------------

        [Test]
        public void Host_StandsOneSitePerDistinctValidBed_AtItsPosition_AndRebuildsInPlace()
        {
            PickingBedDef[] beds = PlacedFiles.Select(Load).ToArray();
            var invalid = ScriptableObject.CreateInstance<PickingBedDef>();
            _made.Add(invalid);
            LogAssertWarnings(3);
            PickingBedHost host = NewHost(beds.Concat(new[] { beds[0], invalid, null }).ToArray());
            Assert.AreEqual(beds.Length, host.Sites.Count);
            Assert.AreEqual(beds.Length, host.transform.childCount);
            foreach (PickingBedDef bed in beds)
            {
                PickingBedSite site = host.Sites.Single(s => s.Bed == bed);
                Assert.AreEqual(bed.Id, site.name);
                Assert.AreEqual(bed.Position, (Vector2)site.transform.localPosition);
                Assert.IsNotNull(site.Marker);
                Assert.AreSame(bed.FullSprite, site.Marker.sprite, "an unpicked bed shows its full picture");
                Assert.AreEqual(PickingBedLookState.Full, site.LookState);
                Assert.AreEqual(bed.Id, site.Id);
                Assert.AreEqual(bed.ReachMetres, site.ReachMeters);
                Assert.AreEqual(InteractPriority.ToolTarget, site.Priority);
                Assert.AreEqual(PickingBedSite.PickVerb, site.VerbLabel);
            }
            host.Build();
            Assert.AreEqual(beds.Length, host.transform.childCount, "a second build reuses the children");
        }

        private static void LogAssertWarnings(int count)
        {
            for (int i = 0; i < count; i++)
                UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[PickingBedHost\]"));
        }

        [Test]
        public void Host_FrameIsTheRegionFrame_EvenWhenTheHostIsMoved()
        {
            PickingBedDef bed = Load("StPetersWestTrailMussels");
            PickingBedHost host = NewHost(bed);
            host.transform.position = new Vector3(500f, -200f, 0f);
            PickingBedSite site = host.Sites[0];
            Bare(bed);
            PickingBedCheck check = site.TryPick(WorldOf(site));
            Assert.AreEqual(PickingBedStatus.Picked, check.Status);
        }

        // ---- the tide gate ---------------------------------------------------------------------------

        [Test]
        public void TideGate_CoveredBedRefusesAndSaysSo_BareBedPicks()
        {
            PickingBedDef bed = Load("StPetersWestTrailMussels");
            PickingBedSite site = NewHost(bed).Sites[0];

            Cover(bed);
            Assert.IsFalse(site.IsUncoveredNow());
            Assert.IsFalse(site.IsAvailable, "a covered bed is not offered on the prompt");
            PickingBedCheck covered = site.TryPick(WorldOf(site));
            Assert.AreEqual(PickingBedStatus.Covered, covered.Status);
            Assert.IsEmpty(_hands.Held);
            CollectionAssert.Contains(_notices, covered.Reason);
            Assert.AreEqual(bed.MarkerSortingOrderCovered, site.Marker.sortingOrder);

            Bare(bed);
            Assert.IsTrue(site.IsUncoveredNow());
            Assert.IsTrue(site.IsAvailable);
            site.RefreshMarker();
            Assert.AreEqual(bed.MarkerSortingOrderUncovered, site.Marker.sortingOrder);
            PickingBedCheck picked = site.TryPick(WorldOf(site));
            Assert.AreEqual(PickingBedStatus.Picked, picked.Status);
            Assert.AreEqual(bed.Capacity - 1, picked.Remaining);
        }

        [Test]
        public void TideGate_FollowsTheEnvironmentWaterLevel_ExactlyAtTheThreshold()
        {
            PickingBedDef bed = Load("StPetersWestTrailOysters");
            PickingBedSite site = NewHost(bed).Sites[0];
            _tide.Level = bed.UncoveredBelowMetres;
            Assert.IsFalse(site.IsUncoveredNow(), "at the threshold the bed is still covered (strict)");
            _tide.Level = bed.UncoveredBelowMetres - 0.001f;
            Assert.IsTrue(site.IsUncoveredNow());
            GameServices.Environment = null;
            Assert.IsFalse(site.IsUncoveredNow(), "no tide reads as covered");
            Assert.IsFalse(site.IsAvailable);
        }

        [Test]
        public void TooFarAway_OrInAnotherRegion_DoesNotPick()
        {
            PickingBedDef bed = Load("StPetersWestLedgeMussels");
            PickingBedSite site = NewHost(bed).Sites[0];
            Bare(bed);
            PickingBedCheck far = site.TryPick(WorldOf(site) + new Vector2(bed.ReachMetres + 1f, 0f));
            Assert.AreEqual(PickingBedStatus.OutOfReach, far.Status);
            GameServices.CurrentRegionId = "region.nine_mile_creek";
            Assert.IsFalse(site.IsAvailable);
            Assert.AreEqual(PickingBedStatus.WrongRegion, site.TryPick(WorldOf(site)).Status);
            Assert.IsEmpty(_hands.Held);
        }

        // ---- the hand-over ---------------------------------------------------------------------------

        [Test]
        public void HandOver_GoesIntoHisHand_LikeADugClam_WithoutFishCaught()
        {
            PickingBedDef bed = Load("StPetersWestTrailMussels");
            PickingBedSite site = NewHost(bed).Sites[0];
            Bare(bed);
            site.Interact(new InteractActor(WorldOf(site), Vector2.zero, InteractContext.OnFoot));
            Assert.AreEqual(1, _hands.Held.Count);
            Assert.AreEqual(bed.Species.Id, _hands.Held[0].SpeciesId);
            Assert.AreEqual(0, _fishCaught, "FishCaught means a hold changed; a shellfish in hand is not that");
        }

        [Test]
        public void HandOver_FallsBackToTheBucket_WhenNoHandsArePublished()
        {
            GameServices.CatchHands = null;
            var bucket = new Bucket();
            GameServices.PlayerHold = bucket;
            PickingBedDef bed = Load("StPetersWestTrailOysters");
            PickingBedSite site = NewHost(bed).Sites[0];
            Bare(bed);
            Assert.AreEqual(PickingBedStatus.Picked, site.TryPick(WorldOf(site)).Status);
            Assert.AreEqual(1, bucket.UsedUnits);
            Assert.AreEqual(bed.Species.Id, bucket.Items[0].SpeciesId);
            Assert.AreEqual(1, _fishCaught);

            GameServices.PlayerHold = null;
            PickingBedCheck nowhere = site.TryPick(WorldOf(site));
            Assert.AreEqual(PickingBedStatus.HandsUnavailable, nowhere.Status);
            Assert.AreEqual(bed.Capacity - 1, site.Session.RemainingAt(_clock.Seconds), "a refused hand-over takes nothing");
        }

        [Test]
        public void Availability_NeedsAFreeHandForTheCatch()
        {
            Assert.IsTrue(PickingBedSite.HasHandForCatch(null));
            var hand = new OneHand();
            Assert.IsTrue(PickingBedSite.HasHandForCatch(hand));
            hand.Carried = new HeldCatch();
            Assert.IsFalse(PickingBedSite.HasHandForCatch(hand), "a shellfish already in hand goes in the bucket first");

            PickingBedDef bed = Load("StPetersWestTrailMussels");
            PickingBedSite site = NewHost(bed).Sites[0];
            Bare(bed);
            GameServices.Hands = hand;
            Assert.IsFalse(site.IsAvailable, "the bed steps aside so the same press stows the catch");
            hand.Carried = null;
            Assert.IsTrue(site.IsAvailable);
        }

        // ---- regrowth and the world session ----------------------------------------------------------

        [Test]
        public void Regrowth_IsDeterministic_AndExactlyRegrowDaysLater()
        {
            PickingBedDef bed = Load("StPetersLedgeBenchMussels");
            double regrow = bed.RegrowDays * GameServices.SecondsPerDay;
            double[] times = { 10000d, 10050d, 10400d };

            float[] Run()
            {
                PickingBedRegistry.Reset();
                _hands.Held.Clear();
                PickingBedSite site = NewHost(bed).Sites[0];
                Bare(bed);
                foreach (double t in times)
                {
                    _clock.Seconds = t;
                    Assert.AreEqual(PickingBedStatus.Picked, site.TryPick(WorldOf(site)).Status);
                }
                PickingBedSession s = site.Session;
                Assert.AreEqual(bed.Capacity - 3, s.RemainingAt(times[2]));
                Assert.AreEqual(bed.Capacity - 3, s.RemainingAt(times[0] + regrow - 1d));
                Assert.AreEqual(bed.Capacity - 2, s.RemainingAt(times[0] + regrow));
                Assert.AreEqual(bed.Capacity, s.RemainingAt(times[2] + regrow));
                return _hands.Held.Select(h => h.WeightKg).ToArray();
            }

            float[] first = Run();
            float[] second = Run();
            CollectionAssert.AreEqual(first, second, "same seed, bed and times give the same shellfish");
            _tide.WorldSeed = 99;
            CollectionAssert.AreNotEqual(first, Run(), "the world seed is part of the roll");
        }

        [Test]
        public void Registry_KeepsPicksAcrossARegionExit_AndRefillsOnLoadOrRewind()
        {
            PickingBedDef bed = Load("StPetersWestTrailMussels");
            PickingBedHost host = NewHost(bed);
            Bare(bed);
            host.Sites[0].TryPick(WorldOf(host.Sites[0]));
            Object.DestroyImmediate(host.gameObject);

            _clock.Seconds += 60d;
            PickingBedHost back = NewHost(bed);
            Assert.AreEqual(bed.Capacity - 1, back.Sites[0].Session.RemainingAt(_clock.Seconds),
                "walking off the island and back finds the bed as he left it");

            back.OnGameLoaded(default);
            Assert.AreEqual(0, PickingBedRegistry.Count);
            Assert.AreEqual(bed.Capacity, back.Sites[0].Session.RemainingAt(_clock.Seconds), "a load refills (not saved yet)");

            back.Sites[0].TryPick(WorldOf(back.Sites[0]));
            _clock.Seconds -= 30d;
            Assert.AreEqual(bed.Capacity, back.Sites[0].Session.RemainingAt(_clock.Seconds),
                "a clock that went backwards is a different moment of the world");
        }

        [Test]
        public void Registry_ReturnsNothingForInvalidContentOrNoTide()
        {
            var invalid = ScriptableObject.CreateInstance<PickingBedDef>();
            _made.Add(invalid);
            Assert.IsNull(PickingBedRegistry.SessionFor(invalid, _tide, 1800d, 0d));
            Assert.IsNull(PickingBedRegistry.SessionFor(Load("StPetersWestTrailMussels"), null, 1800d, 0d));
            Assert.IsNull(PickingBedRegistry.SessionFor(Load("StPetersWestTrailMussels"), _tide, 0d, 0d));
            Assert.IsNotNull(PickingBedRegistry.SessionFor(Load("StPetersWestTrailMussels"), _tide, 1800d, 0d));
        }

        // ---- the scene step --------------------------------------------------------------------------

        [Test]
        public void PatchStep_AddsOneHostListingTheBeds_AndIsIdempotent()
        {
            string text = System.IO.File.ReadAllText(StPetersLayerRefresh.ScenePath);
            var beds = StPetersLayerRefresh.PlacedPickingBeds();
            var refs = new List<StPetersLayerRefresh.ObjRef>();
            foreach (PickingBedDef bed in beds)
            {
                Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(bed, out string guid, out long local));
                refs.Add(new StPetersLayerRefresh.ObjRef(local, guid, 2));
            }
            var script = new StPetersLayerRefresh.EditorVillageLightAssets().ScriptFor(typeof(PickingBedHost));
            var patch = StPetersLayerRefresh.PickingBeds(StPetersLayerRefresh.SceneYaml.Parse(text), script, refs);
            bool alreadyApplied = text.Contains("m_Name: " + StPetersLayerRefresh.PickingBedsRootName + "\n");
            if (!alreadyApplied)
            {
                Assert.AreEqual(3, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Add));
                Assert.AreEqual(1, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Edit), "only SceneRoots is edited");
                Assert.AreEqual(0, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Delete));
            }
            string after = patch.ApplyTo(text);
            foreach (var r in refs) StringAssert.Contains("  - " + r.Yaml, after);
            var again = StPetersLayerRefresh.PickingBeds(StPetersLayerRefresh.SceneYaml.Parse(after), script, refs);
            Assert.AreEqual(after, again.ApplyTo(after), "a second run changes nothing");
        }
    }
}
