using System.Collections;
using System.Text;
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
    /// Plates of an NPC lobster boat's DECK in daylight, steaming and at a hauling stop, in the real Nine Mile
    /// Creek scene through the game's own camera: what stands on her deck (crates, pots) must read in the same
    /// three-quarter view as her hull. Each plate is followed by a list of every renderer standing over her
    /// deck (name, picture, order) in the log, so a reviewer can tell what drew what. GPU only; CI skips it.
    /// Plates land under the temporary cache path and are never committed.
    /// </summary>
    public sealed class NpcPotDeckPropsPlatePlayTests
    {
        private const string SceneName = "NineMileCreek";
        private const string PlateDir = "npc-deck-props";
        private static readonly string[] DefIds = { "potday.nmc_gallant_marie", "potday.nmc_doiron_yvette" };
        private const float DayHour = 11f;
        private const float SettleRealSeconds = 0.5f;
        private const float ListRadiusMeters = 8f;

        private WharfNightStage _stage;
        private bool _autoBindWas;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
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
        public IEnumerator HerDeck_SteamingAndHauling_InDaylight()
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            _autoBindWas = NpcPotBoats.AutoBind;

            NpcPotBoats.AutoBind = false;
            _stage = new WharfNightStage(SceneName, PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(DayHour);

            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            Assert.IsNotNull(library);
            NpcPotBoats.AutoBind = true;
            foreach (string defId in DefIds)
            {
                NpcPotDayDef def = null;
                foreach (NpcPotDayDef d in library.Days) if (d != null && d.Id == defId) def = d;
                Assert.IsNotNull(def, defId);

                MooredBoat hull = null;
                foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                    if (m.Owner != null && m.Owner.Id == def.OwnerId) hull = m;
                Assert.IsNotNull(hull, $"the scene has no moored boat for {def.OwnerId}");

                float until = Time.realtimeSinceStartup + 3f;
                while ((NpcPotBoats.Instance == null || !NpcPotBoats.Instance.IsBound(defId)) && Time.realtimeSinceStartup < until)
                    yield return null;
                Assert.IsTrue(NpcPotBoats.Instance != null && NpcPotBoats.Instance.IsBound(defId), $"{defId} was not bound in the real scene");

                double day = GameServices.SecondsPerDay;
                int dayIndex = NpcPotDay.DayIndexOf(GameServices.Clock.TotalSeconds, day);
                NpcPotDay today = NpcPotDay.Build(def, GameServices.Environment.WorldSeed, dayIndex, day);
                int midPot = today.PotCount / 2;
                string who = defId.Substring(defId.LastIndexOf('.') + 1);

                // Steaming home with her crates full, at a hauling stop, and back at her berth.
                yield return Shoot($"{who}-1-steaming-home.png", today.ReturnSeconds - 40.0, hull);
                yield return Shoot($"{who}-2-hauling.png", (today.HaulStart[midPot] + today.HaulEnd[midPot]) * 0.5, hull);
                yield return Shoot($"{who}-3-at-her-berth.png", today.ReturnSeconds + 5.0, hull);
            }
        }

        private IEnumerator Shoot(string name, double clockSeconds, MooredBoat hull)
        {
            GameServices.Clock.SeekTo(clockSeconds);
            Time.timeScale = 1f;
            float until = Time.realtimeSinceStartup + SettleRealSeconds;
            while (Time.realtimeSinceStartup < until) yield return null;
            Vector2 at = hull.transform.position;
            if (_stage.Camera == null) yield return _stage.FrameOn(at);
            else yield return _stage.ReFrameOn(at);
            _stage.SavePlate(name, _stage.Capture());
            Vector3 c = _stage.Camera.WorldToScreenPoint(hull.transform.position);
            Debug.Log($"[{PlateDir}] {name}: clock {GameServices.Clock.HourOfDay:0.00} h, hull at {at}, " +
                      $"heading {-hull.transform.eulerAngles.z:0}, hull on the plate at ({c.x:0},{_stage.Height - c.y:0}) px");
            Debug.Log(ListRenderers(name, at));
        }

        private static string ListRenderers(string plate, Vector2 at)
        {
            var sb = new StringBuilder($"[{PlateDir}] renderers over her deck in {plate}:\n");
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (((Vector2)r.bounds.center - at).sqrMagnitude > ListRadiusMeters * ListRadiusMeters) continue;
                string picture = r is SpriteRenderer s && s.sprite != null
                    ? $"{s.sprite.name} ({s.sprite.texture.name} {s.sprite.rect.width}x{s.sprite.rect.height})"
                    : r.sharedMaterial != null ? r.sharedMaterial.name : "-";
                sb.Append($"  {Path(r.transform)} | {r.GetType().Name} | {picture} | layer {r.sortingLayerName} " +
                          $"order {r.sortingOrder} | at {(Vector2)r.bounds.center}\n");
            }
            return sb.ToString();
        }

        private static string Path(Transform t)
        {
            string p = t.name;
            for (Transform u = t.parent; u != null; u = u.parent) p = u.name + "/" + p;
            return p;
        }
    }
}
