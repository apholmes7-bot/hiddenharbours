using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One animal he has met, as the guide shows it: a catch (how many, the best one's weight) or a
    /// sighting (how many pictures, and when and where the first was taken).</summary>
    public sealed class NotebookMet
    {
        public string SubjectId = "";
        public string Name = "";
        public NotebookAnimalDef Def;
        public int Count;

        public float BestKg;
        public int LetGo;

        public int FirstDay;
        public double FirstHour;
        public string FirstPlace = "";

        public bool IsSeen => Def != null && Def.Chapter == NotebookChapter.Seen;
    }

    /// <summary>
    /// <b>The field guide</b>: a list with small pictures, a chapter to a leaf, and then a page for each animal
    /// with its picture, a measuring stick under it and what is known of it. Only what he has met is here, and
    /// nothing says how much is not.
    /// </summary>
    public static class NotebookFieldGuide
    {
        private const int OneLeafCols = 31, OneLeafLines = 20;
        private const int NamesOnlyLines = 9, NamesOnlyCols = 17;
        private const int CloseLines = 12;

        // ---- who is in it ------------------------------------------------------------------------------

        /// <summary>
        /// The catches, in the guide's order. An animal whose page is for looking at is never listed here, and
        /// a catch the guide has no page for stands last, with its name and its figures and no picture.
        /// </summary>
        public static List<NotebookMet> Catches(IReadOnlyList<CaughtSpeciesEntry> caught,
                                                IReadOnlyList<NotebookAnimalDef> animals)
        {
            var met = new List<NotebookMet>();
            if (caught == null) return met;
            for (int i = 0; i < caught.Count; i++)
            {
                CaughtSpeciesEntry e = caught[i];
                if (string.IsNullOrEmpty(e.SpeciesId) || e.Count <= 0) continue;
                NotebookAnimalDef def = Find(animals, e.SpeciesId);
                if (def != null && def.Chapter == NotebookChapter.Seen) continue;
                met.Add(new NotebookMet
                {
                    SubjectId = e.SpeciesId,
                    Name = !string.IsNullOrEmpty(e.DisplayName) ? e.DisplayName
                         : def != null ? def.Name : PlainName.FromId(e.SpeciesId),
                    Def = def,
                    Count = e.Count,
                    BestKg = e.RecordWeightKg,
                    LetGo = e.ReleasedCount,
                });
            }
            SortByBook(met);
            return met;
        }

        /// <summary>The animals in his pictures, in the guide's order: how many pictures hold each, and the
        /// earliest of them. Only animals that have a page for looking at, and one whose page waits for a good picture
        /// only once there is one.</summary>
        public static List<NotebookMet> Sightings(SaveData save, string playerKey, PhotoCameraDef camera,
                                                  float secondsPerDay, IReadOnlyList<NotebookAnimalDef> animals)
        {
            var met = new List<NotebookMet>();
            if (save?.Photos == null) return met;
            string key = SavePlayerKeys.Normalise(playerKey);
            double day = secondsPerDay > 0f ? secondsPerDay : 1d;
            var first = new Dictionary<string, double>();
            var good = new HashSet<string>();

            foreach (PhotoRecordDto photo in save.Photos)
            {
                if (photo?.Subjects == null || SavePlayerKeys.Normalise(photo.PlayerKey) != key) continue;
                var here = new HashSet<string>();
                foreach (PhotoSubjectDto subject in photo.Subjects)
                {
                    if (subject == null || string.IsNullOrEmpty(subject.SubjectId) || !here.Add(subject.SubjectId)) continue;
                    NotebookAnimalDef def = Find(animals, subject.SubjectId);
                    if (def == null || def.Chapter != NotebookChapter.Seen) continue;

                    NotebookMet row = met.Find(m => m.SubjectId == subject.SubjectId);
                    if (row == null)
                    {
                        row = new NotebookMet { SubjectId = subject.SubjectId, Name = def.Name, Def = def };
                        met.Add(row);
                    }
                    row.Count++;
                    if (camera == null || subject.Score >= camera.GoodScore) good.Add(subject.SubjectId);
                    if (first.TryGetValue(subject.SubjectId, out double earliest) && earliest <= photo.GameTimeSeconds) continue;
                    first[subject.SubjectId] = photo.GameTimeSeconds;
                    double days = Math.Max(0d, photo.GameTimeSeconds) / day;
                    row.FirstDay = (int)Math.Floor(days) + 1;
                    row.FirstHour = (days - Math.Floor(days)) * 24d;
                    row.FirstPlace = camera != null ? camera.PlaceName(photo.RegionId) : "";
                }
            }
            met.RemoveAll(m => m.Def.WaitsForAGoodPicture && !good.Contains(m.SubjectId));
            SortByBook(met);
            return met;
        }

        private static NotebookAnimalDef Find(IReadOnlyList<NotebookAnimalDef> animals, string subjectId)
        {
            if (animals != null)
                for (int i = 0; i < animals.Count; i++)
                    if (animals[i] != null && animals[i].SubjectId == subjectId) return animals[i];
            return null;
        }

        private static void SortByBook(List<NotebookMet> met)
        {
            var place = new Dictionary<NotebookMet, int>();
            for (int i = 0; i < met.Count; i++) place[met[i]] = i;
            met.Sort((a, b) =>
            {
                int chapter = ChapterOf(a).CompareTo(ChapterOf(b));
                if (chapter != 0) return chapter;
                int order = (a.Def != null ? a.Def.Order : 0).CompareTo(b.Def != null ? b.Def.Order : 0);
                return order != 0 ? order : place[a].CompareTo(place[b]);
            });
        }

        private const int NoPage = int.MaxValue;
        private static int ChapterOf(NotebookMet met) => met.Def != null ? (int)met.Def.Chapter : NoPage;

        private static string ChapterHead(int chapter)
        {
            switch (chapter)
            {
                case (int)NotebookChapter.Fish: return NotebookPageStrings.ChapterFish;
                case (int)NotebookChapter.Shells: return NotebookPageStrings.ChapterShells;
                case (int)NotebookChapter.Claws: return NotebookPageStrings.ChapterClaws;
                case (int)NotebookChapter.Seen: return NotebookPageStrings.ChapterSeen;
                default: return NotebookPageStrings.ChapterOther;
            }
        }

        // ---- the spreads -------------------------------------------------------------------------------

        /// <summary>The list, then the animals in the same order. A line of the list opens its animal's page.</summary>
        public static List<NotebookPageDrawing> Draw(IReadOnlyList<NotebookMet> met, float lengthCoefficient,
                                                     int cols, int lines)
        {
            var spreads = new List<NotebookPageDrawing>();
            if (met.Count == 0)
            {
                var empty = new NotebookPageDrawing(cols, lines);
                empty.Left.Head(NotebookPageStrings.GuideHead);
                empty.Left.Words(0, 0, NotebookKit.TitleColsFor(cols), lines, NotebookPageStrings.GuideEmpty,
                                 NotebookPageInk.Pencil);
                spreads.Add(empty);
                return spreads;
            }

            bool oneLeaf = OneLeafEach(cols, lines);
            List<Slot> slots = PlaceTheList(met, cols, lines, out int listSpreads);
            for (int i = 0; i < listSpreads; i++) spreads.Add(new NotebookPageDrawing(cols, lines));

            int headed = -1;
            for (int i = 0; i < met.Count; i++)
            {
                Slot slot = slots[i];
                NotebookPen pen = spreads[slot.Leaf / 2].Leaf(slot.Leaf % 2);
                if (slot.Leaf != headed)
                {
                    pen.Head(ChapterHead(ChapterOf(met[i])));
                    headed = slot.Leaf;
                }
                DrawEntry(pen, met[i], slot, listSpreads + (oneLeaf ? i / 2 : i));
            }

            for (int i = 0; i < met.Count; i++)
            {
                if (!oneLeaf || i % 2 == 0) spreads.Add(new NotebookPageDrawing(cols, lines));
                NotebookPageDrawing page = spreads[spreads.Count - 1];
                if (oneLeaf) DrawOnOneLeaf(page.Leaf(i % 2), met[i], lengthCoefficient);
                else DrawOnTwoLeaves(page, met[i], lengthCoefficient);
            }
            return spreads;
        }

        /// <summary>A big book puts one animal on each leaf; otherwise the picture is left and the words right.</summary>
        public static bool OneLeafEach(int cols, int lines) => cols >= OneLeafCols && lines >= OneLeafLines;

        private struct Slot
        {
            public int Leaf;                 // counted through the spreads
            public int Letter, Line, Cols, Lines;
            public int PictureLetter, PictureCols, WordsLetter;   // PictureCols 0: the name alone
            public bool Under;               // the name under the picture
        }

        private static List<Slot> PlaceTheList(IReadOnlyList<NotebookMet> met, int cols, int lines, out int spreads)
        {
            int letters = NotebookKit.TitleColsFor(cols);
            bool namesOnly = lines < NamesOnlyLines || cols < NamesOnlyCols;
            bool seen = met[0].IsSeen, under = seen && cols < 26;
            int across = 1, wide = letters, tall = 1, pictureLetter = 0, pictureCols = 0, wordsLetter = 0, room = 0;
            if (!namesOnly && !seen)
            {
                across = Math.Max(1, letters / 20);
                wide = letters / across;
                tall = 3;
                room = across > 1 ? 1 : 0;                         // clear of the next column's picture
                pictureLetter = -1;
                pictureCols = 10;
                wordsLetter = 9;
            }
            else if (!namesOnly)
            {
                tall = under ? 4 : 3;
                pictureCols = under ? letters : 17;
                wordsLetter = under ? 0 : 18;
            }

            var slots = new List<Slot>();
            int onALeaf = across * (lines / tall), leaf = -1, used = 0, chapter = -1;
            for (int i = 0; i < met.Count; i++)
            {
                if (leaf < 0 || used == onALeaf || ChapterOf(met[i]) != chapter)
                {
                    leaf++;
                    used = 0;
                    chapter = ChapterOf(met[i]);
                }
                slots.Add(new Slot
                {
                    Leaf = leaf,
                    Letter = used % across * wide,
                    Line = used / across * tall,
                    Cols = wide - room,
                    Lines = tall,
                    PictureLetter = pictureLetter,
                    PictureCols = pictureCols,
                    WordsLetter = wordsLetter,
                    Under = under && !namesOnly,
                });
                used++;
            }
            spreads = leaf / 2 + 1;
            return slots;
        }

        private static void DrawEntry(NotebookPen pen, NotebookMet met, in Slot slot, int opens)
        {
            int x = NotebookPen.XOf(slot.Letter + Math.Min(0, slot.PictureLetter));
            pen.Link(x, NotebookPen.YOf(slot.Line), NotebookPen.XOf(slot.Letter + slot.Cols) - x,
                     slot.Lines * NotebookKit.Pitch, opens);
            if (slot.PictureCols == 0)
            {
                pen.Text(slot.Letter, slot.Line, met.Name, NotebookPageInk.Ink, slot.Cols);
                return;
            }

            if (met.Def != null)
            {
                RectInt drawn = met.Def.Icon.Drawn;
                int roomW = slot.PictureCols * NotebookKit.CellWidth;
                int roomH = (slot.Under ? 3 : slot.Lines) * NotebookKit.Pitch;
                pen.Picture(met.Def.Icon,
                            NotebookPen.XOf(slot.Letter + slot.PictureLetter) + FloorHalf(roomW - drawn.width),
                            NotebookPen.YOf(slot.Line) + FloorHalf(roomH - 3 - drawn.height));
            }

            int letter = slot.Letter + slot.WordsLetter, room = slot.Cols - slot.WordsLetter;
            int used = pen.Words(letter, slot.Line + (slot.Under ? 3 : 0), room, slot.Under ? 1 : 2, met.Name,
                                 NotebookPageInk.Ink);
            if (slot.Under) return;
            string format = !met.IsSeen ? NotebookPageStrings.CaughtLine
                          : met.Count == 1 ? NotebookPageStrings.OnePhotoLine : NotebookPageStrings.PhotosLine;
            pen.Text(letter, slot.Line + used, NotebookNumbers.Format(format, met.Count), NotebookPageInk.Pencil, room);
        }

        private static void DrawOnTwoLeaves(NotebookPageDrawing page, NotebookMet met, float coefficient)
        {
            int letters = NotebookKit.TitleColsFor(page.Cols);
            bool close = page.Lines < CloseLines;
            NotebookPen left = page.Left, right = page.Right;
            float metres = LengthOf(met, coefficient);

            left.Head(met.Name);
            DrawPicture(left, met, metres, 0, page.Lines);

            right.Head(met.IsSeen ? NotebookPageStrings.NeverCaught
                                  : NotebookPageStrings.Caught + " " + NotebookNumbers.Whole(met.Count));
            if (met.IsSeen)
            {
                Row(right, 0, NotebookPageStrings.Pictures, NotebookNumbers.Whole(met.Count));
                string day = NotebookNumbers.Format(NotebookPageStrings.Day, met.FirstDay);
                if (close) Row(right, 1, day, NotebookNumbers.Clock(met.FirstHour));
                else
                {
                    Row(right, 2, NotebookPageStrings.FirstOne, day);
                    right.TextRight(3, NotebookNumbers.Clock(met.FirstHour), NotebookPageInk.Ink);
                }
                right.TextRight(close ? 2 : 4, met.FirstPlace, NotebookPageInk.Ink);
            }
            else
            {
                if (met.BestKg > 0f)
                {
                    bool weightAlone = close || metres <= 0f;
                    Row(right, 0, NotebookPageStrings.Best,
                        weightAlone ? WeightFormat.Text(met.BestKg) : NotebookNumbers.Length(metres));
                    if (!weightAlone) right.TextRight(1, WeightFormat.Text(met.BestKg), NotebookPageInk.Ink);
                }
                if (met.LetGo > 0)
                    Row(right, close ? 1 : 3, NotebookPageStrings.LetGo, NotebookNumbers.Whole(met.LetGo));
            }

            if (met.Def == null) return;
            if (close) Notes(right, met.Def.ShortText, 4, 2, letters);
            else Notes(right, met.Def.LongText, 7, Math.Min(page.Lines - 7, 5), letters);
        }

        private static void DrawOnOneLeaf(NotebookPen pen, NotebookMet met, float coefficient)
        {
            const int PictureLines = 11, Facts = 12, NotesLine = 17;
            float metres = LengthOf(met, coefficient);
            pen.Head(met.Name);
            DrawPicture(pen, met, metres, 0, PictureLines);
            Row(pen, Facts, met.IsSeen ? NotebookPageStrings.Pictures : NotebookPageStrings.Caught,
                NotebookNumbers.Whole(met.Count));
            if (met.IsSeen)
            {
                Row(pen, Facts + 1, NotebookPageStrings.Never, NotebookPageStrings.NeverCaughtShort);
                Row(pen, Facts + 2, NotebookNumbers.Format(NotebookPageStrings.Day, met.FirstDay),
                    NotebookNumbers.Clock(met.FirstHour));
                pen.TextRight(Facts + 3, met.FirstPlace, NotebookPageInk.Ink);
            }
            else
            {
                if (met.BestKg > 0f)
                    Row(pen, Facts + 1, NotebookPageStrings.Best,
                        (metres > 0f ? NotebookNumbers.Length(metres) + ", " : "") + WeightFormat.Text(met.BestKg));
                if (met.LetGo > 0) Row(pen, Facts + 2, NotebookPageStrings.LetGo, NotebookNumbers.Whole(met.LetGo));
            }
            if (met.Def != null) Notes(pen, met.Def.LongText, NotesLine, 2, pen.Letters);
        }

        private static void Row(NotebookPen pen, int line, string label, string value)
        {
            pen.Text(0, line, label, NotebookPageInk.Pencil);
            pen.TextRight(line, value, NotebookPageInk.Ink, after: label.Length + 1);
        }

        private static void Notes(NotebookPen pen, string[] notes, int line, int lines, int cols)
        {
            int end = line + lines;
            for (int i = 0; notes != null && i < notes.Length && line < end; i++)
                line += pen.Words(0, line, cols, end - line, notes[i], NotebookPageInk.Pencil);
        }

        /// <summary>
        /// How long it is, metres: the cube law (<see cref="CatchSize.LengthMeters(float,float)"/>) with the
        /// animal's own number, since a clam and a cod of one weight are not one length. A catch with no page has
        /// only <paramref name="coefficient"/>, the game's one number for how a fish is held. One that is only
        /// looked at is the length of a grown animal. 0 is no length: a lobster or a crab, which the gauge on deck
        /// has measured and the record has not kept (<see cref="NotebookMeasure.ByWeight"/>).
        /// </summary>
        public static float LengthOf(NotebookMet met, float coefficient) =>
            met.IsSeen ? met.Def.GrownCm / 100f
            : met.Def != null && met.Def.Measure == NotebookMeasure.ByWeight ? 0f
            : CatchSize.LengthMeters(met.BestKg, met.Def != null && met.Def.CmAtOneKg > 0f ? met.Def.CmAtOneKg / 100f : coefficient);

        // ---- the picture and the stick -----------------------------------------------------------------

        /// <summary>The largest of the pictures that stands in the room at its own size. Nothing is ever shrunk,
        /// so a room too small for all of them gets none.</summary>
        public static bool Pick(NotebookAnimalDef def, int width, int height, out NotebookPlate plate)
        {
            plate = default;
            if (def == null || def.Plates == null) return false;
            foreach (NotebookPlate p in def.Plates)
                if (p.Drawn.width > 0 && p.Drawn.width <= width && p.Drawn.height <= height)
                {
                    plate = p;
                    return true;
                }
            return false;
        }

        private static void DrawPicture(NotebookPen pen, NotebookMet met, float metres, int line, int lines)
        {
            int under = metres > 0f ? 2 : 0;                       // the stick and the length
            const int OverTheFirstLine = 3;                        // clear paper under the heading's line
            int cell = NotebookKit.CellWidth, cols = pen.Letters, wide = cols + 3;
            int high = (lines - under) * NotebookKit.Pitch + OverTheFirstLine;
            if (!Pick(met.Def, wide * cell - 2, high, out NotebookPlate plate)) return;

            int w = plate.Drawn.width, h = plate.Drawn.height;
            int need = Math.Min(lines - under, (h + NotebookKit.Pitch) / NotebookKit.Pitch);
            int top = line + (lines - need - under) / 2;
            bool insideMargin = w <= cols * cell - 1;
            int x = insideMargin ? NotebookPen.XOf(0) + (cols * cell - 1 - w) / 2
                                 : NotebookPen.XOf(-3) + (wide * cell - w) / 2;
            int stickY = NotebookPen.YOf(top + need);
            pen.Picture(plate, x, stickY - 1 - h);
            if (metres <= 0f) return;

            int x0 = x + (int)Math.Round(w * (double)met.Def.SpanFrom), x1 = x + (int)Math.Round(w * (double)met.Def.SpanTo);
            Stick(pen, x0, x1, stickY, metres * 100f);
            string label = NotebookNumbers.Length(metres);
            string over = met.IsSeen ? NotebookPageStrings.Grown
                        : met.Def.Measure == NotebookMeasure.Shell ? NotebookPageStrings.AcrossShell : null;
            if (over != null) label = NotebookNumbers.Format(over, label);
            int at = (int)Math.Round((x1 - NotebookPen.TitleX) / (double)cell) - (label.Length + 1) / 2;
            pen.Text(Math.Max(0, Math.Min(cols - label.Length, at)), top + need + 1, label, NotebookPageInk.Ink);
        }

        private static readonly double[] StickSteps = { 0.5, 1, 2, 5, 10, 20, 50, 100, 200, 500 };
        private const int LeastPixelsAStep = 5;

        /// <summary>The measuring stick laid along the animal: it starts at the nose (or the shell's edge), the red mark stands at
        /// the far end, and the divisions are what change with the size of the best one. The picture never does.</summary>
        private static void Stick(NotebookPen pen, int x0, int x1, int y, double cm)
        {
            int px = Math.Max(1, x1 - x0);
            double step = StickSteps[StickSteps.Length - 1];
            foreach (double s in StickSteps)
                if (s * px / cm >= LeastPixelsAStep)
                {
                    step = s;
                    break;
                }
            int from = Math.Max(2, x0 - 2), to = Math.Min(pen.Width - 2, x0 + px + 5);
            pen.Fill(from, y + 2, to - from, 5, NotebookPageInk.Sand);
            pen.Fill(from, y + 7, to - from, 1, NotebookPageInk.Cloth);
            for (int k = 0; k * step <= cm * (px + 3) / px; k++)
                pen.Fill(x0 + (int)Math.Round(k * step * px / cm), y + 2, 1, k % 5 == 0 ? 4 : 2, NotebookPageInk.Ink);
            pen.Fill(x1 - 1, y - 1, 2, 10, NotebookPageInk.RedDeep);
        }

        private static int FloorHalf(int n) => (int)Math.Floor(n / 2d);
    }
}
