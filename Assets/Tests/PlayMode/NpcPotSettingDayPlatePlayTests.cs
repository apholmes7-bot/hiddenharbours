using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Plates of her setting day in St Peters, drawn by the runtime's own stack presenter (<see cref="NpcPotStacks"/>)
    /// fed her real setting day: her berth's wharf stack before she casts off and after, and her deck stack loaded at
    /// cast-off, partway down her string and near its end. She is held at her mooring for the camera (the day's own
    /// pose would have her at sea). GPU only; CI skips it. Crops land under the temporary cache path (pot-stacks/).
    /// </summary>
    public sealed class NpcPotSettingDayPlatePlayTests
    {
        private const string PlateDir = "pot-stacks";
        private const string DayPath = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";
        private const float NoonHour = 12f;
        private const int Seed = 1234;

        private WharfNightStage _stage;
        private bool _autoBindWas;
        private NpcPotStacks _stacks;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _stacks?.Dispose();
            _stacks = null;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _autoBindWas;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator StPeters_HerSettingDay_TheWharfStackAndTheDeckStack()
        {
#if UNITY_EDITOR
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(DayPath);
#else
            NpcPotDayDef def = null;
            Assert.Ignore("editor only");
#endif
            Assert.IsNotNull(def, DayPath);
            Assert.IsNotNull(NpcPotStacks.Pot, "bake the deck gear: no pot stack def in Resources");

            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            Debug.Log($"[{PlateDir}] save in use: {SaveStore.ActivePath}");
            _autoBindWas = NpcPotBoats.AutoBind;
            NpcPotBoats.AutoBind = false;   // the presenter is driven here, from her real setting day
            _stage = new WharfNightStage("StPeters", PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(NoonHour);

            MooredBoat hull = null;
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == def.OwnerId) hull = m;
            Assert.IsNotNull(hull, $"no moored boat for {def.OwnerId}");

            NpcPotDay day = SettingDay(def);
            int n = day.PotCount;
            _stacks = new NpcPotStacks(def, hull);
            Debug.Log($"[{PlateDir}] {def.Id}: {n} pots, deck holds {_stacks.DeckCapacity}, setting day {day.DayIndex}");
            Assert.IsTrue(NpcPotStacks.TryShorePlan(def, NpcPotStacks.Pot, n, out _, out _, out Vector2 shoreAt));
            Vector2 ladder = def.LandingRoute[0];
            Vector2 wharfView = Vector2.Lerp(ladder, shoreAt, 0.5f) + new Vector2(0f, 0.8f);

            // The wharf, before she casts off and after.
            foreach ((string tag, double t) in new[] { ("before", day.DepartSeconds - 30.0), ("after", day.DepartSeconds + 1.0) })
            {
                _stacks.Tick(day, t, false);
                yield return Frame(wharfView);
                Debug.Log($"[{PlateDir}] berth-{tag}: ashore {_stacks.AshoreShown}, aboard {_stacks.AboardShown}");
                SaveCrop($"berth-{tag}.png", _stage.Capture(), wharfView, 10f, 7f);
            }

            // Her deck: loaded at cast-off, a third of the way down her string, two thirds.
            int third = Mathf.Max(1, n / 3);
            foreach ((string tag, double t) in new[]
                     {
                         ("1-castoff", day.DepartSeconds + 1.0),
                         ("2-third", day.SetStart[third - 1] + 0.5),
                         ("3-two-thirds", day.SetStart[2 * third - 1] + 0.5),
                     })
            {
                _stacks.Tick(day, t, false);
                Vector2 at = hull.transform.position;
                yield return Frame(at);
                Debug.Log($"[{PlateDir}] setting-{tag}: aboard {_stacks.AboardShown}, ashore {_stacks.AshoreShown}, " +
                          $"load {hull.GetComponent<IDeckLoad>()?.DeckLoadKg ?? -1f} kg");
                SaveCrop($"setting-{tag}.png", _stage.Capture(), at, 13f, 9f);
            }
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
