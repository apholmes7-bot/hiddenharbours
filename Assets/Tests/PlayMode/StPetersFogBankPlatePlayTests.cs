#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    // The fog bank as he meets it, from the play camera, with the game's own dory. Local evidence only.
    public partial class WharfBuildingPass2PlatePlayTests
    {
        sealed class WeekOneSave : ISaveService
        {
            readonly System.Collections.Generic.HashSet<string> _flags = new System.Collections.Generic.HashSet<string>();
            readonly ISaveService _was;
            public WeekOneSave(ISaveService was) { _was = was; _flags.Add("st_peters.first_week"); }
            public SaveData Current => _was != null ? _was.Current : null;
            public bool GetFlag(string key) => _flags.Contains(key) || key != "st_peters.weather_turned" && _was != null && _was.GetFlag(key);
            public void SetFlag(string key, bool value) { if (value) _flags.Add(key); else _flags.Remove(key); }
            public void Save() { }
        }

        /// <summary>The player's own boat in this scene, or the first hull that is anybody's.</summary>
        static BoatController FilmBoat()
        {
            var boats = Object.FindObjectsByType<BoatController>(FindObjectsInactive.Exclude);
            return boats.FirstOrDefault(b => b.Hull != null && b.Hull.name.StartsWith("Dory"))
                   ?? boats.First(b => b.Hull != null);
        }

        /// <summary>Him aboard and at the oars, by the switcher's own two steps; the keys are left to the film.</summary>
        static BoatController TakeTheOars()
        {
            var switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.IsNotNull(switcher, "no ControlSwitcher");
            object Its(string name) => typeof(ControlSwitcher).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(switcher);
            void Do(string name) => typeof(ControlSwitcher).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, System.Type.EmptyTypes, null).Invoke(switcher, null);
            if (switcher.Mode == ControlMode.OnFoot) Do("BoardDeckFromShore");
            if (switcher.Mode == ControlMode.OnDeck) Do("TakeHelm");
            Assert.AreEqual(ControlMode.Aboard, switcher.Mode);
            if (Its("_boatInput") is Behaviour keys) keys.enabled = false;
            return (BoatController)Its("_boatController");
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_FogBank([Values("day", "night", "gale", "storm")] string which)
        {
            string dir = WeatherDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "fog_" + which;
            string film = Path.Combine(dir, "film_" + which);
            Directory.CreateDirectory(film);
            _filmFrame = 0;

            CampaignBarrierDirector director = CampaignBarrierDirector.Instance;
            var walls = Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder);
            var committed = Resources.LoadAll<FogBankDef>(CampaignBarrierDirector.ResourcesFolder);
            FogBankDef fog = Object.Instantiate(committed.Single());
            fog.StandsInsteadOfStorm = which != "storm";
            ISaveService save = GameServices.Save;
            var wall = walls.Single(w => w.Id == "campaign_barrier.st_peters_storm_south");
            BoatController boat = FilmBoat();
            Vector3 was = boat.transform.position;
            Quaternion lay = boat.transform.rotation;
            bool ran = boat.enabled;
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 3, 32);   // what the game frames the dory at
            try
            {
                yield return PinTheHour(which == "night" ? 2 * 24 + 23f : which == "gale" ? 4 * 24 + 22f : 24 + 11f, 6f);
                GameServices.Save = new WeekOneSave(save);
                director.LoadWalls(walls);
                director.LoadFog(fog);
                Vector2 start = wall.EdgePoint + wall.PushDirection * (fog.CloseFromMetres + 2f) + new Vector2(40f, 0f);
                boat.enabled = true;
                var body = boat.GetComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Dynamic;
                body.simulated = true;
                boat.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, -wall.PushDirection)));
                body.position = start;
                boat.Stop();
                Assert.AreSame(boat, TakeTheOars(), "he rows the boat that is filmed");
                GameServices.Helm.SetPilotedHull(boat);
                GameServices.Helm.SetPlayersBoat(boat);
                yield return RunFor(2f);   // the camera takes up the boat's framing by itself; it is held to it after
                body.position = start;
                body.linearVelocity = Vector2.zero;
                yield return FrameOn(OnTheHalfMetre(start), tall);
                yield return ShadersReady();
                yield return RunFor(1f);   // FrameOn leaves the game stopped
                body.linearVelocity = -wall.PushDirection * 2.5f;

                Time.captureFramerate = FilmFramesPerSecond;
                float after = 0f, without = 0f, blind = 0f;
                bool turned = false;
                int kept = 0;
                for (int f = 0; f < FilmFramesPerSecond * 29 && after < 8f; f++)
                {
                    // As he would: out until she turns, then hands off, then home.
                    boat.SetOarInput(1f, 1f, false);
                    boat.SetControl(1f, 0f);
                    yield return null;
                    Vector3 at = boat.transform.position;
                    _anchor.transform.position = new Vector3(at.x, at.y, 0f);   // the game's own follow keeps her
                    float dt = 1f / FilmFramesPerSecond;
                    if (director.TurningHome) { without += dt; turned = true; }
                    else if (turned) after += dt;
                    if (LocalWeather.Fog.Blind01 >= 1f) blind += dt;
                    WriteFilmFrame(film);
                    if (f % (FilmFramesPerSecond * 2) == 0)
                    {
                        WriteWindFrame(Path.Combine(dir, $"F_{which}_{kept++:00}.png"));
                        Debug.Log($"[Weather] FOG {which} s {f / (float)FilmFramesPerSecond:0.0} inside {LocalWeather.Fog.Inside(at):0.0} " +
                                  $"closed {director.Close01:0.00} sees {LocalWeather.Fog.SeeMetres:0.0} turning {director.TurningHome}");
                    }
                }
                Time.captureFramerate = 0;
                Debug.Log($"[Weather] FOG {which} without helm {without:0.0} s, blind {blind:0.0} s, wind {GameServices.Environment.Sample().WindVector.magnitude:0.0}");

                // What it costs: the same view with and without the bank, right in it.
                boat.enabled = false;
                body.simulated = false;
                Vector2 deep = wall.EdgePoint + wall.PushDirection * (fog.BlindMetres + 8f) + new Vector2(40f, 0f);
                boat.transform.position = deep;
                yield return FrameOn(OnTheHalfMetre(deep), tall);
                yield return RunFor(2f);
                float with = 0f, bare = 0f;
                LocalFog shown = LocalWeather.Fog;
                for (int round = 0; round < 3; round++)
                {
                    LocalWeather.SetFog(in shown);
                    with += FrameMs();
                    LocalWeather.SetFog(default);
                    bare += FrameMs();
                }
                Debug.Log($"[Weather] COST fog {which} {bare / 3f:0.00} ms without, {with / 3f:0.00} ms with");

                if (which == "day" || which == "night")
                {
                    LocalWeather.SetFog(in shown);
                    foreach (float inside in new[] { fog.CloseFromMetres + 14f, fog.CloseFromMetres + 2f })
                    {
                        Vector2 off = wall.EdgePoint + wall.PushDirection * inside + new Vector2(40f, 0f);
                        boat.transform.position = off;
                        yield return FrameOn(OnTheHalfMetre(off), CameraFollow.WorldHeightAtZoom(PlateHeightPx, 1, 32));
                        yield return RunFor(1f);
                        WriteWindFrame(Path.Combine(dir, $"F_{which}_widest_{inside:0}.png"));
                    }
                }
            }
            finally
            {
                Time.captureFramerate = 0;
                Time.timeScale = 1f;
                GameServices.Save = save;
                GameServices.Helm.SetPilotedHull(null);
                GameServices.Helm.SetPlayersBoat(null);
                director.LoadWalls(walls);
                director.LoadFog(committed);
                LocalWeather.Clear();
                Object.Destroy(fog);
                if (boat != null) { boat.transform.SetPositionAndRotation(was, lay); boat.enabled = ran; }
            }
        }

        /// <summary>The bank from where it first comes into the picture, sun, rain and night; and the same places seen with
        /// the bank and without it, which must be the same picture wherever the bank is not in view.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_TheBankFromInside()
        {
            string dir = WeatherDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "bank_from_inside";
            CampaignBarrierDirector director = CampaignBarrierDirector.Instance;
            FogBankDef fog = Resources.LoadAll<FogBankDef>(CampaignBarrierDirector.ResourcesFolder).Single();
            var south = Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder).Single(w => w.Id == "campaign_barrier.st_peters_storm_south");
            ISaveService save = GameServices.Save;
            float foot = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 3, 32), widest = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var changed = new System.Collections.Generic.List<string>();
            BoatController boat = FilmBoat();
            bool aboard = false;
            try
            {
                foreach (var hour in new (string Name, float At, float Rain)[] { ("sun", 5 * 24 + 13f, 0f), ("rain", 5 * 24 + 13f, 1f), ("night", 5 * 24 + 23f, 0f) })
                {
                    GameServices.Save = save;
                    LocalWeather.Clear();
                    yield return PinTheHour(hour.At, 6f);
                    GameServices.Save = new WeekOneSave(save);
                    yield return RunFor(1f);
                    Assert.IsTrue(LocalWeather.Fog.Showing, "the bank stands");
                    if (hour.Rain > 0f)
                    {
                        LocalWeather.Set(new LocalWeatherShade(1f, Vector2.zero, 0.55f, 0.3f), false);
                        LocalWeather.SetSquall(new LocalSquall(0f, Vector2.right, 0f, 0.5f, Color.black, hour.Rain, new Vector2(8f, 2f)));
                    }
                    Vector2 At(float inside) => south.EdgePoint + south.PushDirection * inside + new Vector2(40f, 0f);
                    // A boat as big as frames the most water, and his dory a few strokes further out.
                    yield return FrameOn(OnTheHalfMetre(At(fog.BankMetres + 2f)), CameraFollow.WorldHeightAtZoom(PlateHeightPx, 1, 32));
                    yield return ShadersReady();
                    yield return RunFor(1f);
                    WriteWindFrame(Path.Combine(dir, $"B_{hour.Name}_wide.png"));
                    var body = boat.GetComponent<Rigidbody2D>();
                    boat.enabled = true;
                    body.bodyType = RigidbodyType2D.Dynamic;
                    body.simulated = true;
                    boat.transform.SetPositionAndRotation(At(fog.CloseFromMetres - 4f), Quaternion.Euler(0f, 0f, 180f));
                    body.position = At(fog.CloseFromMetres - 4f);
                    boat.Stop();
                    if (!aboard) { TakeTheOars(); aboard = true; }
                    boat.enabled = false;
                    body.simulated = false;
                    GameServices.Helm.SetPilotedHull(boat);
                    GameServices.Helm.SetPlayersBoat(boat);
                    yield return RunFor(2f);
                    yield return FrameOn(OnTheHalfMetre(At(fog.CloseFromMetres - 4f)), foot);
                    yield return RunFor(1f);
                    WriteWindFrame(Path.Combine(dir, $"B_{hour.Name}_dory.png"));
                    GameServices.Helm.SetPilotedHull(null);
                    GameServices.Helm.SetPlayersBoat(null);
                    yield return RunFor(1f);
                    foreach (var shot in new (string Name, Vector2 At, float Tall)[]
                    {
                        ("village", new Vector2(10f, 24f), widest), ("wharf", new Vector2(222f, 0f), widest),
                        ("pots", new Vector2(261f, -80f), widest), ("wednesday", new Vector2(238f, -107f), widest),
                        ("sunday", new Vector2(-200f, -80f), widest), ("barend", new Vector2(-350f, 0f), widest), ("southshore", new Vector2(60f, -80f), widest),
                    })
                    {
                        yield return FrameOn(OnTheHalfMetre(shot.At), shot.Tall);
                        yield return ShadersReady();
                        yield return RunFor(1f);
                        Time.timeScale = 0f;
                        LocalFog bank = LocalWeather.Fog;
                        yield return null;
                        yield return null;
                        byte[] with = Capture();
                        if (shot.Name is "barend" or "village" or "southshore") WriteWindFrame(Path.Combine(dir, $"B_{hour.Name}_{shot.Name}.png"));
                        byte[] again = Capture();
                        LocalWeather.SetFog(default);
                        HiddenHarbours.Art.FogBank.Instance.gameObject.SetActive(false);
                        byte[] bare = Capture();
                        HiddenHarbours.Art.FogBank.Instance.gameObject.SetActive(true);
                        LocalWeather.SetFog(in bank);
                        int unlike = 0, own = 0;
                        for (int k = 0; k < with.Length; k++) { if (with[k] != bare[k]) unlike++; if (with[k] != again[k]) own++; }
                        Debug.Log($"[Weather] BANK {hour.Name} {shot.Name}: {unlike} bytes unlike without it, {own} between two alike, of {with.Length}");
                        if (unlike > own) changed.Add($"{hour.Name} {shot.Name} {unlike} over {own}");
                    }
                    Time.timeScale = 1f;
                }
                Assert.IsEmpty(changed, string.Join("\n", changed));
            }
            finally
            {
                Time.timeScale = 1f;
                GameServices.Save = save;
                LocalWeather.Clear();
            }
        }

        /// <summary>The sea off the south bank with the bank and without it, the same moment: side by side with the
        /// dory in view, and how light and how grey it is at every five metres from the map's edge.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_TheSeaByTheBank_WithItAndWithout()
        {
            string dir = WeatherDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "sea_by_the_bank";
            FogBankDef fog = Resources.LoadAll<FogBankDef>(CampaignBarrierDirector.ResourcesFolder).Single();
            var south = Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder).Single(w => w.Id == "campaign_barrier.st_peters_storm_south");
            ISaveService save = GameServices.Save;
            var sky = (IVisibilitySource)GameServices.Environment;
            float widest = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 1, 32);
            BoatController boat = FilmBoat();
            bool aboard = false;
            // The clearest middle of a day there is in the first week, by the game's own schedule.
            float clear = 0f, best = -1f;
            for (int day = 1; day < 7; day++)
                for (float h = 10f; h <= 15f; h += 0.5f)
                {
                    float view = sky.VisibilityAt((day + h / 24.0) * GameServices.Config.SecondsPerDay);
                    if (view > best) (best, clear) = (view, (day - 1) * 24f + h);
                }
            Vector2 At(float inside) => south.EdgePoint + south.PushDirection * inside + new Vector2(40f, 0f);
            try
            {
                foreach (var hour in new (string Name, float At, float Rain)[] { ("sun", clear, 0f), ("rain", clear, 1f), ("night", 5 * 24 + 23f, 0f) })
                {
                    GameServices.Save = save;
                    LocalWeather.Clear();
                    yield return PinTheHour(hour.At, 6f);
                    GameServices.Save = new WeekOneSave(save);
                    yield return RunFor(1f);
                    Assert.IsTrue(LocalWeather.Fog.Showing, "the bank stands");
                    if (hour.Rain > 0f)
                    {
                        LocalWeather.Set(new LocalWeatherShade(1f, Vector2.zero, 0.55f, 0.3f), false);
                        LocalWeather.SetSquall(new LocalSquall(0f, Vector2.right, 0f, 0.5f, Color.black, hour.Rain, new Vector2(8f, 2f)));
                    }
                    EnvironmentSample air = GameServices.Environment.Sample();
                    Debug.Log($"[Weather] SEA {hour.Name}: day {(int)(hour.At / 24f) + 2} hour {hour.At % 24f:0.0}, view {air.Visibility:0.00}, wind {air.WindVector.magnitude:0.0} m/s, sea {air.SeaState01:0.00}");
                    Vector2 hers = At(fog.CloseFromMetres + 2f);
                    var body = boat.GetComponent<Rigidbody2D>();
                    boat.enabled = true;
                    body.bodyType = RigidbodyType2D.Dynamic;
                    body.simulated = true;
                    boat.transform.SetPositionAndRotation(hers, Quaternion.Euler(0f, 0f, 180f));
                    body.position = hers;
                    boat.Stop();
                    if (!aboard) { TakeTheOars(); aboard = true; }
                    boat.enabled = false;
                    body.simulated = false;
                    GameServices.Helm.SetPilotedHull(boat);
                    GameServices.Helm.SetPlayersBoat(boat);
                    yield return RunFor(2f);
                    foreach (float middle in new[] { 28f, 58f, fog.CloseFromMetres + 2f, 88f, 100f, 118f })
                    {
                        Vector2 at = OnTheHalfMetre(At(middle));
                        yield return FrameOn(at, widest);
                        yield return ShadersReady();
                        yield return RunFor(1f);
                        Time.timeScale = 0f;
                        LocalFog bank = LocalWeather.Fog;
                        yield return null;
                        yield return null;
                        byte[] with = Capture();
                        LocalWeather.SetFog(default);
                        HiddenHarbours.Art.FogBank.Instance.gameObject.SetActive(false);
                        byte[] bare = Capture();
                        HiddenHarbours.Art.FogBank.Instance.gameObject.SetActive(true);
                        LocalWeather.SetFog(in bank);
                        WriteBeside(Path.Combine(dir, $"S_{hour.Name}_{middle:0}_with_and_without.png"), with, bare);
                        float metres = _cam.orthographicSize * 2f / _h, foot = at.y - _cam.orthographicSize - south.EdgePoint.y;
                        for (float band = Mathf.Ceil(foot / 5f) * 5f; band + 5f <= foot + _h * metres; band += 5f)
                        {
                            int from = Mathf.RoundToInt((band - foot) / metres), to = Mathf.RoundToInt((band + 5f - foot) / metres);
                            Debug.Log($"[Weather] SEA {hour.Name} frame {middle:0} {band:0}-{band + 5f:0} m: with {Reading(with, from, to)}; without {Reading(bare, from, to)}; {Unlike(with, bare, from, to):0.0} % of it changed");
                        }
                    }
                    GameServices.Helm.SetPilotedHull(null);
                    GameServices.Helm.SetPlayersBoat(null);
                    // The east and the north, with nobody on the water: the same reading.
                    foreach (string side in new[] { "east", "north" })
                    {
                        var wall = Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder).Single(w => w.Id == "campaign_barrier.st_peters_storm_" + side);
                        Vector2 along = new Vector2(-wall.PushDirection.y, wall.PushDirection.x);
                        foreach (float middle in new[] { 30f, 60f, 90f })
                        {
                            Vector2 at = OnTheHalfMetre(wall.EdgePoint + wall.PushDirection * middle + along * 40f);
                            yield return FrameOn(at, widest);
                            yield return ShadersReady();
                            yield return RunFor(1f);
                            Time.timeScale = 0f;
                            LocalFog bank = LocalWeather.Fog;
                            yield return null;
                            yield return null;
                            byte[] with = Capture();
                            LocalWeather.SetFog(default);
                            HiddenHarbours.Art.FogBank.Instance.gameObject.SetActive(false);
                            byte[] bare = Capture();
                            HiddenHarbours.Art.FogBank.Instance.gameObject.SetActive(true);
                            LocalWeather.SetFog(in bank);
                            WriteBeside(Path.Combine(dir, $"S_{hour.Name}_{side}_{middle:0}_with_and_without.png"), with, bare);
                            SideReading($"{hour.Name} {side} frame {middle:0}", with, bare, at, wall);
                        }
                    }
                }
            }
            finally
            {
                Time.timeScale = 1f;
                GameServices.Save = save;
                LocalWeather.Clear();
            }
        }

        /// <summary>A rain of the first week's own, now that thick air is no fog, beside the same rain as it was; and the
        /// week's one foggy morning.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_RainThatIsNoFog_AndTheFoggyMorning()
        {
            string dir = WeatherDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "rain_and_fog_days";
            IEnvironmentService env = GameServices.Environment;
            var sky = (IVisibilitySource)env;
            float widest = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            float Falls(float hours)
            {
                double at = (1.0 + hours / 24.0) * GameServices.Config.SecondsPerDay;
                return AmbientParticleMath.RainIntensity(sky.AirClarityAt(at), env.SeaState01At(at), 0f, 1f, 0.65f, 0.40f, 0.30f);
            }
            float wet = 0f, most = 0f;
            for (int day = 0; day < 3; day++)
                for (float h = 8f; h <= 18f; h += 0.25f)
                    if (Falls(day * 24f + h) > most) (most, wet) = (Falls(day * 24f + h), day * 24f + h);
            Assert.Greater(most, 0.1f, "it rains by day in the first week");
            var shots = new (string Name, Vector2 At)[] { ("village", new Vector2(10f, 24f)), ("wharf", new Vector2(222f, 0f)), ("sea", new Vector2(261f, -80f)) };
            try
            {
                LocalWeather.Clear();
                yield return PinTheHour(wet, 6f);
                EnvironmentSample air = env.Sample();
                Debug.Log($"[Weather] RAIN day {(int)(wet / 24f) + 2} hour {wet % 24f:0.00}: falls {most:0.00}, view {air.Visibility:0.00} (was {air.AirClarity:0.00}), wind {air.WindVector.magnitude:0.0}");
                foreach (var shot in shots)
                {
                    LocalWeather.Clear();
                    yield return FrameOn(OnTheHalfMetre(shot.At), widest);
                    yield return ShadersReady();
                    yield return RunFor(6f);
                    Time.timeScale = 0f;
                    yield return null;
                    byte[] now = Capture();
                    LocalWeather.Set(new LocalWeatherShade(1f, Vector2.zero, air.AirClarity, 0f), false);
                    yield return RunFor(6f);
                    Time.timeScale = 0f;
                    yield return null;
                    byte[] before = Capture();
                    WriteBeside(Path.Combine(dir, $"R_rain_{shot.Name}_now_and_before.png"), now, before);
                }
                LocalWeather.Clear();
                foreach (var hour in new[] { 5f, 6.5f, 7.75f, 8.5f })
                {
                    yield return PinTheHour(3 * 24 + hour, 6f);
                    Debug.Log($"[Weather] FOGGY MORNING day 5 hour {hour:0.00}: view {env.Sample().Visibility:0.00}");
                    foreach (var shot in shots)
                    {
                        yield return FrameOn(OnTheHalfMetre(shot.At), widest);
                        yield return ShadersReady();
                        yield return RunFor(2f);
                        WriteWindFrame(Path.Combine(dir, $"R_day5_{hour * 100f:0000}_{shot.Name}.png"));
                    }
                }
            }
            finally
            {
                Time.timeScale = 1f;
                LocalWeather.Clear();
            }
        }

        /// <summary>The same reading off any side: each picture point by its own distance from that side's edge.</summary>
        void SideReading(string name, byte[] with, byte[] bare, Vector2 at, CampaignBarrierDef wall)
        {
            const int Bands = 40;
            var n = new int[Bands];
            var unlike = new int[Bands];
            var light = new double[Bands, 2];
            float metres = _cam.orthographicSize * 2f / _h;
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    Vector2 point = at + new Vector2((x + 0.5f - _w * 0.5f) * metres, (y + 0.5f - _h * 0.5f) * metres);
                    int band = Mathf.FloorToInt(Vector2.Dot(point - wall.EdgePoint, wall.PushDirection) / 5f);
                    if (band < 0 || band >= Bands) continue;
                    int k = (y * _w + x) * 4;
                    n[band]++;
                    light[band, 0] += 0.2126 * with[k] + 0.7152 * with[k + 1] + 0.0722 * with[k + 2];
                    light[band, 1] += 0.2126 * bare[k] + 0.7152 * bare[k + 1] + 0.0722 * bare[k + 2];
                    if (with[k] != bare[k] || with[k + 1] != bare[k + 1] || with[k + 2] != bare[k + 2]) unlike[band]++;
                }
            for (int b = 0; b < Bands; b++)
                if (n[b] > 10000)
                    Debug.Log($"[Weather] SEA {name} {b * 5}-{b * 5 + 5} m: light with {light[b, 0] / n[b] / 2.55:0.0} without {light[b, 1] / n[b] / 2.55:0.0}; {100.0 * unlike[b] / n[b]:0.0} % of it changed");
        }

        /// <summary>How light (0 to 100) and how coloured (0 to 100) the rows are on the whole, the boat left out.</summary>
        string Reading(byte[] of, int from, int to)
        {
            double light = 0, colour = 0;
            int n = 0;
            for (int y = from; y < to; y++)
                for (int x = 0; x < _w; x++)
                {
                    if (Mathf.Abs(x - _w / 2) < 120) continue;
                    int k = (y * _w + x) * 4;
                    int most = Mathf.Max(of[k], of[k + 1], of[k + 2]), least = Mathf.Min(of[k], of[k + 1], of[k + 2]);
                    light += 0.2126 * of[k] + 0.7152 * of[k + 1] + 0.0722 * of[k + 2];
                    if (most > 0) colour += (most - least) / (double)most;
                    n++;
                }
            return $"light {light / n / 2.55:0.0} colour {colour / n * 100:0.0}";
        }

        double Unlike(byte[] a, byte[] b, int from, int to)
        {
            int n = 0;
            for (int k = from * _w * 4; k < to * _w * 4; k += 4)
                if (a[k] != b[k] || a[k + 1] != b[k + 1] || a[k + 2] != b[k + 2]) n++;
            return 100.0 * n / ((to - from) * _w);
        }

        void WriteBeside(string path, byte[] left, byte[] right)
        {
            var tex = new Texture2D(_w * 2 + 8, _h, TextureFormat.RGBA32, false);
            var both = new byte[tex.width * _h * 4];
            for (int i = 0; i < both.Length; i++) both[i] = 255;
            for (int y = 0; y < _h; y++)
            {
                System.Array.Copy(left, y * _w * 4, both, y * tex.width * 4, _w * 4);
                System.Array.Copy(right, y * _w * 4, both, (y * tex.width + _w + 8) * 4, _w * 4);
            }
            tex.LoadRawTextureData(both);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
#endif
