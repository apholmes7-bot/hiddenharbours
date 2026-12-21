using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The tavern's doorstep, in pictures.</b> An evidence run only, by name, into the folder named by
    /// <c>HH_MEDIA_DIR</c>; ignored everywhere else (CI has no graphics device). St Peters framed on the tavern's door at
    /// the game lens and closer: day, 20:50 and night, the door shut and held open, and a villager climbing the step and
    /// going in at 20:50. The save is never written (a no-op save stands in) and the real save's redirect is asserted first.
    /// </summary>
    public class ZzTavernDoorstepPlates
    {
        const string Scene = "StPeters";
        const string PlateDir = "zz-tavern-doorstep";
        const string DirEnv = "HH_MEDIA_DIR";
        const int Fps = 60;
        const int W = 1920, H = 1080;
        const int Timeout = 3_600_000;
        const int StudyDay = 1101;
        const float WalkSpeed = 1.4f;
        /// <summary>The game lens: 1080 px at 3 px per art pixel and 32 art pixels a metre.</summary>
        const float GameLens = 1080f / (3f * 32f);
        /// <summary>The camera stands this far up the screen from the door, metres, so the whole front is in.</summary>
        static readonly Vector2 CamFromDoor = new Vector2(0f, 2.0f);
        static readonly float[] StripAt = { 3.0f, 1.6f, 0.9f, 0.3f, -0.3f, -0.9f };

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        WharfNightStage _stage;
        bool _loadedAny, _introOnEntry;
        ISaveService _saveBefore;
        bool _saveSwapped;
        HiddenHarbours.Environment.EnvironmentService _env;
        IGameClock _clock;
        PlayerWalkController _player;
        Rigidbody2D _playerBody;
        CameraFollow _follow;
        RenderTexture _rt;
        Texture2D _read, _out;
        Color32[] _pixels;
        string _dir;
        readonly StringBuilder _log = new StringBuilder();
        double _spd;
        GameObject _anchor;
        bool _hidePlayer;
        BuildingInterior _tavern;
        DoorLeaf _door;
        VillagerRoutine _walker;
        float _hour;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            ShowThePlayer();
            if (_env != null) { _env.DevForceSeaState = false; _env = null; }
            if (_saveSwapped) { GameServices.Save = _saveBefore; _saveSwapped = false; }
            if (_read != null) Object.DestroyImmediate(_read);
            if (_out != null) Object.DestroyImmediate(_out);
            _read = null; _out = null; _pixels = null;
            if (_rt != null)
            {
                if (_stage?.Camera != null && _stage.Camera.targetTexture == _rt) _stage.Camera.targetTexture = null;
                _rt.Release();
                Object.DestroyImmediate(_rt);
                _rt = null;
            }
            if (_walker != null) WalkerRoster.Leave(_walker);
            _player = null; _playerBody = null; _clock = null; _follow = null; _anchor = null; _walker = null;
            if (_stage != null) { yield return _stage.TearDown(); _stage = null; }
            if (!_loadedAny) yield break;
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _introOnEntry;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _loadedAny = false;
            yield return null;
        }

        /// <summary>The times the doorstep is shown at: day, the dusk the clips film (20:50), and night.</summary>
        static readonly float[] Hours = { 14f, 20f + 50f / 60f, 23f };

        /// <summary>The closer look: half the game lens's height, so the step fills four times the screen.</summary>
        const float CloseLens = GameLens * 0.5f;

        /// <summary>Where the camera stands for the closer look, from the door: down the screen, on the step.</summary>
        static readonly Vector2 CloseFromDoor = new Vector2(0f, -0.6f);

        /// <summary>
        /// The doorstep at day, 20:50 and night, the door shut and the door open (a villager hidden in the doorway
        /// holds it open), at the game lens and closer; then a villager walking up the step and in at 20:50.
        /// </summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernDoorstep_Looks()
        {
            yield return Begin();
            _tavern = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                            .FirstOrDefault(b => b.GetComponent<TavernDoor>() != null);
            Assert.IsNotNull(_tavern, "no tavern in the scene");
            _door = _tavern.GetComponent<DoorLeaf>();
            Assert.IsNotNull(_door, "the tavern in the scene has no DoorLeaf");
            Vector2 doorAt = _tavern.DoorWorld;
            Vector2 away = doorAt + new Vector2(30f, -20f);
            Note($"door {Pt(doorAt)}");
            _walker = PickAWalker(doorAt);
            Assert.IsNotNull(_walker, "no villager on the roster");
            Note($"walker '{_walker.name}'");

            foreach (float h in Hours)
            {
                foreach (bool open in new[] { false, true })
                {
                    if (open) { ParkTheWalker(OutOf(0.3f)); ShowTheWalker(false); }
                    else ParkTheWalker(doorAt + new Vector2(-25f, -20f));
                    yield return Frame(doorAt + CamFromDoor, h, away, true);
                    if (!open) ParkTheWalker(doorAt + new Vector2(-25f, -20f));
                    else { ParkTheWalker(OutOf(0.3f)); ShowTheWalker(false); }
                    yield return Hold(150);
                    string tag = $"{Tag(h)}_{(open ? "open" : "shut")}";
                    SaveFrame(Path.Combine(_dir, $"step_{tag}_game.png"));
                    Note($"{tag}: openness {_door.Openness:0.00}, spill on {(_door.Spill != null && _door.Spill.activeInHierarchy)}");
                    yield return Camera(doorAt + CloseFromDoor, CloseLens);
                    yield return Hold(30);
                    SaveFrame(Path.Combine(_dir, $"step_{tag}_close.png"));
                }
            }

            // A villager up the step and in, at 20:50 (the clips' hour): she lands on the treads and the door opens.
            ParkTheWalker(doorAt + new Vector2(-25f, -20f));
            yield return Frame(doorAt + CamFromDoor, Hours[1], away, true);
            yield return WalkStrip(_walker.transform, 3.5f, -2.5f, "climb_2050", hideInside: true);
            Note($"after the climb: inside {_tavern.IsInside}, openness {_door.Openness:0.00}");
            Flush();
        }

        /// <summary>Compare the landing at game zoom, using the same camera and clock on both revisions.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernDoorstep_ShadowAtGameZoom()
        {
            yield return Begin();
            _tavern = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                            .FirstOrDefault(b => b.GetComponent<TavernDoor>() != null);
            Assert.IsNotNull(_tavern, "no tavern in the scene");
            Vector2 doorAt = _tavern.DoorWorld;
            Vector2 away = doorAt + new Vector2(30f, -20f);
            foreach (float hour in new[] { 10f, 16f, 21.5f })
            {
                yield return Frame(doorAt + CamFromDoor, hour, away, true);
                yield return Hold(3);
                SaveFrame(Path.Combine(_dir, $"tavern_{Tag(hour)}_game.png"));
                Note($"{Tag(hour)} door {Pt(doorAt)}, camera height {_stage.Camera.orthographicSize * 2f:0.00} m");
            }
            Flush();
        }

        /// <summary>Diagnosis: what lights the doorstep at night with the door open. Every scene light within 4 m of the
        /// door with its numbers, then the same frame with the door's light off, the lamp shadows off and the ground
        /// pools off, one at a time.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernDoorstep_LightDiagnosis()
        {
            yield return Begin();
            _tavern = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                            .FirstOrDefault(b => b.GetComponent<TavernDoor>() != null);
            _door = _tavern.GetComponent<DoorLeaf>();
            Vector2 doorAt = _tavern.DoorWorld;
            Vector2 away = doorAt + new Vector2(30f, -20f);
            _walker = PickAWalker(doorAt);
            ParkTheWalker(OutOf(0.3f)); ShowTheWalker(false);
            yield return Frame(doorAt + CamFromDoor, 23f, away, true);
            ParkTheWalker(OutOf(0.3f)); ShowTheWalker(false);
            yield return Hold(150);
            foreach (SceneLight l in Object.FindObjectsByType<SceneLight>(FindObjectsSortMode.None))
            {
                if (Vector2.Distance(l.WorldOrigin, doorAt) > 4f) continue;
                Note(string.Format(CultureInfo.InvariantCulture,
                    "light '{0}' at {1} active {2}: intensity {3:0.###}, reach {4:0.##}, height {5:0.##}, wall {6}, indoor {7}, bloom {8}",
                    PathOf(l.transform), Pt(l.WorldOrigin), l.isActiveAndEnabled, l.Intensity, l.ReachMetres, l.LampHeightMeters,
                    Pt(l.WallFacing), l.Indoor, l.DrawsBloom));
            }
            SaveFrame(Path.Combine(_dir, "diag_2300_open_all.png"));
            GameObject spill = _door.Spill;
            if (spill != null)
            {
                foreach (SceneLight l in spill.GetComponentsInChildren<SceneLight>(true)) l.enabled = false;
                yield return Hold(30);
                SaveFrame(Path.Combine(_dir, "diag_2300_open_nospill.png"));
                foreach (SceneLight l in spill.GetComponentsInChildren<SceneLight>(true)) l.enabled = true;
                yield return Hold(30);
            }
            var shadows = Object.FindFirstObjectByType<LampShadowSystem>();
            if (shadows != null) { shadows.enabled = false; yield return Hold(30); SaveFrame(Path.Combine(_dir, "diag_2300_open_noshadows.png")); shadows.enabled = true; yield return Hold(30); }
            var pools = Object.FindFirstObjectByType<LampPoolSystem>();
            if (pools != null) { pools.enabled = false; yield return Hold(30); SaveFrame(Path.Combine(_dir, "diag_2300_open_nopools.png")); pools.enabled = true; yield return Hold(30); }
            Note($"shadow system {(shadows != null)}, pool system {(pools != null)}");
            Flush();
        }

        /// <summary>Diagnosis: what draws the dark patch on the road below the step by day. The close frame at 14:00, then
        /// every renderer whose bounds hold a point on the patch switched off one at a time, with the patch's mean before
        /// and after, and the frame saved where switching it off brightens the patch.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernDoorstep_RoadPatchDiagnosis()
        {
            yield return Begin();
            _tavern = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                            .FirstOrDefault(b => b.GetComponent<TavernDoor>() != null);
            Assert.IsNotNull(_tavern, "no tavern in the scene");
            _door = _tavern.GetComponent<DoorLeaf>();
            Vector2 doorAt = _tavern.DoorWorld;
            Vector2 away = doorAt + new Vector2(30f, -20f);
            yield return Frame(doorAt + CamFromDoor, Hours[0], away, true);
            yield return Camera(doorAt + CloseFromDoor, CloseLens);
            yield return Hold(30);
            SaveFrame(Path.Combine(_dir, "patch_1400_all.png"));
            double inside = PatchMean(true), outside = PatchMean(false), band = BandMean();
            Note(string.Format(CultureInfo.InvariantCulture, "door {0}; patch mean {1:0.0}, road beside it {2:0.0}, grass band before the wall {3:0.0}",
                Pt(doorAt), inside, outside, band));
            // Every renderer near the door, not only those over the patch: a shadow drawn by a shader that moves its
            // caster's picture keeps the caster's bounds.
            var near = new Bounds(new Vector3(doorAt.x, doorAt.y - 1f, 0f), new Vector3(12f, 12f, 1000f));
            var hits = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                             .Where(r => r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff)
                             .Where(r => r.bounds.Intersects(near) && !(_walker != null && r.transform.IsChildOf(_walker.transform)) &&
                                         !(_player != null && r.transform.IsChildOf(_player.transform)))
                             .ToList();
            Note($"{hits.Count} renderer(s) within 6 m of {Pt(doorAt + Vector2.down)}");
            int saved = 0;
            foreach (Renderer r in hits)
            {
                Material m = r.sharedMaterial;
                string what = string.Format(CultureInfo.InvariantCulture,
                    "'{0}' {1} layer {2}/{3} mat '{4}' shader '{5}' bounds {6}..{7}",
                    PathOf(r.transform), r.GetType().Name, r.sortingLayerName, r.sortingOrder, m != null ? m.name : "-",
                    m != null && m.shader != null ? m.shader.name : "-", Pt(r.bounds.min), Pt(r.bounds.max));
                r.forceRenderingOff = true;
                yield return Hold(3);
                Render();
                double offIn = PatchMean(true), offOut = PatchMean(false);
                r.forceRenderingOff = false;
                double offBand = BandMean();
                Note(string.Format(CultureInfo.InvariantCulture, "{0}: off -> patch {1:0.0} ({2:+0.0;-0.0}), road beside {3:0.0} ({4:+0.0;-0.0}), wall band {5:0.0} ({6:+0.0;-0.0})",
                    what, offIn, offIn - inside, offOut, offOut - outside, offBand, offBand - band));
                if ((offIn - inside > 3.0 || offBand - band > 3.0) && saved < 6)
                {
                    r.forceRenderingOff = true;
                    yield return Hold(3);
                    SaveFrame(Path.Combine(_dir, $"patch_1400_off_{saved++}.png"));
                    r.forceRenderingOff = false;
                }
                yield return Hold(2);
            }
            // The sun shadows: a SpriteShadow draws through its own object, which a scene search does not return, so
            // each one installed on a caster near the door is quieted in turn.
            var shadows = new List<SpriteShadow>();
            if (SunCasterInstaller.Instance != null) shadows.AddRange(SunCasterInstaller.Instance.Installed);
            shadows.AddRange(Object.FindObjectsByType<SpriteShadow>(FindObjectsSortMode.None));
            foreach (SpriteShadow s in shadows.Where(s => s != null).Distinct())
            {
                if (Vector2.Distance(s.transform.position, doorAt) > 8f || !s.IsDrawing) continue;
                s.Quiet = true;
                yield return Hold(3);
                Render();
                double offIn = PatchMean(true), offBand = BandMean();
                s.Quiet = false;
                Note(string.Format(CultureInfo.InvariantCulture, "sun shadow of '{0}' at {1} quiet -> patch {2:0.0} ({3:+0.0;-0.0}), wall band {4:0.0} ({5:+0.0;-0.0})",
                    PathOf(s.transform), Pt(s.transform.position), offIn, offIn - inside, offBand, offBand - band));
                if ((offIn - inside > 3.0 || offBand - band > 3.0) && saved < 6)
                {
                    s.Quiet = true;
                    yield return Hold(3);
                    SaveFrame(Path.Combine(_dir, $"patch_1400_noshadow_{saved++}.png"));
                    s.Quiet = false;
                }
                yield return Hold(2);
            }
            foreach (Behaviour system in new Behaviour[]
                     {
                         Object.FindFirstObjectByType<LampShadowSystem>(), Object.FindFirstObjectByType<LampPoolSystem>(),
                         Object.FindFirstObjectByType<CloudShadowSystem>(),
                     })
            {
                if (system == null) continue;
                system.enabled = false;
                yield return Hold(10);
                Render();
                Note(string.Format(CultureInfo.InvariantCulture, "system {0} off -> patch {1:0.0}, road beside {2:0.0}",
                    system.GetType().Name, PatchMean(true), PatchMean(false)));
                system.enabled = true;
                yield return Hold(10);
            }
            Flush();
        }

        /// <summary>The day hours the step's sun shadow is judged at: morning, the afternoon the clips film, late afternoon.</summary>
        static readonly float[] DayHours = { 9f, 14f, 17.5f };

        /// <summary>
        /// The step's sun shadow by day: at 09:00, 14:00 and 17:30, at the game lens and closer, the tavern shell's shadow
        /// as the game now casts it (its cast floor at the front wall's foot) and, the same frame, with the floor taken off
        /// (how it cast before). Logs the patch on the road below the step and the band before the wall each way.
        /// </summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernStepShadow_Day()
        {
            yield return Begin();
            _tavern = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                            .FirstOrDefault(b => b.GetComponent<TavernDoor>() != null);
            Assert.IsNotNull(_tavern, "no tavern in the scene");
            _door = _tavern.GetComponent<DoorLeaf>();
            Vector2 doorAt = _tavern.DoorWorld;
            Vector2 away = doorAt + new Vector2(30f, -20f);
            Assert.IsNotNull(SunCasterInstaller.Instance, "no sun caster installer in the running game");
            SpriteShadow shell = SunCasterInstaller.Instance.Installed
                .FirstOrDefault(s => s != null && s.transform == _tavern.transform);
            Assert.IsNotNull(shell, "the tavern shell has no installed sun shadow");
            float floor = shell.CastFloorBelowPivot;
            Assert.IsFalse(float.IsInfinity(floor), "the installer did not hand the tavern shell its cast floor");
            int floored = SunCasterInstaller.Instance.Installed.Count(s => s != null && !float.IsInfinity(s.CastFloorBelowPivot));
            Note(string.Format(CultureInfo.InvariantCulture, "door {0}; shell at {1}; cast floor {2:0.#####} below the pivot; casters with a floor: {3}",
                Pt(doorAt), Pt(_tavern.transform.position), floor, floored));
            foreach (float h in DayHours)
            {
                yield return Frame(doorAt + CamFromDoor, h, away, true);
                yield return Hold(150);
                foreach (bool after in new[] { true, false })
                {
                    shell.CastFloorBelowPivot = after ? floor : float.PositiveInfinity;
                    yield return Hold(10);
                    SaveFrame(Path.Combine(_dir, $"stepshadow_{Tag(h)}_{(after ? "after" : "before")}_game.png"));
                }
                yield return Camera(doorAt + CloseFromDoor, CloseLens);
                yield return Hold(30);
                foreach (bool after in new[] { true, false })
                {
                    shell.CastFloorBelowPivot = after ? floor : float.PositiveInfinity;
                    yield return Hold(10);
                    SaveFrame(Path.Combine(_dir, $"stepshadow_{Tag(h)}_{(after ? "after" : "before")}_close.png"));
                    Note(string.Format(CultureInfo.InvariantCulture, "{0} {1}: patch below the step {2:0.0}, road beside it {3:0.0}, band before the wall {4:0.0}",
                        Tag(h), after ? "after " : "before", PatchMean(true), PatchMean(false), BandMean()));
                }
                shell.CastFloorBelowPivot = floor;
            }
            Flush();
        }

        /// <summary>The close frame's mean brightness on the dark patch below the step (screen x 830..1060, y 800..930 from
        /// the top) or on the road east of the lamp post (x 1260..1460, same rows).</summary>
        double PatchMean(bool onPatch)
        {
            int w = _rt.width, h = _rt.height, x0 = onPatch ? 830 : 1260, x1 = onPatch ? 1060 : 1460;
            double sum = 0; int n = 0;
            for (int y = 800; y < 930; y++)
                for (int x = x0; x < x1; x++)
                {
                    Color32 p = _pixels[(h - 1 - y) * w + x];
                    sum += (p.r + p.g + p.b) / 3.0; n++;
                }
            return sum / n;
        }

        /// <summary>The close frame's mean brightness on the grass before the front wall west of the step (screen x 300..700,
        /// y 470..600 from the top).</summary>
        double BandMean()
        {
            int w = _rt.width, h = _rt.height;
            double sum = 0; int n = 0;
            for (int y = 470; y < 600; y++)
                for (int x = 300; x < 700; x++)
                {
                    Color32 p = _pixels[(h - 1 - y) * w + x];
                    sum += (p.r + p.g + p.b) / 3.0; n++;
                }
            return sum / n;
        }

        static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;

        void Probe(string what, bool save = true)
        {
            Render();
            int w = _rt.width, h = _rt.height;
            // the top step under the doorway: screen x 910..1000, y 735..775 from the top
            double r = 0, g = 0, b = 0; int n = 0;
            for (int y = 735; y < 775; y++)
                for (int x = 910; x < 1000; x++)
                {
                    Color32 p = _pixels[(h - 1 - y) * w + x];
                    r += p.r; g += p.g; b += p.b; n++;
                }
            Note(string.Format(CultureInfo.InvariantCulture, "{0}: step mean ({1:0.0}, {2:0.0}, {3:0.0}); openness {4:0.00}", what, r / n, g / n, b / n, _door.Openness));
            if (save) SaveFrame(System.IO.Path.Combine(_dir, "probe_" + what.Replace(' ', '-').Replace("+", "and").Replace(",", "") + ".png"));
        }

        VillagerRoutine PickAWalker(Vector2 near)
        {
            VillagerRoutine best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < WalkerRoster.Count; i++)
            {
                VillagerRoutine v = WalkerRoster.Get(i);
                if (v == null || v.IsAway || !v.gameObject.activeInHierarchy) continue;
                float d = Vector2.Distance(v.transform.position, near);
                if (d < bestD) { bestD = d; best = v; }
            }
            if (best == null) return null;
            // Her day stops here so the plate can walk her; she stays on the roster so the door sees her.
            best.enabled = false;
            WalkerRoster.Join(best);
            ShowTheWalker(true);
            return best;
        }

        void ShowTheWalker(bool show)
        {
            if (_walker == null) return;
            foreach (Renderer r in _walker.GetComponentsInChildren<Renderer>(true))
            {
                r.forceRenderingOff = !show;
                if (show && r is SpriteRenderer sr && !sr.enabled) sr.enabled = true;
            }
        }

        void ParkTheWalker(Vector2 at)
        {
            if (_walker == null) return;
            _walker.transform.position = new Vector3(at.x, at.y, _walker.transform.position.z);
            ShowTheWalker(true);
        }

        Vector2 OutOf(float along)
        {
            InteriorFootprint fp = _tavern.Footprint;
            Vector2 door = fp.WorldToModel(_tavern.DoorWorld);
            float outward = fp.DoorSign >= 0f ? 1f : -1f;
            return fp.ModelToWorld(door + new Vector2(0f, outward * along));
        }

        IEnumerator WalkStrip(Transform who, float from, float to, string name, bool hideInside)
        {
            // A picture at each of the strip's places on the walk, and one each time the drawn door picture
            // changes (so every swing position, opening and shutting, is caught), numbered in time order.
            bool isPlayer = _player != null && who == _player.transform;
            float at = from, dir = Mathf.Sign(to - from);
            int shot = 0, seq = 0, lastFrame = -2;
            float[] marks = dir < 0f ? StripAt : StripAt.Reverse().ToArray();
            Place(who, OutOf(at), isPlayer);
            yield return null;
            void Take(string why)
            {
                SaveFrame(Path.Combine(_dir, $"{name}_{seq:00}.png"));
                Note($"{name}_{seq:00} ({why}): {(isPlayer ? "player" : "villager")} {at:0.00} m out; openness {_door.Openness:0.00}, " +
                     $"frame {_door.Frame}, leaf drawn {_door.Leaf.enabled}, light {(_door.Spill != null && _door.Spill.activeInHierarchy)}, " +
                     $"inside {_tavern.IsInside}");
                seq++;
            }
            for (int guard = 0; guard < 2000 && (to - at) * dir > 0f; guard++)
            {
                float was = at;
                at = dir > 0f ? Mathf.Min(to, at + WalkSpeed / Fps) : Mathf.Max(to, at - WalkSpeed / Fps);
                Place(who, OutOf(at), isPlayer);
                if (hideInside) ShowTheWalker(at > -_door.Def.SweepInMetres * 0.8f);
                _clock.SeekTo(At(_hour));
                yield return null;
                bool taken = false;
                int drawn = _door.Leaf.enabled ? _door.Frame : -1;
                if (drawn != lastFrame) { lastFrame = drawn; Take($"door picture {drawn}"); taken = true; }
                while (shot < marks.Length && (was - marks[shot]) * (at - marks[shot]) <= 0f)
                {
                    if (!taken) { Take($"mark {marks[shot]:0.0}"); taken = true; }
                    shot++;
                }
            }
            for (int i = 0; i < 120; i++)
            {
                _clock.SeekTo(At(_hour)); Place(who, OutOf(at), isPlayer); yield return null;
                int drawn = _door.Leaf.enabled ? _door.Frame : -1;
                if (drawn != lastFrame) { lastFrame = drawn; Take($"door picture {drawn}"); }
            }
            Take("after");
        }
        void Place(Transform who, Vector2 at, bool isPlayer)
        {
            if (isPlayer) { PutThePlayerAt(at); return; }
            who.position = new Vector3(at.x, at.y, who.position.z);
        }

        IEnumerator Hold(int frames, Vector2? playerAt = null)
        {
            for (int i = 0; i < frames; i++)
            {
                if (playerAt.HasValue) PutThePlayerAt(playerAt.Value);
                _clock.SeekTo(At(_hour));
                yield return null;
                ForceHidden();
            }
        }

        // ------------------------------------------------------------------------------------------ harness

        IEnumerator Begin()
        {
            string root = System.Environment.GetEnvironmentVariable(DirEnv);
            if (string.IsNullOrEmpty(root)) Assert.Ignore($"films only into a folder named by {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            LogAssert.ignoreFailingMessages = true;
            string active = SaveStore.ActivePath;
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(active), "the real save must never be active");
            Assert.IsTrue(Path.GetFullPath(active).StartsWith(@"D:\hh-boxes\", System.StringComparison.OrdinalIgnoreCase), "save not box-local: " + active);
            _dir = root;
            Directory.CreateDirectory(_dir);
            Note($"active save {active}");

            if (!_loadedAny) _introOnEntry = GameServices.OpeningCinematicRunning;
            _loadedAny = true;
            _saveBefore = GameServices.Save;
            GameServices.Save = new PlateSave();
            _saveSwapped = true;
            _stage = new WharfNightStage(Scene, PlateDir);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            if (GameServices.Clock == null)
            {
                var live = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
                if (live != null) { GameServices.Clock = live; if (GameServices.Config == null) GameServices.Config = live.Config; }
            }
            _clock = GameServices.Clock;
            Assert.IsNotNull(_clock, "harness: no clock");
            Assert.IsNotNull(GameServices.Config, "harness: no config");
            _clock.IsHeld = false;
            _clock.IsPaused = false;
            _clock.TimeScale = 1f;
            _spd = GameServices.Config.SecondsPerDay;
            _env = GameServices.Environment as HiddenHarbours.Environment.EnvironmentService;
            Assert.IsNotNull(_env, "harness: no environment service");
            _env.DevForceSeaState = true;
            _env.DevSeaState01 = 0f;
            for (int f = 0; f < 240 && _player == null; f++)
            {
                Transform published = GameServices.PlayerTransform;
                _player = published != null ? published.GetComponent<PlayerWalkController>() : null;
                if (_player == null) yield return null;
            }
            Assert.IsNotNull(_player, "harness: no on-foot player");
            _playerBody = _player.GetComponent<Rigidbody2D>();
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f != null) _follow = f;
            Time.captureFramerate = Fps;
            _hour = 12f;
            yield return SeekHour(12f, 60);
        }

        double At(float hour) => (StudyDay + hour / 24.0) * _spd;

        IEnumerator SeekHour(float hour, int frames)
        {
            _hour = hour;
            _clock.SeekTo(At(hour));
            for (int i = 0; i < frames; i++) { _clock.SeekTo(At(hour)); yield return null; ForceHidden(); }
        }

        void PutThePlayerAt(Vector2 at)
        {
            if (_playerBody != null) { _playerBody.linearVelocity = Vector2.zero; _playerBody.position = at; }
            Vector3 was = _player.transform.position;
            _player.transform.position = new Vector3(at.x, at.y, was.z);
        }

        IEnumerator Frame(Vector2 c, float h, Vector2 playerAt, bool hidePlayer)
        {
            HideThePlayer(hidePlayer);
            PutThePlayerAt(playerAt);
            yield return SeekHour(h - 0.05f, 20);
            PutThePlayerAt(playerAt);
            yield return Camera(c, GameLens);
            yield return SeekHour(h, 240);   // the tavern lamps' own real-second clock check runs inside this
        }

        IEnumerator Camera(Vector2 at, float worldHeight)
        {
            if (_rt == null)
            {
                yield return _stage.FrameOn(at);
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
                _stage.Camera.targetTexture = _rt;
            }
            if (_anchor == null) _anchor = _stage.Track(new GameObject("ClipAnchor"));
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            _follow.Target = _anchor.transform;
            _follow.Smooth = 1000f;
            Time.timeScale = 1f;
            _follow.SetFraming(worldHeight, 0f);
            for (int f = 0; f < 20; f++) { yield return null; ForceHidden(); }
        }

        void Render()
        {
            UnityEngine.Camera cam = _stage.Camera;
            cam.Render();
            int w = _rt.width, h = _rt.height;
            if (_read == null) _read = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true);
            if (_pixels == null) _pixels = new Color32[w * h];
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            _read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _read.Apply(false);
            RenderTexture.active = prev;
            Color[] px = _read.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b);
                c = c.gamma;
                _pixels[i] = new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f),
                                         (byte)Mathf.RoundToInt(c.b * 255f), 255);
            }
        }

        Color32[] SaveFrame(string path)
        {
            Render();
            if (_out == null) _out = new Texture2D(_rt.width, _rt.height, TextureFormat.RGBA32, false);
            _out.SetPixels32(_pixels);
            _out.Apply(false);
            File.WriteAllBytes(path, _out.EncodeToPNG());
            return (Color32[])_pixels.Clone();
        }

        void HideThePlayer(bool hide)
        {
            _hidePlayer = hide;
            if (!hide) { ShowThePlayer(); return; }
            ForceHidden();
        }

        void ForceHidden()
        {
            if (_player == null || !_hidePlayer) return;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        }

        void ShowThePlayer()
        {
            _hidePlayer = false;
            if (_player != null) foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
        }

        static string Tag(float h)
        {
            int m = Mathf.RoundToInt(Mathf.Repeat(h, 24f) * 60f);
            return $"{m / 60:00}{m % 60:00}";
        }

        static string Pt(Vector2 p) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00})", p.x, p.y);

        void Note(string s) => _log.AppendLine(s);

        void Flush()
        {
            if (_dir != null) File.WriteAllText(Path.Combine(_dir, $"log-{TestContext.CurrentContext.Test.Name}.txt"), _log.ToString(), new UTF8Encoding(false));
        }
    }
}
