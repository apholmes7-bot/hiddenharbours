using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The tavern's evening light</b> (<see cref="StPetersTavernLight"/>): the hearth's flickering light on the
    /// barroom floor, the lit ground-floor windows' steady pools on the ground outside (found by the shared
    /// <see cref="WindowSpillSites"/>, with dark ground between them), the chimney and stovepipe smoke at the art's own
    /// anchors, all switched with the lamps, all from the tavern's data; and the step writes nothing a second time.
    /// </summary>
    public class TavernEveningLightTests
    {
        static TavernDef Def()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(StPetersTavern.DefPath);
            Assert.That(def, Is.Not.Null, StPetersTavern.DefPath);
            return def;
        }

        static GameObject Prefab()
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(go, Is.Not.Null, StPetersTavern.PrefabPath);
            return go;
        }

        // ---- the shared window-spill finder -------------------------------------------------------------------

        [Test]
        public void TheSpillFinder_StandsOneSpillPerWindow_AtTheFootOfTheWallBelowIt()
        {
            const int w = 64, h = 40;
            var lit = new bool[w * h];
            var drawn = new bool[w * h];
            for (int y = 4; y < 36; y++) for (int x = 2; x < 62; x++) drawn[y * w + x] = true;    // the wall
            void Window(int x0, int y0) { for (int y = y0; y < y0 + 6; y++) for (int x = x0; x < x0 + 6; x++) lit[y * w + x] = true; }
            Window(8, 20);
            Window(40, 20);
            List<WindowSpillSites.GlowSite> sites = WindowSpillSites.Sites(lit, drawn, w, h, new Vector2(32f, 4f), 32f,
                cellPixels: 4, minPixels: 20, maxClusters: 6);
            Assert.AreEqual(2, sites.Count, "two windows, far apart: two spills");
            foreach (WindowSpillSites.GlowSite s in sites)
            {
                Assert.AreEqual(0f, s.Foot.y, 1e-4f, "at the wall's foot (the pivot row)");
                Assert.That(s.Rise, Is.GreaterThan(0f), "the glass is above the foot");
            }
            Assert.That(Mathf.Abs(sites[0].Foot.x - sites[1].Foot.x), Is.EqualTo(1f).Within(0.05f));
            Assert.AreEqual(0, WindowSpillSites.Sites(lit, drawn, w, h, new Vector2(32f, 4f), 32f, 4, 40, 6).Count,
                "a window under the fewest texels throws none");
        }

        [Test]
        public void OnlyTheGroundFloorsSources_ThrowPools()
        {
            Assert.IsTrue(StPetersTavernLight.GroundFloorSource(EmitterSourceGains.Kitchen));
            Assert.IsTrue(StPetersTavernLight.GroundFloorSource(EmitterSourceGains.Parlour));
            Assert.IsTrue(StPetersTavernLight.GroundFloorSource(EmitterSourceGains.Hall));
            Assert.IsFalse(StPetersTavernLight.GroundFloorSource(EmitterSourceGains.Upper), "the flat's windows are upstairs");
            Assert.IsFalse(StPetersTavernLight.GroundFloorSource(EmitterSourceGains.None));
        }

        // ---- the prefab -----------------------------------------------------------------------------------------

        [Test]
        public void TheHearth_StandsInTheBarroom_OnTheLanternPreset_PoolOnly_Flickering_SwitchedWithTheLamps()
        {
            TavernDef def = Def();
            GameObject prefab = Prefab();
            Transform ground = prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            Assert.That(ground, Is.Not.Null);
            Transform hearth = ground.Find(StPetersTavernLight.HearthName);
            Assert.That(hearth, Is.Not.Null, "the hearth light stands in the barroom's furniture");
            Assert.AreEqual((Vector3)def.HearthGlowOffset, hearth.localPosition);
            var light = hearth.GetComponent<SceneLight>();
            var preset = hearth.GetComponent<PreconfiguredLight>();
            Assert.IsTrue(light.Indoor);
            Assert.IsTrue(light.PoolFlickers, "the one live flame: its pool breathes");
            Assert.AreEqual(LightPresets.Kind.Lantern, preset.Preset);
            Assert.IsTrue(preset.PoolOnly, "no fire art: the light is on the floor, not a dot");
            Assert.IsFalse(hearth.gameObject.activeSelf, "dark until the lamps are lit");
            Assert.That(prefab.GetComponent<TavernLamps>().LitObjects, Has.Member(hearth.gameObject));
        }

        [Test]
        public void TheWindowPools_AreOnePerLitGroundFloorWindow_Steady_DarkBetween_AndSwitchedWithTheLamps()
        {
            TavernDef def = Def();
            GameObject prefab = Prefab();
            var shell = prefab.GetComponent<SpriteRenderer>();
            List<WindowSpillSites.GlowSite> sites = StPetersTavernLight.WindowPoolSites(shell.sprite, def);
            Assert.That(sites.Count, Is.InRange(2, def.WindowPoolMaxCount), "the front's lit ground-floor windows");
            Transform root = prefab.transform.Find(StPetersTavernLight.WindowPoolsName);
            Assert.That(root, Is.Not.Null);
            var pools = root.Cast<Transform>().Where(t => t.name.StartsWith(StPetersTavernLight.WindowPoolPrefix)).ToList();
            Assert.AreEqual(sites.Count, pools.Count);
            GameObject[] lit = prefab.GetComponent<TavernLamps>().LitObjects;
            foreach (Transform p in pools)
            {
                var light = p.GetComponent<SceneLight>();
                var preset = p.GetComponent<PreconfiguredLight>();
                Assert.AreEqual(LightPresets.Kind.WindowGlow, preset.Preset, p.name);
                Assert.IsTrue(preset.PoolOnly, p.name);
                Assert.IsFalse(light.PoolFlickers, p.name + ": electric light, steady");
                Assert.IsFalse(p.gameObject.activeSelf, p.name + ": dark by day");
                Assert.That(lit, Has.Member(p.gameObject), p.name);
            }
            var xs = sites.Select(s => s.Foot.x).OrderBy(x => x).ToList();
            for (int i = 1; i < xs.Count; i++)
                Assert.That(xs[i] - xs[i - 1], Is.GreaterThan(2f * def.WindowPoolReachMetres),
                    "the ground between two windows' pools stays dark");
        }

        [Test]
        public void TheSmoke_StandsAtTheArtsChimneyAndStovepipeAnchors()
        {
            GameObject prefab = Prefab();
            var shell = prefab.GetComponent<SpriteRenderer>();
            List<(string name, Vector2 top)> tops = StPetersTavernLight.SmokeTops(shell.sprite);
            Assert.That(tops.Select(t => t.name), Has.Member(StPetersTavernLight.StovepipeSmokeName));
            Assert.That(tops.Count, Is.GreaterThanOrEqualTo(2), "the chimney and the stovepipe");
            Vector2 lift = StPetersTavernLight.FlueOffset();
            foreach ((string name, Vector2 top) in tops)
            {
                Transform t = prefab.transform.Find(name);
                Assert.That(t, Is.Not.Null, name);
                Assert.That(t.GetComponent<ChimneySmoke>(), Is.Not.Null, name);
                Assert.That(((Vector2)t.localPosition + lift - top).magnitude, Is.LessThan(1e-4f), name + ": the plume leaves the flue");
                Assert.That(top.y, Is.GreaterThan(3f), name + ": up on the roof");
            }
        }

        [Test]
        public void TheStep_WritesNothingASecondTime()
        {
            var log = new System.Text.StringBuilder();
            Assert.AreEqual(0, StPetersTavernLight.RunPrefab(false, log), log.ToString());
        }
    }
}
