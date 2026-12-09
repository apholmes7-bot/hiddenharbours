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
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Plates of the wharf stacks: the three Nine Mile Creek pot boats on their setting day, loaded for their first
    /// trip at their berths with the rest of their strings on the wharf, and Monique's whole string on the St Peters
    /// wharf before she casts off, where the player comes ashore. Drawn by the runtime's own presenter
    /// (<see cref="NpcPotStacks"/>) fed each fisher's real setting day; every wharf stack is checked clear of where
    /// the player stands when the scene loads and of every fisher's ladder. GPU only; CI skips it.
    /// </summary>
    public sealed class NpcPotCreekStacksPlatePlayTests
    {
        private const string PlateDir = "pot-stacks";
        private const string Traps = "Assets/_Project/Data/Traps/";
        private const int Seed = 1234;
        private const float LadderClearMeters = 0.8f;
        private const float ArrivalClearMeters = 1.0f;

        private WharfNightStage _stage;
        private bool _autoBindWas;
        private readonly List<NpcPotStacks> _stacks = new List<NpcPotStacks>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (NpcPotStacks s in _stacks) s.Dispose();
            _stacks.Clear();
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _autoBindWas;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator NineMileCreek_SettingDay_EachBoatLoadedAtHerBerth_TheRestOnTheWharf()
        {
            var defs = new[] { Def("NmcArsenaultLeoPotDay"), Def("NmcGallantMariePotDay"), Def("NmcDoironYvettePotDay") };
            yield return Stage("NineMileCreek");
            Vector2 arrival = Arrival();
            foreach (NpcPotDayDef def in defs)
            {
                MooredBoat hull = HullOf(def);
                NpcPotDay day = SettingDay(def);
                var stacks = new NpcPotStacks(def, hull);
                _stacks.Add(stacks);
                stacks.Tick(day, day.TripDepartSeconds[0] + 0.01, false);
                Debug.Log($"[{PlateDir}] {def.Id}: string {day.StringPots}, trips {string.Join("/", day.TripLoad)}, " +
                          $"aboard {stacks.AboardShown}, ashore {stacks.AshoreShown}, home " +
                          $"{24.0 * (day.ActiveUntilSeconds - day.DayStartSeconds) / GameConfig.DefaultSecondsPerDay:0.00} h");
                Assert.AreEqual(day.TripLoad[0], stacks.AboardShown);
                Assert.AreEqual(day.StringPots - day.TripLoad[0], stacks.AshoreShown);
                CheckClear(def, defs, day.StringPots - day.TripLoad[0], arrival);
            }
            foreach (NpcPotDayDef def in defs)
            {
                MooredBoat hull = HullOf(def);
                Vector2 shore = def.LandingRoute[0] + new Vector2(-1.5f, 2f);
                if (!def.ShoreStack.NoStack)
                    Assert.IsTrue(NpcPotStacks.TryShorePlan(def, NpcPotStacks.Pot, 1, out _, out _, out shore));
                Vector2 at = 0.5f * ((Vector2)hull.transform.position + shore);
                yield return Frame(at);
                SaveCrop($"creek-{def.OwnerId.Replace("owner.", "")}.png", _stage.Capture(), at, 16f, 15f);
            }

            // Yvette's whole string ashore (before she casts off, as on any closed day): the biggest her block gets.
            NpcPotDayDef yvette = defs[2];
            NpcPotDay her = SettingDay(yvette);
            _stacks[2].Tick(her, her.DepartSeconds - 30.0, false);
            Assert.AreEqual(her.StringPots, _stacks[2].AshoreShown);
            CheckClear(yvette, defs, her.StringPots, arrival);
            Assert.IsTrue(NpcPotStacks.TryShorePlan(yvette, NpcPotStacks.Pot, her.StringPots, out _, out _, out Vector2 full));
            Vector2 fullAt = full + new Vector2(-1.5f, 1.5f);
            yield return Frame(fullAt);
            SaveCrop("creek-doiron_yvette-whole-string.png", _stage.Capture(), fullAt, 16f, 15f);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator StPeters_MoniquesWholeString_OnTheWharfBeforeSheCastsOff()
        {
            NpcPotDayDef def = Def("StpLandryMoniquePotDay");
            yield return Stage("StPeters");
            Vector2 arrival = Arrival();
            MooredBoat hull = HullOf(def);
            NpcPotDay day = SettingDay(def);
            var stacks = new NpcPotStacks(def, hull);
            _stacks.Add(stacks);
            stacks.Tick(day, day.DepartSeconds - 30.0, false);
            Assert.AreEqual(day.StringPots, stacks.AshoreShown);
            CheckClear(def, new[] { def }, day.StringPots, arrival);
            Assert.IsTrue(NpcPotStacks.TryShorePlan(def, NpcPotStacks.Pot, day.StringPots, out _, out _, out Vector2 shore));
            Vector2 at = 0.5f * (shore + arrival) + new Vector2(0f, 0.5f);
            yield return Frame(at);
            SaveCrop("stp-monique-moved.png", _stage.Capture(), at, 13f, 8f);
        }

        // ---- helpers --------------------------------------------------------------------------------------

        private IEnumerator Stage(string scene)
        {
            Assert.IsNotNull(NpcPotStacks.Pot, "bake the deck gear: no pot stack def in Resources");
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            Debug.Log($"[{PlateDir}] save in use: {SaveStore.ActivePath}");
            _autoBindWas = NpcPotBoats.AutoBind;
            NpcPotBoats.AutoBind = false;
            _stage = new WharfNightStage(scene, PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(12f);
        }

        private static Vector2 Arrival()
        {
            var walk = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk, "no player walking here");
            Vector2 feet = walk.transform.position;
            Debug.Log($"[{PlateDir}] the player comes ashore at {feet}");
            return feet;
        }

        private static void CheckClear(NpcPotDayDef def, NpcPotDayDef[] all, int count, Vector2 arrival)
        {
            if (def.ShoreStack.NoStack) { Debug.Log($"[{PlateDir}] {def.Id}: no wharf stack (no clear place chosen)"); return; }
            Assert.IsTrue(NpcPotStacks.TryShorePlan(def, NpcPotStacks.Pot, count, out List<PotColumn> cols, out _, out Vector2 at));
            foreach (PotColumn c in cols)
            {
                var r = new Rect(c.PlanRect.position + at, c.PlanRect.size);
                Assert.Greater(Distance(r, arrival), ArrivalClearMeters, $"{def.Id}: a stack stands where the player comes ashore");
                foreach (NpcPotDayDef other in all)
                    if (other.LandingRoute != null && other.LandingRoute.Length > 0)
                        Assert.Greater(Distance(r, other.LandingRoute[0]), LadderClearMeters, $"{def.Id}: a stack crowds {other.Id}'s ladder");
            }
        }

        private static float Distance(Rect r, Vector2 p)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static NpcPotDayDef Def(string name)
        {
#if UNITY_EDITOR
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(Traps + name + ".asset");
#else
            NpcPotDayDef def = null;
#endif
            Assert.IsNotNull(def, name);
            return def;
        }

        private static MooredBoat HullOf(NpcPotDayDef def)
        {
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == def.OwnerId) return m;
            Assert.Fail($"no moored boat for {def.OwnerId}");
            return null;
        }

        private static NpcPotDay SettingDay(NpcPotDayDef def)
        {
            double spd = GameConfig.DefaultSecondsPerDay;
            for (int d = 1; d < 8 * GameConfig.DefaultDaysPerSeason; d++)
            {
                NpcPotDay day = NpcPotDay.Build(def, Seed, d, spd, GameConfig.DefaultDaysPerSeason, GameConfig.DefaultDaysPerSeason);
                if (day.SettingDay) return day;
            }
            Assert.Fail($"{def.Id}: no setting day");
            return null;
        }

        private IEnumerator Frame(Vector2 at)
        {
            if (_stage.Camera == null) yield return _stage.FrameOn(at);
            else yield return _stage.ReFrameOn(at);
            for (int i = 0; i < 4; i++) yield return null;
        }

        private void SaveCrop(string name, byte[] frame, Vector2 at, float wMeters, float hMeters)
        {
            Camera cam = _stage.Camera;
            int w = _stage.Width, h = _stage.Height;
            float ppm = h / (2f * cam.orthographicSize);
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(at.x, at.y, 0f));
            int cw = Mathf.Min(w, Mathf.RoundToInt(wMeters * ppm));
            int ch = Mathf.Min(h, Mathf.RoundToInt(hMeters * ppm));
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
