using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The shellfish bed's look: which of its three pictures (full, part picked, bare) it shows for the stock
    /// left, from thresholds that are data on <see cref="PickingBedDef"/>; that the site swaps the picture when
    /// a pick lands and again when a picked shellfish grows back; and that the picture is a pure function of
    /// the picks and the game time.
    /// </summary>
    public class PickingBedLookTests
    {
        private const string BedPath = "Assets/_Project/Data/PickingBeds/StPetersWestLedgeMussels.asset";

        private readonly List<Object> _made = new();
        private Clock _clock;
        private Tide _tide;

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
            public bool TryPutInHand(in CatchItem item) => true;
            public bool TryTakeFromHand(out CatchItem item) { item = default; return false; }
            public bool TryPeekHand(out CatchItem item) { item = default; return false; }
        }

        private sealed class Licences : ILicenseService
        {
            public bool IsLicensed(string licenseId) => true;
            public void Grant(string licenseId) { }
            public int Count => 1;
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            PickingBedRegistry.Reset();
            UnlicensedCatch.ResetCatalog();
            EventBus.Clear<DevNotice>();
            EventBus.Clear<FishCaught>();
            EventBus.Clear<CatchLanded>();
            _clock = new Clock { Seconds = 10000d };
            _tide = new Tide();
            GameServices.Clock = _clock;
            GameServices.Environment = _tide;
            GameServices.CatchHands = new Hands();
            GameServices.Licenses = new Licences();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            PickingBedRegistry.Reset();
            GameServices.Reset();
            UnlicensedCatch.ResetCatalog();
            EventBus.Clear<DevNotice>();
            EventBus.Clear<FishCaught>();
            EventBus.Clear<CatchLanded>();
        }

        /// <summary>A copy of a shipped bed (its tuning) with test-made state pictures: the shipped beds draw the
        /// stand-in until edged bed art lands, so the swap rule is pinned on a fixture.</summary>
        private PickingBedDef LoadBed()
        {
            var shipped = AssetDatabase.LoadAssetAtPath<PickingBedDef>(BedPath);
            Assert.IsNotNull(shipped, BedPath);
            PickingBedDef bed = Object.Instantiate(shipped);
            _made.Add(bed);
            bed.FullSprite = NewSprite("full");
            bed.PartPickedSprite = NewSprite("part");
            bed.BareSprite = NewSprite("bare");
            Assert.IsTrue(bed.HasStateLook);
            return bed;
        }

        private PickingBedSite NewSite(PickingBedDef bed)
        {
            var go = new GameObject("PickingBedLookTest");
            _made.Add(go);
            var host = go.AddComponent<PickingBedHost>();
            host.Configure(new[] { bed });
            Assert.AreEqual(1, host.Sites.Count);
            return host.Sites[0];
        }

        private void Pick(PickingBedSite site, int times)
        {
            for (int i = 0; i < times; i++)
                Assert.AreEqual(PickingBedStatus.Picked, site.TryPick(site.transform.position).Status, "pick " + i);
        }

        // ---- the rule --------------------------------------------------------------------------------

        [TestCase(16, PickingBedLookState.Full)]
        [TestCase(12, PickingBedLookState.Full)]      // 0.75 exactly: at the full threshold
        [TestCase(11, PickingBedLookState.PartPicked)]
        [TestCase(5, PickingBedLookState.PartPicked)]
        [TestCase(4, PickingBedLookState.Bare)]       // 0.25 exactly: at the bare threshold
        [TestCase(1, PickingBedLookState.Bare)]
        [TestCase(0, PickingBedLookState.Bare)]
        public void StateFor_ReadsTheThresholdsInclusively(int remaining, PickingBedLookState expected)
            => Assert.AreEqual(expected, PickingBedLook.StateFor(remaining, 16, 0.75f, 0.25f));

        [Test]
        public void StateFor_EdgeCases()
        {
            Assert.AreEqual(PickingBedLookState.Full, PickingBedLook.StateFor(0, 0, 0.75f, 0.25f), "no capacity: nothing taken");
            Assert.AreEqual(PickingBedLookState.Bare, PickingBedLook.StateFor(0, 8, 1f, 0f), "none left is bare at any threshold");
            Assert.AreEqual(PickingBedLookState.Full, PickingBedLook.StateFor(8, 8, 1f, 0f), "untouched is full at any threshold");
            Assert.AreEqual(PickingBedLookState.Bare, PickingBedLook.StateFor(5, 8, 0.25f, 0.75f),
                "thresholds the wrong way round never show a picked-down bed as full");
            Assert.AreEqual(PickingBedLookState.Bare, PickingBedLook.StateFor(-3, 8, 0.75f, 0.25f));
        }

        [Test]
        public void ShippedBed_StateTracksItsOwnDataThresholds()
        {
            PickingBedDef bed = LoadBed();
            Assert.IsTrue(bed.HasValidLookTuning);
            for (int left = 0; left <= bed.Capacity; left++)
            {
                double fraction = (double)left / bed.Capacity;
                PickingBedLookState want = left == 0 || fraction <= bed.BareAtOrBelowFraction ? PickingBedLookState.Bare
                    : fraction >= bed.FullAtOrAboveFraction ? PickingBedLookState.Full : PickingBedLookState.PartPicked;
                Assert.AreEqual(want, bed.LookStateFor(left), "left " + left);
            }
        }

        [Test]
        public void LookSprite_FallsBackTowardFull_ThenTheStandIn()
        {
            var bed = ScriptableObject.CreateInstance<PickingBedDef>();
            _made.Add(bed);
            var stand = NewSprite("stand-in");
            var full = NewSprite("full");
            var part = NewSprite("part");
            var bare = NewSprite("bare");
            bed.MarkerSprite = stand;
            Assert.IsFalse(bed.HasStateLook);
            Assert.AreSame(stand, bed.LookSpriteFor(PickingBedLookState.Bare), "no state art: the stand-in");

            bed.FullSprite = full;
            Assert.AreSame(full, bed.LookSpriteFor(PickingBedLookState.PartPicked));
            Assert.AreSame(full, bed.LookSpriteFor(PickingBedLookState.Bare));
            bed.PartPickedSprite = part;
            Assert.AreSame(part, bed.LookSpriteFor(PickingBedLookState.Bare));
            bed.BareSprite = bare;
            Assert.AreSame(full, bed.LookSpriteFor(PickingBedLookState.Full));
            Assert.AreSame(part, bed.LookSpriteFor(PickingBedLookState.PartPicked));
            Assert.AreSame(bare, bed.LookSpriteFor(PickingBedLookState.Bare));
        }

        private Sprite NewSprite(string name)
        {
            var tex = new Texture2D(2, 2);
            _made.Add(tex);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.one * 0.5f, 32f);
            sprite.name = name;
            _made.Add(sprite);
            return sprite;
        }

        // ---- the site --------------------------------------------------------------------------------

        [Test]
        public void Site_SwapsThePictureAsPicksLand_AndBackAsTheBedRegrows()
        {
            PickingBedDef bed = LoadBed();
            _tide.Level = bed.UncoveredBelowMetres - 0.5f;
            PickingBedSite site = NewSite(bed);
            Assert.AreSame(bed.FullSprite, site.Marker.sprite);

            int toPart = bed.Capacity - Mathf.CeilToInt(bed.FullAtOrAboveFraction * bed.Capacity) + 1;
            Pick(site, toPart);
            Assert.AreEqual(PickingBedLookState.PartPicked, site.LookState, "the pick that crosses the line swaps at once");
            Assert.AreSame(bed.PartPickedSprite, site.Marker.sprite);

            Pick(site, bed.Capacity - toPart);
            Assert.AreEqual(PickingBedLookState.Bare, site.LookState);
            Assert.AreSame(bed.BareSprite, site.Marker.sprite);

            double regrow = GameServices.SecondsPerDay * bed.RegrowDays;
            _clock.Seconds += regrow - 1d;
            site.RefreshMarker();
            Assert.AreEqual(PickingBedLookState.Bare, site.LookState, "a second short of the regrow it is still bare");
            _clock.Seconds += 1d;
            site.RefreshMarker();
            Assert.AreEqual(PickingBedLookState.Full, site.LookState, "every shellfish taken at one time grows back together");
            Assert.AreSame(bed.FullSprite, site.Marker.sprite);
        }

        [Test]
        public void Site_RegrowsOneStepAtATime_WhenPicksWereSpreadOut()
        {
            PickingBedDef bed = LoadBed();
            _tide.Level = bed.UncoveredBelowMetres - 0.5f;
            PickingBedSite site = NewSite(bed);
            double start = _clock.Seconds;
            for (int i = 0; i < bed.Capacity; i++) { Pick(site, 1); _clock.Seconds += 10d; }
            Assert.AreEqual(PickingBedLookState.Bare, site.LookState);

            double regrow = GameServices.SecondsPerDay * bed.RegrowDays;
            var seen = new List<PickingBedLookState>();
            for (int i = 0; i < bed.Capacity; i++)
            {
                _clock.Seconds = start + regrow + i * 10d;
                site.RefreshMarker();
                if (seen.Count == 0 || seen[seen.Count - 1] != site.LookState) seen.Add(site.LookState);
            }
            CollectionAssert.AreEqual(new[] { PickingBedLookState.Bare, PickingBedLookState.PartPicked, PickingBedLookState.Full }, seen);
        }

        [Test]
        public void Site_ShowsFullAgain_WhenTheRegistryRefills()
        {
            PickingBedDef bed = LoadBed();
            _tide.Level = bed.UncoveredBelowMetres - 0.5f;
            PickingBedSite site = NewSite(bed);
            Pick(site, bed.Capacity);
            Assert.AreEqual(PickingBedLookState.Bare, site.LookState);
            PickingBedRegistry.Reset();   // what a load does (the host's GameLoaded handler)
            site.RefreshMarker();
            Assert.AreEqual(PickingBedLookState.Full, site.LookState);
            Assert.AreSame(bed.FullSprite, site.Marker.sprite);
        }

        [Test]
        public void Site_FollowsRestoredPicks_AfterALoad()
        {
            PickingBedDef bed = LoadBed();
            _tide.Level = bed.UncoveredBelowMetres - 0.5f;
            PickingBedSite site = NewSite(bed);
            Pick(site, bed.Capacity);
            Assert.AreEqual(PickingBedLookState.Bare, site.LookState);

            var save = new SaveData { WorldSeed = _tide.WorldSeed };
            PickingBedRegistry.WriteTo(save, _clock.Seconds);
            Assert.AreEqual(1, save.PickingBeds.Count, "the picked bed wrote its row");

            PickingBedRegistry.Reset();   // a fresh session: every bed full
            site.RefreshMarker();
            Assert.AreEqual(PickingBedLookState.Full, site.LookState);

            PickingBedRegistry.LoadFrom(save);   // the load: the saved picks come back
            site.RefreshMarker();
            Assert.AreEqual(PickingBedLookState.Bare, site.LookState, "the look follows the restored picks");
            Assert.AreSame(bed.BareSprite, site.Marker.sprite);

            double regrow = GameServices.SecondsPerDay * bed.RegrowDays;
            _clock.Seconds += regrow;
            site.RefreshMarker();
            Assert.AreEqual(PickingBedLookState.Full, site.LookState, "restored picks regrow on their saved times");

            PickingBedRegistry.LoadFrom(new SaveData { WorldSeed = _tide.WorldSeed });   // a save with no row
            site.RefreshMarker();
            Assert.AreEqual(PickingBedLookState.Full, site.LookState);
        }

        [Test]
        public void Site_LookIsDeterministic_FromThePicksAndTheGameTime()
        {
            PickingBedLookState[] first = Run(), second = Run();
            CollectionAssert.AreEqual(first, second);
        }

        private PickingBedLookState[] Run()
        {
            PickingBedRegistry.Reset();
            _clock.Seconds = 20000d;
            PickingBedDef bed = LoadBed();
            _tide.Level = bed.UncoveredBelowMetres - 0.5f;
            PickingBedSite site = NewSite(bed);
            var states = new List<PickingBedLookState>();
            for (int step = 0; step < 40; step++)
            {
                if (step % 3 == 0 && site.Session.RemainingAt(_clock.Seconds) > 0) Pick(site, 1);
                _clock.Seconds += GameServices.SecondsPerDay * 0.1;
                site.RefreshMarker();
                states.Add(site.LookState);
            }
            Object.DestroyImmediate(site.transform.parent.gameObject);
            return states.ToArray();
        }
    }
}
