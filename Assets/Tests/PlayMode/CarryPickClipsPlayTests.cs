using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The real player in St Peters plays the two clips the game now wires: a press at the real oyster bed at
    /// a low-water moment of the real tide plays <c>pickShell</c> facing the bed (the shellfish is in his hand
    /// the same frame, as before), and a test-only box that needs both hands plays the two-hand lift, idle
    /// and set-down through the real hands. With <c>HH_CARRY_PICK_PLATES=1</c> and a graphics device each
    /// case also writes native and 4x plates to <c>HH_CARRY_PICK_PLATES_OUT</c> (under the project).
    /// </summary>
    public class CarryPickClipsPlayTests
    {
        private const string SceneName = "StPeters";
        private const string BedId = "pickingbed.st_peters_west_trail_oysters";
        private const double ScanStepSeconds = 30d;
        private const double ScanSpanDays = 3d;
        private const float TideMarginMetres = 0.05f;
        private const float StandNorthOfBedMetres = 0.5f;
        private const string PlateGate = "HH_CARRY_PICK_PLATES";
        private const int CropPx = 96, Zoom = 4;

        private WharfNightStage _stage;
        private ISaveService _previousSave;
        private ILicenseService _previousLicences;

        private sealed class MemorySave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private sealed class AllLicences : ILicenseService
        {
            public bool IsLicensed(string licenseId) => true;
            public void Grant(string licenseId) { }
            public int Count => 1;
        }

        /// <summary>A test-only load that takes both hands (its own data says so), drawn as a flat box.</summary>
        private sealed class TwoHandTestBox : MonoBehaviour, ICarriable, IHandsNeeded
        {
            public int HandsNeeded => 2;
            public string DefId => "test.two_hand_box";
            public bool IsCarriable => true;
            public Transform Transform => this != null ? transform : null;
            public int BakedFacings => 0;
            public void ShowFacing(int facingIndex) { }
            public void RideSortingBand(int sortingLayerId, int sortingOrder)
            {
                var sr = GetComponent<SpriteRenderer>();
                if (sr == null) return;
                sr.sortingLayerID = sortingLayerId;
                sr.sortingOrder = sortingOrder;
            }
            public void OnLifted(ICarrier carrier) { }
            public void OnPlaced() { }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            PickingBedRegistry.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            GameServices.Save = _previousSave;
            GameServices.Licenses = _previousLicences;
            yield return null;
        }

        private IEnumerator LoadStPeters(MemorySave save)
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must redirect the save");
            _previousSave = GameServices.Save;
            _previousLicences = GameServices.Licenses;
            GameServices.Save = save;
            _stage = new WharfNightStage(SceneName, "carry-pick");
            yield return _stage.Load();
            for (int i = 0; i < 2; i++) yield return null;
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.Save = save;
            GameServices.Licenses = new AllLicences();
            yield return null;
            Assert.IsNotNull(GameServices.Clock, "the island core wired no clock");
            Assert.IsNotNull(GameServices.Environment, "the island core wired no environment");
            Assert.IsNotNull(GameServices.Config, "the island core wired no GameConfig");
            Assert.IsTrue(GameServices.Config.MeshFishingAndDig, "the shipped config plays the mesh dig and pick");
            GameServices.Clock.IsPaused = true;
        }

        private static void Teleport(PlayerWalkController walk, Vector2 at)
        {
            var body = walk.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            walk.transform.position = new Vector3(at.x, at.y, walk.transform.position.z);
        }

        private static DeckRiderMeshPresenter Presenter()
        {
            Assert.IsNotNull(GameServices.PlayerTransform, "the player is published");
            var p = GameServices.PlayerTransform.GetComponentInChildren<DeckRiderMeshPresenter>();
            Assert.IsNotNull(p, "the player carries the mesh presenter");
            return p;
        }

        private static string Drawn(DeckRiderMeshPresenter p) =>
            p.AshoreFigure != null ? p.AshoreFigure.DrawnStateKey : null;

        // ---- the pick -------------------------------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator APressAtTheRealOysterBed_PlaysPickShellFacingTheBed_AndTheCatchLandsAtOnce()
        {
            bool plates = PlatesWanted();
            var save = new MemorySave();
            if (save.Current.OwnedGear == null) save.Current.OwnedGear = new List<string>();
            save.Current.OwnedGear.Add(PlayerGear.BucketId);
            yield return LoadStPeters(save);

            IGameClock clock = GameServices.Clock;
            IEnvironmentService env = GameServices.Environment;
            var host = Object.FindAnyObjectByType<PickingBedHost>();
            Assert.IsNotNull(host, "StPeters.unity carries the picking beds host");
            PickingBedSite site = null;
            foreach (PickingBedSite s in host.Sites) if (s.Bed != null && s.Bed.Id == BedId) site = s;
            Assert.IsNotNull(site, BedId);
            PickingBedDef bed = site.Bed;

            double low = Scan(env, clock.TotalSeconds, t => env.WaterLevelAt(t) < bed.UncoveredBelowMetres - TideMarginMetres);
            clock.SeekTo(low);
            yield return null;

            var walk = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk);
            var animator = walk.GetComponentInChildren<PlayerFishingAnimator>();
            Assert.IsNotNull(animator, "the player carries the fishing animator (it plays the dig and the pick)");
            Vector2 bedAt = site.transform.position;
            Vector2 stand = bedAt + new Vector2(0f, StandNorthOfBedMetres);   // the bed to his south: he faces the camera
            Teleport(walk, stand);
            for (int i = 0; i < 4; i++) yield return null;
            DeckRiderMeshPresenter presenter = Presenter();
            Assert.AreNotEqual(PlayerFishingAnimMath.PickStateKey, Drawn(presenter), "not picking before the press");

            if (plates) yield return _stage.FrameOn(stand + Vector2.up * 0.6f);

            var actor = new InteractActor((Vector2)walk.transform.position, Vector2.zero, InteractContext.OnFoot);
            Assert.IsTrue(site.IsUncoveredNow(), "the bed is bare at low water");
            Assert.IsTrue(InteractResolver.TryResolveNow(actor, 360f, out IInteractable first), "nothing to press");
            Assert.AreSame(site, first, $"the press goes to the bed, not {first?.Id}");
            first.Interact(actor);
            Assert.IsTrue(GameServices.CatchHands.TryPeekHand(out CatchItem inHand), "the pick is instant: nothing in his hand");
            Assert.AreEqual(bed.Species.Id, inHand.SpeciesId);
            Assert.IsTrue(animator.PickPlaying, "the kept pick started the pick clip");

            yield return null;
            Assert.AreEqual(PlayerFishingAnimMath.PickStateKey, Drawn(presenter), "the real player draws pickShell");
            CharacterSkinDef skin = presenter.AshoreFigure.SkinDef;
            Assert.IsNotNull(skin, "the player has a skin");
            Assert.IsTrue(animator.TryMeshPose(skin, out string key, out int f0, out float heading));
            Assert.AreEqual(PlayerFishingAnimMath.PickStateKey, key);
            Assert.AreEqual(180f, Mathf.Repeat(heading, 360f), 1f, "facing the bed, due south of him");

            int lastFrame = f0, frames = 0;
            float started = Time.realtimeSinceStartup;
            int plateIndex = 0;
            while (animator.PickPlaying && Time.realtimeSinceStartup - started < 10f)
            {
                yield return null;
                if (!animator.PickPlaying) break;
                Assert.AreEqual(PlayerFishingAnimMath.PickStateKey, Drawn(presenter), "through the whole pick");
                int frame = presenter.AshoreFigure.DrawnFrame;
                Assert.GreaterOrEqual(frame, lastFrame, "the pick runs forward");
                lastFrame = frame;
                frames++;
                if (plates && plateIndex < 3 && frame >= (plateIndex + 1) * 6)
                {
                    WritePlates($"pick-f{frame:00}", stand);
                    plateIndex++;
                }
            }
            Assert.IsFalse(animator.PickPlaying, "the pick ended within its timing");
            Assert.Greater(frames, 0);
            Assert.AreEqual(skin.TryGetClip(key, out var clip) ? clip.FrameCount - 1 : -1, lastFrame, "the last frame was reached");
            yield return null;
            Assert.AreNotEqual(PlayerFishingAnimMath.PickStateKey, Drawn(presenter), "back to his gait");
        }

        // ---- the two-hand carry ---------------------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator ATwoHandedTestBox_PlaysTheLift_TheTwoHandIdle_AndTheSetDown()
        {
            bool plates = PlatesWanted();
            yield return LoadStPeters(new MemorySave());
            IGameClock clock = GameServices.Clock;
            var walk = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk);
            var hands = GameServices.Hands as CarryHands;
            Assert.IsNotNull(hands, "the player's hands are published");
            var table = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
            Assert.IsNotNull(table);
            DeckRiderMeshPresenter presenter = Presenter();
            for (int i = 0; i < 4; i++) yield return null;
            CharacterSkinDef skin = presenter.EffectiveSkin;
            Assert.IsNotNull(skin, "the player has a skin");
            Assert.IsTrue(skin.TryGetClip(table.TwoHandLiftState, out var liftClip), "the player carries the lift");
            Assert.IsTrue(skin.TryGetClip(table.TwoHandSetState, out var setClip), "the player carries the set-down");
            double liftSeconds = liftClip.FrameCount / (double)liftClip.FramesPerSecond;
            double setSeconds = setClip.FrameCount / (double)setClip.FramesPerSecond;

            // Stand him still first: the spawn can hand over a figure still in its arrival stride.
            var sprite = walk.GetComponentInChildren<IsoCharacterSprite>();
            Vector2 at = walk.transform.position;
            for (int i = 0; i < 300 && sprite != null && sprite.Gait != CharacterGait.Idle; i++)
            {
                Teleport(walk, at);
                yield return null;
            }
            Assert.IsTrue(sprite == null || sprite.Gait == CharacterGait.Idle, $"he never stood still: gait {sprite?.Gait}");
            if (plates) yield return _stage.FrameOn(at + Vector2.up * 0.6f);

            var boxGo = _stage.Track(new GameObject("TwoHandTestBox"));
            boxGo.transform.position = at;
            var sr = boxGo.AddComponent<SpriteRenderer>();
            sr.sprite = _stage.Track(FlatBox());
            var box = boxGo.AddComponent<TwoHandTestBox>();

            Assert.AreEqual(TwoHandBeat.None, presenter.TwoHandBeatNow, "nothing in both hands before the pick-up");
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(box), "the empty hands take the box");
            Assert.IsTrue(TwoHandCarryClips.OneThingInBothHands(hands), "one thing in both hands");
            yield return null;
            Assert.AreEqual(TwoHandBeat.Lift, presenter.TwoHandBeatNow,
                $"gait {(sprite != null ? sprite.Gait.ToString() : "?")}, not drawing: {presenter.NotDrawingReason}, drawn {Drawn(presenter)}");
            Assert.AreEqual(table.TwoHandLiftState, Drawn(presenter), "the lift plays on the pick-up");
            double t0 = clock.TotalSeconds;
            CharacterCarryPoseDef.Row row = table.TwoHandItem;

            // The reach: his hands are not on it yet, so it lies on the ground in front of him, drawn.
            AssertLoadAt(presenter, box, row, resting: true, "lift f0");
            Assert.IsTrue(sr.enabled && sr.sprite != null, "the box is drawn through the lift");
            clock.SeekTo(t0 + FrameSeconds(liftClip, table.TwoHandLiftGripFrame - 2));
            yield return null;
            Assert.Less(presenter.AshoreFigure.DrawnFrame, table.TwoHandLiftGripFrame);
            Assert.IsTrue(hands.TwoHandLoadResting, "before the grip frame it rests");
            AssertLoadAt(presenter, box, row, resting: true, "lift reach");
            float groundY = box.transform.position.y;
            if (plates) WritePlates("carry-lift-reach", at);

            // The rise: from the grip frame it goes up with his hands.
            clock.SeekTo(t0 + FrameSeconds(liftClip, 11));
            yield return null;
            Assert.AreEqual(table.TwoHandLiftState, Drawn(presenter), "mid-lift");
            Assert.GreaterOrEqual(presenter.AshoreFigure.DrawnFrame, table.TwoHandLiftGripFrame);
            Assert.IsFalse(hands.TwoHandLoadResting);
            AssertLoadAt(presenter, box, row, resting: false, "lift rise");
            Assert.Greater(box.transform.position.y, groundY + 0.02f, "it rose off the ground with his hands");
            if (plates) WritePlates("carry-lift-mid", at);

            clock.SeekTo(t0 + liftSeconds + 0.05);
            yield return null;
            Assert.AreEqual(TwoHandBeat.Hold, presenter.TwoHandBeatNow);
            Assert.AreEqual(table.TwoHandIdleState, Drawn(presenter), "holding it, standing: the two-hand idle");
            AssertLoadAt(presenter, box, row, resting: false, "two-hand idle");
            if (plates) WritePlates("carry-idle", at);

            // A few steps east: the two-hand walk, the box still between his hands.
            float wasScale = Time.timeScale;
            Time.timeScale = 1f;
            var body = walk.GetComponent<Rigidbody2D>();
            Vector2 p = at;
            bool walking = false;
            for (int i = 0; i < 60 && !walking; i++)
            {
                p += Vector2.right * WalkMetresPerFrame;
                Teleport(walk, p);
                if (body != null) body.linearVelocity = Vector2.right * WalkMetresPerSecond;
                yield return null;
                walking = Drawn(presenter) == table.TwoHandWalkState;
            }
            Assert.IsTrue(walking, $"walking with it: drawn {Drawn(presenter)}, gait {sprite?.Gait}");
            AssertLoadAt(presenter, box, row, resting: false, "two-hand walk");
            if (plates) WritePlates("carry-walk", p);
            for (int i = 0; i < 300 && sprite != null && sprite.Gait != CharacterGait.Idle; i++)
            {
                Teleport(walk, p);
                yield return null;
            }
            Time.timeScale = wasScale;
            yield return null;
            Assert.AreEqual(table.TwoHandIdleState, Drawn(presenter), "standing again");

            // The set-down: the box stays in his hands until the release frame, then lies where it was put.
            Vector3 feet = walk.transform.position;
            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(box), "set down at his feet");
            yield return null;
            Assert.AreEqual(TwoHandBeat.Set, presenter.TwoHandBeatNow);
            Assert.AreEqual(table.TwoHandSetState, Drawn(presenter), "the set-down plays on putting it down");
            Assert.IsFalse(TwoHandCarryClips.OneThingInBothHands(hands), "the hands are empty at once (the rules unchanged)");
            Assert.AreSame(box, hands.SettlingLoad, "its picture follows his hands");
            AssertLoadAt(presenter, box, row, resting: false, "set f0");
            double t1 = clock.TotalSeconds;
            clock.SeekTo(t1 + FrameSeconds(setClip, 4));
            yield return null;
            Assert.Less(presenter.AshoreFigure.DrawnFrame, table.TwoHandSetReleaseFrame);
            AssertLoadAt(presenter, box, row, resting: false, "set lowering");
            if (plates) WritePlates("carry-set-mid", p);

            clock.SeekTo(t1 + FrameSeconds(setClip, table.TwoHandSetReleaseFrame));
            yield return null;
            Assert.GreaterOrEqual(presenter.AshoreFigure.DrawnFrame, table.TwoHandSetReleaseFrame);
            Assert.IsNull(hands.SettlingLoad, "released at the release frame");
            Assert.Less(Vector2.Distance(box.transform.position, feet), 1e-3f, "it lies exactly where the hands put it");
            if (plates) WritePlates("carry-set-released", p);

            clock.SeekTo(t1 + setSeconds + 0.05);
            yield return null;
            Assert.AreEqual(TwoHandBeat.None, presenter.TwoHandBeatNow);
            Assert.AreNotEqual(table.TwoHandSetState, Drawn(presenter), "the set-down ran once and handed back");
            Assert.AreNotEqual(table.TwoHandIdleState, Drawn(presenter));
            Assert.Less(Vector2.Distance(box.transform.position, feet), 1e-3f, "still where it was put");
        }

        private const float WalkMetresPerSecond = 1.2f;
        private const float WalkMetresPerFrame = 0.02f;

        /// <summary>The middle of a clip frame's span on the game clock, from the clip's start.</summary>
        private static double FrameSeconds(CharacterSkinDef.SkinClip clip, int frame) => (frame + 0.5) / clip.FramesPerSecond;

        /// <summary>The box's pivot is the row's pivot on the frame the figure drew: between the two hand
        /// sockets (less the grip height), or the rest grip on the ground.</summary>
        private static void AssertLoadAt(DeckRiderMeshPresenter presenter, TwoHandTestBox box,
                                         CharacterCarryPoseDef.Row row, bool resting, string when)
        {
            IsoCharacterFigureRenderer figure = presenter.AshoreFigure;
            Assert.IsNotNull(figure, when + ": the mesh figure draws him");
            CharacterSkinDef skin = figure.SkinDef;
            Assert.IsTrue(figure.TryBonePoint(skin.IndexOfBone(row.SocketLeft), out Vector3 l), when);
            Assert.IsTrue(figure.TryBonePoint(skin.IndexOfBone(row.SocketRight), out Vector3 r), when);
            Vector3 want = figure.FacetTransform.localToWorldMatrix.MultiplyPoint3x4(
                TwoHandCarryClips.PivotInFigure(l, r, in row, resting));
            Vector2 got = box.transform.position;
            Assert.Less(Vector2.Distance(got, want), 2e-3f, $"{when}: the box at {got}, the row puts it at {(Vector2)want}");
        }
        // ---- helpers --------------------------------------------------------------------------------

        private static bool PlatesWanted()
        {
            if (System.Environment.GetEnvironmentVariable(PlateGate) != "1") return false;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            return true;
        }

        private static Sprite FlatBox()
        {
            // 14 x 10 art px: a lid tone over a side tone, flat steps, no outline.
            const int w = 14, h = 10;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var side = new Color32(122, 92, 58, 255);
            var lid = new Color32(150, 116, 76, 255);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, y >= h - 3 ? lid : side);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 32f);
        }

        private void WritePlates(string name, Vector2 feetWorld)
        {
            string outRel = System.Environment.GetEnvironmentVariable(PlateGate + "_OUT");
            if (string.IsNullOrEmpty(outRel)) outRel = "Evidence~/carry-pick";
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outRel));
            Directory.CreateDirectory(dir);
            byte[] rgba = _stage.Capture();
            int w = _stage.Width, h = _stage.Height;
            File.WriteAllBytes(Path.Combine(dir, name + "-native.png"), Png(rgba, w, h));
            Vector3 feet = _stage.Camera.WorldToScreenPoint(feetWorld);
            int x0 = Mathf.Clamp(Mathf.RoundToInt(feet.x) - CropPx / 2, 0, w - CropPx);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(feet.y) - CropPx / 4, 0, h - CropPx);
            int zw = CropPx * Zoom;
            var zoomed = new byte[zw * zw * 4];
            for (int y = 0; y < zw; y++)
                for (int x = 0; x < zw; x++)
                {
                    int src = ((y0 + y / Zoom) * w + x0 + x / Zoom) * 4;
                    int dst = (y * zw + x) * 4;
                    for (int c = 0; c < 4; c++) zoomed[dst + c] = rgba[src + c];
                }
            File.WriteAllBytes(Path.Combine(dir, name + "-4x.png"), Png(zoomed, zw, zw));
            Debug.Log($"[carry-pick] plates written: {Path.Combine(dir, name)}-native/-4x.png");
        }

        private static byte[] Png(byte[] rgba, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return png;
        }

        private static double Scan(IEnvironmentService env, double from, System.Func<double, bool> wanted)
        {
            double perDay = GameServices.SecondsPerDay;
            for (double t = from + ScanStepSeconds; t < from + ScanSpanDays * perDay; t += ScanStepSeconds)
                if (wanted(t)) return t;
            Assert.Fail("no such tide within the scan");
            return from;
        }
    }
}
