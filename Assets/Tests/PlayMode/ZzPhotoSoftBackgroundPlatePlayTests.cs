#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The camera's soft background, seen and measured, in St Peters: the same frames with every look, in the live
    /// view and as the kept print. The seals and the porpoise are the game's own subjects; the birds and the boat
    /// are not yet, so a stand-in names their real renderers. Writes pictures only when <c>PHOTO_SOFT_EVIDENCE</c>
    /// names a folder; ignored with no graphics device.
    /// </summary>
    public class ZzPhotoSoftBackgroundPlatePlayTests
    {
        const int W = 1920, H = 1080;
        const string Seal = "wildlife.grey_seal";

        sealed class Album : ISaveService
        {
            readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => _flags.TryGetValue(key, out bool value) && value;
            public void SetFlag(string key, bool value) => _flags[key] = value;
            public void Save() { }
        }

        sealed class Water : IEnvironmentService
        {
            public IEnvironmentService Inner;
            public float Level = -2f;
            public float Clear = -1f;
            public int WorldSeed => Inner.WorldSeed;
            public TideProfile ActiveTideProfile { get => Inner.ActiveTideProfile; set => Inner.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
            {
                var s = Inner.Sample();
                return new EnvironmentSample(s.WindVector, s.CurrentVector, Level, s.SeaState, Clear >= 0f ? Clear : s.Visibility, s.SeaState01);
            }
            public float TideHeightAt(double seconds) => Level;
            public float WaterLevelAt(double seconds) => Level;
        }

        /// <summary>Names renderers the game does not count as animals, to see them in focus.</summary>
        sealed class StandIn : IWildlifePresence, IWildlifePictures
        {
            public Renderer[] Pictures;
            public int Count => 1;
            public int CopySightings(WildlifeSighting[] into)
            {
                into[0] = new WildlifeSighting(Seal, Pictures[0].bounds.center, WildlifePose.Resting, 777);
                return 1;
            }
            public int CopyPictures(string subjectId, int key, Renderer[] into, int count)
            {
                if (key != 777) return count;
                foreach (Renderer r in Pictures) if (count < into.Length) into[count++] = r;
                return count;
            }
        }

        readonly List<Object> _made = new List<Object>();
        readonly WildlifeSighting[] _seen = new WildlifeSighting[64], _scratch = new WildlifeSighting[64];
        Camera _camera;
        Water _water;
        string _out;
        PhotoCameraDef _photo;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            PhotoFocus.Clear();
            PhotoViewfinder.Reset();
            if (_camera != null) _camera.targetTexture = null;
            foreach (Object o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            yield return null;
        }

        IEnumerator Island()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Needs a graphics device.");
            _out = System.Environment.GetEnvironmentVariable("PHOTO_SOFT_EVIDENCE");
            if (!string.IsNullOrEmpty(_out)) Directory.CreateDirectory(_out);
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            var save = new Album();
            save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            GameServices.Save = save;
            yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return null;
            yield return null;
            ShellFlow.ContinueGame();
            yield return null;
            _camera = Camera.main;
            _camera.GetComponent<CameraFollow>().enabled = false;
            if (_camera.TryGetComponent(out PixelPerfectCamera ppc)) ppc.enabled = false;
            _camera.ResetWorldToCameraMatrix();
            _camera.aspect = (float)W / H;
            _camera.orthographicSize = H / 128f;   // two screen pixels to an art pixel, as at 1920 x 1080 in play
            _photo = PhotoCameraDef.Load();
            _water = new Water { Inner = GameServices.Environment };
            GameServices.Environment = _water;
            GameServices.Clock.IsPaused = true;
            At(13);
            double until = Time.realtimeSinceStartupAsDouble + 20d;
            do { yield return null; }
            while (Time.realtimeSinceStartupAsDouble < until && Mathf.Abs(Shader.GetGlobalVector("_HHSeaLevelWorld").x - _water.Level) > .01f);
            var host = Object.FindAnyObjectByType<SealHaulout>();
            host.Haulout = host.Haulout;
            yield return new WaitForSecondsRealtime(1.5f);
        }

        static void At(double hour) => GameServices.Clock.SeekTo(GameServices.SecondsPerDay * hour / 24d);

        void Look(Vector2 at)
        {
            float px = 1f / 64f;
            _camera.transform.position = new Vector3(Mathf.Round(at.x / px) * px, Mathf.Round(at.y / px) * px, _camera.transform.position.z);
        }

        static readonly (string name, PhotoSoftLook look)[] Looks =
        {
            ("A", PhotoSoftLook.Off), ("B", PhotoSoftLook.Soft), ("C", PhotoSoftLook.SoftAndCalm),
        };

        PhotoSoftBackgroundDef Def(PhotoSoftLook look)
        {
            PhotoSoftBackgroundDef def = Object.Instantiate(PhotoSoftBackgroundDef.Load());
            _made.Add(def);
            def.Look = look;
            def.ComeSeconds = def.GoSeconds = 0f;
            return def;
        }
        /// <summary>One subject with every look: the kept print, and the live view.</summary>
        IEnumerator Scene(string name, Rect frame, bool nothing = false, bool whole = false)
        {
            var plain = new Color32[0];
            foreach (var (look, kind) in Looks)
            {
                PhotoSoftBackgroundDef def = Def(kind);
                int n = WildlifePresences.CopyInFrame(PhotoFocus.ReadFrame(def, frame), _scratch, _seen, true);
                // Twice: one under the water is held only once something else is in focus.
                for (int i = 0; i < 2; i++) PhotoFocus.Step(_photo, def, frame.center, frame, _seen, n, Time.unscaledTime, 1f);
                Assert.AreEqual(kind != PhotoSoftLook.Off && !nothing, PhotoFocus.IsLive, $"{name}: something in focus among {n}");
                PhotoViewfinder.Show(frame, "");
                Vector3 mid = _camera.WorldToScreenPoint(frame.center);
                if (kind == PhotoSoftLook.Off) Debug.Log($"[soft crop] {name} {mid.x / _camera.pixelWidth * W:0} {H - mid.y / _camera.pixelHeight * H:0}");
                yield return null;
                var results = new PhotoSubjectResult[4];
                int kinds = PhotoScoring.Evaluate(_photo, frame.center, frame, _seen, n, results);
                Rect print = kinds > 0 ? PhotoThumbnailCapture.AlbumFrame(_photo, frame, results[0]) : frame;
                string kept = PhotoThumbnailCapture.Take(_photo, print);
                Color32[] px = PhotoThumbnail.Decode(kept, out int w, out int h);
                if (kind == PhotoSoftLook.Off)
                {
                    plain = px;
                    PhotoFocus.Clear();
                    // A hull on the water does not come out the same twice in one frame: a pixel of its edge.
                    string again = PhotoThumbnailCapture.Take(_photo, print);
                    if (name != "boat-sea") Assert.AreEqual(kept, again, $"{name}: with the look off the print is the plain one, to the pixel");
                }
                else
                {
                    int changed = 0;
                    for (int i = 0; i < px.Length; i++) if (px[i].r != plain[i].r || px[i].g != plain[i].g || px[i].b != plain[i].b) changed++;
                    Debug.Log($"[soft] {name} {look}: {PhotoFocus.AnimalCount} animals, {PhotoFocus.PictureCount} pictures, {changed} of {px.Length} pixels of the print differ");
                    if (nothing) Assert.Less(changed, px.Length / 4, "with nothing in the frame only the world itself moves");
                    else Assert.Greater(changed, px.Length / 4, $"{name} {look}: the print goes soft");
                }
                if (string.IsNullOrEmpty(_out)) continue;
                Write(px, w, h, $"{name}-print-{look}.png");
                yield return ZzPhotoAlbumPolaroidPlatePlayTests.Plate(_camera, null, Path.Combine(_out, $"{name}-live-{look}"), false);
                if (!whole || kind == PhotoSoftLook.Off) continue;
                def.WholeView = true;
                yield return ZzPhotoAlbumPolaroidPlatePlayTests.Plate(_camera, null, Path.Combine(_out, $"{name}-whole-{look}"), false);
            }
            PhotoFocus.Clear();
            PhotoViewfinder.Hide();
        }
        void Write(Color32[] px, int w, int h, string file)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(_out, file), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        Rect FrameOn(Vector2 at) => PhotoScoring.FrameAt(_photo, at);

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryLook_OnTheSameFrames()
        {
            yield return Island();
            Vector2 seals = Vector2.zero;
            var host = Object.FindAnyObjectByType<SealHaulout>();
            int n = host.CopySightings(_seen);
            var lying = _seen.Take(n).Where(s => s.Visible).Select(s => s.WorldPosition).ToList();
            Assert.Greater(lying.Count, 1);
            // The most of them one frame can hold.
            seals = lying.OrderByDescending(p => lying.Count(q => FrameOn(p).Contains(q))).First();
            Look(seals + new Vector2(-3f, 1f));
            yield return new WaitForSecondsRealtime(1f);
            yield return Scene("seals", FrameOn(seals), whole: true);
            // The brown one: the seal whose coat has the most red over blue.
            SpriteRenderer brown = null;
            var one = new Renderer[4];
            foreach (WildlifeSighting s in _seen.Take(host.CopySightings(_seen)).ToArray())
            {
                if (!s.Visible || WildlifePresences.CopyPictures(s.SubjectId, s.Key, one, 0) == 0) continue;
                var r = (SpriteRenderer)one[0];
                Debug.Log($"[soft] seal at {s.WorldPosition} {s.Pose} coat {r.color}");
                if (brown == null || r.color.r - r.color.b - r.color.grayscale * .5f > brown.color.r - brown.color.b - brown.color.grayscale * .5f) brown = r;
            }
            Vector2 at0 = brown.bounds.center;
            Look(at0 + new Vector2(-2f, 1f));
            yield return new WaitForSecondsRealtime(1f);
            yield return Scene("brown-seal", FrameOn(at0 + new Vector2(0.8f, 0.6f)));
            Look(seals + new Vector2(-3f, 1f));
            At(20.2);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Scene("seals-dusk", FrameOn(seals));
            At(13);
            _water.Clear = 0.25f;
            yield return new WaitForSecondsRealtime(4f);
            yield return Scene("seals-fog", FrameOn(seals));
            _water.Clear = -1f;
            yield return new WaitForSecondsRealtime(2f);

            // A gull standing at the water's edge, and one in the grass above the cottage.
            Sprite standing = Resources.Load<SeagullVisualDef>(SeagullVisualDef.ResourcesPath).Cell(2, SeagullStates.Stand, 0);
            Assert.IsNotNull(standing);
            Vector2 edge = Edge(seals), grass = new Vector2(165.8f, -39.2f);
            foreach ((string name, Vector2 at) in new[] { ("gull-water", edge), ("bird-grass", grass + new Vector2(-3.6f, 2.7f)) })
            {
                var go = new GameObject("StandInBird");
                _made.Add(go);
                go.transform.position = at;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = standing;
                sr.sortingOrder = SwimmerPicture.Order(at.y) + 2;
                var stand = new StandIn { Pictures = new Renderer[] { sr } };
                WildlifePresences.Register(stand);
                Look(at + new Vector2(2f, -1f));
                yield return new WaitForSecondsRealtime(1f);
                yield return Scene(name, FrameOn(at + new Vector2(0.6f, -0.4f)));
                WildlifePresences.Unregister(stand);
                go.SetActive(false);
            }

            Look(grass);
            yield return new WaitForSecondsRealtime(1f);
            yield return Scene("nothing", FrameOn(grass), true);

            var boat = Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None).First(b => b.Hull != null && b.Hull.Id == "boat.dory");
            boat.GetComponent<BoatMooring>()?.Stow();
            var body = boat.GetComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezeAll;
            var sea = new Vector2(245f, -66f);
            boat.transform.position = new Vector3(sea.x, sea.y, boat.transform.position.z);
            body.position = sea;
            Physics2D.SyncTransforms();
            Look(sea);
            yield return new WaitForSecondsRealtime(1.5f);
            foreach (Renderer r in boat.GetComponentsInChildren<Renderer>())
                Debug.Log($"[soft] boat {r.GetType().Name} {r.name} {(r.sharedMaterial != null ? r.sharedMaterial.shader.name : "-")} on {r.enabled} at {r.bounds.center} size {r.bounds.size}");
            Renderer[] hull = boat.GetComponentsInChildren<Renderer>()
                .Where(r => r.enabled && r.sharedMaterial != null && r.sharedMaterial.shader.name.EndsWith("IsoFacet")).ToArray();
            Debug.Log($"[soft] boat pictures {hull.Length}");
            if (hull.Length > 0)
            {
                var stand = new StandIn { Pictures = hull };
                WildlifePresences.Register(stand);
                yield return Scene("boat-sea", FrameOn(hull[0].bounds.center));
                WildlifePresences.Unregister(stand);
            }

        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryLook_OnAFoxAndAHare()
        {
            yield return Island();
            var host = Object.FindAnyObjectByType<LandAnimalHost>();
            foreach ((string name, string id) in new[] { ("fox", "wildlife.red_fox"), ("hare", "wildlife.snowshoe_hare") })
            {
                bool found = false;
                for (int day = 1; day < 28 && !found; day++)
                {
                    At(day * 24 + 8);
                    yield return null;
                    yield return null;
                    int n = host.CopySightings(_seen);
                    foreach (WildlifeSighting s in _seen.Take(n).Where(s => s.SubjectId == id).Take(1).ToArray())
                    {
                        found = true;
                        Look(s.WorldPosition + new Vector2(-2f, 1f));
                        yield return new WaitForSecondsRealtime(1.5f);
                        Rect frame = FrameOn(s.WorldPosition + new Vector2(0.6f, 0.4f));
                        yield return Scene(name, frame);
                        if (string.IsNullOrEmpty(_out)) continue;
                        // Shipped, the print holds the whole frame; and as near as a bird's.
                        PhotoSoftBackgroundDef def = Def(PhotoSoftLook.SoftAndCalm);
                        PhotoFocus.Step(_photo, def, frame.center, frame, new[] { s }, 1, Time.unscaledTime, 1f);
                        yield return null;
                        Color32[] near = PhotoThumbnail.Decode(PhotoThumbnailCapture.Take(_photo,
                            new Rect(s.WorldPosition.x - 1.5f, s.WorldPosition.y - 0.76f, 3f, 2.125f)), out int w, out int h);
                        Write(near, w, h, name + "-near-print-C.png");
                        yield return Dump(_photo, frame, s.WorldPosition, Path.Combine(_out, name));
                        PhotoFocus.Clear();
                    }
                }
                Assert.IsTrue(found, id);
            }
        }

        /// <summary>Without a window the main camera draws only when it is given something to draw in.</summary>
        void Screen()
        {
            var target = new RenderTexture(W, H, 24);
            _made.Add(target);
            _camera.targetTexture = target;
        }

        /// <summary>A gull behind the widest building of the island, where it does not show past.</summary>
        SpriteRenderer Gull(out SpriteRenderer wall)
        {
            wall = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && r.sprite != null && r.color.a >= 1f && r.sprite.name.IndexOf("cannery", StringComparison.OrdinalIgnoreCase) >= 0
                            && r.bounds.size.x > 5f && r.bounds.size.y > 3f)
                .OrderByDescending(r => r.bounds.size.x * r.bounds.size.y).First();
            var go = new GameObject("StandInBird");
            _made.Add(go);
            go.transform.position = (Vector2)wall.bounds.center;
            var bird = go.AddComponent<SpriteRenderer>();
            bird.sprite = Resources.Load<SeagullVisualDef>(SeagullVisualDef.ResourcesPath).Cell(2, SeagullStates.Stand, 0);
            bird.sortingLayerID = wall.sortingLayerID;
            bird.sortingOrder = wall.sortingOrder - 1;
            WildlifePresences.Register(new StandIn { Pictures = new Renderer[] { bird } });
            return bird;
        }

        /// <summary>The quick look against the picture itself: a gull set down behind and beside the things of the
        /// island, and the same patch drawn by the camera with it and without it.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheLookAgreesWithThePicture()
        {
            yield return Island();
            SpriteRenderer bird = Gull(out _);
            var things = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && r != bird && (r is SpriteRenderer || r is MeshRenderer) && r.sortingOrder > SortingBands.DecorFloor && r.sortingOrder < SortingBands.WorldTint
                            && r.bounds.size.x > .8f && r.bounds.size.y > .8f && r.bounds.size.x < 30f)
                .OrderBy(r => r.bounds.center.x * 7919f % 1f).ThenBy(r => r.bounds.center.y).Take(150).ToArray();
            int both = 0, neither = 0, only = 0, missed = 0;
            var press = new List<double>();
            var clock = new System.Diagnostics.Stopwatch();
            foreach (Renderer thing in things)
            {
                Bounds b = thing.bounds;
                Vector2 at = new Vector2(b.center.x, b.min.y + b.size.y * .35f);
                bird.transform.position = at;
                bird.sortingOrder = SwimmerPicture.Order(at.y);
                Look(at);
                yield return null;
                yield return null;
                PhotoFocus.Clear();
                var patch = new Rect(at.x - 1.5f, at.y - .8f, 3f, 2.125f);
                Color32[] with = PhotoThumbnail.Decode(PhotoThumbnailCapture.Take(_photo, patch), out _, out _);
                bird.forceRenderingOff = true;
                Color32[] without = PhotoThumbnail.Decode(PhotoThumbnailCapture.Take(_photo, patch), out _, out _);
                bird.forceRenderingOff = false;
                int differ = 0;
                for (int i = 0; i < with.Length; i++) if (!with[i].Equals(without[i])) differ++;
                bool really = differ >= _photo.LeastSeenPixels;
                Rect frame = FrameOn(at);
                int n = WildlifePresences.CopyInFrame(frame, _scratch, _seen);
                clock.Restart();
                int left = PhotoSeen.AtThePress(_photo, at, frame, _seen, n, Time.unscaledTime);
                press.Add(clock.Elapsed.TotalMilliseconds);
                bool told = _seen.Take(left).Any(s => s.Key == 777);
                if (really && told) both++;
                else if (!really && !told) neither++;
                else
                {
                    if (told) only++; else missed++;
                    Debug.Log($"[seen agree] {thing.GetType().Name} {thing.name} {thing.sharedMaterial.shader.name} at {at}: {differ} pixels in the picture, told {told}");
                }
            }
            Debug.Log($"[seen agree] {things.Length} places: seen by both {both}, hidden to both {neither}, told seen but hidden {only}, told hidden but seen {missed}");
            int first = press.IndexOf(press.Max());
            press.Sort();
            Debug.Log($"[seen cost] number {first + 1} was the longest; the next {string.Join(" ", press.Skip(press.Count - 6).Take(5).Select(v => v.ToString("0.0")))}. A press on an animal just come: middle {press[press.Count / 2]:0.0}, longest {press[press.Count - 1]:0.0} ms of {press.Count}");
            Assert.Greater(both, 10);
            Assert.Greater(neither, 5);
            Assert.LessOrEqual(missed, things.Length / 25, "it must not lose an animal he sees");
            Assert.LessOrEqual(only, things.Length / 10);
        }

        /// <summary>One behind a wall stands in the frame, and is not in the picture.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator APictureHoldsOnlyWhatCanBeSeen()
        {
            yield return Island();
            Screen();
            SpriteRenderer bird = Gull(out SpriteRenderer wall);
            GameObject go = bird.gameObject;
            Vector2 at = go.transform.position;
            Look(at);
            yield return new WaitForSecondsRealtime(1f);

            var model = new PhotoCameraModel(_photo);
            model.Raise();
            Vector2 him = at - model.Aim;
            PhotoSoftBackgroundDef soft = Def(PhotoSoftLook.SoftAndCalm);
            foreach (bool before in new[] { false, true })
            {
                bird.sortingOrder = wall.sortingOrder + (before ? 1 : -1);
                // Out from behind the wall while the camera stays up: known at once, not at the next look.
                if (before) go.transform.position = at + new Vector2(0.8f, 0f);
                PhotoFocus.Clear();
                for (int i = 0; i < 40; i++)
                {
                    model.Focus(soft, him, Time.unscaledTime, 0.05f);
                    yield return null;
                }
                Assert.AreEqual(before, PhotoFocus.Holds(Seal, 777), before ? "in focus before the wall" : "no hold on one behind the wall");
                int n = WildlifePresences.CopyInFrame(model.FrameFor(him), _scratch, _seen);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                int left = PhotoSeen.AtThePress(_photo, him, model.FrameFor(him), _seen, n, Time.unscaledTime);
                Debug.Log($"[seen] before the wall {before}: {left} of {n}, {clock.Elapsed.TotalMilliseconds:0.0} ms at the press");
                Assert.AreEqual(before, _seen.Take(left).Any(s => s.Key == 777), "counted only when it is seen");
            }
        }

        /// <summary>A porpoise at the top of a roll, off the island, in a day with enough of them to find one.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryLook_OnAPorpoiseAtSea()
        {
            yield return Island();
            GameServices.Environment = _water.Inner;
            SeaMammalHost own = Resources.FindObjectsOfTypeAll<SeaMammalHost>().Single();
            own.enabled = false;
            SeaMammalHost swim = CrowdedSwim.Host(CrowdedSwim.Place);
            _made.Add(swim.gameObject);
            var watch = new Vector2(245, -66);
            double hour = GameServices.SecondsPerDay / 24d;
            bool seen = false;
            for (double t = 10 * hour; t < 18 * hour && !seen; t += .125)
            {
                GameServices.Clock.SeekTo(t);
                float y = watch.y + TidalRide.ScreenRise(GameServices.Environment.WaterLevelAt(t), 0);
                Look(new Vector2(watch.x, y));
                swim.Refresh(_camera);
                int m = swim.CopySightings(_seen);
                for (int i = 0; i < m && !seen; i++)
                {
                    Vector2 back = _seen[i].WorldPosition;
                    if (!_seen[i].Visible || Mathf.Abs(back.x - watch.x) > 9f || Mathf.Abs(back.y - y) > 4.5f) continue;
                    seen = true;
                    GameServices.Clock.SeekTo(t + .2);
                    yield return null;
                    yield return new WaitForSecondsRealtime(1f);
                    yield return Scene("porpoise", FrameOn(back));
                }
            }
            own.enabled = true;
            Assert.IsTrue(seen, "one rolls by daylight");
        }

        /// <summary>
        /// Ten seconds of aiming with C through the real camera: over to the seals, past them and back. The softness
        /// may only come once and go once for each time they are in the frame, never jump, and be gone when the
        /// camera is lowered.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AimingWithTheBackgroundSoft()
        {
            yield return Island();
            var host = Object.FindAnyObjectByType<SealHaulout>();
            int n = host.CopySightings(_seen);
            Vector2 seal = _seen.Take(n).Where(s => s.Visible).Select(s => s.WorldPosition)
                .OrderByDescending(p => _seen.Take(n).Count(q => FrameOn(p).Contains(q.WorldPosition))).First();
            Vector2 stand = seal + new Vector2(-9.5f, 3f);
            Look(seal + new Vector2(-4f, 1f));
            yield return new WaitForSecondsRealtime(1.5f);

            // The camera's own logic by the clock of the pictures, twenty to the second: writing them is slower.
            PhotoSoftBackgroundDef soft = Object.Instantiate(PhotoSoftBackgroundDef.Load());
            _made.Add(soft);
            soft.Look = PhotoSoftLook.SoftAndCalm;
            var model = new PhotoCameraModel(_photo);
            model.Raise();
            const float Dt = 0.05f;
            string shots = string.IsNullOrEmpty(_out) ? null : Path.Combine(_out, "clip");
            // Off to one side, on to them, stay, over the edge and back, away, and on to them again.
            (float seconds, Vector2 to)[] way =
            {
                (1.0f, new Vector2(-9f, 4f)), (2.6f, new Vector2(0.6f, 0.4f)), (1.2f, new Vector2(-1.5f, -0.6f)),
                (2.2f, new Vector2(-9f, 3f)), (3.0f, new Vector2(0.4f, 0.4f)),
            };
            float last = 0f, most = 0f, going = 0f, now = 0f;
            // Begin with nothing in the frame.
            for (float t = 0f; t < 3f; t += Dt)
            {
                Vector2 off = seal + way[0].to - model.FrameFor(stand).center;
                if (off.magnitude > 0.25f) model.Steer(Vector2.ClampMagnitude(off, 1f), Dt);
            }
            int turns = 0, picture = 0;
            foreach ((float seconds, Vector2 to) in way)
                for (float t = 0f; t < seconds - 0.001f; t += Dt)
                {
                    now += Dt;
                    Vector2 off = seal + to - model.FrameFor(stand).center;
                    if (off.magnitude > 0.25f) model.Steer(Vector2.ClampMagnitude(off, 1f) * 0.8f, Dt);
                    model.Focus(soft, stand, now, Dt);
                    PhotoViewfinder.Show(model.FrameFor(stand), "");
                    if (shots == null) yield return null;
                    else yield return ZzPhotoAlbumPolaroidPlatePlayTests.Plate(_camera, null, Path.Combine(shots, $"f{picture:000}"), false);
                    picture++;
                    float step = PhotoFocus.Amount - last;
                    if (step != 0f && going != 0f && Mathf.Sign(step) != Mathf.Sign(going)) turns++;
                    if (step != 0f) going = step;
                    most = Mathf.Max(most, Mathf.Abs(step));
                    last = PhotoFocus.Amount;
                }
            Debug.Log($"[soft aim] {picture} pictures, softness turned {turns} times, largest step {most:0.00}, now {last:0.00}");
            Assert.AreEqual(2, turns, "in once, out once, in once: no flicker");
            Assert.Less(most, 0.2f, "gently");
            Assert.AreEqual(1f, last, "in focus at the end");
        }

        /// <summary>The whole frame as the camera holds it, for choosing the look of the print.</summary>
        internal static IEnumerator Dump(PhotoCameraDef def, Rect frame, Vector2 animal, string path)
        {
            PhotoThumbnailCapture.Held held = PhotoThumbnailCapture.Hold(def, frame);
            for (int i = 0; i < 200 && held.Pixels == null; i++) yield return null;
            var tex = new Texture2D(held.Width, held.Height, TextureFormat.RGBA32, false);
            tex.SetPixels32(held.Pixels);
            File.WriteAllBytes(path + "-frame.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            File.WriteAllText(path + "-frame.txt", FormattableString.Invariant($"{animal.x - frame.xMin} {animal.y - frame.yMin} {held.Amount} {held.Calm.x} {held.Calm.y} {held.Calm.z}"));
        }

        /// <summary>He lifts the camera and presses at once, before anything about him is gathered: the picture is
        /// taken in that frame, nobody waits, and it is named a few frames later by what could be seen in it.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator PressedAsSoonAsItIsUp()
        {
            yield return Island();
            Screen();
            var host = Object.FindAnyObjectByType<SealHaulout>();
            Vector2 seal = _seen.Take(host.CopySightings(_seen)).First(s => s.Visible).WorldPosition;
            Vector2 behind = Gull(out _).transform.position;
            Transform player = GameServices.PlayerTransform;
            var body = player.GetComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezeAll;
            if (PlayerPhotoCamera.Instance == null) PlayerPhotoCamera.Install();
            PlayerPhotoCamera camera = PlayerPhotoCamera.Instance;
            var held = new HeldCameraIntents();
            camera.Configure(_photo, held);
            camera.enabled = false;   // its frames are run here, against the clock
            var update = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), camera,
                typeof(PlayerPhotoCamera).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
            var clock = new System.Diagnostics.Stopwatch();
            List<double> press = new List<double>(), after = new List<double>(), frames = new List<double>(), known = new List<double>();
            SaveData album = GameServices.Save.Current;
            int hidden = 0;
#if UNITY_EDITOR
            var shutter = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Indoor/camera_shutter.ogg");
            var was = shutter.loadState;
            clock.Restart();
            shutter.LoadAudioData();
            Debug.Log($"[early shutter] the sound was {was}; to load it took {clock.Elapsed.TotalMilliseconds:0.0} ms");
#endif
            // By the frame after the press, and last the one that names it: work of its own is there every time.
            var steps = new List<List<double>>();
            var naming = new List<double>();
            double firstNamed = -1d;
            for (int turn = 0; turn < 20; turn++)
            {
                bool shows = turn % 2 == 0;
                Vector2 at = shows ? seal : behind, stand = at + new Vector2(-9.5f, 0f);
                player.position = new Vector3(stand.x, stand.y, player.position.z);
                body.position = stand;
                body.linearVelocity = Vector2.zero;
                Physics2D.SyncTransforms();
                Look(at);
                yield return new WaitForSecondsRealtime(0.6f);
                int had = album.Photos?.Count ?? 0;
                held.PressRaise();
                clock.Restart();
                update();
                after.Add(clock.Elapsed.TotalMilliseconds);
                Assert.IsTrue(camera.Model.IsUp);
                held.Release();
                Vector2 off = at - camera.Model.FrameFor(InteractActorProbe.Current.Position).center;
                camera.Model.Steer(off.normalized, off.magnitude / _photo.AimSpeedMetresPerSecond);
                Rect frame = camera.Model.FrameFor(InteractActorProbe.Current.Position);
                Assert.IsTrue(frame.Contains(at), $"{frame} holds {at}");
                yield return null;
                // The gull behind the cannery may have flown: with nothing in the frame there is nothing to look up.
                int there = _seen.Take(WildlifePresences.CopyInFrame(frame, _scratch, _seen))
                    .Count(s => s.Visible && frame.Contains(s.WorldPosition) && _photo.Knows(s.SubjectId));
                held.PressShutter();
                clock.Restart();
                update();
                double pressed = clock.Elapsed.TotalMilliseconds;
                held.Release();
                Assert.AreEqual(there > 0, camera.Model.IsLooking, $"taken, and not yet named: turn {turn}, {there} in the frame");
                if (there > 0) press.Add(pressed);
                if (there > 0 && !shows) hidden++;
                Assert.AreEqual(had, album.Photos?.Count ?? 0);
                int took = 0;
                while (camera.Model.IsLooking && took < 300)
                {
                    yield return null;
                    took++;
                    clock.Restart();
                    update();
                    after.Add(clock.Elapsed.TotalMilliseconds);
                    while (steps.Count < took) steps.Add(new List<double>());
                    (camera.Model.IsLooking ? steps[took - 1] : naming).Add(after[after.Count - 1]);
                    if (!camera.Model.IsLooking && firstNamed < 0d) firstNamed = after[after.Count - 1];
                }
                if (there > 0) frames.Add(took);
                Assert.IsFalse(camera.Model.IsLooking);
                for (int i = 0; i < 5; i++) yield return null;
                int seals = _seen.Take(WildlifePresences.CopyInFrame(frame, _scratch, _seen)).Count();
                if (shows)
                {
                    Assert.IsNotNull(camera.Model.LastKept, "a seal in the open is in the album");
                    Assert.AreEqual(had + 1, album.Photos.Count);
                    for (int i = 0; i < 120 && string.IsNullOrEmpty(album.Photos[had].Thumbnail); i++)
                    {
                        yield return null;
                        clock.Restart();
                        update();
                        after.Add(clock.Elapsed.TotalMilliseconds);
                    }
                    Assert.IsTrue(PhotoThumbnail.IsValid(album.Photos[had].Thumbnail), "with its print");
                    if (turn == 0 && !string.IsNullOrEmpty(_out))
                    {
                        Color32[] px = PhotoThumbnail.Decode(album.Photos[had].Thumbnail, out int w, out int h);
                        Write(px, w, h, "early-press-print.png");
                    }
                    // And the ordinary press at the same place, when all of it is known.
                    double until = Time.realtimeSinceStartupAsDouble + _photo.ShutterCooldownSeconds + 0.6d;
                    while (Time.realtimeSinceStartupAsDouble < until) { update(); yield return null; }
                    held.PressShutter();
                    clock.Restart();
                    update();
                    double ms = clock.Elapsed.TotalMilliseconds;
                    held.Release();
                    if (!camera.Model.IsLooking) known.Add(ms);
                    while (camera.Model.IsLooking) { update(); yield return null; }
                }
                else if (seals == 1) Assert.IsNull(camera.Model.LastKept, "a gull behind the cannery is not");
                held.PressRaise();
                update();
                held.Release();
                yield return new WaitForSecondsRealtime(_photo.ShutterCooldownSeconds + 0.1f);
            }
            camera.enabled = true;
            Assert.Greater(hidden, 0, "the gull behind the cannery was looked up at least once");
            double first = press[0];
            known.Sort();
            press.Sort();
            after.Sort();
            frames.Sort();
            string Of(List<double> of) { of.Sort(); return of.Count == 0 ? "-" : $"{of[of.Count / 2]:0.0}/{of[of.Count - 1]:0.0}"; }
            Debug.Log($"[early steps] middle/longest ms, frame by frame after the press: {string.Join(" ", steps.Select(Of))}; the frame that names it: {Of(naming)}, the first of all {firstNamed:0.0}");
            Debug.Log($"[early press] the press: middle {press[press.Count / 2]:0.0}, longest {string.Join(" ", press.Skip(press.Count - 5).Select(v => v.ToString("0.0")))} ms of {press.Count}, the first of all {first:0.0}; the same press with all known: middle {(known.Count > 0 ? known[known.Count / 2] : 0):0.0}, longest {(known.Count > 0 ? known[known.Count - 1] : 0):0.0} of {known.Count}; " +
                      $"the frames after: middle {after[after.Count / 2]:0.00}, longest {string.Join(" ", after.Skip(after.Count - 8).Select(v => v.ToString("0.0")))} ms of {after.Count}; named after {frames[frames.Count / 2]} frames, at most {frames[frames.Count - 1]}");
        }

        /// <summary>The real camera, by its keys: soft while it is up and a seal is in the frame; nothing once down.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator LoweringTheCameraEndsIt()
        {
            yield return Island();
            var host = Object.FindAnyObjectByType<SealHaulout>();
            Vector2 seal = _seen.Take(host.CopySightings(_seen)).First(s => s.Visible).WorldPosition;
            Transform player = GameServices.PlayerTransform;
            Vector2 stand = seal + new Vector2(-9.5f, 0f);
            player.position = new Vector3(stand.x, stand.y, player.position.z);
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = stand; body.linearVelocity = Vector2.zero; body.constraints = RigidbodyConstraints2D.FreezeAll; }
            Physics2D.SyncTransforms();
            host.Haulout = host.Haulout;
            yield return new WaitForSecondsRealtime(1.5f);
            PhotoSoftBackgroundDef shipped = PhotoSoftBackgroundDef.Load();
            PhotoSoftLook before = shipped.Look;
            shipped.Look = PhotoSoftLook.SoftAndCalm;
            if (PlayerPhotoCamera.Instance == null) PlayerPhotoCamera.Install();
            PlayerPhotoCamera camera = PlayerPhotoCamera.Instance;
            var held = new HeldCameraIntents();
            camera.Configure(_photo, held);
            try
            {
                held.PressRaise();
                yield return null;
                held.Release();
                double until = Time.realtimeSinceStartupAsDouble + 8d;
                while (Time.realtimeSinceStartupAsDouble < until && PhotoFocus.Amount < 1f)
                {
                    Vector2 off = seal - camera.Model.FrameFor(player.position).center;
                    held.HoldAim(off.magnitude < 0.5f ? Vector2.zero : off.normalized);
                    yield return null;
                }
                Assert.IsTrue(camera.Model.IsUp);
                Assert.AreEqual(1f, PhotoFocus.Amount, "a seal in the frame, in focus");
                Assert.Greater(PhotoFocus.PictureCount, 0);
                held.PressRaise();
                yield return null;
                held.Release();
                yield return null;
                Assert.IsFalse(PhotoFocus.IsLive, "nothing when the camera is down");
                Assert.AreEqual(0, PhotoFocus.PictureCount);
            }
            finally
            {
                shipped.Look = before;
                camera.enabled = false;
                camera.enabled = true;
                camera.Configure(_photo, null);
            }
        }
        /// <summary>The nearest place to <paramref name="from"/> that has just come dry.</summary>
        Vector2 Edge(Vector2 from)
        {
            ITidalTerrain ground = GameServices.TidalTerrain;
            for (float r = 3f; r < 60f; r += 0.5f)
                for (int k = 0; k < 48; k++)
                {
                    float a = k * Mathf.PI / 24f;
                    Vector2 p = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    float up = ground.ElevationAt(p) - _water.Level;
                    if (up > 0.03f && up < 0.12f) return p;
                }
            return from;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator WhatItCostsOnTheCard()
        {
            yield return Island();
            var host = Object.FindAnyObjectByType<SealHaulout>();
            int n = host.CopySightings(_seen);
            Vector2 seal = _seen.Take(n).First(s => s.Visible).WorldPosition;
            Look(seal);
            foreach (ProfilingSampler timer in PhotoSoftBackgroundFeature.Timers) timer.enableRecording = true;
            foreach ((int w, int h) in new[] { (1920, 1080), (3440, 1440) })
            {
                var target = new RenderTexture(w, h, 24);
                _made.Add(target);
                _camera.targetTexture = target;
                _camera.aspect = (float)w / h;
                foreach (var (look, kind) in Looks)
                    foreach (bool whole in new[] { false, true })
                    {
                        if (kind == PhotoSoftLook.Off && whole) continue;
                        PhotoSoftBackgroundDef def = Def(kind);
                        def.WholeView = whole;
                        Rect frame = FrameOn(seal);
                        var card = PhotoSoftBackgroundFeature.Timers.Select(_ => new List<double>()).ToArray();
                        var processor = new List<double>();
                        for (int f = 0; f < 150; f++)
                        {
                            int m = WildlifePresences.CopyInFrame(PhotoFocus.ReadFrame(def, frame), _scratch, _seen, true);
                            PhotoFocus.Step(_photo, def, seal, frame, _seen, m, Time.unscaledTime, 1f);
                            yield return null;
                            if (f < 20) continue;
                            // The card's clock answers only now and then: count the answers.
                            for (int k = 0; k < card.Length; k++)
                            {
                                double ms = PhotoSoftBackgroundFeature.Timers[k].gpuElapsedTime;
                                if (ms > 0d) card[k].Add(ms);
                            }
                            processor.Add(PhotoSoftBackgroundFeature.Timers.Sum(t => t.inlineCpuElapsedTime));
                        }
                        foreach (List<double> c in card) c.Sort();
                        double middle = card.Sum(c => c.Count > 0 ? c[c.Count / 2] : 0d), worst = card.Sum(c => c.Count > 0 ? c[c.Count - 1] : 0d);
                        processor.Sort();
                        Debug.Log($"[soft cost] {w}x{h} {look} {(whole ? "whole view" : "frame")}: card {middle:0.000} ms (worst {worst:0.000}; answers {string.Join("/", card.Select(c => c.Count))}), processor {processor[processor.Count / 2]:0.000} ms");
                    }
                _camera.targetTexture = null;
                yield return null;
            }
            foreach (ProfilingSampler timer in PhotoSoftBackgroundFeature.Timers) timer.enableRecording = false;

            // Which animals can be seen: twenty seconds of aiming at the seals and at a gull behind the cannery, and presses.
            Screen();
            SpriteRenderer bird = Gull(out _);
            foreach (Vector2 at in new[] { seal, (Vector2)bird.transform.position })
            {
                Look(at);
                yield return new WaitForSecondsRealtime(1f);
                PhotoFocus.Clear();
                var aiming = new List<double>();
                var press = new List<double>();
                var clock = new System.Diagnostics.Stopwatch();
                Rect about = FrameOn(at);
                double until = Time.realtimeSinceStartupAsDouble + 20d;
                int presses = 0;
                while (Time.realtimeSinceStartupAsDouble < until)
                {
                    int m = WildlifePresences.CopyInFrame(about, _scratch, _seen, true);
                    clock.Restart();
                    PhotoSeen.WhileAiming(_photo, at, about, _seen, m, Time.unscaledTime);
                    aiming.Add(clock.Elapsed.TotalMilliseconds);
                    if (Time.realtimeSinceStartupAsDouble > until - 18d + presses * 1.7d)
                    {
                        presses++;
                        m = WildlifePresences.CopyInFrame(about, _scratch, _seen, true);
                        clock.Restart();
                        PhotoSeen.AtThePress(_photo, at, about, _seen, m, Time.unscaledTime);
                        press.Add(clock.Elapsed.TotalMilliseconds);
                    }
                    yield return null;
                }
                aiming.Sort();
                press.Sort();
                Debug.Log($"[seen cost] at {(at == seal ? "the seals" : "the wall")}: aiming, {aiming.Count} frames: middle {aiming[aiming.Count / 2]:0.000} ms, the ten longest {string.Join(" ", aiming.Skip(aiming.Count - 10).Select(v => v.ToString("0.00")))} ms; {press.Count} presses: middle {press[press.Count / 2]:0.0}, longest {press[press.Count - 1]:0.0} ms");
            }
        }
    }
}
#endif