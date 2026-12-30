using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.UI;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>What the drawn pages are given in these tests: the shipped animals and how-tos, a sea with a
    /// tide of its own, and a save with everything in it.</summary>
    internal static class NotebookPageFixture
    {
        public const double Day = 1800d;
        public const string Seal = "wildlife.grey_seal";

        /// <summary>A little over two highs a day, so no two days are the same.</summary>
        public static float Height(double seconds) =>
            (float)(1.6 * Math.Cos(2d * Math.PI * (seconds / Day * 24d - 3.1d) / 12.42d));

        public static NotebookSea Sea(double seconds) =>
            new NotebookSea(Height, seconds, Day, 0f, 1.6f, TideTableSettings.Default);

        public static NotebookPageSource Source(SaveData save, Func<double> seconds)
        {
            NotebookPageSource source = NotebookPageSource.Game();
            source.Save = () => save;
            source.Seconds = seconds;
            source.SecondsPerDay = () => (float)Day;
            source.Sea = () => Sea(seconds());
            source.LengthCoefficient = () => GameConfig.DefaultFishLengthPerKgCubeRootMeters;
            return source;
        }

        public static List<CaughtSpeciesEntry> Every(IEnumerable<NotebookAnimalDef> animals)
        {
            var caught = animals.Where(a => a.Chapter != NotebookChapter.Seen).Reverse()
                                .Select((a, i) => new CaughtSpeciesEntry(a.SubjectId, a.Name, 1234, i % 2 * 87, 0.09f + i * 0.7f))
                                .ToList();
            caught.Add(new CaughtSpeciesEntry("fish.not_in_the_guide", "Atlantic Lumpfish", 2, 0, 1.5f));
            return caught;
        }

        public static SaveData WithPhotographs(int count, params string[] subjects)
        {
            SaveData save = SaveMigration.NewGame();
            save.Photos = new List<PhotoRecordDto>();
            for (int i = 0; i < count; i++)
                save.Photos.Add(new PhotoRecordDto
                {
                    PlayerKey = SavePlayerKeys.Local,
                    Number = i + 1,
                    GameTimeSeconds = Day * (i + 0.35d),
                    RegionId = "region.st_peters",
                    Score = 80,
                    Subjects = new List<PhotoSubjectDto>
                    {
                        new PhotoSubjectDto { SubjectId = subjects[i % subjects.Length], Count = i % 12 + 1, Score = 80 },
                    },
                });
            return save;
        }

        public static IEnumerable<(int Cols, int Lines)> Sizes()
        {
            foreach (int cols in new[] { 16, 17, 18, 21, 26, 31, 39, 40 })
                foreach (int lines in new[] { 6, 8, 9, 11, 12, 13, 17, 20, 22 }) yield return (cols, lines);
        }

        /// <summary>Every kind of drawn page there is, full, for a book of this size.</summary>
        public static List<(string Name, List<NotebookPageDrawing> Spreads)> Everything(int cols, int lines)
        {
            NotebookPageSource source = NotebookPageSource.Game();
            float k = GameConfig.DefaultFishLengthPerKgCubeRootMeters;
            PhotoCameraDef camera = PhotoCameraDef.Load();
            string[] seen = source.Animals.Where(a => a.Chapter == NotebookChapter.Seen).Select(a => a.SubjectId).ToArray();
            SaveData save = WithPhotographs(12, seen);
            return new List<(string, List<NotebookPageDrawing>)>
            {
                ("empty guide", NotebookFieldGuide.Draw(new List<NotebookMet>(), k, cols, lines)),
                ("guide", NotebookFieldGuide.Draw(NotebookFieldGuide.Catches(Every(source.Animals), source.Animals), k, cols, lines)),
                ("seen", NotebookFieldGuide.Draw(NotebookFieldGuide.Sightings(save, SavePlayerKeys.Local, camera, (float)Day,
                                                                             source.Animals), k, cols, lines)),
                ("tide", NotebookTidePage.Draw(Sea(Day * 3.4d), source.TidePage, cols, lines)),
                ("tide, day 1000", NotebookTidePage.Draw(Sea(Day * 999.99d), source.TidePage, cols, lines)),
                ("album", NotebookAlbumPages.Draw(NotebookPhotoPage.Entries(save, SavePlayerKeys.Local, camera, (float)Day),
                                                  camera.ThumbnailWidthPx, camera.ThumbnailHeightPx, cols, lines)),
                ("how to", NotebookHowToPages.Draw(source.HowTos, cols, lines)),
            };
        }

        public static IEnumerable<string> Lettered(IEnumerable<NotebookPageDrawing> spreads) =>
            spreads.SelectMany(s => s.Marks).Where(m => m.Kind == NotebookMarkKind.Text).Select(m => m.Text);
    }

    /// <summary>The drawn pages as lists of marks: what is on them, that it fits at every size, and that they say
    /// nothing they must not.</summary>
    public class NotebookPagePlanTests
    {
        private static NotebookPageSource Shipped() => NotebookPageSource.Game();
        private static float Coefficient => GameConfig.DefaultFishLengthPerKgCubeRootMeters;

        // ---- what is authored ----------------------------------------------------------------------------

        [Test]
        public void EveryCatchHasAPage_NamedAsTheFishIs()
        {
            FishSpeciesDef[] species = AssetsOf<FishSpeciesDef>();
            Assert.That(species, Is.Not.Empty);
            NotebookPageSource source = Shipped();
            foreach (NotebookAnimalDef page in source.Animals.Where(a => a.Chapter != NotebookChapter.Seen))
            {
                FishSpeciesDef fish = species.FirstOrDefault(s => s.Id == page.SubjectId);
                Assert.IsNotNull(fish, $"{page.name} is the page of '{page.SubjectId}', which is no catch");
                Assert.AreEqual(fish.DisplayName, page.Name, page.name);
            }
            foreach (FishSpeciesDef fish in species)
                Assert.IsTrue(source.Animals.Any(a => a.SubjectId == fish.Id), $"{fish.Id} has no page in the guide");
        }

        [Test]
        public void OnlyWildAnimalsStandUnderSeen()
        {
            foreach (NotebookAnimalDef page in Shipped().Animals)
                Assert.AreEqual(page.SubjectId.StartsWith("wildlife.", StringComparison.Ordinal) ||
                                page.SubjectId.StartsWith("bird.", StringComparison.Ordinal),
                                page.Chapter == NotebookChapter.Seen, page.name);
        }

        [Test]
        public void EveryPictureIsThere_AndItsDrawnPartIsMeasuredOffIt()
        {
            foreach (NotebookAnimalDef page in Shipped().Animals)
            {
                Assert.That(page.Plates, Is.Not.Empty, page.name);
                foreach (NotebookPlate plate in page.Plates.Append(page.Icon))
                    Assert.AreEqual(DrawnPart(plate.Key, out _), plate.Drawn, $"{page.name}: {plate.Key}");
                for (int i = 1; i < page.Plates.Length; i++)
                    Assert.Less(page.Plates[i].Drawn.width, page.Plates[i - 1].Drawn.width, $"{page.name}: largest first");
            }
        }

        [Test]
        public void EveryStepHasItsDrawing()
        {
            Assert.AreEqual(5, Shipped().HowTos.Count);
            foreach (NotebookHowToDef page in Shipped().HowTos)
            {
                Assert.AreEqual(3, page.StepsText.Length, page.name);
                Assert.AreEqual(3, page.Drawings.Length, page.name);
                foreach (string key in page.Drawings)
                {
                    DrawnPart(key, out Vector2Int size);
                    Assert.AreEqual(new Vector2Int(NotebookHowToPages.DrawingW, NotebookHowToPages.DrawingH), size, key);
                }
            }
        }

        [Test]
        public void EverySignOfAHowToIsAThingInTheGame()
        {
            var ids = new HashSet<string>();
            foreach (string file in Directory.GetFiles("Assets/_Project/Data", "*.asset", SearchOption.AllDirectories))
                foreach (string line in File.ReadLines(file))
                {
                    string t = line.TrimStart(' ', '-');
                    if (t.StartsWith("Id: ", StringComparison.Ordinal)) ids.Add(t.Substring(4).Trim());
                }
            foreach (NotebookHowToDef page in Shipped().HowTos)
                foreach (string sign in page.OwnsGear.Concat(page.HasPots).Concat(page.OwnsBoats).Concat(page.HasCaught))
                    Assert.IsTrue(ids.Contains(sign), $"{page.name}: '{sign}' is nothing in the game");
        }

        // ---- how to: when a page is in the book ------------------------------------------------------------

        [Test]
        public void AHowToComesWithTheThingInHisHands()
        {
            var save = new SaveData();
            CollectionAssert.AreEqual(new[] { "notebook_howto.wind" }, Known(save), "only the page with no sign, from the start");

            save.OwnedGear = new List<string> { "gear.shovel" };
            CollectionAssert.Contains(Known(save), "notebook_howto.clam");
            save.OwnedBoats = new List<string> { "boat.dory" };
            CollectionAssert.Contains(Known(save), "notebook_howto.row");
            save.PotStock = new List<PotStock> { new PotStock { TrapDefId = "trap.crab", Count = 0 } };
            CollectionAssert.DoesNotContain(Known(save), "notebook_howto.pot", "an empty stock is no pot");
            save.PotStock[0] = new PotStock { TrapDefId = "trap.crab", Count = 1 };
            CollectionAssert.Contains(Known(save), "notebook_howto.pot");
            CollectionAssert.DoesNotContain(Known(save), "notebook_howto.cook");
            save.CaughtSpecies = new List<CaughtSpeciesDto> { new CaughtSpeciesDto { SpeciesId = "fish.blue_mussel", Count = 1 } };
            CollectionAssert.Contains(Known(save), "notebook_howto.cook");
        }

        [Test]
        public void APotInTheWaterIsStillHisPot()
        {
            var save = new SaveData { PlacedTraps = new List<PlacedTrapDto> { new PlacedTrapDto { TrapDefId = "trap.lobster" } } };
            CollectionAssert.Contains(Known(save), "notebook_howto.pot");
        }

        private static string[] Known(SaveData save) =>
            Shipped().HowTos.Where(h => h.IsKnown(save)).Select(h => h.Id).ToArray();

        // ---- who is in the guide -----------------------------------------------------------------------------

        [Test]
        public void AnAnimalForLookingAtIsNeverACatch_WhateverTheRecordSays()
        {
            NotebookPageSource source = Shipped();
            var caught = source.Animals.Select(a => new CaughtSpeciesEntry(a.SubjectId, a.Name, 3, 0, 2f)).ToList();
            foreach (NotebookMet met in NotebookFieldGuide.Catches(caught, source.Animals))
                Assert.IsFalse(met.SubjectId.StartsWith("wildlife.", StringComparison.Ordinal) ||
                               met.SubjectId.StartsWith("bird.", StringComparison.Ordinal), met.SubjectId);
            Assert.AreEqual(source.Animals.Count(a => a.Chapter != NotebookChapter.Seen),
                            NotebookFieldGuide.Catches(caught, source.Animals).Count);
        }

        [Test]
        public void TheBookIsTheSame_HoweverManyAnimalsItCouldHold()
        {
            NotebookPageSource source = Shipped();
            var caught = new List<CaughtSpeciesEntry>
            {
                new CaughtSpeciesEntry("fish.mackerel", "Mackerel", 4, 0, 0.6f),
                new CaughtSpeciesEntry("fish.rock_crab", "Rock Crab", 1, 0, 0.3f),
            };
            List<NotebookAnimalDef> onlyThese = source.Animals.Where(a => caught.Any(c => c.SpeciesId == a.SubjectId)).ToList();
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
            {
                List<NotebookPageDrawing> all = NotebookFieldGuide.Draw(NotebookFieldGuide.Catches(caught, source.Animals), Coefficient, cols, lines);
                List<NotebookPageDrawing> few = NotebookFieldGuide.Draw(NotebookFieldGuide.Catches(caught, onlyThese), Coefficient, cols, lines);
                CollectionAssert.AreEqual(Marks(few), Marks(all), $"{cols} x {lines}: a book that knows more animals gives itself away");
                foreach (NotebookAnimalDef other in source.Animals.Except(onlyThese))
                    Assert.IsFalse(NotebookPageFixture.Lettered(all).Any(t => t.Contains(other.Name)), $"{other.Name} is not met yet");
            }
        }

        private static List<string> Marks(IEnumerable<NotebookPageDrawing> spreads) =>
            spreads.SelectMany((s, i) => s.Marks.Select(m => $"{i} {m.Kind} {m.Leaf} {m.X} {m.Y} {m.W} {m.H} {m.Text}")).ToList();

        [Test]
        public void NoTabStandsForWhatHeHasNotMet()
        {
            NotebookPageSource source = NotebookPageFixture.Source(SaveMigration.NewGame(), () => 0d);
            string[] keys = Weave(source, new List<CaughtSpeciesEntry>()).Select(t => t.Key).ToArray();
            CollectionAssert.Contains(keys, NotebookContent.TabCaught);
            CollectionAssert.DoesNotContain(keys, NotebookContent.TabSeen, "an empty SEEN tab says there is something to see");
            CollectionAssert.DoesNotContain(keys, NotebookContent.TabPhotos);
            Assert.IsFalse(Weave(source, new List<CaughtSpeciesEntry>()).Any(t => t.Label == "MAP"), "no tab until there is a map");
        }

        [Test]
        public void TheFirstPictureOfAnAnimalIsTheOneTheSeenPageTells()
        {
            SaveData save = NotebookPageFixture.WithPhotographs(3, NotebookPageFixture.Seal);
            save.Photos.Reverse();
            save.Photos.Add(new PhotoRecordDto { PlayerKey = "somebody_else", Number = 9, GameTimeSeconds = 1d,
                                                 Subjects = { new PhotoSubjectDto { SubjectId = NotebookPageFixture.Seal } } });
            NotebookMet seal = NotebookFieldGuide.Sightings(save, SavePlayerKeys.Local, PhotoCameraDef.Load(),
                                                            (float)NotebookPageFixture.Day, Shipped().Animals).Single();
            Assert.AreEqual(3, seal.Count);
            Assert.AreEqual(1, seal.FirstDay);
            Assert.AreEqual(24d * 0.35d, seal.FirstHour, 0.001d);
            Assert.AreEqual(PhotoCameraDef.Load().PlaceName("region.st_peters"), seal.FirstPlace);
        }

        private static List<NotebookTab> Weave(NotebookPageSource source, List<CaughtSpeciesEntry> caught)
        {
            List<NotebookTab> written = NotebookContent.Build(new List<QuestDef>(), new List<KnowledgePageDef>(),
                new List<NotebookNote>(), new InMemoryFlagStore(), 26, maxTabs: int.MaxValue);
            return source.Weave(written, caught, new List<NotebookPhotoEntry>(), NotebookLayout.Fit(1100, 618));
        }

        // ---- one length ----------------------------------------------------------------------------------------

        /// <summary>
        /// Each kind against the drawings' true size (32 px = 1 m; the rigs' own length and mass) and against the
        /// animal itself, all as centimetres at 1 kg over the measure the page names. Real ones are round figures
        /// from common length and weight tables.
        /// </summary>
        [TestCase("fish.atlantic_cod", 48.4f, 47.2f), TestCase("fish.haddock", 45.8f, 45.9f)]
        [TestCase("fish.pollock", 47.8f, 46.4f), TestCase("fish.mackerel", 48.1f, 48.5f)]
        [TestCase("fish.striped_bass", 45.1f, 44.3f), TestCase("fish.atlantic_herring", 46.9f, 48.9f)]
        [TestCase("fish.rainbow_smelt", 55.6f, 54f), TestCase("fish.atlantic_tomcod", 48.3f, 48f)]
        [TestCase("fish.cunner", 36.7f, 39f), TestCase("fish.winter_flounder", 46.1f, 42.5f)]
        [TestCase("fish.soft_shell_clam", 22.5f, 21.5f), TestCase("fish.northern_quahog", 17f, 16f)]
        [TestCase("fish.atlantic_surf_clam", 22.7f, 22.4f), TestCase("fish.blue_mussel", 26.2f, 25f)]
        [TestCase("fish.american_oyster", 22.3f, 21.5f), TestCase("fish.sea_scallop", 23.2f, 22.2f)]

        public void EachKindHasItsOwnLength_NearTheDrawingAndTheAnimal(string id, float drawn, float real)
        {
            NotebookAnimalDef def = Shipped().Animals.Single(a => a.SubjectId == id);
            Assert.That(def.CmAtOneKg, Is.EqualTo(drawn).Within(drawn * 0.12f), "the drawing's true size");
            Assert.That(def.CmAtOneKg, Is.EqualTo(real).Within(real * 0.12f), "the animal's");
            FishSpeciesDef species = AssetsOf<FishSpeciesDef>().Single(f => f.Id == id);
            foreach (float kg in new[] { species.MinWeightKg, (species.MinWeightKg + species.MaxWeightKg) / 2f, species.MaxWeightKg })
            {
                float metres = NotebookFieldGuide.LengthOf(new NotebookMet { Def = def, BestKg = kg }, 0.52f);
                Assert.That(metres, Is.EqualTo(def.CmAtOneKg / 100f * Mathf.Pow(kg, 1f / 3f)).Within(1e-4f));
                TestContext.WriteLine($"{id} {def.Measure} {kg:0.###} kg {NotebookNumbers.Length(metres)}, " +
                                      $"{metres * 32f:0.0} px in the world, real {real * Mathf.Pow(kg, 1f / 3f):0.0} cm");
            }
        }

        [Test]
        public void EveryCatchHasALengthOfItsOwn_AndOneTheGaugeReadsHasNone()
        {
            foreach (NotebookAnimalDef a in Shipped().Animals.Where(a => a.Chapter != NotebookChapter.Seen))
            {
                if (a.Chapter == NotebookChapter.Claws) Assert.AreEqual(0f, a.CmAtOneKg, a.Name + ": kept by weight alone");
                else Assert.Greater(a.CmAtOneKg, 0f, a.Name);
                NotebookMeasure measure = a.Chapter == NotebookChapter.Shells ? NotebookMeasure.Shell
                                        : a.Chapter == NotebookChapter.Claws ? NotebookMeasure.ByWeight : NotebookMeasure.NoseToTail;
                Assert.AreEqual(measure, a.Measure, a.Name);
            }
        }

        [Test]
        public void ACatchWithNoPageHasTheLengthOfTheFishInHisHands()
        {
            Assert.AreEqual(CatchSize.LengthMeters(3f, 0.52f), NotebookFieldGuide.LengthOf(new NotebookMet { BestKg = 3f }, 0.52f), 1e-6f);
        }

        [TestCase("fish.soft_shell_clam", 0.09f, "shell 10 cm"), TestCase("fish.atlantic_cod", 9.4f, "102 cm")]
        public void ThePageSaysWhatWasMeasured_AtEverySize(string id, float kg, string label)
        {
            NotebookAnimalDef def = Shipped().Animals.Single(a => a.SubjectId == id);
            var met = new NotebookMet { SubjectId = id, Name = def.Name, Def = def, Count = 1, BestKg = kg };
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
            {
                List<string> words = NotebookPageFixture.Lettered(NotebookFieldGuide.Draw(new[] { met }, 0.52f, cols, lines)).ToList();
                // The smallest page has no room for the stick under a tall animal, and then gives the weight alone.
                if (lines > 6 || words.Any(w => w.EndsWith(" cm"))) CollectionAssert.Contains(words, label, $"{cols} x {lines}");
            }
        }

        /// <summary>The gauge on deck says "Keeper (95 mm)" of the animal in his hand and the record keeps only the
        /// weight, so a length worked out here would be a second answer to a thing he has just measured.</summary>
        [TestCase("fish.lobster", 1.1f), TestCase("fish.rock_crab", 0.32f), TestCase("fish.green_crab", 0.06f)]
        public void WhatTheGaugeMeasured_ThePageGivesByWeightAlone_AtEverySize(string id, float kg)
        {
            NotebookAnimalDef def = Shipped().Animals.Single(a => a.SubjectId == id);
            var met = new NotebookMet { SubjectId = id, Name = def.Name, Def = def, Count = 1, BestKg = kg };
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
            {
                List<string> words = NotebookPageFixture.Lettered(NotebookFieldGuide.Draw(new[] { met }, 0.52f, cols, lines)).ToList();
                CollectionAssert.Contains(words, WeightFormat.Text(kg), $"{cols} x {lines}");
                Assert.IsFalse(words.Any(w => w.Contains(" cm") || w.Contains(" mm") || w.Contains("carapace")),
                               $"{cols} x {lines}: {string.Join(" | ", words)}");
            }
        }

        // ---- what is written -------------------------------------------------------------------------------------

        /// <summary>A note may not name an animal he may never have met. Its own name is his already.</summary>
        [Test]
        public void NoNoteNamesAnotherAnimal()
        {
            List<NotebookAnimalDef> all = Shipped().Animals.ToList();
            var named = new List<string>();
            foreach (NotebookAnimalDef page in all)
            {
                var words = new HashSet<string>(page.ShortText.Concat(page.LongText)
                    .SelectMany(t => t.ToLowerInvariant().Split(' ', '.', ',', '\'', ';', ':', '-')));
                string own = Kind(page);
                foreach (NotebookAnimalDef other in all)
                    if (Kind(other) != own && (words.Contains(Kind(other)) || words.Contains(Kind(other) + "s")))
                        named.Add($"{page.Name} names a {Kind(other)}");
            }
            Assert.IsEmpty(named, string.Join("; ", named));
        }

        private static string Kind(NotebookAnimalDef a) => a.Name.Split(' ').Last().ToLowerInvariant();

        /// <summary>The album lost this once: what the animal was doing, where its name is long.</summary>
        [Test]
        public void ThePoseStandsUnderTheLargePrint_AtEverySize()
        {
            var photo = new NotebookPhotoEntry(1, "", new List<string>(), "Harbour porpoise", "Day 104, The Harbour Mouth", "",
                                               default, pose: "Rolling");
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
            {
                List<string> words = NotebookPageFixture.Lettered(NotebookAlbumPages.Draw(new[] { photo }, 96, 68, cols, lines)).ToList();
                string all = string.Join(" | ", words);
                StringAssert.Contains("Harbour porpoise", all, $"{cols} x {lines}");
                StringAssert.Contains("rolling", all.ToLowerInvariant(), $"{cols} x {lines}");
                StringAssert.Contains("ay 104", all, $"{cols} x {lines}");
            }
        }

        /// <summary>One print to a leaf, in the shape of the pictures, whole steps of them or a whole share: so a
        /// picture of half the size, kept before they grew, stands in it at whole pixels too.</summary>
        [Test]
        public void TheAlbumHasOnePrintToALeaf_AtWholePixels_AtEverySize()
        {
            var photos = Enumerable.Range(1, 5).Select(i => new NotebookPhotoEntry(i, "", new List<string>(), "3 grey seals",
                                                                                   "Day 1, St Peters", "", default)).ToList();
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
            {
                List<NotebookPageDrawing> spreads = NotebookAlbumPages.Draw(photos, 96, 68, cols, lines);
                Assert.AreEqual(3, spreads.Count, "five pictures, two leaves to a spread");
                List<NotebookMark> prints = spreads.SelectMany(s => s.Marks).Where(m => m.Kind == NotebookMarkKind.Photo).ToList();
                CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, prints.Select(p => p.Photo));
                CollectionAssert.AreEqual(new[] { 0, 1, 0, 1, 0 }, prints.Select(p => p.Leaf));
                foreach (NotebookMark p in prints)
                {
                    Assert.IsTrue(p.W % 48 == 0 && p.H == p.W / 48 * 34, $"{cols} x {lines}: a print of {p.W} x {p.H}");
                    if (lines >= 11) Assert.GreaterOrEqual(p.W, 96, $"{cols} x {lines}: every pixel he kept is shown");
                }
            }
        }

        [Test]
        public void TheLineUnderAHeadingIsAsLongAsItsWords_AtEverySize()
        {
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
                foreach ((string name, List<NotebookPageDrawing> spreads) in NotebookPageFixture.Everything(cols, lines))
                    foreach (NotebookPageDrawing s in spreads)
                        foreach (NotebookMark rule in s.Marks.Where(m => m.Kind == NotebookMarkKind.Fill && m.Y == NotebookPen.HeadRuleY && m.H == 1))
                            foreach (NotebookMark t in s.Marks.Where(m => m.Kind == NotebookMarkKind.Text && m.Leaf == rule.Leaf && m.Y < rule.Y))
                                Assert.LessOrEqual(t.X + t.W, rule.X + rule.W, $"{name} at {cols} x {lines}: '{t.Text}'");
        }

        // ---- it fits ---------------------------------------------------------------------------------------------

        [Test]
        public void EveryMarkStandsOnItsLeaf_AtEverySize()
        {
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
                foreach ((string name, List<NotebookPageDrawing> spreads) in NotebookPageFixture.Everything(cols, lines))
                {
                    Assert.That(spreads, Is.Not.Empty, name);
                    int w = NotebookKit.PageWidthFor(cols), h = NotebookKit.PageHeightFor(lines);
                    foreach (NotebookMark m in spreads.SelectMany(s => s.Marks))
                    {
                        bool inside = m.X >= 1 && m.Y >= 2 && m.X + m.W <= w - 1 && m.Y + m.H <= h - 1;
                        bool lettersInside = m.Kind != NotebookMarkKind.Text || m.X + m.W <= w - 3 && m.Y + m.H <= h - NotebookKit.PadB;
                        Assert.IsTrue(inside && lettersInside,
                            $"{name} at {cols} x {lines}: {m.Kind} '{m.Text}' at {m.X},{m.Y} size {m.W} x {m.H} on a leaf of {w} x {h}");
                    }
                    foreach (NotebookPageDrawing s in spreads)
                        foreach (NotebookLink link in s.Links)
                            Assert.That(link.Spread, Is.InRange(1, spreads.Count - 1), name);
                }
        }

        [Test]
        public void NoWordsStandOnOtherWordsOrOnAPicture_AtEverySize()
        {
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
                foreach ((string name, List<NotebookPageDrawing> spreads) in NotebookPageFixture.Everything(cols, lines))
                    foreach (NotebookPageDrawing s in spreads)
                    {
                        List<NotebookMark> solid = s.Marks.Where(m => m.Kind != NotebookMarkKind.Fill).ToList();
                        for (int i = 0; i < solid.Count; i++)
                            for (int j = i + 1; j < solid.Count; j++)
                            {
                                NotebookMark a = solid[i], b = solid[j];
                                if (a.Leaf != b.Leaf || a.Kind != NotebookMarkKind.Text && b.Kind != NotebookMarkKind.Text) continue;
                                bool apart = a.X + a.W <= b.X || b.X + b.W <= a.X || a.Y + a.H <= b.Y || b.Y + b.H <= a.Y;
                                Assert.IsTrue(apart, $"{name} at {cols} x {lines}: {a.Kind} '{a.Text}' and {b.Kind} '{b.Text}'");
                            }
                    }
        }

        [Test]
        public void EveryNameAndEveryStepIsWhole_AtEverySize()
        {
            NotebookPageSource source = Shipped();
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
            {
                var pages = NotebookPageFixture.Everything(cols, lines).ToDictionary(p => p.Name, p => p.Spreads);
                string guide = string.Join(" ", NotebookPageFixture.Lettered(pages["guide"]));
                foreach (NotebookAnimalDef a in source.Animals.Where(a => a.Chapter != NotebookChapter.Seen))
                    Assert.GreaterOrEqual(Times(guide, a.Name), 2, $"{a.Name} in the list and on its page at {cols} x {lines}");
                string howTo = string.Join(" ", NotebookPageFixture.Lettered(pages["how to"]));
                foreach (NotebookHowToDef page in source.HowTos)
                    foreach (string step in page.StepsText)
                        StringAssert.Contains(step, howTo, $"{cols} x {lines}");
            }
        }

        private static int Times(string text, string part)
        {
            int n = 0;
            for (int at = text.IndexOf(part, StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + 1, StringComparison.Ordinal)) n++;
            return n;
        }

        [Test]
        public void NothingOnAPageCountsWhatIsMissing()
        {
            foreach ((string name, List<NotebookPageDrawing> spreads) in NotebookPageFixture.Everything(26, 13))
                foreach (string t in NotebookPageFixture.Lettered(spreads))
                    Assert.IsFalse(t.Contains("/") || t.Contains("%") || t.Contains(" of ") && t.Any(char.IsDigit), $"{name}: '{t}'");
        }

        // ---- the tide ----------------------------------------------------------------------------------------------

        [Test]
        public void TheTurnsAreTheTideTables()
        {
            TideTableSettings s = TideTableSettings.Default;
            double hour = NotebookPageFixture.Day / 24d;
            for (int day = 0; day < 40; day++)
            {
                var table = new List<TideTurn>();
                TideAlmanac.FindTurns(NotebookPageFixture.Height, day * NotebookPageFixture.Day, (day + 1) * NotebookPageFixture.Day,
                                      s.SlopeStepHours * hour, s.ScanStepHours * hour, NotebookPageFixture.Day, s.MaxTurns, table);
                List<NotebookTideTurn> page = NotebookTideDay.Read(NotebookPageFixture.Sea(day * NotebookPageFixture.Day), day, 0f).Turns;
                Assert.AreEqual(table.Count, page.Count, $"day {day + 1}");
                for (int i = 0; i < page.Count; i++)
                {
                    Assert.AreEqual(table[i].IsHigh, page[i].High);
                    Assert.AreEqual((table[i].Seconds - day * NotebookPageFixture.Day) / hour, page[i].Hour, 1d / 120d, $"day {day + 1}");
                    Assert.AreEqual(table[i].HeightMeters, page[i].Metres, 0.01f);
                }
            }
        }

        [Test]
        public void TheFlatsAreBareWhenAClamCanBeDug()
        {
            FishSpeciesDef clam = AssetsOf<FishSpeciesDef>().First(f => f.Id == "fish.soft_shell_clam");
            NotebookTidePageDef def = Shipped().TidePage;
            Assert.IsNotNull(def);
            Assert.AreEqual(clam.MaxTide, def.FlatsBareBelowMetres, 1e-6f);

            NotebookSea sea = NotebookPageFixture.Sea(0d);
            NotebookTideDay day = NotebookTideDay.Read(sea, 0, def.FlatsBareBelowMetres);
            Assert.That(day.Bare, Is.Not.Empty);
            for (int m = 0; m < 1440; m++)
            {
                bool told = day.Bare.Any(b => m >= Math.Round(b.From * 60d) && m < Math.Round(b.To * 60d));
                Assert.AreEqual(sea.At(0, m / 60d) < clam.MaxTide, told, NotebookNumbers.Clock(m / 60d));
            }
        }

        [Test]
        public void TheRedLineStandsAtTheHourThePageTells()
        {
            NotebookPageDrawing page = NotebookTidePage.Draw(NotebookPageFixture.Sea(NotebookPageFixture.Day * 2.5d), Shipped().TidePage, 26, 13)[0];
            Assert.AreEqual(12 * NotebookTidePage.PixelsAnHour(26), page.NowPixel);
            Assert.IsTrue(page.Marks.Any(m => m.Kind == NotebookMarkKind.Text && m.Leaf == 1 && m.Text.StartsWith("Now 12:00, ", StringComparison.Ordinal)));
            Assert.IsTrue(page.Marks.Any(m => m.Text == "TIDE, DAY 3"));
        }

        [Test]
        public void ASeaThatNeverMovesStillHasAPage()
        {
            var still = new NotebookSea(_ => -1f, 100d, 1800d, 0f, 0f, TideTableSettings.Default);
            foreach ((int cols, int lines) in NotebookPageFixture.Sizes())
                Assert.That(NotebookTidePage.Draw(still, Shipped().TidePage, cols, lines), Is.Not.Empty);
        }

        // ---- the groups ----------------------------------------------------------------------------------------------

        [Test]
        public void EveryPageHasADoor_InOneOfFourGroups()
        {
            List<NotebookTab> tabs = NotebookTabGroups.Arrange(new[]
            {
                Tab("tab.notes", NotebookPageKind.Notes), Tab("tab.water", NotebookPageKind.Knowledge),
                Tab("tab.quests", NotebookPageKind.Quests), Tab("tab.gear", NotebookPageKind.Knowledge),
                Tab("tab.done", NotebookPageKind.Done), Tab("tab.photos", NotebookPageKind.Photos),
                Tab("tab.caught", NotebookPageKind.Caught), Tab("tab.kit", NotebookPageKind.Gear),
                Tab("tab.seen", NotebookPageKind.Seen), Tab("tab.of_tomorrow", (NotebookPageKind)99),
            });
            Assert.AreEqual(10, tabs.Count);
            for (int open = 0; open < tabs.Count; open++)
            {
                List<NotebookChip> chips = NotebookTabGroups.Chips(tabs, open, 12, touch: false);
                Assert.AreEqual(3, chips.Count(c => c.IsClosedGroup));
                CollectionAssert.AreEqual(Enumerable.Range(0, tabs.Count).Where(i => NotebookTabGroups.GroupOf(tabs[i]) == NotebookTabGroups.GroupOf(tabs[open])),
                                          chips.Where(c => !c.IsClosedGroup).Select(c => c.Tab));
            }
        }

        [Test]
        public void TheStubsStandOnTheCover_AndAFingersOnesAreFingerSize()
        {
            var tabs = NotebookTabGroups.Arrange(new[]
            {
                Tab("tab.quests", NotebookPageKind.Quests), Tab("tab.water", NotebookPageKind.Tide),
                Tab("tab.caught", NotebookPageKind.Caught), Tab("tab.seen", NotebookPageKind.Seen),
                Tab("tab.photos", NotebookPageKind.Photos), Tab("tab.notes", NotebookPageKind.Notes),
            });
            int catchPage = tabs.FindIndex(t => t.Kind == NotebookPageKind.Caught);
            foreach (int lines in new[] { 6, 8, 12, 13, 22 })
                foreach (bool touch in new[] { false, true })
                {
                    List<NotebookChip> chips = NotebookTabGroups.Chips(tabs, catchPage, lines, touch);
                    Assert.AreEqual(6, chips.Count);
                    for (int i = 0; i < chips.Count; i++)
                    {
                        Assert.GreaterOrEqual(chips[i].Height, NotebookKit.GlyphHeight + 2);
                        Assert.LessOrEqual(chips[i].Y + chips[i].Height, NotebookKit.SpreadHeightFor(lines));
                        if (i > 0) Assert.GreaterOrEqual(chips[i].Y, chips[i - 1].Y + chips[i - 1].Height);
                    }
                    if (touch && lines >= 13) Assert.AreEqual(NotebookTabGroups.TouchPitchPx, chips[0].Pitch);
                }
        }

        private static NotebookTab Tab(string key, NotebookPageKind kind) =>
            new NotebookTab(key, "LABEL", kind, new List<NotebookBlock>());

        // ---- helpers ----------------------------------------------------------------------------------------------------

        private static T[] AssetsOf<T>() where T : ScriptableObject =>
            UnityEditor.AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Project/Data" })
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<T>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null).ToArray();

        private static RectInt DrawnPart(string key, out Vector2Int size)
        {
            string file = "Assets/_Project/Art/UI/Resources/" + key + ".png";
            Assert.IsTrue(File.Exists(file), file);
            Assert.IsNotNull(Resources.Load<Texture2D>(key), key + " does not load");
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(file)), file);
                size = new Vector2Int(texture.width, texture.height);
                Color32[] px = texture.GetPixels32();
                int x0 = size.x, y0 = size.y, x1 = -1, y1 = -1;
                for (int y = 0; y < size.y; y++)
                    for (int x = 0; x < size.x; x++)
                    {
                        if (px[(size.y - 1 - y) * size.x + x].a == 0) continue;
                        x0 = Math.Min(x0, x);
                        x1 = Math.Max(x1, x);
                        y0 = Math.Min(y0, y);
                        y1 = Math.Max(y1, y);
                    }
                return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
