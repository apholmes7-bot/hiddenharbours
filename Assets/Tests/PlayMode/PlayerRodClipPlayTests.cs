using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The player fishing off the St Peters wharf at dusk, filmed</b> (explicit only, never part of a suite run):
    /// the rod's look the wharf angler shares (the cast flying off the rod tip, the current water's splash, the fish
    /// on the line and into his free hand, the show-catch to the camera and the stow), drawn by the game's own
    /// player presenters, stepped one frame per 1/60 s of the clock and written as numbered full-HD frames.
    ///
    /// <para><b>A puppet, in the player's own convention.</b> His fishing states come from the same pure angler
    /// timeline under his own key, rewritten as the fishing controller publishes them: the flying cast's aim scaled
    /// by its progress, the Landed result for <see cref="ResultSeconds"/> and then Idle, the catch offered to his
    /// hands at the landing. It is a picture of what the presenters draw, not of live input.</para>
    ///
    /// <para>Needs a graphics device; films only into the folder named by <c>HH_CLIP_DIR</c>. The save is never
    /// written: the shell is cleared with <see cref="ShellFlow.Reset"/>, never a new game.</para>
    /// </summary>
    public class PlayerRodClipPlayTests
    {
        private const string PlateDir = "player-rod-clip";
        private const string ClipDirEnv = "HH_CLIP_DIR";
        private const string StPetersScene = "StPeters";
        private const string AnglerActivityPath = "Assets/_Project/Data/NPCs/Activities/WharfRodActivity.asset";
        private const string RodToolPath = "Assets/_Project/Data/Tools/Rod.asset";
        private const string PuppetKey = "player.rod_clip_puppet";

        /// <summary>The evening asked for: day 1008 at about 18:26.</summary>
        private const int ClipDay = 1008;
        private const float ClipHour = 18.44f;
        private const int ClipFps = 60;
        private const int ClipJpegQuality = 92;
        private const int ClipWidthPx = 1920, ClipHeightPx = 1080;
        private const int ClipTimeoutMs = 1_800_000;
        private const int SettleFrames = 90;
        private const int MaxSlotsSearched = 80;

        /// <summary>The fishing controller's Landed result (FishingController._resultDisplay), after which it
        /// publishes Idle; the show-catch plays on in the picture past it.</summary>
        private const float ResultSeconds = 1.5f;
        /// <summary>The puppet's cast: short and straight out, so the touchdown is in the close frame, and a short
        /// wait so the clip is mostly the cast and the landing.</summary>
        private const float PuppetCastReachM = 3.5f;
        private const float PuppetWaitMinSeconds = 2f, PuppetWaitMaxSeconds = 3f;
        /// <summary>The player stands this far to the right of the wharf head's stand (the villager's own spot).</summary>
        private const float RightOfStandMetres = 1.8f;
        /// <summary>The frame's centre sits this far out over the water from his feet.</summary>
        private const float WaterAheadMetres = 1.6f;
        private const double LeadSeconds = 0.5d, TailSeconds = 1.0d;

        private WharfNightStage _stage;
        private bool _loadedAny;
        private bool _introOnEntry;
        private IGameClock _clock;
        private PlayerWalkController _player;
        private IsoCharacterSprite _playerIso;
        private Rigidbody2D _playerBody;
        private bool _playerBodyWasSimulated;
        private bool _published;
        private bool _putInHand;
        private GameObject _rodGo;
        private RenderTexture _rt;
        private Texture2D _read, _out;
        private Color32[] _pixels;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            if (_published) EventBus.Publish(new FishingStateChanged(FishingState.Idle));
            _published = false;
            if (_putInHand && GameServices.CatchHands != null) GameServices.CatchHands.TryTakeFromHand(out _);
            _putInHand = false;
            if (_rodGo != null) Object.Destroy(_rodGo);
            _rodGo = null;
            if (_playerIso != null) _playerIso.ReleaseHeading();
            if (_playerBody != null) _playerBody.simulated = _playerBodyWasSimulated;
            _player = null; _playerIso = null; _playerBody = null; _clock = null;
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
            if (_stage != null)
            {
                yield return _stage.TearDown();
                _stage = null;
            }
            if (!_loadedAny) yield break;
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _introOnEntry;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _loadedAny = false;
            yield return null;
        }

        [UnityTest, Timeout(ClipTimeoutMs), Explicit("Writes over a thousand full-HD frames for a video; run by name only.")]
        public IEnumerator Clip_ThePlayerCastsLandsAndShowsHisCatch_StPetersWharf_Dusk()
        {
            string dir = System.Environment.GetEnvironmentVariable(ClipDirEnv);
            if (string.IsNullOrEmpty(dir))
                Assert.Ignore($"films only into a folder named by {ClipDirEnv}; none is set, so no frames are written");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);

            yield return Arrive();
            yield return FindThePlayer();
            var log = new StringBuilder();

#if UNITY_EDITOR
            var activity = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcAnglingActivityDef>(AnglerActivityPath);
#else
            NpcAnglingActivityDef activity = null;
#endif
            Assert.IsNotNull(activity, "harness: the wharf rod activity asset");
            Assert.IsTrue(GameServices.ShoreCatch.TryGetStand(activity.CatchSpotId, out ShoreStand stand),
                          "harness: the wharf head has no stand");

            AnglerScript script = activity.Script;
            script.CastReachM = PuppetCastReachM;
            script.CastBearingJitterDegrees = 0f;
            script.CastBearingDegrees = 0f;
            script.WaitMinSeconds = PuppetWaitMinSeconds;
            script.WaitMaxSeconds = PuppetWaitMaxSeconds;

            float heading = stand.HeadingDegrees;
            Vector2 fwd = Compass(heading), right = Compass(heading + 90f);
            Vector2 at = stand.Position + right * RightOfStandMetres;
            ShoreEdge edge = stand.Edge.RelativeTo(at);

            int seed = GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;
            uint key = FigureKeyHash.Of(PuppetKey);
            double spd = GameServices.Config.SecondsPerDay;
            double asked = (ClipDay + ClipHour / 24.0) * spd;
            long slot = AnglerTimeline.SlotIndex(in script, seed, key, asked);
            ShoreCatch fish = default;
            bool found = false;
            for (long i = 0; i < MaxSlotsSearched && !found; i++, slot++)
                found = GameServices.ShoreCatch.TryPick(activity.CatchSpotId, seed, key, slot,
                    AnglerTimeline.SlotStartSeconds(in script, seed, key, slot), out fish);
            if (found) slot--;
            Assert.IsTrue(found, "harness: no slot with a fish near the evening asked for");
            double start = AnglerTimeline.SlotStartSeconds(in script, seed, key, slot);

            // The phase edges off the same timeline.
            double windBack = double.NaN, landStart = double.NaN;
            FishingPhase last = FishingPhase.Idle;
            for (double t = start; t < start + script.SlotSeconds; t += 0.005d)
            {
                AnglerTimeline.Evaluate(in script, in fish, true, seed, key, heading, t, in edge, out AnglerBeat b);
                if (b.Phase == last) continue;
                if (double.IsNaN(windBack) && b.Phase != FishingPhase.Idle) windBack = b.PhaseStartSeconds;
                if (b.Phase == FishingPhase.Landed) { landStart = b.PhaseStartSeconds; break; }
                last = b.Phase;
            }
            Assert.IsFalse(double.IsNaN(landStart), "harness: the puppet's session never lands its fish");

            yield return Seek(windBack - LeadSeconds);
            for (int f = 0; f < SettleFrames; f++) yield return null;
            PutThePlayerAt(at, heading);
            GiveHimTheRod();
            yield return _stage.FrameOn(at + fwd * WaterAheadMetres);

            Camera cam = _stage.Camera;
            var follow = cam.GetComponent<CameraFollow>();
            Assert.IsNotNull(follow, "harness: the stage camera has no CameraFollow");
            _rt = new RenderTexture(ClipWidthPx, ClipHeightPx, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            cam.targetTexture = _rt;
            Time.timeScale = 1f;   // the player's presenters keep their clocks on engine time
            float closest = GameServices.Config.PlayerZoom.Sanitized().ClosestWorldHeightMeters;
            follow.SetFraming(closest, 0f);
            for (int f = 0; f < 12; f++) yield return null;
            Time.captureFramerate = ClipFps;

            var rod = _player.GetComponent<RodFightPresenter>();
            var anim = _player.GetComponent<PlayerFishingAnimator>();
            var mesh = _player.GetComponent<DeckRiderMeshPresenter>();
            Assert.IsNotNull(rod, "harness: the player has no rod presenter");
            Assert.IsNotNull(anim, "harness: the player has no fishing animator");
            Assert.IsNotNull(rod.RodLook, "the rod's look did not load");
            SpriteRenderer splash = rod.transform.Find("Splash")?.GetComponent<SpriteRenderer>();
            PlayerRodLookDef look = rod.RodLook;

            double end = landStart + ResultSeconds + look.LandingSecondsNeeded + TailSeconds;
            log.AppendLine($"clock: day {ClipDay} asked at {ClipHour:0.00} h; slot {slot} starts {start:0.00}s " +
                           $"(hour {(start / spd - System.Math.Floor(start / spd)) * 24.0:0.000}), seed {seed}");
            log.AppendLine($"catch {fish.FishId} {fish.WeightKg:0.###} kg; player at {at} facing {heading:0} deg; " +
                           $"camera {closest:0.###} m world height at {ClipWidthPx}x{ClipHeightPx}, {ClipFps} fps");
            log.AppendLine("frame t phase(published) key stage landing drawsLanded onLine splash meshRod rodRefusal");

            int frame = 0;
            for (double t = windBack - LeadSeconds; t <= end; t += 1d / ClipFps, frame++)
            {
                _clock.SeekTo(t);
                AnglerTimeline.Evaluate(in script, in fish, true, seed, key, heading, t, in edge, out AnglerBeat b);
                FishingState s = AsThePlayer(in b, t - landStart);
                if (s.Phase == FishingPhase.Landed && !_putInHand && GameServices.CatchHands != null)
                {
                    var item = new CatchItem(fish.FishId, fish.FishId, s.Category, fish.WeightKg, 1, 0f);
                    _putInHand = GameServices.CatchHands.TryPutInHand(in item);
                    log.AppendLine($"landed: put in hand {_putInHand}");
                }
                EventBus.Publish(new FishingStateChanged(s));
                _published = true;
                yield return null;   // never WaitForEndOfFrame: it does not fire in batchmode
                string name = $"frame_{frame:0000}.jpg";
                SaveFrame(Path.Combine(dir, name));
                PlayerLandingPose lp = anim.LandingPose;
                string drawnKey = mesh != null && mesh.AshoreFigure != null ? mesh.AshoreFigure.DrawnStateKey : "-";
                log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0} {1:+0.000;-0.000} {2} {3} {4} {5:0.000} {6} {7} {8} {9} {10}",
                    name, t - landStart, s.Phase, drawnKey, anim.LandingRunning ? lp.Stage.ToString() : "-",
                    anim.LandingSeconds, rod.DrawsLandedCatch, rod.LandedOnLine,
                    splash != null && splash.enabled, rod.DrawsMeshRod,
                    rod.MeshRod != null ? rod.MeshRod.LastRefusal.ToString() : "-"));
            }
            EventBus.Publish(new FishingStateChanged(FishingState.Idle));
            File.WriteAllText(Path.Combine(dir, "clip-log.txt"), log.ToString(), new UTF8Encoding(false));
            Debug.Log($"[{PlateDir}] clip: {frame} frames at {ClipFps} fps written to {dir}");
            Assert.Greater(frame, ClipFps * 5, "the clip is too short to be a session");
        }

        /// <summary>The timeline's beat as the fishing controller publishes it for the player: the flying cast's aim
        /// scaled by its progress (FishingController.CastAimRead), no aim in the fight or the result, and the Landed
        /// result for <see cref="ResultSeconds"/>, then Idle.</summary>
        // He fishes with the rod in his hand, as in play (the controller will not cast without it): the shipped
        // rod, picked up into his hands, so the mesh rod and the landing after the result draw as they do.
        private void GiveHimTheRod()
        {
#if UNITY_EDITOR
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<ToolDef>(RodToolPath);
#else
            ToolDef def = null;
#endif
            Assert.IsNotNull(def, "harness: the shipped rod");
            var hands = _player.GetComponent<CarryHands>();
            Assert.IsNotNull(hands, "harness: the player has no hands");
            if (hands.HeldFightRod != null) return;
            _rodGo = new GameObject("ClipRod");
            var tool = _rodGo.AddComponent<CarriableTool>();
            tool.Configure(def, _rodGo.AddComponent<SpriteRenderer>(), def.Id + "#clip");
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(tool), "harness: the rod would not go in his hand");
        }

        private static FishingState AsThePlayer(in AnglerBeat b, double sinceLanded)
        {
            if (!b.InSession) return FishingState.Idle;
            FishingState s = b.State;
            if (s.Phase == FishingPhase.Landed && sinceLanded >= ResultSeconds) return FishingState.Idle;
            float aimX = s.CastAimX, aimY = s.CastAimY;
            if (s.Phase == FishingPhase.Cast) { aimX *= s.CastCharge01; aimY *= s.CastCharge01; }
            else if (s.Phase != FishingPhase.WindBack && s.Phase != FishingPhase.Waiting
                     && s.Phase != FishingPhase.Bite && s.Phase != FishingPhase.BiteNibble) { aimX = 0f; aimY = 0f; }
            return new FishingState(s.Phase, s.Tension01, s.Landing01, s.FishId, s.DisplayName, s.Category, s.WeightKg,
                                    s.Depth01, s.SlackWindowOpen, s.RodBend01, s.FishOffsetX, s.FishOffsetY,
                                    s.CastCharge01, aimX, aimY, s.RigDepthM, s.FishRunDirX, s.FishRunDirY, s.Size01);
        }

        private IEnumerator Arrive()
        {
            if (!_loadedAny) _introOnEntry = GameServices.OpeningCinematicRunning;
            _loadedAny = true;
            if (GameServices.ShoreCatch is EmptyShoreCatchFacts)
            {
                var lib = Resources.Load<ShoreSpotLibrary>(ShoreCatchRegistrar.ResourcesPath);
                Assert.IsNotNull(lib, "harness: no shore spot library in Resources");
                GameServices.ShoreCatch = lib.BuildFacts();
            }
            if (GameServices.FishBehaviour is EmptyFishBehaviourFacts)
            {
                var species = Resources.Load<FishSpeciesLibrary>(FishSpeciesRegistrar.ResourcesPath);
                Assert.IsNotNull(species, "harness: no fish species library in Resources");
                species.RegisterAll();
            }
            _stage = new WharfNightStage(StPetersScene, PlateDir);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            if (GameServices.Clock == null)
            {
                var live = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
                if (live != null) GameServices.Clock = live;
            }
            _clock = GameServices.Clock;
            Assert.IsNotNull(_clock, "harness: the region registered no clock");
            Assert.IsNotNull(GameServices.Config, "harness: the region registered no GameConfig");
            _clock.SeekTo((ClipDay + ClipHour / 24.0) * GameServices.Config.SecondsPerDay);
            _clock.TimeScale = 0f;
            for (int i = 0; i < SettleFrames; i++) yield return null;
        }

        private IEnumerator Seek(double t)
        {
            _clock.SeekTo(t);
            for (int i = 0; i < 4; i++) yield return null;
        }

        private IEnumerator FindThePlayer()
        {
            for (int f = 0; f < 240 && _player == null; f++)
            {
                Transform published = GameServices.PlayerTransform;
                _player = published != null ? published.GetComponent<PlayerWalkController>() : null;
                if (_player == null) yield return null;
            }
            Assert.IsNotNull(_player, "harness: the region has no on-foot player");
            _playerIso = _player.GetComponent<IsoCharacterSprite>();
            _playerBody = _player.GetComponent<Rigidbody2D>();
        }

        private void PutThePlayerAt(Vector2 at, float headingDegrees)
        {
            if (_playerBody != null)
            {
                _playerBodyWasSimulated = _playerBody.simulated;
                _playerBody.linearVelocity = Vector2.zero;
                _playerBody.position = at;
                _playerBody.simulated = false;
            }
            Vector3 was = _player.transform.position;
            _player.transform.position = new Vector3(at.x, at.y, was.z);
            if (_playerIso != null) _playerIso.HoldHeading(headingDegrees);
        }

        /// <summary>Render the game's camera into the clip's target and write it as a JPEG, gamma-corrected as the
        /// stage's plates are (the project is linear).</summary>
        private void SaveFrame(string path)
        {
            Camera cam = _stage.Camera;
            cam.Render();
            int w = _rt.width, h = _rt.height;
            if (_read == null) _read = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true);
            if (_out == null) _out = new Texture2D(w, h, TextureFormat.RGBA32, false);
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
            _out.SetPixels32(_pixels);
            _out.Apply(false);
            File.WriteAllBytes(path, _out.EncodeToJPG(ClipJpegQuality));
        }

        private static Vector2 Compass(float headingDegrees)
        {
            float r = headingDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }
    }
}
