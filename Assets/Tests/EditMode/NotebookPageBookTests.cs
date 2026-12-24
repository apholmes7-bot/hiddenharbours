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
    /// <summary>The drawn pages in the open book: the folded stubs and what they remember, the presses, the tide's
    /// line, and that the pictures go when the book shuts.</summary>
    public class NotebookPageBookTests
    {
        private GameObject _host;
        private NotebookPresenter _book;
        private double _seconds;

        [SetUp]
        public void Open()
        {
            _host = new GameObject("[NotebookPageBookTest]");
            _book = _host.AddComponent<NotebookPresenter>();
            _book.ScreenPixelsOverride = new Vector2Int(1280, 720);
            _book.TouchStubsOverride = false;
            _seconds = NotebookPageFixture.Day * 2.5d;

            NotebookPageSource pages = NotebookPageSource.Game();
            SaveData save = NotebookPageFixture.WithPhotographs(9, NotebookPageFixture.Seal);
            save.OwnedGear = new List<string> { "gear.shovel" };
            KnowledgePageDef[] lessons = NotebookContentSource.Knowledge().ToArray();
            _book.WireContent(() => new List<QuestDef>(), () => lessons, () => new List<NotebookNote>(),
                              new InMemoryFlagStore(), () => NotebookPageFixture.Every(pages.Animals));
            _book.WirePhotos(() => NotebookPhotoPage.Entries(save, SavePlayerKeys.Local, PhotoCameraDef.Load(), 1800f));
            _book.WirePages(NotebookPageFixture.Source(save, () => _seconds));
            _book.Open();
        }

        [TearDown]
        public void Shut()
        {
            _book.Close();
            Object.DestroyImmediate(_host);
            InteractionGate.Reset();
        }

        private string Showing => _book.Tabs[_book.TabIndex].Key;
        private NotebookChip Chip(string label) => _book.Chips().First(c => c.Label == label);

        [Test]
        public void EveryPageOfTodayIsStillInTheBook()
        {
            CollectionAssert.AreEqual(new[]
            {
                NotebookContent.TabQuests, NotebookContent.TabDone, NotebookContent.TabTide, NotebookContent.TabCaught,
                NotebookContent.TabSeen, NotebookContent.TabPhotos, NotebookContent.TabHow, NotebookContent.TabNotes,
            }, _book.Tabs.Select(t => t.Key));
            Assert.AreEqual("NOTES", _book.Tabs.Last().Label);

            foreach (KnowledgePageDef lesson in NotebookContentSource.Knowledge())
                Assert.AreEqual(1, _book.Tabs.Count(t => t.Blocks.Any(b => b.SourceId == lesson.Id)), lesson.Id + " has a page");
            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabHow));
            int drawn = _book.Tabs[_book.TabIndex].Draw().Count;
            Assert.Greater(_book.Spreads.Count, drawn, "the written lessons follow the drawings");
        }

        [Test]
        public void SteppingDownTheStubsGoesRoundEveryPage()
        {
            var seen = new HashSet<string> { Showing };
            for (int i = 0; i < _book.Tabs.Count; i++)
            {
                _book.DriveAxis(new Vector2(0f, -1f));
                _book.DriveAxis(Vector2.zero);
                seen.Add(Showing);
            }
            Assert.AreEqual(_book.Tabs.Count, seen.Count);
            Assert.AreEqual(NotebookContent.TabDone, Showing, "and round to the first group, at the page it was left at");
        }

        [TestCase(1280, 720), TestCase(1920, 1080), TestCase(3440, 1440), TestCase(844, 390), TestCase(304, 120)]
        public void AStepsBoxIsWhole_AndADoneOneIsTicked(int width, int height)
        {
            var flags = new InMemoryFlagStore();
            flags.Set("read_logbook", true);
            QuestDef letter = NotebookContentSource.Quests().First(q => q.Steps.Any(st => st.Flag == "read_logbook"));
            _book.Close();
            _book.ScreenPixelsOverride = new Vector2Int(width, height);
            _book.WireContent(() => new List<QuestDef> { letter }, () => new KnowledgePageDef[0], () => new List<NotebookNote>(),
                              flags, () => new List<CaughtSpeciesEntry>());
            _book.WirePages(NotebookPageFixture.Source(new SaveData(), () => _seconds));
            _book.Open();
            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabQuests));

            List<RectTransform> boxes = _book.GetComponentsInChildren<RectTransform>()
                                             .Where(r => r.name == "Box" || r.name == "BoxTicked").ToList();
            Assert.AreEqual(1, boxes.Count(b => b.name == "BoxTicked"));
            Assert.Greater(boxes.Count, 1, "and open ones beside it");
            foreach (RectTransform box in boxes)
            {
                int w = (int)box.sizeDelta.x, h = (int)box.sizeDelta.y;
                var inked = new HashSet<(int, int)>();
                int ticks = 0;
                foreach (Transform child in box)
                {
                    var part = (RectTransform)child;
                    if (part.name == "Tick") { ticks++; continue; }
                    Assert.AreEqual(1f, part.GetComponent<Image>().color.a);
                    for (int x = 0; x < (int)part.sizeDelta.x; x++)
                        for (int y = 0; y < (int)part.sizeDelta.y; y++)
                            inked.Add(((int)part.anchoredPosition.x + x, (int)-part.anchoredPosition.y + y));
                }
                Assert.AreEqual(2 * (w + h) - 4, inked.Count, "every pixel of the four sides, and none inside");
                Assert.AreEqual(box.name == "BoxTicked", ticks > 0);
            }
        }

        [Test]
        public void AGroupOpensWhereItWasLeft_WhileTheBookIsOpen()
        {
            _book.OpenChip(Chip("FOUND"));
            Assert.AreEqual(NotebookContent.TabCaught, Showing);
            _book.TurnPage(2);
            _book.OpenChip(Chip("MINE"));
            Assert.AreEqual(0, _book.SpreadIndex);
            _book.OpenChip(Chip("FOUND"));
            Assert.AreEqual(NotebookContent.TabCaught, Showing);
            Assert.AreEqual(2, _book.SpreadIndex);

            _book.OpenChip(Chip("PHOTO"));
            _book.OpenChip(Chip("WATER"));
            _book.OpenChip(Chip("FOUND"));
            Assert.AreEqual(NotebookContent.TabPhotos, Showing);

            _book.OpenChip(Chip("WATER"));
            _book.Close();
            _book.Open();
            _book.OpenChip(Chip("FOUND"));
            Assert.AreEqual(NotebookContent.TabCaught, Showing, "a shut book forgets");
            Assert.AreEqual(0, _book.SpreadIndex);
        }

        [Test]
        public void NoMoreThanSixStubsAtOnce_AndOneOfThemOn()
        {
            for (int i = 0; i < _book.Tabs.Count; i++)
            {
                _book.SelectTab(i);
                RectTransform[] stubs = _host.GetComponentsInChildren<RectTransform>(true).Where(r => r.name == "Tab").ToArray();
                Assert.LessOrEqual(stubs.Length, 6);
                Assert.AreEqual(1, _host.GetComponentsInChildren<RectTransform>(true).Count(r => r.name == "TabOnEdge"));
            }
        }

        [TestCase(false), TestCase(true)]
        public void APressOnAStubOpensIt(bool finger)
        {
            int edge = NotebookKit.SpreadWidthFor(_book.Fit.Cols) - NotebookKit.TabCol + 6;
            NotebookChip found = Chip("FOUND");
            _book.PressAt(edge, found.Y + 3, finger);
            Assert.AreEqual(NotebookContent.TabCaught, Showing);
            _book.TurnPage(3);
            _book.PressAt(edge, Chip("CATCH").Y + 3, finger);
            Assert.AreEqual(0, _book.SpreadIndex, "the stub of the page showing goes back to its start");
        }

        [Test]
        public void APressOnALineOfTheListOpensThatAnimal_AndACornerTurnsThePage()
        {
            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabCaught));
            NotebookPageDrawing list = _book.Drawing;
            NotebookLink link = list.Links[2];
            string name = NotebookFieldGuide.Catches(NotebookPageFixture.Every(NotebookPageSource.Game().Animals),
                                                     NotebookPageSource.Game().Animals)[2].Name;
            int left = NotebookKit.CoverPad + NotebookKit.Edge;
            int right = left + NotebookKit.PageWidthFor(_book.Fit.Cols) + NotebookKit.Gutter;
            _book.PressAt((link.Leaf == 0 ? left : right) + link.Area.x + 2, left + link.Area.y + 2);
            Assert.AreEqual(link.Spread, _book.SpreadIndex);
            Assert.IsTrue(_book.Drawing.Marks.Any(m => m.Text == name), name);

            int foot = left + NotebookKit.PageHeightFor(_book.Fit.Lines) - 3, at = _book.SpreadIndex;
            _book.PressAt(right + NotebookKit.PageWidthFor(_book.Fit.Cols) - 3, foot);
            Assert.AreEqual(at + 1, _book.SpreadIndex);
            _book.PressAt(left + 3, foot);
            Assert.AreEqual(at, _book.SpreadIndex);
        }

        [Test]
        public void TheTideIsDrawnWhenItsLineMoves_AndNotOtherwise()
        {
            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabTide));
            int drawn = _book.TimesDrawn, pixel = _book.Drawing.NowPixel;
            _book.FollowTheTide();
            _seconds += 1d;
            Assert.That(() => _book.FollowTheTide(), Is.Not.AllocatingGCMemory());
            Assert.AreEqual(drawn, _book.TimesDrawn, "an open, still page is left alone");

            _seconds += NotebookPageFixture.Day / 24d / NotebookTidePage.PixelsAnHour(_book.Fit.Cols);
            _book.FollowTheTide();
            Assert.AreEqual(drawn + 1, _book.TimesDrawn);
            Assert.AreEqual(pixel + 1, _book.Drawing.NowPixel);

            _seconds += NotebookPageFixture.Day;
            _book.FollowTheTide();
            Assert.AreEqual(drawn + 2, _book.TimesDrawn, "the same hour of the next day is another page");

            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabCaught));
            drawn = _book.TimesDrawn;
            _seconds += NotebookPageFixture.Day / 3d;
            _book.FollowTheTide();
            Assert.AreEqual(drawn, _book.TimesDrawn, "no other page has a line");
        }

        [Test]
        public void ThePicturesAreLoadedForThePage_AndLetGoWhenTheBookShuts()
        {
            Assert.AreEqual(0, _book.PagePicturesHeld, "the tasks need no picture");
            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabCaught));
            Assert.Greater(_book.PagePicturesHeld, 0);
            Image[] pictures = _host.GetComponentsInChildren<Image>().Where(i => i.name == NotebookPresenter.PagePicturePieceName).ToArray();
            Assert.That(pictures, NUnit.Framework.Is.Not.Empty);
            foreach (Image i in pictures) Assert.AreEqual(FilterMode.Point, i.sprite.texture.filterMode);
            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabTide));
            _book.Close();
            Assert.AreEqual(0, _book.PagePicturesHeld);
            Assert.AreEqual(0, _host.GetComponentsInChildren<Image>(true).Length, "and no page is left behind it");
        }

        [Test]
        public void EveryPictureIsDrawnAtAWholeNumberOfPixels()
        {
            for (int tab = 0; tab < _book.Tabs.Count; tab++)
            {
                _book.SelectTab(tab);
                for (int s = 0; s < _book.Spreads.Count; s++, _book.TurnPage(1))
                    foreach (Image i in _host.GetComponentsInChildren<Image>())
                    {
                        if (i.name != NotebookPresenter.PagePicturePieceName && i.name != NotebookPresenter.PagePhotoPieceName) continue;
                        float across = i.rectTransform.rect.width / i.sprite.rect.width, down = i.rectTransform.rect.height / i.sprite.rect.height;
                        Assert.AreEqual(Mathf.Round(across), across, 1e-4f);
                        Assert.AreEqual(across, down, 1e-4f);
                        Assert.AreEqual(Mathf.Round(i.rectTransform.anchoredPosition.x), i.rectTransform.anchoredPosition.x, 1e-4f);
                    }
            }
        }

        [Test]
        public void AFingerGetsLargerStubs()
        {
            _book.TouchStubsOverride = null;
            int before = _book.Chips()[0].Pitch;
            _book.PressAt(60, 60, finger: true);
            Assert.Greater(_book.Chips()[0].Pitch, before);
        }

        [Test]
        public void TheMoneyStandsAtTheFootOfADrawnPage()
        {
            _book.OnMoneyChanged(new MoneyChanged(240, 240));
            _book.SelectTab(_book.TabIndexOf(NotebookContent.TabCaught));
            Text purse = _host.GetComponentsInChildren<Text>().Single(t => t.text == _book.PurseLine());
            Assert.Less(purse.rectTransform.anchoredPosition.y, -NotebookKit.HeadHeight - 10f, "clear of the page's own heading");
        }
    }
}
