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
        string _region;
        NotebookPresenter _book;
        SaveData _save;
        System.Func<string> _source;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractActorProbe.Reset();
            _source = LocalMapPresentRegion.Source;
            LocalMapPresentRegion.Source = () => _region;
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
            LocalMapPresentRegion.Source = _source;
            InteractionGate.Reset();
            InteractActorProbe.Reset();
            GameServices.Reset();
        }

        static LocalMapDef Map(string region) => Resources.Load<LocalMapDef>(LocalMapDef.KeyFor(region));

        void Stand(string region, Vector2 at, ControlMode mode = ControlMode.OnFoot, Vector2 facing = default)
        {
            _region = region;
            InteractActorProbe.Set(InteractActor.For(at, facing, mode));
        }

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
        public void ARegionOnceReachedStaysInTheBook_AndItStillOpensAtThePresentOne()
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
            note.Tick(0.1f, _region, flags);
            OpenMap();
            Assert.AreEqual(creek.Sheets.Length + 1, _book.Spreads.Count, "the creek and the island, and neither of the others");
            Assert.AreSame(creek, _book.Drawing.Map.Map);
            _book.TurnPage(_book.Spreads.Count);
            Assert.AreSame(Map(StPeters), _book.Drawing.Map.Map);
            Assert.IsFalse(_book.MapMark != null && _book.MapMark.gameObject.activeInHierarchy, "she is not on that island");
            Assert.AreEqual("", _book.MapWords);

            // Another game loaded in the same place is written down too.
            var other = new InMemoryFlagStore();
            for (int n = 0; n < 30; n++) note.Tick(0.1f, _region, other);
            Assert.IsTrue(other.Get(ReachedRegions.FlagFor(_region)));
        }
        [Test]
        public void AboardTheMarkStaysWhereSheLeftTheShore()
        {
            var wharf = new Vector2(205f, 4f);
            Stand(StPeters, wharf, ControlMode.OnFoot, Vector2.right);
            EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
            Stand(StPeters, wharf + new Vector2(3f, 0f), ControlMode.OnDeck);
            OpenMap();
            Assert.LessOrEqual(Vector2.Distance(wharf, Marked()), 1f);
            Assert.AreEqual(NotebookPageStrings.MapAboard, _book.MapWords);

            EventBus.Publish(new ControlModeChanged(ControlMode.Aboard));
            Stand(StPeters, new Vector2(60f, -60f), ControlMode.Aboard);
            _book.FollowTheMark();
            Assert.LessOrEqual(Vector2.Distance(wharf, Marked()), 1f, "the boat's own place is never shown");
            Assert.AreEqual(NotebookPageStrings.MapAtSea, _book.MapWords);

            // Another region reached by sea: there is no shore there that she left.
            _region = "region.rice_point";
            _book.Close();
            OpenMap();
            Assert.IsNull(_book.MapMark);
            Assert.AreEqual(NotebookPageStrings.MapAboard, _book.MapWords);

            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            Stand("region.rice_point", new Vector2(-60f, -105f));
            _book.FollowTheMark();
            Assert.AreEqual(NotebookPageStrings.MapHere, _book.MapWords);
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
        public void PutAboardWithoutWalkingThere_ThereIsNoMark()
        {
            Stand(StPeters, new Vector2(84f, 28f));
            EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
            Stand(StPeters, new Vector2(300f, 0f), ControlMode.OnDeck);
            OpenMap();
            Assert.IsNull(_book.MapMark);
            Assert.AreEqual(NotebookPageStrings.MapAboard, _book.MapWords);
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