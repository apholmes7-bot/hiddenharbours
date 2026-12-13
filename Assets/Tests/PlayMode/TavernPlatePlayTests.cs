using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The St Peters tavern, photographed.</b> An evidence run only, asked for on the command line with
    /// <c>-tavernPlates &lt;dir&gt;</c>, and skipped everywhere else (CI has no graphics device, and the plates
    /// are for a person to look at, not a number to assert). It takes the game's own camera at the game's own
    /// lens on the tavern's ground point: outside at midday, at dusk and at 21:00, the site overview through a
    /// wider lens, and inside (the player stood in the taproom) empty at noon and with the evening's
    /// villagers at 21:00. Each plate gets a sidecar naming the hour, the camera and the lens, so the
    /// pictures can be checked against the numbers.
    /// </summary>
    public class TavernPlatePlayTests
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;
        /// <summary>How far east of the keeper Wendell's standee stands, metres (still behind the bar), and
        /// which way it faces (south, to the camera).</summary>
        const float WendellStandeeStep = 0.8f, StandeeHeadingDegrees = 180f;

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;
        IRelationshipService _previousRelationships;
        bool _swappedRelationships;

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheTavernOutsideAndInside_AtTheHoursItKeeps()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-tavernPlates");
            if (output == null) Assert.Ignore("Tavern plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "TavernPlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;

            // The site survey runs before the tavern stands (no building of that name yet): it frames the
            // candidate sites named on the command line, "x,y;x,y;...".
            GameObject tavern = GameObject.Find(BuildingName);
            string survey = Arg("-tavernSurvey");
            Vector2 subject = tavern != null ? (Vector2)tavern.transform.position : new Vector2(5f, 15f);
            Time.timeScale = 1f;
            yield return _stage.FrameOn(subject);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow);
            follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;

            if (survey != null)
            {
                yield return Lens(4f);
                yield return Shoot(clock, output, "site-overview", new Vector2(8f, 16f), 12f);
                yield return Lens(1f);
                int n = 0;
                foreach (string pair in survey.Split(';'))
                {
                    string[] xy = pair.Split(',');
                    var at = new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
                    yield return Shoot(clock, output, "site-candidate-" + (++n), at, 12f);
                }
                yield break;
            }

            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            var interior = tavern.GetComponent<HiddenHarbours.World.BuildingInterior>();
            Assert.IsNotNull(interior, "the tavern has no seamless interior");
            Vector2 ground = tavern.transform.position;
            // "-tavernFlatOnly": just the round-8 plates (the keeper's storey and the gated flat).
            bool flatOnly = Arg("-tavernFlatOnly") != null;
            if (!flatOnly)
            {
            yield return Lens(4f);
            yield return Shoot(clock, output, "site-overview-after", new Vector2(8f, 16f), 12f);
            yield return Lens(2f);
            yield return Shoot(clock, output, "outside-1200-wide", ground + new Vector2(0f, 1.5f), 12f);
            yield return Lens(1f);
            yield return Shoot(clock, output, "outside-1200-midday", ground + new Vector2(0f, 1.5f), 12f);
            // Dusk by the tavern's own hour: its lamps and windows come on before the shared sunset.
            yield return Shoot(clock, output, "outside-dusk", ground + new Vector2(0f, 1.5f), TavernDuskHour());
            yield return Shoot(clock, output, "outside-2100-evening", ground + new Vector2(0f, 1.5f), 21f);
            yield return Shoot(clock, output, "outside-2200-night", ground + new Vector2(0f, 1.5f), 22f);
            // Half past eleven: the flat's lamp burns over the bar while the keeper still serves below.
            yield return Shoot(clock, output, "outside-2330-flat-lit", ground + new Vector2(0f, 1.5f), 23.5f);
            yield return Shoot(clock, output, "outside-0900-closed", ground + new Vector2(0f, 1.5f), 9f);
            yield return Shoot(clock, output, "outside-0100-closed-night", ground + new Vector2(0f, 1.5f), 1f);
            }
            else yield return Lens(1f);

            // Inside: the player stands in the taproom, so the shell comes away the way it does in play.
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 inside = ground + new Vector2(0f, 0.6f);
            if (body != null) body.position = inside;
            player.transform.position = inside;
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            GameObject keeper = GameObject.Find("HubertGaudet");
            Assert.IsNotNull(keeper, "the tavern keeper is not in the scene");
            if (!flatOnly)
            {
            yield return Shoot(clock, output, "inside-1200-midday", ground, 12f);
            yield return Shoot(clock, output, "inside-2100-evening", ground, 21f);
            File.WriteAllText(Path.Combine(output, "lamps-2100.txt"), LampReport());
            yield return Shoot(clock, output, "inside-2300-late", ground, 23f);
            File.WriteAllText(Path.Combine(output, "lamps-2300.txt"), LampReport());
            File.WriteAllText(Path.Combine(output, "inside.txt"), "inside=" + interior.IsInside + "\n");

            // The indoor lamps' own-colour share, swept on request ("-tavernShares 0.75,1"): the same room at
            // 21:00 and 23:00 at each share, the shipped profile put back after. Evidence for a choice that is
            // the lighting's to make, not this room's; nothing here is saved.
            string shares = Arg("-tavernShares");
            if (shares != null)
            {
                var profile = Resources.Load<LampShadowProfile>("LampShadowProfile");
                Assert.IsNotNull(profile, "no lamp shadow profile");
                float shipped = profile.IndoorPoolOwnColour;
                try
                {
                    foreach (string s in shares.Split(','))
                    {
                        float share = float.Parse(s, CultureInfo.InvariantCulture);
                        profile.IndoorPoolOwnColour = share;
                        string tag = "-share" + Mathf.RoundToInt(share * 100f).ToString("000", CultureInfo.InvariantCulture);
                        yield return Shoot(clock, output, "inside-2100-evening" + tag, ground, 21f);
                        yield return Shoot(clock, output, "inside-2300-late" + tag, ground, 23f);
                    }
                }
                finally { profile.IndoorPoolOwnColour = shipped; }
            }

            // The keeper close, behind his bar of an evening.
            clock.SeekTo((1.0 + 21.0 / 24.0) * clock.Config.SecondsPerDay);
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(4f);
            yield return Lens(0.5f);
            yield return Shoot(clock, output, "keeper-2100-close", (Vector2)keeper.transform.position + new Vector2(0f, 0.6f), 21f);
            File.WriteAllText(Path.Combine(output, "keeper.txt"), "keeper at " + ((Vector2)keeper.transform.position).ToString("F2") + "\n");

            // And beside Wendell, to tell the two apart: Wendell keeps the fish buyer's truck at Nine Mile Creek and
            // is not on the island, so a standee in his own baked build stands a step east of the keeper, in the
            // same light, at the close lens and at the game's own.
            var wendellDef = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.NpcDef>(
                "Assets/_Project/Data/NPCs/WendellArsenault.asset");
            Assert.IsNotNull(wendellDef, "no Wendell def");
            var wendell = new GameObject("WendellStandee");
            wendell.transform.position = keeper.transform.position + new Vector3(WendellStandeeStep, 0f, 0f);
            var wendellSprite = wendell.AddComponent<SpriteRenderer>();
            HiddenHarbours.App.Editor.NpcBodyDresser.Dress(wendell, wendellSprite, wendellDef, null, null, Color.white,
                                                            StandeeHeadingDegrees);
            wendell.AddComponent<YSortSprite>();
            Vector2 twoMen = (Vector2)keeper.transform.position + new Vector2(WendellStandeeStep / 2f, 0.6f);
            yield return Shoot(clock, output, "keeper-beside-wendell-1200-close", twoMen, 12f);
            yield return Shoot(clock, output, "keeper-beside-wendell-2100-close", twoMen, 21f);
            yield return Lens(1f);
            yield return Shoot(clock, output, "keeper-beside-wendell-2100-game", twoMen, 21f);
            Object.Destroy(wendell);
            }

            // Round 8: the keeper lives upstairs. With the player in the bar at one in the morning (abed) and at
            // half past eight (his tea in the armchair) he is on the flat's storey, so the bar does not draw him.
            var log = new System.Text.StringBuilder();
            yield return Shoot(clock, output, "bar-0100-keeper-upstairs", ground, 1f);
            log.Append(KeeperLine("bar 01:00", keeper, interior));
            yield return Shoot(clock, output, "bar-0830-keeper-upstairs", ground, 8.5f);
            log.Append(KeeperLine("bar 08:30", keeper, interior));
            yield return Shoot(clock, output, "bar-2100-keeper-at-the-bar", ground, 21f);
            log.Append(KeeperLine("bar 21:00", keeper, interior));

            // The backroom: framed on its stair (the stair stands along the backroom's east wall).
            HiddenHarbours.World.InteriorStair up = null;
            foreach (var stair in tavern.GetComponentsInChildren<HiddenHarbours.World.InteriorStair>(true))
                if (stair.FromLevel == 0 && stair.ToLevel == 1) up = stair;
            Assert.IsNotNull(up, "the tavern has no stair up");
            Vector2 back = (Vector2)up.transform.position + new Vector2(-1.2f, 0f);
            if (body != null) body.position = back;
            player.transform.position = back;
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            if (!flatOnly)
            {
                yield return Shoot(clock, output, "backroom-1200", back, 12f);
                yield return Shoot(clock, output, "backroom-2100", back, 21f);
                yield return Shoot(clock, output, "backroom-2300", back, 23f);
            }

            // The flat over it, up the gated stair, through the stair's own press from its foot. A stranger to
            // the keeper is refused with the tavern's line (round 9: shot, the bar at 21:00 with the line on
            // screen); the stage is raised HERE, in this fixture only (nothing in play raises it yet), and then
            // the same press climbs.
            Vector2 foot = up.transform.position;
            if (body != null) body.position = foot;
            player.transform.position = foot;
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            var notices = new System.Collections.Generic.List<string>();
            System.Action<DevNotice> listen = n => notices.Add(n.Text);
            EventBus.Subscribe(listen);
            _previousRelationships = GameServices.Relationships;
            _swappedRelationships = true;
            GameServices.Relationships = new PlateStanding(RelationshipStage.Stranger);
            yield return Shoot(clock, output, "bar-2100-stranger-refused", ground, 21f,
                               () => up.Interact(new InteractActor(player.position, Vector2.up, InteractContext.OnFoot)),
                               toastOnPlate: true);
            bool refused = interior.Level == 0;
            log.Append("stranger press: refused=" + refused + " level=" + interior.Level
                       + " notice=\"" + string.Join("|", notices) + "\"\n");
            GameServices.Relationships = new PlateStanding(RelationshipStage.Acquaintance);
            Time.timeScale = 1f;
            up.Interact(new InteractActor(player.position, Vector2.up, InteractContext.OnFoot));
            for (int i = 0; i < 600 && interior.IsClimbing; i++) yield return null;
            EventBus.Unsubscribe(listen);
            Vector2 landedAt = player.position;
            log.Append("acquaintance press: level=" + interior.Level + " landed at " + landedAt.ToString("F2")
                       + " feet " + interior.FootingOf(player).ToString("F2") + " stair head "
                       + ((Vector2)up.Landing.position).ToString("F2") + "\n");
            Assert.IsTrue(refused, "a stranger was let up to the keeper's flat");
            Assert.That(notices, Is.Not.Empty, "the refusal said its line");
            Assert.IsTrue(interior.Level == 1, "the stair would not take an acquaintance up");
            for (int i = 0; i < 20; i++) yield return null;
            Vector2 flat = interior.FootprintFor(1).Centre;
            yield return Shoot(clock, output, "flat-1200-player", flat, 12f);
            log.Append(KeeperLine("flat 12:00", keeper, interior));
            yield return Shoot(clock, output, "flat-2300-player", flat, 23f);
            log.Append(KeeperLine("flat 23:00", keeper, interior));
            yield return Shoot(clock, output, "flat-0100-keeper-abed", flat, 1f);
            log.Append(KeeperLine("flat 01:00", keeper, interior));
            yield return Shoot(clock, output, "flat-0830-keeper-armchair", flat, 8.5f);
            log.Append(KeeperLine("flat 08:30", keeper, interior));
            // Round 9: his spell at his own stove, home from the errands by a quarter past eleven.
            foreach (float hour in new[] { 11f + 15f / 60f, 11.5f, 11f + 50f / 60f })
            {
                string at = Mathf.FloorToInt(hour).ToString("00", CultureInfo.InvariantCulture) +
                            Mathf.RoundToInt((hour % 1f) * 60f).ToString("00", CultureInfo.InvariantCulture);
                yield return Shoot(clock, output, "flat-" + at + "-keeper-kitchen", flat, hour);
                log.Append(KeeperLine("flat " + at, keeper, interior));
            }
            log.Append("player=" + ((Vector2)player.position).ToString("F2") + " flat centre=" + flat.ToString("F2") + "\n");
            File.WriteAllText(Path.Combine(output, "flat.txt"), log.ToString());
        }

        static string KeeperLine(string label, GameObject keeper, HiddenHarbours.World.BuildingInterior interior)
        {
            var sprite = keeper.GetComponent<SpriteRenderer>();
            return string.Format(CultureInfo.InvariantCulture, "{0}: keeper at {1} drawn={2}; player inside={3} level={4}\n",
                label, ((Vector2)keeper.transform.position).ToString("F2"), sprite != null && sprite.enabled,
                interior.IsInside, interior.Level);
        }

        sealed class PlateStanding : IRelationshipService
        {
            readonly RelationshipStage _stage;
            public PlateStanding(RelationshipStage stage) { _stage = stage; }
            public RelationshipStage Stage(string a, string b) => _stage;
            public bool Record(in RelationshipEvent e) => false;
            public int ApplyDay() => 0;
        }

        static string LampReport()
        {
            // What the barroom's lamps were doing when the plate was taken: lit or not, and each glow's light.
            var report = new System.Text.StringBuilder();
            foreach (var lamps in Object.FindObjectsByType<HiddenHarbours.World.TavernLamps>(FindObjectsSortMode.None))
            {
                report.Append("lit=").Append(lamps.Lit).Append('\n');
                foreach (GameObject o in lamps.LitObjects)
                {
                    if (o == null) continue;
                    var light = o.GetComponent<SceneLight>();
                    report.Append(o.name).Append(" active=").Append(o.activeInHierarchy);
                    if (light != null)
                        report.Append(" intensity=").Append(light.Intensity.ToString("R", CultureInfo.InvariantCulture));
                    report.Append('\n');
                }
            }
            // Which lamps the ground pools went to (the nearest few to the camera): a lamp that is lit but not
            // chosen lights neither the floor nor the faces of the people on it.
            foreach (var pools in Resources.FindObjectsOfTypeAll<LampPoolSystem>())
            {
                var chosen = typeof(LampPoolSystem).GetField("_chosen", BindingFlags.NonPublic | BindingFlags.Instance)
                                                   ?.GetValue(pools) as System.Collections.Generic.List<SceneLight>;
                if (chosen == null) continue;
                report.Append("pools=").Append(chosen.Count).Append('\n');
                foreach (SceneLight light in chosen)
                    if (light != null)
                        report.Append("  pool ").Append(light.name).Append(" at ")
                              .Append(((Vector2)light.WorldOrigin).ToString("F2")).Append('\n');
            }
            return report.ToString();
        }

        static float TavernDuskHour()
        {
            // A quarter hour after the tavern lights up, by its own data value.
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.TavernDef>(
                "Assets/_Project/Data/Regions/StPetersVillage/tavern.st_peters.asset");
            Assert.IsNotNull(def, "no tavern def");
            return def.LampsLitFromHour + 0.25f;
        }

        static float DuskHour(HiddenHarbours.Environment.GameClock clock)
        {
            // The sunset hour the shared sky uses: the first hour from 16:00 on that reads as night, less a
            // quarter hour, so the plate is the last light with the windows just coming on.
            for (float h = 16f; h < 23f; h += 0.25f)
                if (WatchFaceState.NightAt(h)) return h - 0.25f;
            return 19.5f;
        }

        IEnumerator Lens(float widen)
        {
            int referenceHeight = Mathf.RoundToInt(GameLensHalfHeight * 2f * widen * Read<int>("assetsPPU"));
            Write("refResolutionY", referenceHeight);
            Write("refResolutionX", Mathf.RoundToInt(referenceHeight * _stage.Camera.aspect));
            // No crop: the lens stays as the game ships it, so the figures keep their pixel grid. A survey view
            // taller than the plate holds at one pixel a texel would be narrowed by that lens, so for those the
            // lens steps aside and the camera takes the asked-for height directly.
            bool tallerThanPlate = referenceHeight > _stage.Height;
            _lens.enabled = !tallerThanPlate;
            if (tallerThanPlate)
                _stage.Camera.orthographicSize = referenceHeight * 0.5f / Read<int>("assetsPPU");
            Time.timeScale = 1f;
            yield return null;
            yield return null;
        }

        IEnumerator Shoot(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, float hour,
                          System.Action beforeCapture = null, bool toastOnPlate = false)
        {
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            clock.SeekTo((1.0 + hour / 24.0) * clock.Config.SecondsPerDay);
            // Longer than the slowest clock check in the scene (the tavern's lamps and front look once a real
            // second), so every hour-driven piece has caught up with the seek before the frame is taken.
            yield return new WaitForSecondsRealtime(1.5f);
            // Something to do just before the frame (a press whose toast should be on it), and the toasts drawn
            // INTO the plate: their canvas is an overlay the stage camera never renders, so for this one frame it
            // draws through that camera instead, and is put back after.
            beforeCapture?.Invoke();
            Canvas toast = null;
            RenderMode toastWas = RenderMode.ScreenSpaceOverlay;
            Camera toastCameraWas = null;
            if (toastOnPlate)
            {
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (c.name == "DevToast_Canvas") toast = c;
                Assert.IsNotNull(toast, "no toast canvas to draw the refusal line");
                toastWas = toast.renderMode;
                toastCameraWas = toast.worldCamera;
                toast.renderMode = RenderMode.ScreenSpaceCamera;
                toast.worldCamera = _stage.Camera;
                toast.planeDistance = 1f;
            }
            Time.timeScale = 0f;
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
            for (int i = 0; i < 4; i++) yield return null;
            byte[] frame = _stage.Capture();
            if (toast != null)
            {
                toast.renderMode = toastWas;
                toast.worldCamera = toastCameraWas;
            }
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(frame);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            Vector3 cam = _stage.Camera.transform.position;
            File.WriteAllText(Path.Combine(output, name + ".txt"), string.Format(CultureInfo.InvariantCulture,
                "hour={0:R}\ncameraX={1:R}\ncameraY={2:R}\northoHalfHeight={3:R}\nwidth={4}\nheight={5}\n",
                clock.HourOfDay, cam.x, cam.y, _stage.Camera.orthographicSize, _stage.Width, _stage.Height));
        }

        T Read<T>(string property) => (T)_lens.GetType().GetProperty(property).GetValue(_lens);
        void Write(string property, object value) => _lens.GetType().GetProperty(property).SetValue(_lens, value);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            if (_lens != null)
            {
                Write("refResolutionX", _refX);
                Write("refResolutionY", _refY);
                _lens.enabled = _lensEnabled;
                _lens = null;
            }
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            if (_swappedRelationships) GameServices.Relationships = _previousRelationships;
            _swappedRelationships = false;
            _capturing = false;
            yield return null;
        }
    }
}
