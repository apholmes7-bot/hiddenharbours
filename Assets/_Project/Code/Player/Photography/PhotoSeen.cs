using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>Which of the animals in the frame can be seen</b>. One behind a building stands in the frame all the same,
    /// and must not be counted, scored or kept in focus.
    ///
    /// <para>What could stand before an animal is gathered when the camera is raised, a little in each frame. An
    /// animal with nothing drawn over it is seen, and that is all it costs. For the others only they and what lies
    /// over them are drawn, small, once with the animals and once without: an animal is seen where the two differ.
    /// While he aims the answer comes a frame or two later; at the press it is waited for.</para>
    ///
    /// <para>Two animals one behind the other are seen together. Fog and darkness hide nothing, nor do boats and
    /// people that are drawn by a pass of their own. Without a graphics card everything in the frame counts.</para>
    /// </summary>
    public static class PhotoSeen
    {
        private const int Most = 64, MostDrawn = 256;
        /// <summary>At least so long between two looks while he aims, however many come into the frame.</summary>
        private const float Apart = 0.25f;
        /// <summary>One that was hidden is looked up again when it has moved so far, metres.</summary>
        private const float OutAgain = 0.5f;
        /// <summary>What the gathering may take of one frame, milliseconds.</summary>
        private const double GatherMs = 0.4;
        /// <summary>The gathering is done again when he has gone so far, metres, or after so long, seconds.</summary>
        private const float GatherAfterMetres = 8f, GatherAfterSeconds = 30f;

        private struct Animal
        {
            public string SubjectId;
            public int Key;
            public bool Seen, Covered;
            public Rect Body;
            public Vector2 Stood;
            public long Order;
        }

        private struct Drawn
        {
            public Renderer Picture;
            public long Order;
            public bool IsAnimal;
            public int Pass;
        }

        private struct Thing
        {
            public Renderer Picture;
            public SortingGroup Group;
        }

        private static readonly Renderer[] Pictures = new Renderer[Most * 4];
        // What is being looked up, and what the last answer was.
        private static readonly Animal[] Asked = new Animal[Most], Known = new Animal[Most];
        private static readonly Drawn[] List = new Drawn[MostDrawn];
        private static readonly List<Thing> Near = new List<Thing>(1024);
        private static readonly Dictionary<Shader, int> Passes = new Dictionary<Shader, int>();
        private static readonly ShaderTagId LightMode = new ShaderTagId("LightMode"), Flat = new ShaderTagId("Universal2D"),
            Plain = new ShaderTagId("SRPDefaultUnlit"), Forward = new ShaderTagId("UniversalForward");
        private static readonly Stopwatch Clock = new Stopwatch();
        private static CommandBuffer _commands;
        private static Renderer[] _all;
        private static int _next;
        private static Vector2 _gatheredAt;
        private static float _gatheredWhen = float.NegativeInfinity;
        private static int _asked, _known;
        private static bool _waiting;
        private static float _again, _soonest;
        private static int _least;
        private static Rect _frame;
        private static AsyncGPUReadbackRequest _request;

        private static bool Can(PhotoCameraDef def) => def != null && def.LeastSeenPixels > 0 && Application.isPlaying
            && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && SystemInfo.supportsAsyncGPUReadback;

        /// <summary>Leaves out of <paramref name="sightings"/> what cannot be seen in <paramref name="frame"/> from
        /// <paramref name="standingAt"/>, and returns how many are left.</summary>
        public static int AtThePress(PhotoCameraDef def, Vector2 standingAt, Rect frame, WildlifeSighting[] sightings, int count)
        {
            if (count == 0 || sightings == null || !Can(def)) return count;
            Gather(def, standingAt, Time.unscaledTime, true);
            if (Ask(def, frame, sightings, count))
            {
                _request.WaitForCompletion();
                Answered();
            }
            int kept = 0;
            for (int i = 0; i < count; i++)
                if (Seen(sightings[i], true)) sightings[kept++] = sightings[i];
            return kept;
        }

        /// <summary>The same for the view he aims with, from the last answer. One just come into the frame is not yet
        /// in focus until it is known to be seen; one at the edge or under the water stays as it was.</summary>
        public static int WhileAiming(PhotoCameraDef def, Vector2 standingAt, Rect frame, WildlifeSighting[] sightings, int count, float now)
        {
            if (sightings == null || !Can(def)) return count;
            if (_waiting && _request.done) Answered();
            if (Gather(def, standingAt, now, false) && !_waiting && count > 0)
            {
                bool strange = false;
                for (int i = 0; i < count && !strange; i++) strange = Judged(def, frame, sightings[i]) && Strange(sightings[i]);
                if ((strange && now >= _soonest) || now >= _again || now < _again - def.LookAgainSeconds)
                {
                    _again = now + def.LookAgainSeconds;
                    _soonest = now + Mathf.Min(Apart, def.LookAgainSeconds);
                    Ask(def, frame, sightings, count);
                }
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

        /// <summary>The things near him that can stand before an animal. True when they are gathered.</summary>
        private static bool Gather(PhotoCameraDef def, Vector2 standingAt, float now, bool atOnce)
        {
            if (_all == null)
            {
                bool fresh = (standingAt - _gatheredAt).sqrMagnitude < GatherAfterMetres * GatherAfterMetres
                             && now >= _gatheredWhen && now < _gatheredWhen + GatherAfterSeconds;
                if (fresh) return true;
                _all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                _next = 0;
                _gatheredAt = standingAt;
                Near.Clear();
                if (!atOnce) return false;   // finding them is this frame's share
            }
            float reach = def.MaxReachMetres + def.FrameWidthMetres + GatherAfterMetres;
            var about = new Rect(_gatheredAt.x - reach, _gatheredAt.y - reach, reach * 2f, reach * 2f);
            Clock.Restart();
            for (; _next < _all.Length; _next++)
            {
                if (!atOnce && (_next & 15) == 15 && Clock.Elapsed.TotalMilliseconds > GatherMs) return false;
                Renderer r = _all[_next];
                if (r == null || r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds;
                if (!about.Overlaps(Flatten(b)) || r.sharedMaterial == null || PassOf(r.sharedMaterial.shader) < 0) continue;
                Near.Add(new Thing { Picture = r, Group = r.GetComponentInParent<SortingGroup>() });
            }
            _all = null;
            _gatheredWhen = now;
            return true;
        }

        private static Rect Flatten(Bounds b) => new Rect(b.min.x, b.min.y, b.size.x, b.size.y);

        /// <summary>The pass that draws this shader's colour in a 2D view, or -1.</summary>
        private static int PassOf(Shader shader)
        {
            if (Passes.TryGetValue(shader, out int pass)) return pass;
            pass = -1;
            int best = int.MaxValue;
            for (int i = 0; i < shader.passCount; i++)
            {
                ShaderTagId tag = shader.FindPassTagValue(i, LightMode);
                int rank = tag == Flat ? 0 : tag == Plain || tag == ShaderTagId.none ? 1 : tag == Forward ? 2 : int.MaxValue;
                if (rank < best) { best = rank; pass = i; }
            }
            Passes[shader] = pass;
            return pass;
        }

        private static long OrderOf(int layer, int order) => ((long)SortingLayer.GetLayerValueFromID(layer) << 32) + order;

        /// <summary>Settle what can be told at once, and send for a drawing of the rest. False: all is known now.</summary>
        private static bool Ask(PhotoCameraDef def, Rect frame, WildlifeSighting[] sightings, int count)
        {
            _asked = 0;
            int drawn = 0;
            Rect all = default;
            for (int i = 0; i < count && _asked < Most; i++)
            {
                WildlifeSighting s = sightings[i];
                if (!Judged(def, frame, s)) continue;
                int n = WildlifePresences.CopyPictures(s.SubjectId, s.Key, Pictures, 0);
                var a = new Animal { SubjectId = s.SubjectId, Key = s.Key, Stood = s.WorldPosition, Order = long.MinValue, Seen = n == 0 };
                for (int p = 0; p < n; p++)
                {
                    Rect body = Flatten(Pictures[p].bounds);
                    long order = OrderOf(Pictures[p].sortingLayerID, Pictures[p].sortingOrder);
                    a.Body = p == 0 ? body : Union(a.Body, body);
                    a.Order = Math.Max(a.Order, order);
                    if (drawn < MostDrawn) List[drawn++] = new Drawn { Picture = Pictures[p], Order = order, IsAnimal = true, Pass = PassOf(Pictures[p].sharedMaterial.shader) };
                }
                Array.Clear(Pictures, 0, n);
                if (n > 0) all = all.width > 0f ? Union(all, a.Body) : a.Body;
                Asked[_asked++] = a;
            }

            // What lies over any of them. The veils over the whole view (WorldTint and above) hide nothing.
            int animals = drawn;
            for (int k = 0; k < Near.Count && animals > 0; k++)
            {
                Renderer r = Near[k].Picture;
                if (r == null || !r.enabled || r.sharedMaterial == null) continue;
                SortingGroup group = Near[k].Group;
                bool grouped = group != null && group.isActiveAndEnabled;
                int order = grouped ? group.sortingOrder : r.sortingOrder;
                if (order >= SortingBands.WorldTint) continue;
                Rect at = Flatten(r.bounds);
                if (!at.Overlaps(all) || !r.gameObject.activeInHierarchy) continue;
                long whole = OrderOf(grouped ? group.sortingLayerID : r.sortingLayerID, order);
                bool over = false;
                for (int i = 0; i < _asked; i++) over |= whole > Asked[i].Order && at.Overlaps(Asked[i].Body);
                if (!over || IsAnimal(r, animals)) continue;
                if (drawn == MostDrawn) break;
                for (int i = 0; i < _asked; i++) Asked[i].Covered |= whole > Asked[i].Order && at.Overlaps(Asked[i].Body);
                List[drawn++] = new Drawn { Picture = r, Order = whole, Pass = PassOf(r.sharedMaterial.shader) };
            }
            bool any = false;
            for (int i = 0; i < _asked; i++)
            {
                Asked[i].Seen |= !Asked[i].Covered;
                any |= !Asked[i].Seen;
            }
            if (any) Draw(def, frame, drawn);
            else Keep();
            Array.Clear(List, 0, drawn);
            return any;
        }

        private static bool IsAnimal(Renderer r, int animals)
        {
            for (int i = 0; i < animals; i++) if (ReferenceEquals(List[i].Picture, r)) return true;
            return false;
        }

        private static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
                                                                     Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        private static void Draw(PhotoCameraDef def, Rect frame, int drawn)
        {
            const float Px = FigurePixelGrid.ArtPixelsPerMetre;
            int w = Mathf.Max(1, Mathf.RoundToInt(frame.width * Px)), h = Mathf.Max(1, Mathf.RoundToInt(frame.height * Px));
            // Back to front, as the view draws them.
            for (int i = 1; i < drawn; i++)
            {
                Drawn d = List[i];
                int j = i - 1;
                for (; j >= 0 && List[j].Order > d.Order; j--) List[j + 1] = List[j];
                List[j + 1] = d;
            }
            RenderTexture one = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture both = RenderTexture.GetTemporary(w, h * 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            _commands ??= new CommandBuffer { name = "HH Photo Seen" };
            _commands.Clear();
            // From two hundred metres before the picture, straight at it.
            Matrix4x4 view = Matrix4x4.identity;
            view.SetRow(0, new Vector4(1f, 0f, 0f, -frame.center.x));
            view.SetRow(1, new Vector4(0f, 1f, 0f, -frame.center.y));
            view.SetRow(2, new Vector4(0f, 0f, -1f, -200f));
            Matrix4x4 project = Matrix4x4.Ortho(-frame.width * 0.5f, frame.width * 0.5f, -frame.height * 0.5f, frame.height * 0.5f, 0.01f, 400f);
            for (int half = 0; half < 2; half++)
            {
                _commands.SetRenderTarget(one);
                _commands.ClearRenderTarget(true, true, Color.magenta);
                _commands.SetViewProjectionMatrices(view, project);
                for (int i = 0; i < drawn; i++)
                {
                    if (half == 1 && List[i].IsAnimal) continue;
                    if (List[i].Pass >= 0) _commands.DrawRenderer(List[i].Picture, List[i].Picture.sharedMaterial, 0, List[i].Pass);
                }
                _commands.CopyTexture(one, 0, 0, 0, 0, w, h, both, 0, 0, 0, half * h);
            }
            Graphics.ExecuteCommandBuffer(_commands);
            _least = def.LeastSeenPixels;
            _frame = frame;
            _waiting = true;
            _request = AsyncGPUReadback.Request(both, 0, TextureFormat.RGBA32);
            RenderTexture.ReleaseTemporary(one);
            RenderTexture.ReleaseTemporary(both);
        }

        private static void Answered()
        {
            _waiting = false;
            AsyncGPUReadbackRequest read = _request;
            var px = read.hasError ? default : read.GetData<Color32>();
            for (int i = 0; i < _asked; i++)
                if (!Asked[i].Seen) Asked[i].Seen = read.hasError || Differs(px, Asked[i].Body, read.width, read.height / 2);
            Keep();
        }

        private static void Keep()
        {
            Array.Copy(Asked, Known, _asked);
            _known = _asked;
        }

        private static bool Differs(Unity.Collections.NativeArray<Color32> px, Rect body, int w, int h)
        {
            const float Px = FigurePixelGrid.ArtPixelsPerMetre;
            int left = Mathf.Max(0, Mathf.FloorToInt((body.xMin - _frame.xMin) * Px)), right = Mathf.Min(w, Mathf.CeilToInt((body.xMax - _frame.xMin) * Px));
            int low = Mathf.Max(0, Mathf.FloorToInt((body.yMin - _frame.yMin) * Px)), high = Mathf.Min(h, Mathf.CeilToInt((body.yMax - _frame.yMin) * Px));
            int n = 0;
            for (int y = low; y < high; y++)
                for (int x = left; x < right; x++)
                {
                    Color32 a = px[y * w + x], b = px[(h + y) * w + x];
                    // A trace through the edge of a leaf is not an animal.
                    if (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) > 12 && ++n >= _least) return true;
                }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlay()
        {
            _asked = _known = 0;
            _waiting = false;
            _again = _soonest = 0f;
            _all = null;
            _gatheredWhen = float.NegativeInfinity;
            Near.Clear();
        }
    }
}