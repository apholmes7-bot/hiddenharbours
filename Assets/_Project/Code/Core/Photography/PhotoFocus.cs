using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>What the camera has in focus</b>: which animals, how sharply each is held, and how soft the rest has
    /// become. The camera (Player) steps it every frame it is up; the renderer (Art) reads it. Presentation only:
    /// nothing here is saved, and nothing in the simulation or the score reads it. No allocation after start.
    /// FLAG lead-architect: new Core contract (the camera-to-renderer seam, beside PhotoViewfinder).
    /// </summary>
    public static class PhotoFocus
    {
        public const int MaxAnimals = 32;
        public const int MaxPictures = 64;

        private struct Held
        {
            public string SubjectId;
            public int Key;
            public float Until;
            public float Sharp;
            /// <summary>In the frame, or only just out of it: it keeps the rest soft.</summary>
            public bool Counts;
            /// <summary>Near the edge, so that part of its body may show, or going under: sharp too, but it keeps nothing soft.</summary>
            public bool Near;
        }

        private static readonly Held[] Animals = new Held[MaxAnimals];
        private static int _animals;

        /// <summary>The settings in force; null while the camera is down.</summary>
        public static PhotoSoftBackgroundDef Def { get; private set; }

        /// <summary>How soft everything else is, 0 (as it is) to 1.</summary>
        public static float Amount { get; private set; }

        /// <summary>Colour and light the background keeps, and the light of the animal, for what is in focus now.</summary>
        public static Vector3 Calm => Def == null ? Vector3.one : Vector3.Lerp(Def.Calm, Def.CalmForDark, _dark);
        private static float _dark;

        /// <summary>The patch of world inside the brackets.</summary>
        public static Rect Frame { get; private set; }

        /// <summary>How many animals are held in focus.</summary>
        public static int AnimalCount => _animals;

        /// <summary>The pictures of the animals in focus, and how sharply each is held (0..1).</summary>
        public static readonly Renderer[] Pictures = new Renderer[MaxPictures];
        public static readonly float[] Sharpness = new float[MaxPictures];
        public static int PictureCount { get; private set; }

        /// <summary>The hidden camera that draws the kept picture, while it draws it; else null.</summary>
        public static Camera Print;

        /// <summary>True when there is something to draw.</summary>
        public static bool IsLive => Def != null && Def.IsOn && Amount > 0f;

        /// <summary>The camera is down: nothing is soft and nothing is held.</summary>
        public static void Clear()
        {
            Def = null;
            Amount = 0f;
            _animals = 0;
            for (int i = 0; i < PictureCount; i++) Pictures[i] = null;
            PictureCount = 0;
        }

        /// <summary>The wider patch the camera must read, so an animal just over the edge is still known.</summary>
        public static Rect ReadFrame(PhotoSoftBackgroundDef def, Rect frame)
        {
            return Wider(frame, def != null ? Mathf.Max(def.KeepMarginMetres, def.EdgeMetres) : 0f);
        }

        static Rect Wider(Rect frame, float m)
        {
            return new Rect(frame.x - m, frame.y - m, frame.width + 2f * m, frame.height + 2f * m);
        }

        /// <summary>
        /// One frame with the camera up at <paramref name="standingAt"/> over <paramref name="frame"/>, with the
        /// animals of <see cref="ReadFrame"/> in <paramref name="seen"/>. An animal comes into focus inside the
        /// frame and the distance, and leaves it a margin farther out and a moment later, so one that walks
        /// along the edge does not flicker. While anything is in focus, an animal cut by the edge of the frame,
        /// or going under, is sharp as well.
        /// </summary>
        public static void Step(PhotoCameraDef camera, PhotoSoftBackgroundDef def, Vector2 standingAt, Rect frame,
                                WildlifeSighting[] seen, int count, float now, float dt)
        {
            if (camera == null || def == null || !def.IsOn) { Clear(); return; }
            Def = def;
            Frame = frame;

            Rect keep = Wider(frame, def.KeepMarginMetres), edge = ReadFrame(def, frame);
            for (int i = 0; i < _animals; i++) Animals[i].Near = false;
            int n = seen != null ? Mathf.Min(count, seen.Length) : 0;
            for (int i = 0; i < n; i++)
            {
                WildlifeSighting s = seen[i];
                if (!camera.Knows(s.SubjectId)) continue;
                int at = IndexOf(s.SubjectId, s.Key);
                float reach = def.FocusWithinMetres + (at >= 0 ? def.KeepMarginMetres : 0f);
                if (!edge.Contains(s.WorldPosition) || (s.WorldPosition - standingAt).sqrMagnitude > reach * reach) continue;
                bool inside = s.Visible && frame.Contains(s.WorldPosition);
                if (at < 0 && !inside && Amount <= 0f) continue;
                if (at < 0)
                {
                    if (_animals == MaxAnimals) continue;
                    at = _animals++;
                    // As soft as the rest is now, so nothing jumps: the first is sharp from the start.
                    Animals[at] = new Held { SubjectId = s.SubjectId, Key = s.Key, Sharp = 1f - Amount, Until = float.NegativeInfinity };
                }
                Animals[at].Near = true;
                if (inside || (s.Visible && Animals[at].Counts && keep.Contains(s.WorldPosition))) Animals[at].Until = now + def.KeepSeconds;
            }

            bool any = false, dark = true;
            for (int i = 0; i < _animals; i++)
            {
                Animals[i].Counts = now <= Animals[i].Until;
                any |= Animals[i].Counts;
                if (Animals[i].Counts) dark &= def.IsDark(Animals[i].SubjectId);
            }
            if (any) _dark = Amount > 0f ? Mathf.MoveTowards(_dark, dark ? 1f : 0f, Share(dt, def.ComeSeconds)) : dark ? 1f : 0f;

            Amount = Mathf.MoveTowards(Amount, any ? 1f : 0f, Share(dt, any ? def.ComeSeconds : def.GoSeconds));
            for (int i = _animals - 1; i >= 0; i--)
            {
                // With nothing else in focus the last keeps its edge while the rest comes back.
                if (Animals[i].Counts || Animals[i].Near) Animals[i].Sharp = Mathf.MoveTowards(Animals[i].Sharp, 1f, Share(dt, def.ComeSeconds));
                else if (any) Animals[i].Sharp = Mathf.MoveTowards(Animals[i].Sharp, 0f, Share(dt, def.GoSeconds));
                if (!Animals[i].Counts && (Amount <= 0f || (!Animals[i].Near && Animals[i].Sharp <= 0f))) Animals[i] = Animals[--_animals];
            }

            CopyPictures();
        }

        /// <summary>Is the rest wholly soft and every animal held here wholly sharp?</summary>
        public static bool IsWhole
        {
            get
            {
                for (int i = 0; i < _animals; i++)
                    if ((Animals[i].Counts || Animals[i].Near) && Animals[i].Sharp < 1f) return false;
                return Amount >= 1f;
            }
        }

        /// <summary>A photograph taken before the background has gone soft: until <see cref="EndPrint"/> all of
        /// <paramref name="seen"/> (the animals of <see cref="ReadFrame"/>) that are near enough are in focus and the
        /// rest is wholly soft, for the print alone. As in the view, one cut by the edge of the frame or going under is
        /// sharp as well, but keeps nothing soft. False when there is nothing to soften. With <paramref name="apart"/> each animal has a sharpness of
        /// its own, <see cref="PrintSharp"/>, the foremost the highest, so that one that turns out to be hidden can be
        /// told from the others in the print; <see cref="CopyPrinted"/> says which is which.</summary>
        public static bool BeginPrint(PhotoCameraDef camera, PhotoSoftBackgroundDef def, Vector2 standingAt, Rect frame, WildlifeSighting[] seen, int count, bool apart = false)
        {
            if (camera == null || def == null || !def.IsOn || seen == null || _printing) return false;
            int had = PictureCount, to = 0;
            _printed = 0;
            bool any = false, dark = true;
            Rect edge = ReadFrame(def, frame);
            for (int i = 0; i < Mathf.Min(count, seen.Length); i++)
            {
                WildlifeSighting s = seen[i];
                if (!camera.Knows(s.SubjectId) || !edge.Contains(s.WorldPosition) ||
                    (s.WorldPosition - standingAt).sqrMagnitude > def.FocusWithinMetres * def.FocusWithinMetres) continue;
                if (s.Visible && frame.Contains(s.WorldPosition))
                {
                    any = true;
                    dark &= def.IsDark(s.SubjectId);
                }
                int from = to;
                to = WildlifePresences.CopyPictures(s.SubjectId, s.Key, Pictures, to);
                if (_printed == Printed.Length) continue;
                var p = new PrintedAnimal { Animal = s, From = from, To = to, Order = long.MinValue };
                for (int k = from; k < to; k++)
                    if (Pictures[k] != null && Pictures[k].enabled)
                        p.Order = System.Math.Max(p.Order, ((long)SortingLayer.GetLayerValueFromID(Pictures[k].sortingLayerID) << 32) + Pictures[k].sortingOrder);
                int at = _printed++;
                for (; at > 0 && Printed[at - 1].Order < p.Order; at--) Printed[at] = Printed[at - 1];
                Printed[at] = p;
            }
            if (!any) return false;
            for (int i = 0; i < to; i++) Sharpness[i] = 1f;
            if (apart)
                for (int i = 0; i < _printed; i++)
                    for (int k = Printed[i].From; k < Printed[i].To; k++) Sharpness[k] = PrintSharp(i) / 255f;
            for (int i = to; i < had; i++) Pictures[i] = null;
            PictureCount = to;
            _wasDef = Def;
            _wasAmount = Amount;
            _wasDark = _dark;
            Def = def;
            Amount = 1f;
            _dark = dark ? 1f : 0f;
            return _printing = true;
        }

        /// <summary>The view is as it was before <see cref="BeginPrint"/>.</summary>
        public static void EndPrint()
        {
            if (!_printing) return;
            _printing = false;
            Def = _wasDef;
            Amount = _wasAmount;
            _dark = _wasDark;
            CopyPictures();
        }

        /// <summary>The alpha, of 255, of the animal at <paramref name="place"/> of <see cref="CopyPrinted"/>.</summary>
        public static int PrintSharp(int place) => 255 - place;

        /// <summary>The animals of the print now begun, the foremost first.</summary>
        public static WildlifeSighting[] CopyPrinted()
        {
            var all = new WildlifeSighting[_printing ? _printed : 0];
            for (int i = 0; i < all.Length; i++) all[i] = Printed[i].Animal;
            return all;
        }

        private struct PrintedAnimal
        {
            public WildlifeSighting Animal;
            public int From, To;
            public long Order;
        }

        private static readonly PrintedAnimal[] Printed = new PrintedAnimal[MaxPictures];
        private static int _printed;
        private static bool _printing;
        private static PhotoSoftBackgroundDef _wasDef;
        private static float _wasAmount, _wasDark;

        private static void CopyPictures()
        {
            int had = PictureCount;
            PictureCount = 0;
            for (int i = 0; i < _animals; i++)
            {
                int to = WildlifePresences.CopyPictures(Animals[i].SubjectId, Animals[i].Key, Pictures, PictureCount);
                for (int p = PictureCount; p < to; p++) Sharpness[p] = Animals[i].Sharp;
                PictureCount = to;
            }
            for (int i = PictureCount; i < had; i++) Pictures[i] = null;
        }

        /// <summary>Is this animal held in focus now?</summary>
        public static bool Holds(string subjectId, int key)
        {
            int at = IndexOf(subjectId, key);
            return at >= 0 && Animals[at].Counts;
        }

        /// <summary>Is this animal known here, in focus or going out of it?</summary>
        public static bool Knows(string subjectId, int key) => IndexOf(subjectId, key) >= 0;

        static float Share(float dt, float seconds) => seconds > 0f ? Mathf.Max(0f, dt) / seconds : 1f;

        static int IndexOf(string subjectId, int key)
        {
            for (int i = 0; i < _animals; i++)
                if (Animals[i].Key == key && string.Equals(Animals[i].SubjectId, subjectId, System.StringComparison.Ordinal))
                    return i;
            return -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlay()
        {
            Clear();
            Print = null;
            _printing = false;
        }
    }
}