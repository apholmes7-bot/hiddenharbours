#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Where people live, the ways can be walked after dark: measured on the committed scene, at eleven at night
    /// with no moon, in fog, and once everybody is asleep. The countryside is left dark.
    /// </summary>
    public class NightWalkTests
    {
        const string WalkPath = "Assets/_Project/Data/NightWalks/NightWalk_{0}.asset";
        /// <summary>From here on a dark way is out of reach of a lit one's lamps, metres.</summary>
        const float CountryMetres = 20f;

        static NightLightRuleDef Rule => AssetDatabase.LoadAssetAtPath<NightLightRuleDef>(NightWalkAudit.RulePath);
        static NightWalkDef Walk(string place) => AssetDatabase.LoadAssetAtPath<NightWalkDef>(string.Format(WalkPath, place));

        static readonly Dictionary<string, (List<NightWalkAudit.Lamp> lamps, List<Vector2> doors)> Read =
            new Dictionary<string, (List<NightWalkAudit.Lamp>, List<Vector2>)>();

        static (List<NightWalkAudit.Lamp> lamps, List<Vector2> doors) In(string place)
        {
            if (Read.TryGetValue(place, out var had)) return had;
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + place + ".unity", OpenSceneMode.Additive);
            try { return Read[place] = (NightWalkAudit.LampsInOpenScenes(), NightWalkAudit.DoorsInOpenScenes().Select(d => d.at).ToList()); }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        static NightWalkAudit.Result Measure(string place, float hour, float visibility, bool allNight, Func<NightWalkAudit.Lamp, bool> keep = null)
        {
            var walk = Walk(place);
            return NightWalkAudit.Measure(NightWalkAudit.LitLines(walk, NightWalkAudit.KnownLines()), walk.Sights,
                In(place).lamps.Where(l => keep == null || keep(l)).ToList(), Rule, NightWalkAudit.Pools, hour, visibility, allNight);
        }

        static string List(NightWalkAudit.Result r) => string.Join("\n", r.DarkStretches.Select(d => d.WayId + " " + d.From + " to " + d.To).Concat(r.UnseenSights));

        [Test]
        public void EveryLitWay_CanBeWalked([Values("StPeters", "FinnigansLanding")] string place, [Values(false, true)] bool asleep, [Values(false, true)] bool fog)
        {
            var r = Measure(place, asleep ? Rule.SleepingHour : Rule.EveningHour, fog ? Rule.FogVisibility : 1f, asleep);
            Assert.That(r.WalkedMetres, Is.GreaterThan(100f), "the walk covers the place");
            Assert.That(r.DarkStretches, Is.Empty, List(r));
            Assert.That(r.UnseenSights, Is.Empty, List(r));
            Assert.That(r.MostPools, Is.LessThanOrEqualTo(Rule.MaxPoolsInView), "pools in one view, at " + r.MostPoolsAt);
        }

        [Test]
        public void NoPostStandsInAWay_OrADoorway([Values("StPeters", "FinnigansLanding")] string place) =>
            Assert.That(NightWalkAudit.PostsInTheWay(NightWalkAudit.EveryLine(Walk(place), NightWalkAudit.KnownLines()), In(place).doors, In(place).lamps, Rule), Is.Empty);

        [Test]
        public void TheWharfsOwnPosts_AreLookedAtToo_AndASometimesFireIsNoLamp()
        {
            var lamps = In("StPeters").lamps;
            Assert.That(lamps.Count(l => l.HasPost && l.Id.StartsWith("lanternPost_")), Is.EqualTo(StPetersWharf.AllLampPostSites().Count));
            Assert.That(lamps.Select(l => l.Id), Has.None.Contains("fire_pit"));
            var pier = lamps.First(l => l.Id == "lanternPost_3");
            var across = new NightWalkAudit.Line { Id = "across", Width = 1f, Points = new[] { pier.Foot + Vector2.left, pier.Foot + Vector2.right } };
            Assert.That(NightWalkAudit.PostsInTheWay(new[] { across }, new Vector2[0], new[] { pier }, Rule), Is.Not.Empty);
        }

        [Test]
        public void TheCountrysideStaysDark([Values("StPeters")] string place)
        {
            var known = NightWalkAudit.KnownLines();
            var lit = NightWalkAudit.LitLines(Walk(place), known).Select(l => new WalkedPathMap.Line { Points = l.Points }).ToList();
            var tint = NightWalkAudit.NightTint(Rule.EveningHour, 1f);
            foreach (var way in Walk(place).Ways.Where(w => !w.Lit && known.ContainsKey(w.Id)))
            {
                var out_ = NightWalkAudit.Samples(known[way.Id].Points, 2f)
                    .Where(p => lit.All(l => WalkedPathMap.DistanceSquared(l, p) > CountryMetres * CountryMetres)).ToList();
                if (out_.Count == 0) continue;
                int lamps = out_.Count(p => NightWalkAudit.Level(p, In(place).lamps, tint, NightWalkAudit.Pools) >= Rule.LitLevel);
                Assert.That(lamps, Is.LessThanOrEqualTo(out_.Count / 4), way.Id + " is lit out in the country");
            }
        }

        [Test]
        public void EveryPathOfStPeters_IsOnTheList_LitOrDark()
        {
            var listed = new HashSet<string>(Walk("StPeters").Ways.Select(w => w.Id));
            var missing = NightWalkAudit.KnownLines().Keys.Where(id => id.StartsWith("route.stpeters.") || id.StartsWith("path.stp_")).Where(id => !listed.Contains(id));
            Assert.That(missing, Is.Empty, "a path nobody decided about");
        }

        [Test]
        public void WithoutTheWayHomesLamps_TheMeasureFindsTheDark()
        {
            var r = Measure("StPeters", Rule.EveningHour, 1f, false, l => !l.Id.Contains("_ginny_") && !l.Id.EndsWith("_camper"));
            Assert.That(r.DarkStretches.Select(d => d.WayId), Does.Contain("path.stp_ginnys_north_walk"));
            Assert.That(r.UnseenSights, Has.Some.StartsWith("door.camper"));
        }

        [TestCase(21f, 23.5f, false)] [TestCase(23.4f, 23.5f, false)] [TestCase(23.5f, 23.5f, true)] [TestCase(3f, 23.5f, true)]
        [TestCase(23.9f, .5f, false)] [TestCase(.4f, .5f, false)] [TestCase(.5f, .5f, true)] [TestCase(5f, .5f, true)] [TestCase(20f, .5f, false)]
        public void ALampIsPutOutAtItsHour_AndComesBackTheNextEvening(float hour, float outAt, bool isOut) =>
            Assert.AreEqual(isOut, LampLateHours.IsOut(hour, outAt));

        [Test]
        public void TheWayHomeAndTheWharf_BurnUntilMorning()
        {
            var late = In("StPeters").lamps.Where(l => l.OutAtHour > 0f).Select(l => l.Id).ToList();
            Assert.That(late, Is.Not.Empty, "some go out when people sleep");
            Assert.That(late, Has.None.StartsWith("lanternPost_"));
            Assert.That(late, Has.None.Contains("camper"));
            Assert.That(late, Has.None.Contains("bait_store"), "one low lamp stays by the way up from the wharf");
        }
    }
}
#endif
