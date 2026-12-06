using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The real player in St Peters, his real skin and the shipped landing with the wharf angler's stow length (his own
    /// beat keeps no stow): after the show-catch beat steps him
    /// back round, the stow plays the clip for the facing he stands at (<c>carryStow_&lt;facing&gt;</c>, rig 10.3's
    /// stow add-on) in place of the one <c>stowCatch</c>, from its first frame, through every frame, and holds its
    /// last. The facing is the landing's own (the fishing animator's row off the fish's offset). With
    /// <c>HH_LANDING_STOW_PLATES=1</c> and a graphics device it writes native and 4x strips of the stow at two
    /// facings to <c>HH_LANDING_STOW_PLATES_OUT</c> (under the project). Presentation only: no catch counts here.
    /// </summary>
    public class LandingStowPlayTests
    {
        private const string SceneName = "StPeters";
        private const string PlateGate = "HH_LANDING_STOW_PLATES";
        private const string RodToolPath = "Assets/_Project/Data/Tools/Rod.asset";
        private const string FishId = "fish.mackerel";
        private const string AnglerActivityPath = "Assets/_Project/Data/NPCs/Activities/WharfRodActivity.asset";
        private const int CropPx = 96, Zoom = 4;
        private const float SampleSeconds = 1f / 120f;
        /// <summary>Just inside the stow: the beat finds its stage by subtracting each stage's length in turn, so the
        /// exact boundary can round back into the step back.</summary>
        private const float StowLeadSeconds = 0.002f;
        private const float ArriveMetres = 3f;

        private static readonly string[] Facings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        private static readonly string[] Plated = { "S", "E" };

        private WharfNightStage _stage;
        private ISaveService _previousSave;
        private GameObject _rodGo;
        private bool _inHand;
        private float _timeScaleWas = 1f;
        private PlayerRodLookDef _look;

        private sealed class MemorySave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = _timeScaleWas;
            EventBus.Publish(new FishingStateChanged(FishingState.Idle));
            if (_inHand && GameServices.CatchHands != null) GameServices.CatchHands.TryTakeFromHand(out _);
            _inHand = false;
            if (_rodGo != null) Object.Destroy(_rodGo);
            _rodGo = null;
            if (_look != null) Object.Destroy(_look);
            _look = null;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            ShellFlow.Reset();
            InteractionGate.Reset();
            GameServices.Save = _previousSave;
            yield return null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheStow_PlaysTheFacingsCarryStow_FromItsFirstFrame_AtEveryFacing()
        {
            bool plates = PlatesWanted();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must redirect the save");
            _previousSave = GameServices.Save;
            var save = new MemorySave();
            GameServices.Save = save;
            _stage = new WharfNightStage(SceneName, "landing-stow");
            yield return _stage.Load();
            for (int i = 0; i < 2; i++) yield return null;
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.Save = save;
            yield return null;
            Assert.IsNotNull(GameServices.Config);
            Assert.IsTrue(GameServices.Config.MeshFishingAndDig, "the shipped config plays the mesh landing");
            GameServices.Clock.IsPaused = true;

            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "the player is published");
            var walk = player.GetComponent<PlayerWalkController>();
            var anim = player.GetComponent<PlayerFishingAnimator>();
            var presenter = player.GetComponentInChildren<DeckRiderMeshPresenter>();
            Assert.IsNotNull(walk); Assert.IsNotNull(anim); Assert.IsNotNull(presenter);
            PlayerRodLookDef shipped = anim.RodLook;
            Assert.IsNotNull(shipped, "the shipped landing look");
            // The player's own beat has no stow (he carries the fish on); the wharf angler's has, on these same
            // clips. His look with the angler's stow length draws the angler's stow on the real figure and skin.
            _look = Object.Instantiate(shipped);
            ShowCatchScript script = _look.ShowCatch;
            script.StowSeconds = AnglerStowSeconds();
            Assert.Greater(script.StowSeconds, 0f, "harness: the angler's stow length");
            _look.ShowCatch = script;
            anim.ConfigureRodLook(_look);
            PlayerRodLookDef look = _look;
            Assert.AreEqual(Facings.Length, script.StowClipKeysByFacing.Length);
            FieldInfo landingClock = typeof(PlayerFishingAnimator).GetField("_landingSeconds",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(landingClock, "harness: the animator's landing clock");
            float stowStart = look.LandLiftSeconds + 2f * script.TurnSeconds + 2f * script.RaiseSeconds + script.ShowSeconds;

            // Stand him still where he arrived, the rod in his hand and the fish in the other, as after a landing.
            Vector2 at = walk.transform.position;
            for (int i = 0; i < 240 && !Stood(walk, at); i++) yield return null;
            GiveHimTheRod(player);
            var item = new CatchItem(FishId, FishId, FishCategory.InshoreGroundfish, 0.6f, 1, 0f);
            _inHand = GameServices.CatchHands != null && GameServices.CatchHands.TryPutInHand(in item);
            if (plates) yield return _stage.FrameOn(at + Vector2.up * 0.6f);
            _timeScaleWas = Time.timeScale;
            Time.timeScale = 0f;   // the landing clock is set by hand: no engine time runs it on

            CharacterSkinDef skin = presenter.EffectiveSkin;
            Assert.IsNotNull(skin);
            for (int i = 0; i < Facings.Length; i++)
            {
                string facing = Facings[i], want = "carryStow_" + facing;
                Assert.IsTrue(skin.TryGetClip(want, out var clip), want);
                float heading = 45f * i;
                Vector2 toFish = new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
                EventBus.Publish(new FishingStateChanged(Landed(toFish * ArriveMetres)));
                yield return null;
                EventBus.Publish(new FishingStateChanged(FishingState.Idle));
                yield return null;
                Assert.IsTrue(anim.LandingRunning, $"{facing}: the beat plays on past the result");

                // The last instant of the step back: still the turn clip.
                landingClock.SetValue(anim, stowStart - 0.02f);
                yield return null;
                Assert.AreEqual(script.TurnClipKey, Drawn(presenter), $"{facing}: stepping back on the turn clip");

                var seen = new List<int>();
                var running = new System.Text.StringBuilder();
                var strip = new List<byte[]>();
                bool plateThis = plates && System.Array.IndexOf(Plated, facing) >= 0;
                for (float t = StowLeadSeconds; t <= script.StowSeconds - StowLeadSeconds; t += SampleSeconds)
                {
                    landingClock.SetValue(anim, stowStart + t);
                    yield return null;
                    Assert.AreEqual(want, Drawn(presenter), $"{facing} at {t:0.000}s into the stow");
                    int frame = presenter.AshoreFigure.DrawnFrame;
                    running.Append(anim.LandingRunning ? 'R' : '-');
                    if (seen.Count == 0) Assert.AreEqual(0, frame, $"{facing}: the stow starts on its first frame");
                    else Assert.GreaterOrEqual(frame, seen[seen.Count - 1], $"{facing}: the stow never runs backwards");
                    if (seen.Count == 0 || seen[seen.Count - 1] != frame)
                    {
                        seen.Add(frame);
                        if (plateThis && (frame % 2 == 0 || frame == clip.FrameCount - 1))
                            strip.Add(_stage.Capture());
                    }
                }
                Assert.AreEqual(clip.FrameCount - 1, seen[seen.Count - 1], $"{facing}: the stow reaches its last frame");
                Assert.GreaterOrEqual(seen.Count, clip.FrameCount - 2, $"{facing}: frames seen {string.Join(",", seen)}");
                if (plateThis) WriteStrips($"stow-{facing}", strip, walk.transform.position);
                Debug.Log($"[landing-stow] {facing}: {want} frames {string.Join(",", seen)}; landing running {running}");

                EventBus.Publish(new FishingStateChanged(Cast()));   // a new cast ends the beat
                yield return null;
                EventBus.Publish(new FishingStateChanged(FishingState.Idle));
                yield return null;
                Assert.IsFalse(anim.LandingRunning, $"{facing}: a cast ended it");
            }
        }

        // ---- helpers --------------------------------------------------------------------------------

        private static FishingState Landed(Vector2 fishOffset) =>
            new FishingState(FishingPhase.Landed, 0f, 1f, FishId, FishId, FishCategory.InshoreGroundfish, 0.6f,
                depth01: 0f, slackWindowOpen: false, rodBend01: 0f, fishOffsetX: fishOffset.x, fishOffsetY: fishOffset.y,
                castCharge01: 0f, castAimX: 0f, castAimY: 0f, rigDepthM: 0f);

        private static FishingState Cast() =>
            new FishingState(FishingPhase.WindBack, 0f, 0f, null, null, FishCategory.InshoreGroundfish, 0f,
                depth01: 0f, slackWindowOpen: false, rodBend01: 0f, fishOffsetX: 0f, fishOffsetY: 0f,
                castCharge01: 0.5f, castAimX: 0f, castAimY: 1f, rigDepthM: 0f);

        private static bool Stood(PlayerWalkController walk, Vector2 at)
        {
            var body = walk.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            walk.transform.position = new Vector3(at.x, at.y, walk.transform.position.z);
            var sprite = walk.GetComponentInChildren<IsoCharacterSprite>();
            return sprite == null || sprite.Gait == CharacterGait.Idle;
        }

        private void GiveHimTheRod(Transform player)
        {
#if UNITY_EDITOR
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<ToolDef>(RodToolPath);
#else
            ToolDef def = null;
#endif
            Assert.IsNotNull(def, "harness: the shipped rod");
            var hands = player.GetComponent<CarryHands>();
            Assert.IsNotNull(hands, "harness: the player has no hands");
            if (hands.HeldFightRod != null) return;
            _rodGo = new GameObject("StowRod");
            var tool = _rodGo.AddComponent<CarriableTool>();
            tool.Configure(def, _rodGo.AddComponent<SpriteRenderer>(), def.Id + "#stow");
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(tool), "harness: the rod would not go in his hand");
        }

        private static float AnglerStowSeconds()
        {
#if UNITY_EDITOR
            var so = new UnityEditor.SerializedObject(
                UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>(AnglerActivityPath));
            return so.FindProperty("Script.ShowCatch.StowSeconds").floatValue;
#else
            return 0f;
#endif
        }

        private static string Drawn(DeckRiderMeshPresenter p) =>
            p.AshoreFigure != null ? p.AshoreFigure.DrawnStateKey : null;

        private static bool PlatesWanted()
        {
            if (System.Environment.GetEnvironmentVariable(PlateGate) != "1") return false;
            return SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
        }

        /// <summary>One crop around his feet per captured frame, side by side: native, and 4x.</summary>
        private void WriteStrips(string name, List<byte[]> frames, Vector2 feetWorld)
        {
            string outRel = System.Environment.GetEnvironmentVariable(PlateGate + "_OUT");
            if (string.IsNullOrEmpty(outRel)) outRel = "Evidence~/landing-stow";
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outRel));
            Directory.CreateDirectory(dir);
            int w = _stage.Width, h = _stage.Height;
            Vector3 feet = _stage.Camera.WorldToScreenPoint(feetWorld);
            int x0 = Mathf.Clamp(Mathf.RoundToInt(feet.x) - CropPx / 2, 0, w - CropPx);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(feet.y) - CropPx / 4, 0, h - CropPx);
            foreach (int zoom in new[] { 1, Zoom })
            {
                int cw = CropPx * zoom, sw = cw * frames.Count;
                var strip = new byte[sw * cw * 4];
                for (int k = 0; k < frames.Count; k++)
                    for (int y = 0; y < cw; y++)
                        for (int x = 0; x < cw; x++)
                        {
                            int src = ((y0 + y / zoom) * w + x0 + x / zoom) * 4;
                            int dst = (y * sw + k * cw + x) * 4;
                            for (int c = 0; c < 4; c++) strip[dst + c] = frames[k][src + c];
                        }
                File.WriteAllBytes(Path.Combine(dir, $"{name}-{(zoom == 1 ? "native" : zoom + "x")}.png"), Png(strip, sw, cw));
            }
            Debug.Log($"[landing-stow] strips written: {Path.Combine(dir, name)}-native/-4x.png ({frames.Count} frames)");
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
    }
}
