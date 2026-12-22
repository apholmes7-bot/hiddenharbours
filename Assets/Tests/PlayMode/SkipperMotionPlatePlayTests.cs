using System.Collections;
using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.PlayMode
{
    // Real scene and camera. Four short approach routes exercise all sides of the load.
    public sealed class SkipperMotionPlatePlayTests
    {
        private const string SceneName = "NineMileCreek";
        private const string PlateDir = "npc-lobster";
        private const string DefId = "potday.nmc_doiron_yvette";
        private string _output;

        private WharfNightStage _stage;
        private bool _autoBindWas;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_stage == null) yield break;
            // Let go of every day the real scene bound before the scene goes, so the shared presenter is left
            // as found for the test after this one (it would refuse to bind a day still bound here).
            NpcPotBoats.AutoBind = false;
            NpcPotBoats boats = NpcPotBoats.Instance;
            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            if (boats != null && library != null)
                foreach (NpcPotDayDef d in library.Days)
                    if (d != null) boats.Unbind(d.Id);
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _autoBindWas;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator LandingAndRoll()
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            _autoBindWas = NpcPotBoats.AutoBind;

            _output = System.Environment.GetEnvironmentVariable("HH_ANIM_CAPTURE");
            if (string.IsNullOrEmpty(_output)) Assert.Ignore("Set HH_ANIM_CAPTURE to a plate directory.");
            Directory.CreateDirectory(_output);
            NpcPotBoats.AutoBind = true;
            _stage = new WharfNightStage(SceneName, PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(9f);

            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            Assert.IsNotNull(library);
            NpcPotDayDef def = null;
            foreach (NpcPotDayDef d in library.Days) if (d != null && d.Id == DefId) def = d;
            Assert.IsNotNull(def, DefId);

            MooredBoat hull = null;
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == def.OwnerId) hull = m;
            Assert.IsNotNull(hull, $"the scene has no moored boat for {def.OwnerId}");

            IGameClock clock = GameServices.Clock;
            double day = GameServices.SecondsPerDay;
            int dayIndex = NpcPotDay.DayIndexOf(clock.TotalSeconds, day);
            NpcPotDay today = NpcPotDay.Build(def, GameServices.Environment.WorldSeed, dayIndex, day);
            float until = Time.realtimeSinceStartup + 3f;
            while ((NpcPotBoats.Instance == null || !NpcPotBoats.Instance.IsBound(DefId)) && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsTrue(NpcPotBoats.Instance != null && NpcPotBoats.Instance.IsBound(DefId), "she was not bound in the real scene");
            NpcPotBoats boats = NpcPotBoats.Instance;

            bool winter = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-winterSequence") >= 0;
            if (winter)
            {
                // Yvette normally stays in port in winter. Stage a working day on a private
                // copy so both presenters still read the actual calendar and local rain.
                boats.Unbind(DefId);
                def = _stage.Track(Object.Instantiate(def));
                def.Season = null;
                Assert.IsTrue(boats.TryBind(def, hull));
                int days = GameServices.DaysPerSeason;
                int first = ((int)Season.HardWinter * days - GameServices.Config.StartDayOfYear + 4 * days) % (4 * days);
                for (int d = first; d < first + days; d++)
                {
                    today = NpcPotDay.Build(def, GameServices.Environment.WorldSeed, d, day);
                    clock.SeekTo(today.ReturnSeconds + 5);
                    yield return Settle();
                    if (VisibleRain.Intensity01 <= 0 && boats.LandingOf(DefId).HasLanding) break;
                }
                Assert.AreEqual(Season.HardWinter, clock.Season);
                Assert.AreEqual(0f, VisibleRain.Intensity01);
            }

            clock.SeekTo(today.ReturnSeconds + 5);
            yield return _stage.FrameOn(def.LandingRoute[0]);
            var camera = _stage.Camera;
            var follow = camera.GetComponent<CameraFollow>();
            if (follow != null) follow.enabled = false;
            var plan = boats.LandingOf(DefId);
            Assert.IsTrue(plan.HasLanding);
            var walk = boats.LandingWalkOf(DefId);
            var skipper = hull.GetComponentInChildren<IsoCharacterSprite>(true);
            var presenter = skipper.GetComponent<CharacterFigurePresenter>();
            if (winter)
            {
                var coat = hull.Owner.Skipper.WinterOutfit;
                Assert.IsNotNull(coat);
                var sea = new AshoreFigurePlatePlayTests.MovePlateSea { Source = GameServices.Environment, Water = PlateLevels[0] };
                GameServices.Environment = sea;
                try
                {
                    double start = Find(plan, NpcLandingStep.Climbing, true);
                    int index = 0;
                    // Shot times relative to first grip: approach, set, grip, rungs, step off, lift and leave.
                    foreach (double offset in new[] { -3.5, -2.25, 0.45, 1.7, 3.4, 5.15, 6.5, 7.8, 10.4 })
                    {
                        double t = start + offset;
                        clock.SeekTo(t);
                        yield return Settle();
                        var at = plan.MomentAt(t);
                        var who = at.Ashore ? walk.FigureCharacter.GetComponent<CharacterFigurePresenter>() : presenter;
                        Assert.IsTrue(who.DrawsInsteadOfSprite, who.NotDrawingReason);
                        Assert.AreSame(coat, (at.Ashore ? who.AshoreFigure : who.Figure).Attire, at.Step.ToString());
                        if (at.OnLadder)
                        {
                            Assert.IsTrue(walk.CrossingStage.HasValue);
                            Assert.IsFalse(boats.DeckOf(DefId).InHand.enabled);
                            Assert.IsFalse(walk.InHands.enabled);
                            Assert.IsTrue(walk.AtLadderTop.enabled);
                        }
                        Debug.Log($"[sequence] {offset} {at.Step} {walk.CrossingStage} {walk.InHands.enabled} {walk.AtLadderTop.enabled}");
                        Grab("Yvette", index++, at.Ashore ? walk.Position : (Vector2)skipper.transform.position, who, true);
                    }
                }
                finally { GameServices.Environment = sea.Source; }
                yield break;
            }
            if (WashboardPlate)
            {
                var sea = new AshoreFigurePlatePlayTests.MovePlateSea { Source = GameServices.Environment };
                GameServices.Environment = sea;
                try
                {
                    foreach (float level in PlateLevels)
                    {
                        sea.Water = level;
                        foreach (bool up in new[] { true, false })
                        {
                            double start = up ? Find(plan, NpcLandingStep.SettingAtRail, false)
                                : Find(plan, NpcLandingStep.WalkingBack, true);
                            float duration = def.LadderSeconds + (up ? def.CrateSetDownSeconds + def.CrateLiftSeconds : 0);
                            bool stoodOnCap = false, usedRungs = false;
                            for (int i = 0; i <= duration * 4; i++)
                            {
                                double t = start + i * .25;
                                clock.SeekTo(t);
                                yield return Settle();
                                var sampleAt = plan.MomentAt(t);
                                bool ashore = sampleAt.Ashore;
                                if (sampleAt.OnLadder)
                                {
                                    Assert.IsFalse(walk.InHands.enabled);
                                    Assert.AreEqual(up, walk.AtLadderTop.enabled);
                                    Assert.IsFalse(boats.DeckOf(DefId).InHand.enabled);
                                    if (walk.CrossingStage == WashboardCrossing.Stage.Grip) stoodOnCap = true;
                                    if (walk.CrossingStage == WashboardCrossing.Stage.Rungs)
                                    {
                                        Assert.AreEqual(up, stoodOnCap);
                                        usedRungs = true;
                                    }
                                    Debug.Log($"[crossing] {level} {up} {i} {walk.CrossingStage} {walk.RungLoops} {walk.Position}");
                                    Assert.IsTrue(walk.CrossingStage.HasValue);
                                }
                                Grab($"skipper-{Tide(level)}-{(up ? "up" : "down")}", i,
                                    ashore ? walk.Position : (Vector2)skipper.transform.position,
                                    ashore ? walk.FigureCharacter.GetComponent<CharacterFigurePresenter>() : presenter);
                            }
                            Assert.IsTrue(stoodOnCap);
                            Assert.AreEqual(level < 2.2f, usedRungs);
                        }
                    }
                }
                finally { GameServices.Environment = sea.Source; }
                yield break;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-landingStrip") >= 0)
            {
                int index = 0;
                for (double t = plan.StartSeconds; t < plan.EndSeconds; )
                {
                    var moment = plan.MomentAt(t);
                    clock.SeekTo(t);
                    yield return Settle();
                    if (moment.OnLadder)
                    {
                        Assert.IsFalse(walk.InHands.enabled);
                        Assert.AreEqual(moment.Step == NpcLandingStep.Climbing, walk.AtLadderTop.enabled);
                    }
                    bool near = moment.OnLadder || !moment.Ashore || moment.Velocity == Vector2.zero;
                    var person = moment.Ashore ? walk.FigureCharacter.GetComponent<CharacterFigurePresenter>() : presenter;
                    Grab("trip", index, moment.Ashore ? walk.Position : (Vector2)skipper.transform.position, person, true);
                    Debug.Log($"[landing] {index++} {t - plan.StartSeconds:F1}s {moment.Step} ladder={moment.OnLadder} " +
                              $"top={def.LandingRoute[0]} feet={(moment.Ashore ? walk.Position : (Vector2)presenter.Figure.FacetTransform.position)} " +
                              $"water={GameServices.Environment.WaterLevelAt(t):F2}");
                    t += near && moment.Step != NpcLandingStep.Selling ? 1 : 4;
                }
                yield break;
            }
            double ladder = Find(plan, NpcLandingStep.Climbing, true);
            double set = Find(plan, NpcLandingStep.SettingDown, false);
            double lift = Find(plan, NpcLandingStep.Lifting, false);
            bool deckOnly = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-checkLift") >= 0;
            foreach (string shot in deckOnly ? new[] { "lift", "rail" } : new[] { "ladder", "set", "lift" })
            {
                double start = shot == "ladder" ? ladder : shot == "set" ? set :
                    shot == "rail" ? Find(plan, NpcLandingStep.Carrying, false) : lift;
                bool aboard = shot == "lift" || shot == "rail";
                for (int i = 0; i < (shot == "ladder" ? 24 : 12); i++)
                {
                    double time = start + i * 0.25;
                    clock.SeekTo(time);
                    yield return Settle();
                    if (aboard && !plan.MomentAt(time).Ashore)
                    {
                        var hand = boats.DeckOf(DefId).InHand;
                        Assert.IsTrue(hand.enabled && hand.forceRenderingOff, "the hull mesh owns the load");
                    }
                    Grab(shot, i, aboard ? (Vector2)skipper.transform.position : walk.Position,
                         aboard ? presenter : walk.FigureCharacter.GetComponent<CharacterFigurePresenter>());
                }
            }

            if (deckOnly) yield break;
            clock.SeekTo(today.ReturnSeconds + 5);
            yield return Settle();
            var sample = _stage.Track(Object.Instantiate(def));
            Vector2 centre = def.LandingRoute[def.LandingRoute.Length / 2];
            foreach (var pair in new[] { ("north", Vector2.up), ("east", Vector2.right),
                                        ("south", Vector2.down), ("west", Vector2.left) })
            {
                sample.LandingRoute = new[] { centre - pair.Item2 * 1.6f, centre + pair.Item2 * 1.6f };
                var route = NpcPotLanding.Build(sample, today, boats.CatchOf(DefId));
                var extra = new NpcPotLandingWalk(sample, hull.Owner.Skipper, null, null, null, skipper.transform.position.z);
                try
                {
                    double first = Find(route, NpcLandingStep.Climbing, true) + sample.LadderSeconds + sample.CrateLiftSeconds;
                    for (int i = 0; i < 16; i++)
                    {
                        double time = first + i * 0.125;
                        clock.SeekTo(time);
                        extra.Tick(route, time);
                        yield return Settle();
                        Grab(pair.Item1, i, extra.Position, extra.FigureCharacter.GetComponent<CharacterFigurePresenter>());
                    }
                }
                finally { extra.Dispose(); }
            }

            var driver = hull.GetComponentInChildren<MeshHullDriver>(true);
            Assert.IsNotNull(driver);
            foreach (var wave in hull.GetComponentsInChildren<BoatWaveMotion>(true)) wave.enabled = false;
            foreach (var sea in new[] { ("calm", 0.5f), ("breeze", 5f), ("rough", 14f) })
            {
                for (int i = 0; i < 24; i++)
                {
                    clock.SeekTo(today.ReturnSeconds + 2 + i * 0.125);
                    float phase = i * 360f / 24;
                    driver.SetRockPhaseDegrees(phase);
                    driver.SetStormRock(sea.Item2 / driver.BaseRollDegrees, 0, 0);
                    yield return Settle();
                    Grab(sea.Item1, i, skipper.transform.position, presenter);
                }
            }
        }

        internal static bool WashboardPlate =>
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-washboardPlate") >= 0;
        internal static readonly float[] PlateLevels = { -2.2f, 0f, 2.2f };
        internal static string Tide(float level) => level < 0 ? "low" : level > 0 ? "high" : "mid";

        internal static IEnumerator Settle()
        {
            yield return null;
            yield return null;
            yield return null;
        }

        static double Find(NpcPotLanding plan, NpcLandingStep step, bool ladder)
        {
            for (double t = plan.StartSeconds; t < plan.SoldAtSeconds; t += 0.025)
            {
                var at = plan.MomentAt(t);
                if (at.Step == step && at.OnLadder == ladder) return t;
            }
            throw new AssertionException("Missing " + step);
        }

        void Grab(string shot, int frame, Vector2 feet, CharacterFigurePresenter presenter, bool wide = false)
        {
            var figure = presenter?.AshoreFigure ?? presenter?.Figure;
            if (presenter != null && presenter.Hull != null && presenter.Figure != null)
                feet = presenter.Figure.FacetTransform.position;
            CaptureClose(_stage, _output, shot, frame, feet, wide);
            Debug.Log($"[motion] {shot} {frame} {figure?.DrawnStateKey} {figure?.DrawnFrame} {presenter?.WhyNot} {presenter?.Hull?.RollDegrees}");
        }

        internal static void CaptureClose(WharfNightStage stage, string output, string shot, int frame,
                                          Vector2 feet, bool wide = false)
        {
            var camera = stage.Camera;
            camera.transform.position = new Vector3(feet.x, feet.y + 0.65f, camera.transform.position.z);
            camera.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = camera.targetTexture;
            int size = Mathf.Min(stage.Height, Mathf.RoundToInt(stage.Height * (wide ? 3.5f : 1.6f) / camera.orthographicSize));
            var tex = new Texture2D(size, size, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect((stage.Width-size)/2, (stage.Height-size)/2, size, size), 0, 0);
            RenderTexture.active = prev;
            var pixels = tex.GetPixels();
            for (int i = 0; i < pixels.Length; i++) { pixels[i] = pixels[i].gamma; pixels[i].a = 1; }
            var png = new Texture2D(size, size, TextureFormat.RGBA32, false);
            png.SetPixels(pixels);
            File.WriteAllBytes(Path.Combine(output, $"{shot}-{frame:D2}.png"), png.EncodeToPNG());
            Object.Destroy(png);
            Object.Destroy(tex);
        }
    }
}
