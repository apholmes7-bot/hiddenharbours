using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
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
    /// While he aims the answer comes a frame or two later. At the press it is mostly there already; when it is not,
    /// the photograph is taken at once and the look finished over the next frames, before it is named (Settle).</para>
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
        /// <summary>How many pictures are looked over in a frame while the things about him are gathered; one that is
        /// near counts for <see cref="NearCounts"/> of those that only have to be passed by.</summary>
        private const int GatherInAFrame = 768, NearCounts = 4;
        /// <summary>The share is so many times larger while a photograph waits for its name.</summary>
        private const int Hurry = 4;
        /// <summary>An answer that has not come after so long is not waited for: they count as seen.</summary>
        private const float LongestWait = 1f;
        /// <summary>How many of the things gathered are read again in a frame.</summary>
        private const int ReadAgain = 48;
        /// <summary>The gathering is done again when he has gone so far, metres, or after so long, seconds.</summary>
        private const float GatherAfterMetres = 8f, GatherAfterSeconds = 30f;

        private struct Animal
        {
            public string SubjectId;
            public int Key;
            public bool Seen, Covered, Hidden;
            // How many of its pictures can still be drawn.
            public int Still;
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
            // Which animal it is of, where it was when that was looked up, and how far it is to be put back.
            public int Of;
            public Vector2 Was, Back;
        }

        private struct Thing
        {
            public Renderer Picture;
            public SortingGroup Group;
            // As they were when last read; a few are read again in every frame.
            public Rect At;
            public long Order;
            public bool Stands;
        }

        private static readonly Renderer[] Pictures = new Renderer[Most * 4];
        // What is being looked up, and what the last answer was.
        private static readonly Animal[] Asked = new Animal[Most], Known = new Animal[Most];
        private static readonly Drawn[] List = new Drawn[MostDrawn];
        private static readonly List<Thing> Near = new List<Thing>(1024);
        private static readonly Dictionary<Shader, int> Passes = new Dictionary<Shader, int>();
        private static readonly ShaderTagId LightMode = new ShaderTagId("LightMode"), Flat = new ShaderTagId("Universal2D"),
            Plain = new ShaderTagId("SRPDefaultUnlit"), Forward = new ShaderTagId("UniversalForward");
        private static CommandBuffer _commands;
        // The scenes' roots still to be walked, and the pictures under the last one walked.
        private static readonly List<GameObject> Roots = new List<GameObject>(256), SomeRoots = new List<GameObject>(256);
        private static readonly List<Renderer> Under = new List<Renderer>(2048);
        private static bool _gathering;
        private static int _root, _next, _read;
        private static Vector2 _gatheredAt;
        private static float _gatheredWhen = float.NegativeInfinity;
        private static int _asked, _known;
        private static bool _waiting;
        private static float _again, _soonest, _askedWhen, _knownWhen = float.NegativeInfinity;
        private static int _least;
        private static Rect _frame;
        // One small target to draw in and one that holds both drawings, kept for the next look.
        private static RenderTexture _one, _both;
        // A drawing not yet handed to the card, and answers on their way that nobody waits for any more.
        private static bool _toDraw, _hooked;
        // A photograph is waiting to be named, and whether what it holds has been sent for.
        private static bool _settling, _sent;
        // What was in the frame at that press, in Asked and List, and how many pictures it is.
        private static bool _taken;
        private static int _drawn;
        private static int _stale;
        private static readonly Action<AsyncGPUReadbackRequest> Answer = OnAnswer;

        private static bool Can(PhotoCameraDef def) => def != null && def.LeastSeenPixels > 0 && Application.isPlaying
            && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && SystemInfo.supportsAsyncGPUReadback;

        /// <summary>What is slow the first time is done here, while the game loads, and not in the frame he first
        /// lifts the camera in. Nothing of it is kept but the two targets.</summary>
        public static void Ready(PhotoCameraDef def)
        {
            if (!Can(def)) return;
            Rect frame = PhotoScoring.FrameAt(def, Vector2.zero);
            Gather(def, Vector2.zero, 0f, true);
            WildlifePresences.CopyPictures(string.Empty, 0, Pictures, 0);
            int one = Mathf.Min(1, Near.Count);
            if (one > 0) List[0] = new Drawn { Picture = Near[0].Picture, Order = Near[0].Order, Pass = PassOf(Near[0].Picture.sharedMaterial.shader) };
            Draw(def, frame, one);
            _commands.Clear();
            Array.Clear(List, 0, one);
            Near.Clear();
            _waiting = _toDraw = false;
            _gatheredWhen = float.NegativeInfinity;
        }

        /// <summary>Leaves out of <paramref name="sightings"/> what cannot be seen in <paramref name="frame"/> from
        /// <paramref name="standingAt"/>, and returns how many are left.</summary>
        public static int AtThePress(PhotoCameraDef def, Vector2 standingAt, Rect frame, WildlifeSighting[] sightings, int count, float now)
        {
            bool sent = _settling && _sent;
            _settling = false;
            if (count == 0 || sightings == null || !Can(def)) { Drop(); return count; }
            if (sent)
            {
                // The card is at work on this very photograph, as it was at the press: wait for it.
                if (_waiting && _toDraw)
                {
                    _toDraw = false;
                    Graphics.ExecuteCommandBuffer(_commands);
                }
                if (_waiting) AsyncGPUReadback.WaitAllRequests();
                if (_waiting) GiveUp();
                return Left(sightings, count);
            }
            if (!_taken && IsKnown(def, frame, sightings, count, now)) return Left(sightings, count);
            return LookNow(def, standingAt, frame, sightings, count, now);
        }

        /// <summary>Is it known already, for all of them, which can be seen?</summary>
        public static bool IsKnown(PhotoCameraDef def, Rect frame, WildlifeSighting[] sightings, int count, float now)
        {
            if (sightings == null || !Can(def)) return true;
            bool known = now >= _knownWhen && now - _knownWhen <= def.LookAgainSeconds + 1f, any = false;
            for (int i = 0; i < count; i++)
                if (Judged(def, frame, sightings[i]))
                {
                    any = true;
                    known &= Stands(sightings[i]);
                }
            return known || !any;
        }

        /// <summary>A photograph is taken of what is not looked up yet: where each animal is now, and before and behind
        /// what, is remembered for <see cref="Settle"/>, wherever it runs meanwhile.</summary>
        public static void Pressed(PhotoCameraDef def, Rect frame, WildlifeSighting[] sightings, int count)
        {
            if (sightings == null || !Can(def)) return;
            // What was being looked up for the view is not wanted any more.
            if (_waiting && !_toDraw) _stale++;
            _waiting = _toDraw = _sent = false;
            _settling = true;
            Drop();
            Take(def, frame, sightings, count);
            _taken = true;
        }

        /// <summary>The look for a photograph already taken, a share in every frame until it gives true; then
        /// <paramref name="count"/> is how many of them could be seen, as it was at the press.</summary>
        public static bool Settle(PhotoCameraDef def, Vector2 standingAt, Rect frame, WildlifeSighting[] sightings, ref int count, float now)
        {
            if (sightings == null || !Can(def)) return true;
            if (!_settling) Pressed(def, frame, sightings, count);
            if (!_sent)
            {
                if (Make(ref _one, frame, 1, 24) || Make(ref _both, frame, 2, 0) || !Gather(def, standingAt, now, false, Hurry)) return false;
                _sent = true;
                _askedWhen = now;
                _again = now + def.LookAgainSeconds;
                if (Ask(def, frame, sightings, count))
                {
                    _commands.RequestAsyncReadback(_both, 0, TextureFormat.RGBA32, Answer);
                    return false;
                }
            }
            if (_waiting && (now > _askedWhen + LongestWait || now < _askedWhen)) GiveUp();
            if (_waiting) return false;
            count = Left(sightings, count);
            _settling = false;
            return true;
        }

        private static int LookNow(PhotoCameraDef def, Vector2 standingAt, Rect frame, WildlifeSighting[] sightings, int count, float now)
        {
            Gather(def, standingAt, now, true);
            for (int i = 0; i < Near.Count; i++) Read(i);
            // This answer is wanted now; one still on its way is out of date.
            if (_waiting && !_toDraw) _stale++;
            _toDraw = _waiting = false;
            _askedWhen = now;
            if (Ask(def, frame, sightings, count))
            {
                Graphics.ExecuteCommandBuffer(_commands);
                _toDraw = _waiting = false;
                AsyncGPUReadbackRequest read = AsyncGPUReadback.Request(_both, 0, TextureFormat.RGBA32);
                read.WaitForCompletion();
                Answered(read);
            }
            return Left(sightings, count);
        }

        private static int Left(WildlifeSighting[] sightings, int count)
        {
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
            if (_settling) return Left(sightings, count, def, frame);   // the photograph first
            // Making the targets is the share of the first two frames.
            if (Make(ref _one, frame, 1, 24) || Make(ref _both, frame, 2, 0)) return Left(sightings, count, def, frame);
            if (_waiting && (now > _askedWhen + LongestWait || now < _askedWhen)) GiveUp();
            bool gathered = Gather(def, standingAt, now, false);
            if (gathered) for (int i = Mathf.Min(ReadAgain, Near.Count); i > 0; i--) Read(_read = (_read + 1) % Near.Count);
            if (gathered && !_waiting && count > 0)
            {
                bool strange = false;
                for (int i = 0; i < count && !strange; i++) strange = Judged(def, frame, sightings[i]) && Strange(sightings[i]);
                if ((strange && now >= _soonest) || now >= _again || now < _again - def.LookAgainSeconds)
                {
                    _askedWhen = now;
                    _again = now + def.LookAgainSeconds;
                    _soonest = now + Mathf.Min(Apart, def.LookAgainSeconds);
                    // Drawn with the next view, so that the game does not stop for the card.
                    if (Ask(def, frame, sightings, count)) _commands.RequestAsyncReadback(_both, 0, TextureFormat.RGBA32, Answer);
                }
            }
            return Left(sightings, count, def, frame);
        }

        private static int Left(WildlifeSighting[] sightings, int count, PhotoCameraDef def, Rect frame)
        {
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
            return at < 0 || (!Known[at].Seen && !Stands(s));
        }

        /// <summary>Looked up, and where it was then.</summary>
        private static bool Stands(in WildlifeSighting s)
        {
            int at = Index(s);
            return at >= 0 && (Known[at].Stood - s.WorldPosition).sqrMagnitude <= OutAgain * OutAgain;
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
        private static bool Gather(PhotoCameraDef def, Vector2 standingAt, float now, bool atOnce, int shares = 1)
        {
            bool here = (standingAt - _gatheredAt).sqrMagnitude < GatherAfterMetres * GatherAfterMetres;
            if (!here) _gathering = false;   // what was begun elsewhere is of no use here
            if (!_gathering)
            {
                bool fresh = here && now >= _gatheredWhen && now < _gatheredWhen + GatherAfterSeconds;
                if (fresh) return true;
                if (_waiting && !atOnce) return false;   // one thing at a time; and what was gathered is of another place
                Roots.Clear();
                Under.Clear();
                Near.Clear();
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (!scene.isLoaded) continue;
                    scene.GetRootGameObjects(SomeRoots);
                    Roots.AddRange(SomeRoots);
                }
                SomeRoots.Clear();
                _root = _next = 0;
                _gatheredAt = standingAt;
                _gathering = true;
            }
            float reach = def.MaxReachMetres + def.FrameWidthMetres + GatherAfterMetres;
            var about = new Rect(_gatheredAt.x - reach, _gatheredAt.y - reach, reach * 2f, reach * 2f);
            for (int left = atOnce ? int.MaxValue : GatherInAFrame * shares; ; left--)
            {
                if (left <= 0) return false;
                if (_next >= Under.Count)
                {
                    if (_root >= Roots.Count) break;
                    GameObject root = Roots[_root++];
                    Under.Clear();
                    _next = 0;
                    if (root != null && root.activeInHierarchy) root.GetComponentsInChildren(false, Under);
                    left -= Under.Count / 4;   // to list them is work as well
                    continue;
                }
                Renderer r = Under[_next++];
                if (r == null || r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds;
                if (!about.Overlaps(Flatten(b)) || r.sharedMaterial == null || PassOf(r.sharedMaterial.shader) < 0) continue;
                Near.Add(new Thing { Picture = r, Group = r.GetComponentInParent<SortingGroup>() });
                Read(Near.Count - 1);
                left -= NearCounts - 1;
            }
            Roots.Clear();
            Under.Clear();
            _gathering = false;
            _gatheredWhen = now;
            return true;
        }

        /// <summary>Where a thing is now and how it is ordered. The veils over the whole view (WorldTint and above)
        /// hide nothing.</summary>
        private static void Read(int i)
        {
            Thing t = Near[i];
            Renderer r = t.Picture;
            t.Stands = r != null && r.enabled && r.gameObject.activeInHierarchy && r.sharedMaterial != null;
            if (t.Stands)
            {
                bool grouped = t.Group != null && t.Group.isActiveAndEnabled;
                int order = grouped ? t.Group.sortingOrder : r.sortingOrder;
                t.Stands = order < SortingBands.WorldTint;
                t.Order = OrderOf(grouped ? t.Group.sortingLayerID : r.sortingLayerID, order);
                t.At = Flatten(r.bounds);
            }
            Near[i] = t;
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
            if (!_taken) Take(def, frame, sightings, count);
            _taken = false;
            int drawn = _drawn;
            for (int i = 0; i < drawn; i++)
            {
                // A picture that is gone since the press, as a wake that has stopped, cannot be drawn any more.
                Renderer r = List[i].Picture;
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.sharedMaterial == null) List[i].Pass = -1;
                else
                {
                    List[i].Back = List[i].Was - (Vector2)r.transform.position;
                    Asked[List[i].Of].Still++;
                }
            }
            // An animal of which nothing is left is not held to have been hidden.
            for (int i = 0; i < _asked; i++) Asked[i].Seen |= Asked[i].Still == 0 && !Asked[i].Hidden;
            Rect all = default;
            for (int i = 0; i < _asked; i++)
                if (Asked[i].Body.width > 0f) all = all.width > 0f ? Union(all, Asked[i].Body) : Asked[i].Body;


            // What lies over any of them.
            int animals = drawn;
            for (int k = 0; k < Near.Count && animals > 0; k++)
            {
                if (!Near[k].Stands || !Near[k].At.Overlaps(all)) continue;
                Read(k);
                Thing thing = Near[k];
                Renderer r = thing.Picture;
                Rect at = thing.At;
                long whole = thing.Order;
                bool over = false;
                for (int i = 0; i < _asked && thing.Stands; i++) over |= whole > Asked[i].Order && at.Overlaps(Asked[i].Body);
                if (!over || IsAnimal(r, animals)) continue;
                if (drawn == MostDrawn) break;
                for (int i = 0; i < _asked; i++) Asked[i].Covered |= whole > Asked[i].Order && at.Overlaps(Asked[i].Body);
                List[drawn++] = new Drawn { Picture = r, Order = whole, Pass = PassOf(r.sharedMaterial.shader) };
            }
            bool any = false;
            for (int i = 0; i < _asked; i++)
            {
                Asked[i].Seen |= !Asked[i].Covered && !Asked[i].Hidden;
                any |= !Asked[i].Seen && !Asked[i].Hidden;
            }
            if (any) Draw(def, frame, drawn);
            else Keep();
            Array.Clear(List, 0, drawn);
            _drawn = 0;
            return any;
        }

        /// <summary>The animals in the frame and the pictures they are drawn with, as they are now. A picture that is
        /// switched off, as the wake and the ring of a swimmer are for the most part, shows nothing of it.</summary>
        private static void Take(PhotoCameraDef def, Rect frame, WildlifeSighting[] sightings, int count)
        {
            _asked = _drawn = 0;
            for (int i = 0; i < count && _asked < Most; i++)
            {
                WildlifeSighting s = sightings[i];
                if (!Judged(def, frame, s)) continue;
                int n = WildlifePresences.CopyPictures(s.SubjectId, s.Key, Pictures, 0), on = 0;
                var a = new Animal { SubjectId = s.SubjectId, Key = s.Key, Stood = s.WorldPosition, Order = long.MinValue, Seen = n == 0 };
                for (int p = 0; p < n; p++)
                {
                    Renderer r = Pictures[p];
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.sharedMaterial == null) continue;
                    Rect body = Flatten(r.bounds);
                    long order = OrderOf(r.sortingLayerID, r.sortingOrder);
                    a.Body = on++ == 0 ? body : Union(a.Body, body);
                    a.Order = Math.Max(a.Order, order);
                    if (_drawn < MostDrawn) List[_drawn++] = new Drawn { Picture = r, Order = order, IsAnimal = true, Pass = PassOf(r.sharedMaterial.shader), Of = _asked, Was = r.transform.position };
                }
                a.Hidden = n > 0 && on == 0;
                Array.Clear(Pictures, 0, n);
                Asked[_asked++] = a;
            }
        }

        private static void Drop()
        {
            if (_taken) Array.Clear(List, 0, _drawn);
            _taken = false;
            _drawn = 0;
        }

        /// <summary>The camera is gone: give back the targets and the commands.</summary>
        public static void Release()
        {
            if (_waiting && !_toDraw) _stale++;
            _waiting = _toDraw = _settling = _sent = false;
            Drop();
            Forget();
            _asked = _known = 0;
            if (_hooked) RenderPipelineManager.beginCameraRendering -= WithTheView;
            _hooked = false;
            _commands?.Release();
            _commands = null;
            if (_one != null) Object.Destroy(_one);
            if (_both != null) Object.Destroy(_both);
            _one = _both = null;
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
            Make(ref _one, frame, 1, 24);
            Make(ref _both, frame, 2, 0);
            int w = _one.width, h = _one.height;
            // Back to front, as the view draws them.
            for (int i = 1; i < drawn; i++)
            {
                Drawn d = List[i];
                int j = i - 1;
                for (; j >= 0 && List[j].Order > d.Order; j--) List[j + 1] = List[j];
                List[j + 1] = d;
            }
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
                _commands.SetRenderTarget(_one);
                _commands.ClearRenderTarget(true, true, Color.magenta);
                _commands.SetViewProjectionMatrices(view, project);
                for (int i = 0; i < drawn; i++)
                {
                    if (half == 1 && List[i].IsAnimal) continue;
                    if (List[i].Pass < 0) continue;
                    // An animal that has moved since the press is drawn where it was then.
                    bool moved = List[i].Back != Vector2.zero;
                    if (moved) _commands.SetViewProjectionMatrices(view * Matrix4x4.Translate(List[i].Back), project);
                    _commands.DrawRenderer(List[i].Picture, List[i].Picture.sharedMaterial, 0, List[i].Pass);
                    if (moved) _commands.SetViewProjectionMatrices(view, project);
                }
                _commands.CopyTexture(_one, 0, 0, 0, 0, w, h, _both, 0, 0, 0, half * h);
            }
            _least = def.LeastSeenPixels;
            _frame = frame;
            _waiting = _toDraw = true;
            if (_hooked) return;
            _hooked = true;
            RenderPipelineManager.beginCameraRendering += WithTheView;
        }

        /// <summary>A target the size of the frame, or of several one over the other. True when it had to be made.</summary>
        private static bool Make(ref RenderTexture texture, Rect frame, int frames, int depth)
        {
            const float Px = FigurePixelGrid.ArtPixelsPerMetre;
            int w = Mathf.Max(1, Mathf.RoundToInt(frame.width * Px)), h = Mathf.Max(1, Mathf.RoundToInt(frame.height * Px)) * frames;
            if (texture != null && texture.width == w && texture.height == h) return false;
            if (texture != null) Object.Destroy(texture);
            texture = new RenderTexture(w, h, depth, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            { name = "HH Photo Seen", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
            texture.Create();
            return true;
        }

        private static void WithTheView(ScriptableRenderContext context, Camera camera)
        {
            if (!_toDraw) return;
            _toDraw = false;
            context.ExecuteCommandBuffer(_commands);
        }

        private static void OnAnswer(AsyncGPUReadbackRequest read)
        {
            if (_stale > 0) _stale--;
            else if (_waiting) Answered(read);
        }

        private static void Answered(AsyncGPUReadbackRequest read)
        {
            _waiting = false;
            var px = read.hasError ? default : read.GetData<Color32>();
            for (int i = 0; i < _asked; i++)
                if (!Asked[i].Seen) Asked[i].Seen = read.hasError || Differs(px, Asked[i].Body, read.width, read.height / 2);
            Keep();
        }

        /// <summary>No answer came, as when the view is not being drawn: nothing is held to be hidden.</summary>
        private static void GiveUp()
        {
            if (!_toDraw) _stale++;
            _toDraw = _waiting = false;
            for (int i = 0; i < _asked; i++) Asked[i].Seen = !Asked[i].Hidden;
            Keep();
        }

        private static void Keep()
        {
            Array.Copy(Asked, Known, _asked);
            _known = _asked;
            _knownWhen = _askedWhen;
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

        private static void Came(Scene scene, LoadSceneMode mode) => Forget();
        private static void Went(Scene scene) => Forget();

        /// <summary>The things about him are others when a scene comes or goes: gather and look again.</summary>
        private static void Forget()
        {
            _gathering = false;
            Roots.Clear();
            Under.Clear();
            Near.Clear();
            _gatheredWhen = _knownWhen = float.NegativeInfinity;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlay()
        {
            _asked = _known = 0;
            _waiting = _toDraw = _settling = _sent = _taken = false;
            _drawn = 0;
            _stale = 0;
            _again = _soonest = 0f;
            RenderPipelineManager.beginCameraRendering -= WithTheView;
            _hooked = false;
            Forget();
            SceneManager.sceneLoaded -= Came;
            SceneManager.sceneLoaded += Came;
            SceneManager.sceneUnloaded -= Went;
            SceneManager.sceneUnloaded += Went;
            // Made ready now, not in the frame he first lifts the camera in.
            foreach (System.Reflection.MethodInfo m in typeof(PhotoSeen).GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly))
                System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle);
        }
    }
}