using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>The map page in the open book: where it opens, where the mark stands ashore and afloat, whose bed is
    /// signed, and that nothing of an unreached region is in it.</summary>
    public class LocalMapPageTests
    {
        const string StPeters = "region.st_peters";
        GameObject _host;
        NotebookPresenter _book;
        SaveData _save;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractActorProbe.Reset();
            _host = new GameObject("[LocalMapPageTest]");
            _book = _host.AddComponent<NotebookPresenter>();
            _book.ScreenPixelsOverride = new Vector2Int(1280, 720);
            _book.TouchStubsOverride = false;
            _save = new SaveData();
            NotebookPageSource pages = NotebookPageSource.Game();
            pages.Save = () => _save;
            _book.WireContent(() => new List<QuestDef>(), () => new KnowledgePageDef[0], () => new List<NotebookNote>(),
                              new InMemoryFlagStore(), () => new List<CaughtSpeciesEntry>());
            _book.WirePages(pages);
            _book.Whereabouts.Listen();
        }

        [TearDown]
        public void TearDown()
        {
            _book.Close();
            _book.Whereabouts.StopListening();
            Object.DestroyImmediate(_host);
            InteractionGate.Reset();
            InteractActorProbe.Reset();
            GameServices.Reset();
        }

        static LocalMapDef Map(string region) => Resources.Load<LocalMapDef>(LocalMapDef.KeyFor(region));

        void Stand(string region, Vector2 at, ControlMode mode = ControlMode.OnFoot, Vector2 facing = default)
        {
            GameServices.CurrentRegionId = region;
            InteractActorProbe.Set(InteractActor.For(at, facing, mode));
        }

        /// <summary>Long enough where she is for the map to have seen her there.</summary>
        void Stay() { for (int n = 0; n < 5; n++) _book.Whereabouts.Tick(0.3f); }

        void OpenMap()
        {
            _book.Open();
            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabMap));
        }

        /// <summary>The world point the mark's middle stands on.</summary>
        Vector2 Marked()
        {
            Assert.IsNotNull(_book.MapMark, "the mark is on the page");
            LocalMapView view = _book.Drawing.Map;
            Vector2 at = _book.MapMark.anchoredPosition + new Vector2(view.Shown.x, view.Shown.yMax);
            return view.Paper.Origin + at * view.Paper.MetresPerPixel;
        }

        [Test]
        public void TheMapOpensAtTheSheetSheStandsOn_WithTheMarkOnEachPlace()
        {
            foreach (LocalMapDef map in Resources.LoadAll<LocalMapDef>(LocalMapDef.ResourcesFolder))
                foreach (LocalMapDef.Sign sign in map.Sheets.SelectMany(s => s.Signs))
                {
                    Stand(map.RegionId, sign.At);
                    OpenMap();
                    Assert.AreSame(map, _book.Drawing.Map.Map);
                    Assert.LessOrEqual(Vector2.Distance(sign.At, Marked()), _book.Drawing.Map.Paper.MetresPerPixel, map.Id + ": " + sign.Name);
                    Assert.AreEqual(NotebookPageStrings.MapHere, _book.MapWords);
                    _book.Close();
                }
        }

        [Test]
        public void ANumberTheMarkHidesIsShownAgainBesideIt()
        {
            int checkedOnes = 0;
            foreach (LocalMapDef map in Resources.LoadAll<LocalMapDef>(LocalMapDef.ResourcesFolder))
                foreach (LocalMapDef.Sheet sheet in map.Sheets)
                    foreach (LocalMapDef.Sign sign in sheet.Signs.Where(s => s.Tag.width > 0))
                    {
                        Vector2 on = sheet.Origin + (sign.Tag.center) * sheet.MetresPerPixel;
                        Stand(map.RegionId, on);
                        OpenMap();
                        LocalMapView view = _book.Drawing.Map;
                        if (view.Paper.Picture == sheet.Picture)
                        {
                            Transform again = _book.MapMark.parent.Find(NotebookPresenter.MapTagPieceName);
                            Assert.IsTrue(again.gameObject.activeSelf, map.Id + ": number " + sign.Number);
                            var piece = (RectTransform)again;
                            var at = new Rect(piece.anchoredPosition.x, piece.anchoredPosition.y - piece.sizeDelta.y, piece.sizeDelta.x, piece.sizeDelta.y);
                            var mark = new Rect(_book.MapMark.anchoredPosition - new Vector2(5.5f, 5.5f), new Vector2(11f, 11f));
                            Assert.IsFalse(at.Overlaps(mark), map.Id + ": number " + sign.Number + " is clear of the mark");
                            Assert.IsNotNull(again.GetComponent<Image>().sprite);
                            checkedOnes++;
                        }
                        _book.Close();
                    }
            Assert.Greater(checkedOnes, 10);
        }

        [Test]
        public void OnlyRegionsReachedAreInTheBook()
        {
            Stand(StPeters, Vector2.zero);
            OpenMap();
            Assert.AreEqual(Map(StPeters).Sheets.Length, _book.Spreads.Count, "no page and no word of any other region");
            _book.Close();
            Stand("region.nowhere", Vector2.zero);
            _book.Open();
            Assert.AreEqual(-1, _book.TabIndexOf(NotebookContent.TabMap));
        }

        [Test]
        public void ARegionIsNotWrittenDown_BehindTheTitle()
        {
            var flags = new InMemoryFlagStore();
            var note = new RegionReachedNote();
            try
            {
                ShellFlow.EnterTitle();
                for (int n = 0; n < 30; n++) note.Tick(0.1f, StPeters, flags);
                Assert.IsFalse(flags.Get(ReachedRegions.FlagFor(StPeters)), "his game has not gone on yet");
                ShellFlow.ContinueGame();
                note.Tick(0.1f, StPeters, flags);
                Assert.IsTrue(flags.Get(ReachedRegions.FlagFor(StPeters)));
            }
            finally { ShellFlow.Reset(); }
        }

        [Test]
        public void ARegionOnceReachedStaysInTheBook_AndItStillOpensWhereSheStands()
        {
            var flags = new InMemoryFlagStore();
            var note = new RegionReachedNote();
            note.Tick(0.1f, StPeters, flags);
            Assert.IsTrue(flags.Get("region_reached.region.st_peters"));
            NotebookPageSource pages = NotebookPageSource.Game();
            pages.Save = () => _save;
            pages.Reached = new ReachedRegions(flags, new[] { "region.cumberland", "region.nine_mile_creek", "region.rice_point", StPeters });
            _book.WirePages(pages);

            LocalMapDef creek = Map("region.nine_mile_creek");
            Stand(creek.RegionId, creek.Sheets[1].Signs[0].At);
            note.Tick(0.1f, creek.RegionId, flags);
            OpenMap();
            Assert.AreEqual(creek.Sheets.Length + 1, _book.Spreads.Count, "the creek and the island, and neither of the others");
            Assert.AreSame(creek, _book.Drawing.Map.Map);
            _book.TurnPage(_book.Spreads.Count);
            Assert.AreSame(Map(StPeters), _book.Drawing.Map.Map);
            Assert.IsFalse(_book.MapMark != null && _book.MapMark.gameObject.activeInHierarchy, "she is not on that island");
            Assert.AreEqual("", _book.MapWords);

            // Another game loaded in the same place is written down too.
            var other = new InMemoryFlagStore();
            for (int n = 0; n < 30; n++) note.Tick(0.1f, creek.RegionId, other);
            Assert.IsTrue(other.Get(ReachedRegions.FlagFor(creek.RegionId)));
        }

        [Test]
        public void AboardTheMarkStaysWhereSheLeftTheShore_AndNothingChangesOnTheWay()
        {
            var wharf = new Vector2(205f, 4f);
            Stand(StPeters, wharf, ControlMode.OnFoot, Vector2.right);
            Stay();
            Stand(StPeters, wharf + new Vector2(3f, 0f), ControlMode.OnDeck);
            Stay();
            OpenMap();
            int opened = _book.SpreadIndex;
            Assert.LessOrEqual(Vector2.Distance(wharf, Marked()), 1f);
            Assert.AreEqual(NotebookPageStrings.MapAboard, _book.MapWords);

            // Far out, in another region, open or opened again: the same page, the same mark, the same word.
            foreach ((string region, Vector2 at) in new[] { (StPeters, new Vector2(60f, -60f)), ("region.rice_point", Vector2.zero), ("region.nowhere", Vector2.zero) })
            {
                Stand(region, at, ControlMode.Aboard);
                Stay();
                _book.FollowTheMark();
                Same(region);
                _book.Close();
                OpenMap();
                Same(region);
            }

            // Ashore there, the map is that region's, and the mark is herself again.
            Stand("region.rice_point", new Vector2(-60f, -105f));
            Stay();
            _book.Close();
            OpenMap();
            Assert.AreSame(Map("region.rice_point"), _book.Drawing.Map.Map);
            Assert.AreEqual(NotebookPageStrings.MapHere, _book.MapWords);

            void Same(string region)
            {
                Assert.AreSame(Map(StPeters), _book.Drawing.Map.Map, region);
                Assert.AreEqual(opened, _book.SpreadIndex, region);
                Assert.LessOrEqual(Vector2.Distance(wharf, Marked()), 1f, region);
                Assert.AreEqual(NotebookPageStrings.MapAboard, _book.MapWords, region);
                Assert.AreEqual(Map(StPeters).Sheets.Length, _book.Spreads.Count, "a region only sailed into has no page: " + region);
            }
        }

        [Test]
        public void CarriedOnAnothersBoat_SheIsAboard_ThoughHerOwnControlsSayOnFoot()
        {
            var wharf = new Vector2(205f, 4f);
            Stand(StPeters, wharf);
            Stay();
            EventBus.Publish(new CarriedAboardChanged(true));
            Stand(StPeters, new Vector2(300f, -40f));
            Stay();
            OpenMap();
            Assert.LessOrEqual(Vector2.Distance(wharf, Marked()), 1f);
            Assert.AreEqual(NotebookPageStrings.MapAboard, _book.MapWords);
            EventBus.Publish(new CarriedAboardChanged(false));
            _book.FollowTheMark();
            Assert.AreEqual(LocalMapStanding.Ashore, _book.Whereabouts.Now().Standing);
        }

        [Test]
        public void InTheWaterSheIsNotAshore_AndAWharfOverItIsAShore()
        {
            GameServices.TidalTerrain = new Beach();
            GameServices.Environment = new StillSea();
            var pier = new Pier();
            StandableSurfaces.Register(pier);
            try
            {
                var beach = new Vector2(80f, 30f);
                Stand(StPeters, beach);
                Stay();
                OpenMap();
                Assert.AreEqual(NotebookPageStrings.MapHere, _book.MapWords);
                foreach (float x in new[] { 101f, 140f, 260f })      // wading, swimming, far out
                {
                    Stand(StPeters, new Vector2(x, 30f));
                    Stay();
                    _book.FollowTheMark();
                    Assert.LessOrEqual(Vector2.Distance(beach, Marked()), 1f, "no fix in the water, " + x);
                    Assert.AreEqual(NotebookPageStrings.MapInTheWater, _book.MapWords);
                }
                Stand(StPeters, new Vector2(260f, 32f), ControlMode.OnDeck);
                Stay();
                Assert.AreEqual(beach, _book.Whereabouts.Now().At, "climbing aboard from the water leaves no shore behind");

                Stand(StPeters, Pier.At);
                Stay();
                Assert.AreEqual(LocalMapStanding.Ashore, _book.Whereabouts.Now().Standing, "a wharf");
                Stand(StPeters, new Vector2(260f, 32f), ControlMode.Aboard);
                Assert.AreEqual(Pier.At, _book.Whereabouts.Now().At);
            }
            finally { StandableSurfaces.Unregister(pier); }
        }

        sealed class Beach : ITidalTerrain { public float ElevationAt(Vector2 at) => at.x <= 100f ? 1f : 1f - (at.x - 100f) * 0.4f - 1.1f; }

        sealed class StillSea : IEnvironmentService
        {
            public int WorldSeed => 0;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        sealed class Pier : IStandableSurface
        {
            public static readonly Vector2 At = new Vector2(200f, 0f);
            public string Id => "fixture.pier";
            public bool TryGetDeckElevation(Vector2 at, out float elevation) { elevation = 2f; return Vector2.Distance(at, At) < 5f; }
        }

        [Test]
        public void PutAboardWithoutHavingStoodAshore_ThereIsNoMark_AndTheMapStaysAtThatRegion()
        {
            // A new game sets her down at the spawn, then puts her on a boat at once.
            Stand(StPeters, new Vector2(84f, 28f));
            _book.Whereabouts.Tick(1f);
            EventBus.Publish(new CarriedAboardChanged(true));
            Stand(StPeters, new Vector2(300f, 0f));
            Stay();
            OpenMap();
            Assert.IsNull(_book.MapMark);
            Assert.AreEqual(NotebookPageStrings.MapAboard, _book.MapWords);
            _book.Close();
            Stand("region.rice_point", Vector2.zero);
            Stay();
            OpenMap();
            Assert.AreSame(Map(StPeters), _book.Drawing.Map.Map);
            EventBus.Publish(new CarriedAboardChanged(false));
        }

        [Test]
        public void AnotherGameLoaded_ForgetsTheShoreOfTheLast()
        {
            Stand(StPeters, new Vector2(84f, 28f));
            Stay();
            EventBus.Publish(new GameLoaded());
            Stand("region.nine_mile_creek", Vector2.zero, ControlMode.OnDeck);
            Stay();
            LocalMapSpot spot = _book.Whereabouts.Now();
            Assert.IsFalse(spot.Known);
            Assert.AreEqual("region.nine_mile_creek", spot.Region);
            Assert.AreEqual(LocalMapStanding.Aboard, spot.Standing);
        }

        [Test]
        public void BroughtHomeByOthers_TheMapFollowsAsSoonAsSheStandsThere()
        {
            Stand("region.nine_mile_creek", new Vector2(92f, 120f));
            Stay();
            Stand("region.nine_mile_creek", new Vector2(120f, 60f), ControlMode.OnDeck);
            Stay();
            var bed = new Vector2(84f, 28f);
            Stand(StPeters, bed);
            LocalMapSpot spot = _book.Whereabouts.Now();
            Assert.AreEqual(StPeters, spot.Region);
            Assert.AreEqual(bed, spot.At);
            Stay();
            Stand(StPeters, new Vector2(240f, 0f), ControlMode.OnDeck);
            Assert.AreEqual(bed, _book.Whereabouts.Now().At);
        }
        [Test]
        public void OnAMachineTheMarkIsTheMachine_AndOnceSheIsOffItIsHerselfAgain()
        {
            var quad = new GameObject("Quad");
            try
            {
                quad.transform.position = new Vector2(40f, 20f);
                Stand(StPeters, new Vector2(38f, 20f));
                EventBus.Publish(new ActiveVehicleChanged("fixture.quad", 20f, new Seat { Root = quad.transform }));
                EventBus.Publish(new ControlModeChanged(ControlMode.Driving));
                Assert.AreEqual(new Vector2(40f, 20f), _book.Whereabouts.Now().At);
                Assert.AreEqual(Vector2.up, _book.Whereabouts.Now().Facing);

                EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
                Stand(StPeters, new Vector2(60f, 25f));
                Assert.AreEqual(new Vector2(60f, 25f), _book.Whereabouts.Now().At, "the quad stands where she left it");
            }
            finally { Object.DestroyImmediate(quad); }
        }

        sealed class Seat : IDriveSeat
        {
            public string VehicleId => "fixture.quad";
            public bool IsDrivable => true;
            public Transform Root { get; set; }
            public float CameraWorldHeightMeters => 20f;
            public Vector2 DoorWorldPosition => Root.position;
            public bool HasAltDoor => false;
            public Vector2 AltDoorWorldPosition => Root.position;
            public bool ShowsDriver => true;
            public Vector2 DriverSeatWorldPosition => Root.position;
            public float DriverSeatHeightMeters => 1f;
            public bool IsAlive => Root != null;
            public void TakeControls() { }
            public void SetDriveInput(float throttle, float steer, bool brake) { }
            public void ReleaseControls() { }
        }

        [Test]
        public void AStepMovesTheMark_WithoutDrawingThePageAgain_OrAllocating()
        {
            Stand(StPeters, new Vector2(10f, 10f), ControlMode.OnFoot, Vector2.up);
            OpenMap();
            int drawn = _book.TimesDrawn;
            Vector2 before = Marked();
            Stand(StPeters, new Vector2(18f, 10f), ControlMode.OnFoot, Vector2.right);
            _book.FollowTheMark();
            Assert.Greater(Marked().x, before.x + 6f);
            Assert.AreEqual(drawn, _book.TimesDrawn);
            Assert.That(() => _book.FollowTheMark(), Is.Not.AllocatingGCMemory());
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 4, 6, 8 }, new[]
            {
                NotebookPresenter.WayOf(Vector2.up), NotebookPresenter.WayOf(Vector2.one), NotebookPresenter.WayOf(Vector2.right),
                NotebookPresenter.WayOf(Vector2.down), NotebookPresenter.WayOf(Vector2.left), NotebookPresenter.WayOf(Vector2.zero),
            });
        }

        [Test]
        public void HerBedIsSignedOnlyWhileSheSleepsThere()
        {
            Stand(StPeters, new Vector2(84f, 28f));
            LocalMapDef.Sign bed = Map(StPeters).Sheets[0].Signs.Single(s => !string.IsNullOrEmpty(s.BedId));
            Assert.IsTrue(BedShown(), "before her first night, the bed kept for her");
            Sleep(bed.BedId, false);
            Assert.IsTrue(BedShown());
            Sleep("fixture.some_other_bed", false);
            Assert.IsFalse(BedShown());
            Sleep("", true);
            Assert.IsFalse(BedShown(), "a bunk is not on the map");

            void Sleep(string id, bool aboard) => RestLocker.StampPlace(_save, new SleepPlace(new RestAnchor(StPeters, bed.At, 0), id, 1d, aboard,
                                                                       "", "", Vector2.zero, 0f));
            bool BedShown()
            {
                OpenMap();
                bool shown = _host.GetComponentsInChildren<Image>().Any(i => i.name == NotebookPresenter.PagePicturePieceName &&
                                                                              i.sprite.texture.name == bed.Picture.Split('/').Last());
                _book.Close();
                return shown;
            }
        }

        [TestCase(1280, 720), TestCase(1920, 1080), TestCase(3440, 1440), TestCase(844, 390)]
        public void TheSheetLiesInsideTheBook_AtWholeScreenPixels_AndNoneOfItIsLost(int width, int height)
        {
            _book.ScreenPixelsOverride = new Vector2Int(width, height);
            foreach (LocalMapDef map in Resources.LoadAll<LocalMapDef>(LocalMapDef.ResourcesFolder))
            {
                Stand(map.RegionId, map.Sheets.SelectMany(s => s.Signs).First().At);
                OpenMap();
                foreach (LocalMapDef.Sign sign in map.Sheets.SelectMany(s => s.Signs))
                    Assert.IsTrue(Enumerable.Range(0, _book.Tabs[_book.TabIndex].Draw().Count)
                                            .Any(n => _book.Tabs[_book.TabIndex].Draw()[n].Map.Holds(sign.At)), sign.Name + " can be leafed to");
                for (int s = 0; s < _book.Spreads.Count; s++, _book.TurnPage(1))
                {
                    if (s == 0) _book.TurnPage(-_book.SpreadIndex);
                    RectTransform sheet = _host.GetComponentsInChildren<RectTransform>().Single(r => r.name == NotebookPresenter.MapSheetPieceName);
                    float pixel = sheet.localScale.x * _book.Fit.Scale;
                    Assert.AreEqual(Mathf.Round(pixel), pixel, 1e-3f);
                    Assert.GreaterOrEqual(pixel, LocalMapPages.LeastScreenPixels);
                    float foot = -sheet.anchoredPosition.y + sheet.sizeDelta.y * sheet.localScale.y, side = sheet.anchoredPosition.x + sheet.sizeDelta.x * sheet.localScale.x;
                    int inset = NotebookKit.CoverPad + NotebookKit.Edge;
                    Assert.GreaterOrEqual(sheet.anchoredPosition.x, inset);
                    Assert.LessOrEqual(side, inset + 2 * NotebookKit.PageWidthFor(_book.Fit.Cols) + NotebookKit.Gutter);
                    Assert.LessOrEqual(foot, inset + NotebookKit.PageHeightFor(_book.Fit.Lines) - 9, "clear of the arrows at the foot");
                }
                _book.Close();
                Assert.AreEqual(0, _book.PagePicturesHeld, "and the pictures go when it shuts");
            }
        }
    }
}