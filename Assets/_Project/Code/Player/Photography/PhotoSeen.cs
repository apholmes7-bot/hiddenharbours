using System;
using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>Which of the animals in the frame can be seen</b>. One behind a building stands in the frame all the same,
    /// and must not be counted, scored or kept in focus. The frame is drawn twice, with the animals and without: an
    /// animal is seen where the two differ, whatever stands before it (a wall, a tree, fog, a roof).
    ///
    /// <para>At the press the answer is waited for; while he aims it is looked up now and then and comes a frame or
    /// two later. Two animals one behind the other are seen together. With no main camera, no graphics card, or an
    /// animal that names no pictures, everything in the frame counts, as before.</para>
    /// </summary>
    public static class PhotoSeen
    {
        private const int Most = 64;
        /// <summary>At least so long between two looks while he aims, however many come into the frame.</summary>
        private const float Apart = 0.25f;
        /// <summary>One that was hidden is looked up again when it has moved so far, metres.</summary>
        private const float OutAgain = 0.5f;

        private struct Animal
        {
            public string SubjectId;
            public int Key;
            public bool Seen;
            public RectInt At;
            public Vector2 Stood;
        }

        private static readonly Renderer[] Pictures = new Renderer[Most * 4];
        private static readonly bool[] WasOff = new bool[Most * 4];
        // What is being looked up, and what the last answer was.
        private static readonly Animal[] Asked = new Animal[Most], Known = new Animal[Most];
        private static int _asked, _known;
        private static bool _waiting;
        private static float _again, _soonest;
        private static int _least;
        private static AsyncGPUReadbackRequest _request;

        /// <summary>Leaves out of <paramref name="sightings"/> what cannot be seen in <paramref name="frame"/>, and
        /// returns how many are left.</summary>
        public static int AtThePress(PhotoCameraDef def, Rect frame, WildlifeSighting[] sightings, int count)
        {
            if (!Ask(def, frame, sightings, count)) return count;
            _request.WaitForCompletion();
            Answered();
            int kept = 0;
            for (int i = 0; i < count; i++)
                if (Seen(sightings[i], true)) sightings[kept++] = sightings[i];
            return kept;
        }

        /// <summary>The same for the view he aims with, from the last answer. One just come into the frame is not yet
        /// in focus until it is known to be seen; one at the edge or under the water stays as it was.</summary>
        public static int WhileAiming(PhotoCameraDef def, Rect frame, WildlifeSighting[] sightings, int count, float now)
        {
            if (_waiting && _request.done) Answered();
            bool strange = false;
            for (int i = 0; i < count && !strange; i++) strange = Judged(def, frame, sightings[i]) && Strange(sightings[i]);
            // Nothing can tell: all of it counts.
            if (!_waiting && ((strange && now >= _soonest) || now >= _again || now < _again - def.LookAgainSeconds))
            {
                _again = now + def.LookAgainSeconds;
                _soonest = now + Mathf.Min(Apart, def.LookAgainSeconds);
                if (!Ask(def, frame, sightings, count)) { _known = 0; return count; }
            }
            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                WildlifeSighting s = sightings[i];
                if (!Judged(def, frame, s) || Seen(s, PhotoFocus.Knows(s.SubjectId, s.Key))) sightings[kept++] = s;
            }
            return kept;
        }

        /// <summary>Not looked up yet, or hidden when it was and since then moved: it may have come out.</summary>
        private static bool Strange(in WildlifeSighting s)
        {
            int at = Index(s);
            return at < 0 || (!Known[at].Seen && (Known[at].Stood - s.WorldPosition).sqrMagnitude > OutAgain * OutAgain);
        }

        private static bool Judged(PhotoCameraDef def, Rect frame, in WildlifeSighting s)
            => s.Visible && frame.Contains(s.WorldPosition) && def.Knows(s.SubjectId);

        private static bool Seen(in WildlifeSighting s, bool unknown)
        {
            int at = Index(s);
            return at < 0 ? unknown : Known[at].Seen;
        }

        private static int Index(in WildlifeSighting s)
        {
            for (int i = 0; i < _known; i++)
                if (Known[i].Key == s.Key && string.Equals(Known[i].SubjectId, s.SubjectId, StringComparison.Ordinal)) return i;
            return -1;
        }

        /// <summary>Draw the frame with the animals and without, and send for the two. False: nothing to be asked.</summary>
        private static bool Ask(PhotoCameraDef def, Rect frame, WildlifeSighting[] sightings, int count)
        {
            if (def == null || def.LeastSeenPixels < 1 || sightings == null || !SystemInfo.supportsAsyncGPUReadback) return false;
            const float Px = FigurePixelGrid.ArtPixelsPerMetre;
            int w = Mathf.Max(1, Mathf.RoundToInt(frame.width * Px)), h = Mathf.Max(1, Mathf.RoundToInt(frame.height * Px));
            _asked = 0;
            int pictures = 0;
            bool any = false;
            for (int i = 0; i < count && _asked < Most; i++)
            {
                WildlifeSighting s = sightings[i];
                if (!Judged(def, frame, s)) continue;
                int from = pictures;
                pictures = WildlifePresences.CopyPictures(s.SubjectId, s.Key, Pictures, pictures);
                var a = new Animal { SubjectId = s.SubjectId, Key = s.Key, Stood = s.WorldPosition, Seen = pictures == from };
                Bounds all = default;
                for (int p = from; p < pictures; p++)
                    if (p == from) all = Pictures[p].bounds; else all.Encapsulate(Pictures[p].bounds);
                int left = Mathf.Clamp(Mathf.FloorToInt((all.min.x - frame.xMin) * Px), 0, w), low = Mathf.Clamp(Mathf.FloorToInt((all.min.y - frame.yMin) * Px), 0, h);
                a.At = new RectInt(left, low, Mathf.Clamp(Mathf.CeilToInt((all.max.x - frame.xMin) * Px), left, w) - left,
                                   Mathf.Clamp(Mathf.CeilToInt((all.max.y - frame.yMin) * Px), low, h) - low);
                any |= !a.Seen;
                Asked[_asked++] = a;
            }
            if (!any) return false;

            RenderTexture with = null, without = null, both = null;
            try
            {
                with = PhotoThumbnailCapture.Draw(def, frame, false);
                if (with == null) return false;
                for (int p = 0; p < pictures; p++)
                {
                    WasOff[p] = Pictures[p].forceRenderingOff;
                    Pictures[p].forceRenderingOff = true;
                }
                try { without = PhotoThumbnailCapture.Draw(def, frame, false); }
                finally { for (int p = pictures - 1; p >= 0; p--) Pictures[p].forceRenderingOff = WasOff[p]; }
                if (without == null) return false;
                both = RenderTexture.GetTemporary(w, h * 2, 0, with.graphicsFormat);
                Graphics.CopyTexture(with, 0, 0, 0, 0, w, h, both, 0, 0, 0, 0);
                Graphics.CopyTexture(without, 0, 0, 0, 0, w, h, both, 0, 0, 0, h);
                _least = def.LeastSeenPixels;
                _waiting = true;
                _request = AsyncGPUReadback.Request(both, 0, TextureFormat.RGBA32);
                return true;
            }
            finally
            {
                Array.Clear(Pictures, 0, pictures);
                if (with != null) RenderTexture.ReleaseTemporary(with);
                if (without != null) RenderTexture.ReleaseTemporary(without);
                if (both != null) RenderTexture.ReleaseTemporary(both);
            }
        }

        private static void Answered()
        {
            _waiting = false;
            AsyncGPUReadbackRequest read = _request;
            var px = read.hasError ? default : read.GetData<Color32>();
            int w = read.width, half = w * (read.height / 2);
            for (int i = 0; i < _asked; i++)
            {
                Animal a = Asked[i];
                if (!a.Seen) a.Seen = read.hasError || Differ(px, a.At, w, half) >= _least;
                Known[i] = a;
            }
            _known = _asked;
        }

        private static int Differ(Unity.Collections.NativeArray<Color32> px, RectInt at, int w, int half)
        {
            int n = 0;
            for (int y = at.yMin; y < at.yMax && n < _least; y++)
                for (int x = at.xMin; x < at.xMax && n < _least; x++)
                {
                    Color32 a = px[y * w + x], b = px[half + y * w + x];
                    // One step of a channel is the grain of the light, not an animal.
                    if (Math.Abs(a.r - b.r) > 1 || Math.Abs(a.g - b.g) > 1 || Math.Abs(a.b - b.b) > 1) n++;
                }
            return n;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlay()
        {
            _asked = _known = 0;
            _waiting = false;
            _again = _soonest = 0f;
        }
    }
}