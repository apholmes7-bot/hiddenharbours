using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Plates of the gear on Monique Landry's deck in the real St Peters scene, through the game's own camera:
    /// the same three moments of her day (a pot at her hauler, crates filling) BEFORE (the deck gear drawn as
    /// pictures, the crate cut at its middle, as main draws it) and AFTER (the gear as meshes on her mesh hull),
    /// by day and with her day moved to sunset. The Def changes are made in memory and put back. GPU only; CI
    /// skips it. Crops land under the temporary cache path (deck-gear/) and are never committed.
    /// </summary>
    public sealed class DeckGearPlatePlayTests
    {
        private const string PlateDir = "deck-gear";
        private const float SettleRealSeconds = 0.5f;
        private const float SunsetHour = 19.25f;
        private const float NightHour = 22.5f;
        private const string LobsterLicenceId = "license.lobster";
        private const float CropWidthMeters = 13f, CropHeightMeters = 9f;

        private WharfNightStage _stage;
        private LicenseService _plateLicenses;
        private bool _autoBindWas, _registryWasEmpty;
        private NpcPotDayDef _def;
        private float _departWas;
        private HullPropMeshDef _crateWas, _potWas;
        private Vector2 _footprintWas;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_plateLicenses != null) Object.Destroy(_plateLicenses.gameObject);
            if (_def != null)
            {
                _def.DepartHour = _departWas;
                _def.DeckCrateMesh = _crateWas;
                _def.DeckCrateFootprintMeters = _footprintWas;
                if (_def.Trap != null) _def.Trap.PotMesh = _potWas;
            }
            NpcPotBoats.AutoBind = false;
            NpcPotBoats boats = NpcPotBoats.Instance;
            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            if (boats != null && library != null)
                foreach (NpcPotDayDef d in library.Days)
                    if (d != null) boats.Unbind(d.Id);
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _autoBindWas;
            if (_registryWasEmpty) FishSpeciesRegistry.Reset();
        }

        private string _prefix = "";

        [UnityTest, Timeout(1800000)]
        public IEnumerator HerDeckGear_BeforeAndAfter_DayAndSunset()
            => Run("StPeters", "potday.stp_landry_monique", "", new[] { ("day", 0f), ("sunset", SunsetHour) });

        /// <summary>A Nine Mile Creek pot boat, so the rail the pot is landed on is checked on a second hull.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator ANineMileCreekDeck_BeforeAndAfter_Day()
            => Run("NineMileCreek", "potday.nmc_gallant_marie", "nmc-", new[] { ("day", 0f) });

        /// <summary>Lights are (name, the hour her middle moment is moved to; 0 = her own day).</summary>
        private IEnumerator Run(string sceneName, string defId, string prefix, (string, float)[] lights)
        {
            _prefix = prefix;
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            Debug.Log($"[{PlateDir}] save in use: {SaveStore.ActivePath}");
            _autoBindWas = NpcPotBoats.AutoBind;

            NpcPotBoats.AutoBind = false;
            _stage = new WharfNightStage(sceneName, PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(12f);

            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            Assert.IsNotNull(library);
            foreach (NpcPotDayDef d in library.Days) if (d != null && d.Id == defId) _def = d;
            Assert.IsNotNull(_def, defId);
            Assert.IsNotNull(_def.Trap, "her pot day names no trap");
            _departWas = _def.DepartHour;
            _crateWas = _def.DeckCrateMesh;
            _potWas = _def.Trap.PotMesh;
            _footprintWas = _def.DeckCrateFootprintMeters;
            Assert.IsNotNull(_crateWas, "bake the deck gear first: her pot day has no crate mesh");
            Assert.IsNotNull(_potWas, "bake the deck gear first: the lobster trap has no pot mesh");

            MooredBoat hull = null;
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == _def.OwnerId) hull = m;
            Assert.IsNotNull(hull, $"the scene has no moored boat for {_def.OwnerId}");

            NpcPotBoats.AutoBind = true;
            float until = Time.realtimeSinceStartup + 3f;
            while ((NpcPotBoats.Instance == null || !NpcPotBoats.Instance.IsBound(defId)) && Time.realtimeSinceStartup < until)
                yield return null;
            NpcPotBoats.AutoBind = false;
            NpcPotBoats boats = NpcPotBoats.Instance;
            Assert.IsNotNull(boats, "no pot-boat presenter in the scene");

            double day = GameServices.SecondsPerDay;
            int seed = GameServices.Environment.WorldSeed;
            GameConfig config = GameServices.Config;
            int daysPerSeason = config != null ? config.DaysPerSeason : GameConfig.DefaultDaysPerSeason;
            int startDayOfYear = config != null ? config.StartDayOfYear : GameConfig.DefaultDaysPerSeason;
            int firstDay = NpcPotDay.DayIndexOf(GameServices.Clock.TotalSeconds, day);

            // The catch is rolled off the species registry; a region loaded by the runner may not have booted it.
#if UNITY_EDITOR
            _registryWasEmpty = FishSpeciesRegistry.Count == 0;
            if (_registryWasEmpty)
                foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:FishSpeciesDef", new[] { "Assets/_Project/Data/Fish" }))
                {
                    var fish = UnityEditor.AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                    if (fish != null) FishSpeciesRegistry.Register(fish);
                }
#endif
            Debug.Log($"[{PlateDir}] species registered {FishSpeciesRegistry.Count} (was empty {_registryWasEmpty})");
            // ⚠️ Her keepers are filtered by the PLAYER's licences (DeckPot -> UnlicensedCatch.MustReleaseHauled), so
            // with none every lobster she hauls goes back and no crate ever stands on her deck. The run's own save
            // (never the player's, asserted above) is given the lobster licence so her crates fill.
            // Stage teardown resets the service registry. AfterSceneLoad bootstraps only
            // once per run, so re-register the surviving component or supply a local one.
            if (GameServices.Licenses == null)
            {
                var licenses = Object.FindFirstObjectByType<LicenseService>();
                if (licenses != null) licenses.Register();
                else _plateLicenses = new GameObject("[Deck gear licences]").AddComponent<LicenseService>();
            }
            Assert.IsNotNull(GameServices.Licenses, "no licence service in the scene");
            GameServices.Licenses.Grant(LobsterLicenceId);
            Assert.IsTrue(GameServices.Licenses.IsLicensed(LobsterLicenceId));

            // A day in her season with keepers in her crates by the last pot: her crates only stand on deck
            // once they hold one. The season is the clock's, read at that day.
            int dayIndex = -1;
            NpcPotDay plan = null;
            for (int d = firstDay; d < firstDay + 4 * daysPerSeason && dayIndex < 0; d++)
            {
                GameServices.Clock.SeekTo(d * day + 0.5 * day);
                yield return null;
                NpcPotDay today = NpcPotDay.Build(_def, seed, d, day, daysPerSeason, startDayOfYear);
                NpcPotDay yesterday = NpcPotDay.Build(_def, seed, d - 1, day, daysPerSeason, startDayOfYear);
                if (today.PotCount == 0) continue;
                NpcPotDayCatch c = NpcPotDayCatch.Build(_def, seed, today, yesterday, GameServices.Clock.Season,
                                                        GameServices.Environment.WaterLevelAt, day);
                int last = today.PotCount - 1;
                if (d < firstDay + 3)
                    Debug.Log($"[{PlateDir}] day {d}: fishing {today.Fishing}, setting day {today.SettingDay}, yesterday fishing " +
                              $"{yesterday.Fishing}, kept {c.KeptCount}, returned {c.ReturnedCount}, season {GameServices.Clock.Season}");
                if (today.SetStart[last] - today.HaulEnd[last] > 1.0 && c.StowedAt(AboardAt(today, last)) > 0)
                {
                    dayIndex = d;
                    plan = today;
                }
            }
            Assert.GreaterOrEqual(dayIndex, 0, "no day in a year of hers stows a keeper by her last pot");
            Debug.Log($"[{PlateDir}] shooting day {dayIndex} (first looked at {firstDay}), season {GameServices.Clock.Season}");
            List<double> moments = PickMoments(plan, day);
            Assert.AreEqual(3, moments.Count, "her day has fewer than three moments to shoot");

            // Sunset and night: move her whole day so the middle moment falls at that hour.
            double mid = plan.DepartSeconds + moments[1];
            float midHour = (float)((mid - plan.DayStartSeconds) / day * 24.0);

            foreach ((string light, float hour) in lights)
            {
                float depart = hour <= 0f ? _departWas : Mathf.Clamp(_departWas + (hour - midHour), 0f, 23.5f);
                foreach (bool after in new[] { false, true })
                {
                    _def.DepartHour = depart;
                    _def.DeckCrateMesh = after ? _crateWas : null;
                    _def.Trap.PotMesh = after ? _potWas : null;
                    _def.DeckCrateFootprintMeters = after ? _footprintWas : Vector2.zero;
                    boats.Unbind(defId);
                    yield return null;
                    Assert.IsTrue(boats.TryBind(_def, hull), "she would not bind again");
                    NpcPotDay today = NpcPotDay.Build(_def, seed, dayIndex, day, daysPerSeason, startDayOfYear);
                    for (int k = 0; k < moments.Count; k++)
                    {
                        double t = today.DepartSeconds + moments[k];
                        string name = $"{_prefix}{(after ? "after" : "before")}-{light}-{k}.png";
                        yield return Shoot(name, t, hull, today.PoseAt(t).HeadingDegrees, boats, after);
                    }
                }
            }
        }

        /// <summary>The moment pot <paramref name="p"/> lies at her hauler, between its haul and its set.</summary>
        private static double AboardAt(NpcPotDay d, int p) => 0.5 * (d.HaulEnd[p] + d.SetStart[p]);

        /// <summary>
        /// Three moments late in her day (crates filling) whose headings are as far apart as the last stretch
        /// allows: the last pot at her hauler first, then the two that face most differently from what is
        /// chosen, sampled from the last pot's haul to her berth. Returned as seconds after she departs, so the
        /// same moments can be found in her day moved to sunset.
        /// </summary>
        private static List<double> PickMoments(NpcPotDay d, double secondsPerDay)
        {
            var chosen = new List<double>();
            int last = -1;
            for (int p = d.PotCount - 1; p >= 0 && last < 0; p--) if (d.SetStart[p] - d.HaulEnd[p] > 1.0) last = p;
            if (last < 0) return chosen;
            double first = AboardAt(d, last);
            var samples = new List<(double t, float h)>();
            double from = first - secondsPerDay * (1.5 / 24.0), until = d.ReturnSeconds + 30.0;
            for (double t = from; t <= until; t += 15.0) samples.Add((t, d.PoseAt(t).HeadingDegrees));
            var heads = new List<float> { d.PoseAt(first).HeadingDegrees };
            chosen.Add(first);
            var sb = new System.Text.StringBuilder($"[{PlateDir}] headings from {from:0} to {until:0}:");
            for (int i = 0; i < samples.Count; i += 8) sb.Append($" {samples[i].h:0}");
            Debug.Log(sb.ToString());
            while (chosen.Count < 3)
            {
                double best = double.NaN; float bestGap = -1f, bestH = 0f;
                foreach ((double t, float h) in samples)
                {
                    float gap = float.MaxValue;
                    foreach (float c in heads) gap = Mathf.Min(gap, Mathf.Abs(Mathf.DeltaAngle(h, c)));
                    if (gap > bestGap) { bestGap = gap; best = t; bestH = h; }
                }
                chosen.Add(best);
                heads.Add(bestH);
            }
            chosen.Sort();
            for (int i = 0; i < chosen.Count; i++) chosen[i] -= d.DepartSeconds;
            return chosen;
        }

        private IEnumerator Shoot(string name, double clockSeconds, MooredBoat hull, float heading, NpcPotBoats boats, bool after)
        {
            GameServices.Clock.SeekTo(clockSeconds);
            Time.timeScale = 1f;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int still = 0, frames = 0;
            while (still < 4 && frames < 600)
            {
                yield return null;
                frames++;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                still = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b) < 1e-4f ? still + 1 : 0;
                tint = now;
            }
            float until = Time.realtimeSinceStartup + SettleRealSeconds;
            while (Time.realtimeSinceStartup < until) yield return null;

            Vector2 at = hull.transform.position;
            if (_stage.Camera == null) yield return _stage.FrameOn(at);
            else yield return _stage.ReFrameOn(at);
            byte[] frame = _stage.Capture();

            NpcPotDeck deck = boats.DeckOf(_def.Id);
            Debug.Log($"[{PlateDir}] {name}: clock {GameServices.Clock.HourOfDay:0.00} h, heading {heading:0.0}, " +
                      $"pot mesh {(deck != null && deck.DrawsPotAsMesh)}, crate mesh {(deck != null && deck.DrawsCrateAsMesh(0))}, " +
                      $"wanted meshes {after}");
            SaveCrop(name, frame, at);
            LogGear(name, hull, deck);
            if (after) Probe(name, frame, at, hull);
        }

        /// <summary>
        /// Where the gear meshes land on screen: the same frame rendered again with the gear meshes off, and
        /// again with the skipper off, so a mesh hidden by her or drawn in the wrong place is seen, not guessed.
        /// </summary>
        private void Probe(string name, byte[] frame, Vector2 at, MooredBoat hull)
        {
            var gear = new List<MeshRenderer>();
            foreach (MeshRenderer r in hull.GetComponentsInChildren<MeshRenderer>(true))
                if (r.enabled && r.transform.parent != null && r.transform.parent.name.StartsWith("NpcDeck")) gear.Add(r);
            foreach (MeshRenderer r in gear) r.enabled = false;
            byte[] without = _stage.Capture();
            foreach (MeshRenderer r in gear) r.enabled = true;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1, n = 0;
            for (int i = 0; i < frame.Length; i += 4)
            {
                if (frame[i] == without[i] && frame[i + 1] == without[i + 1] && frame[i + 2] == without[i + 2]) continue;
                int p = i / 4, x = p % _stage.Width, y = p / _stage.Width;
                n++; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            Vector3 vp = _stage.Camera.WorldToViewportPoint(new Vector3(at.x, at.y, 0f));
            Debug.Log($"[{PlateDir}] probe {name}: {gear.Count} gear meshes change {n} px, box x {x0}..{x1} y {y0}..{y1} " +
                      $"(hull pivot at {vp.x * _stage.Width:0},{vp.y * _stage.Height:0}, y up)");
            SaveCrop("probe-nogear-" + name, without, at);
            SavePotCloseUp(name, frame, hull);

            var skipper = new List<Renderer>();
            foreach (IsoCharacterSprite s in hull.GetComponentsInChildren<IsoCharacterSprite>(true))
                foreach (Renderer r in s.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) skipper.Add(r);
            foreach (Renderer r in skipper) r.enabled = false;
            SaveCrop("probe-noskipper-" + name, _stage.Capture(), at);
            foreach (Renderer r in skipper) r.enabled = true;
        }

        /// <summary>The pot alone: its pixels found by drawing the frame again without it, then a fixed 64 x 48 px
        /// window of the real frame centred on them (the stitcher scales it up).</summary>
        private void SavePotCloseUp(string name, byte[] frame, MooredBoat hull)
        {
            MeshRenderer pot = null;
            foreach (MeshRenderer r in hull.GetComponentsInChildren<MeshRenderer>(true))
                if (r.transform.parent != null && r.transform.parent.name == NpcPotDeck.PotMeshSlot) pot = r;
            if (pot == null) { Debug.Log($"[{PlateDir}] pot close-up {name}: no pot bolted"); return; }
            // Between hauls no pot is aboard; the close-up shows it where it would lie, at this heading.
            bool was = pot.enabled;
            pot.enabled = true;
            frame = _stage.Capture();
            pot.enabled = false;
            byte[] without = _stage.Capture();
            pot.enabled = was;
            var xs = new List<int>(); var ys = new List<int>(); int n = 0;
            for (int i = 0; i < frame.Length; i += 4)
            {
                if (frame[i] == without[i] && frame[i + 1] == without[i + 1] && frame[i + 2] == without[i + 2]) continue;
                int p = i / 4; xs.Add(p % _stage.Width); ys.Add(p / _stage.Width); n++;
            }
            xs.Sort(); ys.Sort();   // the median, not the mean: the pot's reflection scatters a few pixels far off
            if (n == 0) { Debug.Log($"[{PlateDir}] pot close-up {name}: the pot changes no pixel"); return; }
            const int cw = 64, ch = 48;
            int x0 = Mathf.Clamp(xs[n / 2] - cw / 2, 0, _stage.Width - cw), y0 = Mathf.Clamp(ys[n / 2] - ch / 2, 0, _stage.Height - ch);
            var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            var px = new Color32[cw * ch];
            for (int y = 0; y < ch; y++)
                for (int x = 0; x < cw; x++)
                {
                    int j = ((y0 + y) * _stage.Width + x0 + x) * 4;
                    px[y * cw + x] = new Color32(frame[j], frame[j + 1], frame[j + 2], 255);
                }
            tex.SetPixels32(px);
            tex.Apply();
            string dir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "pot-" + name), tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log($"[{PlateDir}] pot close-up {name}: {n} px");
        }

        /// <summary>Where the gear stands this frame: the picture crates and the bolted meshes against her hull mesh.</summary>
        private static void LogGear(string name, MooredBoat hull, NpcPotDeck deck)
        {
            var sb = new System.Text.StringBuilder($"[{PlateDir}] gear {name}:");
            if (deck != null)
                for (int g = 0; g < deck.GradeCount; g++)
                {
                    SpriteRenderer box = deck.CrateBox(g);
                    sb.Append($" grade{g} shown {deck.ShownInCrate(g)} box {(box != null && box.enabled)}" +
                              $" drawn {(box != null && box.enabled && !box.forceRenderingOff)} at {(box != null ? (Vector2)box.transform.position : Vector2.zero)};");
                }
            foreach (MeshRenderer r in hull.GetComponentsInChildren<MeshRenderer>(true))
            {
                Transform t = r.transform;
                bool gear = t.parent != null && t.parent.name.StartsWith("NpcDeck");
                bool facet = t.name == "FacetMesh";
                if (!gear && !facet) continue;
                Bounds lb = r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null
                    ? r.GetComponent<MeshFilter>().sharedMesh.bounds : default;
                sb.Append($"\n   {(gear ? t.parent.name : t.name)} enabled {r.enabled} active {r.gameObject.activeInHierarchy} " +
                          $"local {t.localPosition} rot {t.localRotation.eulerAngles} meshBounds {lb.min}..{lb.max} " +
                          $"world {r.bounds.center} size {r.bounds.size} layer {r.gameObject.layer}");
            }
            Debug.Log(sb.ToString());

            // Where the pot is landed (off her deck data) against her hull mesh's own rail there: the highest hull
            // vertex within 0.3 m of the rest station, outboard of it.
            if (deck != null)
                foreach (MeshFilter f in hull.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.name != "FacetMesh" || f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
                    Vector3 rest = deck.PotRestDeckMeters;
                    float top = float.NegativeInfinity, outboard = 0f;
                    foreach (Vector3 v in f.sharedMesh.vertices)
                        if (v.x > rest.x - 0.3f && Mathf.Abs(v.y - rest.y) < 0.3f && v.z < 2.5f && v.z > top) { top = v.z; outboard = v.x; }
                    Debug.Log($"[{PlateDir}] pot rest {rest} (stand {deck.RailDeckMeters}); hull rail top there {top:0.000} m at x {outboard:0.00}");
                    break;
                }
        }

        /// <summary>A crop of the plate around her, at the plate's own pixels (the stitcher scales it).</summary>
        private void SaveCrop(string name, byte[] frame, Vector2 at)
        {
            Camera cam = _stage.Camera;
            int w = _stage.Width, h = _stage.Height;
            float ppm = h / (2f * cam.orthographicSize);
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(at.x, at.y, 0f));
            int cw = Mathf.Min(w, Mathf.RoundToInt(CropWidthMeters * ppm));
            int ch = Mathf.Min(h, Mathf.RoundToInt(CropHeightMeters * ppm));
            int x0 = Mathf.Clamp(Mathf.RoundToInt(vp.x * w) - cw / 2, 0, w - cw);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(vp.y * h) - ch / 2, 0, h - ch);
            var crop = new byte[cw * ch * 4];
            for (int y = 0; y < ch; y++)
                System.Array.Copy(frame, ((y0 + y) * w + x0) * 4, crop, y * cw * 4, cw * 4);
            var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(crop);
            tex.Apply();
            string dir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[{PlateDir}] crop written: {path} ({cw}x{ch}, {ppm:0.0} px/m)");
        }
    }
}
