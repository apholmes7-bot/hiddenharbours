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
using HiddenHarbours.Vehicles;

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
        private const float FootBandMeters = 0.4f;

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
        public IEnumerator NineMileCreek_SettingDay_EachStringOnTheWharf_BeforeSheCastsOff()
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
                stacks.Tick(day, day.DepartSeconds - 30.0, false);
                Debug.Log($"[{PlateDir}] {def.Id}: string {day.StringPots}, trips {string.Join("/", day.TripLoad)}, " +
                          $"aboard {stacks.AboardShown}, ashore {stacks.AshoreShown}, home " +
                          $"{24.0 * (day.ActiveUntilSeconds - day.DayStartSeconds) / GameConfig.DefaultSecondsPerDay:0.00} h");
                Assert.IsFalse(def.ShoreStack.NoStack, $"{def.Id}: every creek fisher has a wharf stack");
                Assert.AreEqual(0, stacks.AboardShown, "nothing aboard before she loads");
                Assert.AreEqual(day.StringPots, stacks.AshoreShown, "her whole string on the wharf");
            }
            yield return null;
            foreach (NpcPotDayDef def in defs) LogNeighbours(def.Id, Block(def, NpcPotDay.StringPotsOf(def)));
            foreach (NpcPotDayDef def in defs) CheckClear(def, defs, NpcPotDay.StringPotsOf(def), arrival);
            foreach (NpcPotDayDef def in defs)
            {
                MooredBoat hull = HullOf(def);
                Rect block = Block(def, NpcPotDay.StringPotsOf(def));
                Vector2 at = new Vector2(block.center.x, 0.5f * (block.yMax + 1.5f + hull.transform.position.y));
                yield return Frame(at);
                SaveCrop($"creek-{def.OwnerId.Replace("owner.", "")}.png", _stage.Capture(), at, 16f, 13f);
            }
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
            yield return null;
            CheckClear(def, new[] { def }, day.StringPots, arrival);
            Rect block = Block(def, day.StringPots);
            Vector2 at = 0.5f * (block.center + arrival) + new Vector2(0f, 0.5f);
            yield return Frame(at);
            SaveCrop("stp-monique-moved.png", _stage.Capture(), at, 14f, 8f);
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

        private static Rect Block(NpcPotDayDef def, int count)
        {
            Assert.IsTrue(NpcPotStacks.TryShorePlan(def, NpcPotStacks.Pot, count, out List<PotColumn> cols, out _, out Vector2 at), def.Id);
            Rect b = default;
            for (int i = 0; i < cols.Count; i++)
            {
                var r = new Rect(cols[i].PlanRect.position + at, cols[i].PlanRect.size);
                b = i == 0 ? r : Rect.MinMaxRect(Mathf.Min(b.xMin, r.xMin), Mathf.Min(b.yMin, r.yMin), Mathf.Max(b.xMax, r.xMax), Mathf.Max(b.yMax, r.yMax));
            }
            return b;
        }

        /// <summary>
        /// Every wharf stack footprint: clear of where the player comes ashore, of every fisher's ladder, of every
        /// other fisher's block, of anything in the scene that stands on the wharf (a parked truck, a drying rack,
        /// a lamp post, a barrel) and on solid wharf: nothing that blocks a walker overlaps it and the wharf's own
        /// ground is under every corner.
        /// </summary>
        private static void CheckClear(NpcPotDayDef def, NpcPotDayDef[] all, int count, Vector2 arrival)
        {
            Assert.IsTrue(NpcPotStacks.TryShorePlan(def, NpcPotStacks.Pot, count, out List<PotColumn> cols, out _, out Vector2 at));
            Rect block = Block(def, count);
            Debug.Log($"[{PlateDir}] {def.Id}: wharf block x {block.xMin:0.00}..{block.xMax:0.00} y {block.yMin:0.00}..{block.yMax:0.00}");
            foreach (PotColumn c in cols)
            {
                var r = new Rect(c.PlanRect.position + at, c.PlanRect.size);
                Assert.Greater(Distance(r, arrival), ArrivalClearMeters, $"{def.Id}: a stack stands where the player comes ashore");
                foreach (NpcPotDayDef other in all)
                    if (other.LandingRoute != null && other.LandingRoute.Length > 0)
                        Assert.Greater(Distance(r, other.LandingRoute[0]), LadderClearMeters, $"{def.Id}: a stack crowds {other.Id}'s ladder");
            }
            foreach (NpcPotDayDef other in all)
                if (other != def && !other.ShoreStack.NoStack)
                    Assert.IsFalse(block.Overlaps(Block(other, NpcPotDay.StringPotsOf(other))), $"{def.Id}: overlaps {other.Id}'s stack");
            var hits = new List<string>();
            foreach (string what in StandingOn(block)) hits.Add(what);
            Assert.IsEmpty(hits, $"{def.Id}: the stack stands on {string.Join(", ", hits)}");
            CheckOnTheWharf(def.Id, block);
        }

        /// <summary>Things in the scene whose footprint (collider, else the bottom of its sprite) overlaps the block.</summary>
        private static IEnumerable<string> StandingOn(Rect block)
        {
            Rect inner = Rect.MinMaxRect(block.xMin + 0.03f, block.yMin + 0.03f, block.xMax - 0.03f, block.yMax - 0.03f);
            foreach (Collider2D c in Physics2D.OverlapBoxAll(inner.center, inner.size, 0f))
                if (!Ignored(c.transform) && !c.isTrigger) yield return $"collider {PathOf(c.transform)}";
            // A parked vehicle stands on the lower part of everything it draws.
            foreach (Component v in Parked())
            {
                Rect foot = VehicleFoot(v);
                if (foot.Overlaps(inner)) yield return $"parked {PathOf(v.transform)} (foot x {foot.xMin:0.00}..{foot.xMax:0.00} y {foot.yMin:0.00}..{foot.yMax:0.00})";
            }
            // Anything drawn on the wharf stands on the bottom of its sprite: its footprint is the bottom band of
            // its bounds. Large things (ground, water, buildings' roofs) and the moving gulls are left out.
            foreach (Renderer r in Object.FindObjectsByType<Renderer>())
            {
                if (Ignored(r.transform) || r is ParticleSystemRenderer || !r.enabled) continue;
                Bounds b = r.bounds;
                if (b.size.x > 10f || b.size.y > 10f) continue;
                var foot = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.min.y + Mathf.Min(FootBandMeters, b.size.y));
                if (foot.Overlaps(inner)) yield return $"{PathOf(r.transform)} (foot x {foot.xMin:0.00}..{foot.xMax:0.00} y {foot.yMin:0.00})";
            }
        }

        /// <summary>
        /// Every footprint corner (and the middle of each edge) is over the wharf the scene registers as a standable
        /// surface, when one is registered there: no stack hangs off the planks into the water.
        /// </summary>
        private static void CheckOnTheWharf(string id, Rect block)
        {
            if (!StandableSurfaces.TryGetDeckElevationNow(block.center, out _))
            {
                Debug.Log($"[{PlateDir}] {id}: no standable surface under the block (the wharf is ground here)");
                return;
            }
            for (int i = 0; i <= 2; i++)
                for (int j = 0; j <= 2; j++)
                {
                    var p = new Vector2(Mathf.Lerp(block.xMin + 0.02f, block.xMax - 0.02f, i / 2f), Mathf.Lerp(block.yMin + 0.02f, block.yMax - 0.02f, j / 2f));
                    Assert.IsTrue(StandableSurfaces.TryGetDeckElevationNow(p, out _), $"{id}: the stack hangs off the wharf at {p}");
                }
            Debug.Log($"[{PlateDir}] {id}: the whole block is over the wharf deck");
        }

        private static IEnumerable<Component> Parked()
        {
            foreach (ParkedVehicle v in Object.FindObjectsByType<ParkedVehicle>()) yield return v;
            foreach (ParkedTrailer v in Object.FindObjectsByType<ParkedTrailer>()) yield return v;
        }

        private static Rect VehicleFoot(Component v)
        {
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in v.GetComponentsInChildren<Renderer>())
            {
                // The body, not its glow: a lamp's light quad or a shadow spread far wider than the vehicle.
                if (!r.enabled || r is ParticleSystemRenderer || r.bounds.size.x > 8f || r.bounds.size.y > 8f) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return new Rect((Vector2)v.transform.position, Vector2.zero);
            return Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.min.y + 0.7f * b.size.y);
        }

        private static bool Ignored(Transform t)
        {
            for (Transform p = t; p != null; p = p.parent)
            {
                if (p.name.StartsWith("NpcPotShoreStack_") || p.name.StartsWith("NpcPotDeckStack")) return true;
                if (p.GetComponent<MooredBoat>() != null || p.GetComponent<PlayerWalkController>() != null) return true;
                if (p.name == "GullFlock" || p.name == "DustMotes") return true;   // drifting ambient, not furniture
                if (p.GetComponent<ParkedVehicle>() != null || p.GetComponent<ParkedTrailer>() != null) return true;
            }
            return false;
        }

        private static void LogNeighbours(string id, Rect block)
        {
            Rect near = Rect.MinMaxRect(block.xMin - 4f, block.yMin - 2f, block.xMax + 4f, block.yMax + 3f);
            foreach (Collider2D c in Physics2D.OverlapBoxAll(near.center, near.size, 0f))
                if (!Ignored(c.transform))
                    Debug.Log($"[{PlateDir}] near {id}: collider {PathOf(c.transform)} trigger {c.isTrigger} bounds {c.bounds.min:F2}..{c.bounds.max:F2}");
            foreach (Component v in Parked())
            {
                Rect foot = VehicleFoot(v);
                if (foot.Overlaps(near)) Debug.Log($"[{PlateDir}] near {id}: parked {PathOf(v.transform)} foot x {foot.xMin:0.00}..{foot.xMax:0.00} y {foot.yMin:0.00}..{foot.yMax:0.00}");
            }
            foreach (Renderer r in Object.FindObjectsByType<Renderer>())
            {
                if (Ignored(r.transform) || r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds;
                if (b.size.x > 10f || b.size.y > 10f) continue;
                var rb = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y);
                if (rb.Overlaps(near))
                    Debug.Log($"[{PlateDir}] near {id}: renderer {PathOf(r.transform)} bounds {b.min:F2}..{b.max:F2}");
            }
        }

        private static string PathOf(Transform t)
        {
            string s = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s;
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
