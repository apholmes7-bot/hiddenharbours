using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Her crates stay in her cockpit under way.</b> On Monique Landry's real Def and hull over a flat deep bed,
    /// at several headings while she is running and working her string, every crate is drawn inside her cockpit as
    /// the hull is DRAWN that frame (the picture's origin, her drawn heading and elevation, the roll, pitch and heave
    /// she applied), upright, at the art's own pixel size; and the catch in her hand is never a rescaled sprite.
    /// </summary>
    public class NpcPotDeckPlayTests
    {
        const string DefPath = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";
        const string OwnerPath = "Assets/_Project/Data/Boats/Skippers/StPetersLandryMonique.asset";
        const string CockpitAreaId = "cockpit";
        const float BedElevation = -6f;
        const double Day = GameConfig.DefaultSecondsPerDay;
        const int Seed = 4242;
        /// <summary>Headings sampled must differ by at least this, so the proof covers the compass, not one leg.</summary>
        const float DistinctHeadingDegrees = 30f;
        const int HeadingsWanted = 4;
        /// <summary>How far inside the drawn cockpit a crate's foot may sit from its edge and still count, metres.</summary>
        const float EdgeToleranceMeters = 0.02f;

        sealed class Sea : IEnvironmentService
        {
            public int WorldSeed => Seed;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        sealed class SetClock : IGameClock
        {
            public double T;
            public double TotalSeconds => T;
            public GameTime Now => new GameTime(T);
            public bool IsPaused { get; set; } = true;
            public float TimeScale { get; set; }
            public int DayIndex => (int)System.Math.Floor(T / Day);
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float DayFraction => (float)((T / Day) % 1.0);
            public float HourOfDay => DayFraction * 24f;
            public void SeekTo(double totalSeconds) => T = totalSeconds;
        }

        sealed class FlatBed : ITidalTerrain
        {
            public float ElevationAt(Vector2 worldPos) => BedElevation;
        }

        readonly List<Object> _spawned = new();
        SetClock _clock;
        NpcPotDayDef _def;
        MooredBoat _hull;
        NpcPotBoats _boats;
        bool _autoBindWas, _registryWasEmpty;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            _clock = new SetClock();
            GameServices.Environment = new Sea();
            GameServices.Clock = _clock;
            GameServices.TidalTerrain = new FlatBed();
            _autoBindWas = NpcPotBoats.AutoBind;
            NpcPotBoats.AutoBind = false;
#if UNITY_EDITOR
            _def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(DefPath);
            var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(OwnerPath);
            Assert.IsNotNull(_def, DefPath);
            Assert.IsNotNull(owner, OwnerPath);
            Vector2 rest = NpcPotDay.RestPosition(_def);
            var go = new GameObject($"Moored_{owner.Id}");
            go.SetActive(false);
            _spawned.Add(go);
            go.transform.position = new Vector3(rest.x, rest.y, 0f);
            _hull = go.AddComponent<MooredBoat>();
            _hull.Configure(owner, NpcPotDay.RestHeadingDegrees(_def));
            go.SetActive(true);
            _registryWasEmpty = FishSpeciesRegistry.Count == 0;   // put back as found: a real-scene test after this does not re-register
            foreach (string guid in AssetDatabase.FindAssets("t:FishSpeciesDef", new[] { "Assets/_Project/Data/Fish" }))
            {
                var fish = AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (fish != null) FishSpeciesRegistry.Register(fish);
            }
#else
            Assert.Ignore("Needs the AssetDatabase: this drives the real committed Def and owner.");
#endif
            _boats = NpcPotBoats.Instance;
            // A real-scene plate before this one may have left her day bound on the shared presenter.
            if (_boats != null && _boats.IsBound(_def.Id)) _boats.Unbind(_def.Id);
            if (_boats == null)
            {
                var host = new GameObject("[NpcPotBoats] (test)");
                _spawned.Add(host);
                _boats = host.AddComponent<NpcPotBoats>();
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (_boats != null && _def != null) _boats.Unbind(_def.Id);
            foreach (var o in _spawned)
                if (o != null) Object.Destroy(o);
            _spawned.Clear();
            NpcPotBoats.AutoBind = _autoBindWas;
            if (_registryWasEmpty) FishSpeciesRegistry.Reset();
            GameServices.Reset();
        }

        IEnumerator At(double clockSeconds)
        {
            _clock.T = clockSeconds;
            float until = Time.unscaledTime + 0.3f;
            while (Time.unscaledTime < until) yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>A working day of hers (in season, hauling yesterday's pots), and the times on it she is under
        /// way or working at headings at least <see cref="DistinctHeadingDegrees"/> apart.</summary>
        List<double> UnderWayTimes(out NpcPotDay today)
        {
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            int perSeason = config != null ? config.DaysPerSeason : GameConfig.DefaultDaysPerSeason;
            int start = config != null ? config.StartDayOfYear : GameConfig.DefaultDaysPerSeason;
            today = null;
            for (int d = 1; d < perSeason * 4 && today == null; d++)
                if (NpcPotDay.FishesOn(_def, d, perSeason, start) && NpcPotDay.FishesOn(_def, d - 1, perSeason, start))
                    today = NpcPotDay.Build(_def, Seed, d, Day, perSeason, start);
            Assert.IsNotNull(today, "she has a hauling day");

            var times = new List<double>();
            var headings = new List<float>();
            for (double t = today.DepartSeconds; t < today.ReturnSeconds && times.Count < HeadingsWanted; t += 5.0)
            {
                NpcPotBoatPose p = today.PoseAt(t);
                bool working = p.Stage == NpcPotBoatStage.DeckWork || p.Stage == NpcPotBoatStage.Hauling;
                if (!p.UnderWay && !working) continue;
                bool fresh = true;
                foreach (float h in headings)
                    if (Mathf.Abs(Mathf.DeltaAngle(h, p.HeadingDegrees)) < DistinctHeadingDegrees) fresh = false;
                if (!fresh) continue;
                headings.Add(p.HeadingDegrees);
                times.Add(t);
            }
            Assert.That(times.Count, Is.GreaterThanOrEqualTo(2), "she runs on at least two distinct headings");
            return times;
        }

        [UnityTest]
        public IEnumerator UnderWay_AtEveryHeading_HerCratesStandInsideHerDrawnCockpit()
        {
            Assert.IsTrue(_def.StowAsCrates, "her catch is stowed as crates");
            List<double> times = UnderWayTimes(out NpcPotDay today);
            _clock.T = today.DayStartSeconds + 1.0;
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            yield return At(_clock.T);
            NpcPotDeck deck = _boats.DeckOf(_def.Id);
            Assert.IsNotNull(deck);

            BoatDeckDef deckDef = _hull.Visual.Deck;
            DeckArea cockpit = null;
            int cockpitIndex = -1;
            for (int a = 0; a < deckDef.Areas.Length; a++)
                if (deckDef.Areas[a].Id == CockpitAreaId) { cockpit = deckDef.Areas[a]; cockpitIndex = a; }
            Assert.IsNotNull(cockpit, $"her deck names a '{CockpitAreaId}' area");
            var drawnOutline = new Vector2[cockpit.Outline.Length];

            foreach (double t in times)
            {
                yield return At(t);
                IBoatHullPresenter hull = deck.LiveHull();
                Assert.IsNotNull(hull, "her hull presenter is found (it is a plain object, not a component)");
                Vector2 boat = _hull.transform.position;
                float fallback = -_hull.transform.eulerAngles.z;
                for (int i = 0; i < cockpit.Outline.Length; i++)
                {
                    Vector2 v = cockpit.Outline[i];
                    drawnOutline[i] = NpcPotDeck.DrawnDeckPoint(boat, hull, new Vector3(v.x, v.y, deckDef.HeightAt(cockpitIndex, v)), fallback);
                }
                NpcPotBoatPose pose = today.PoseAt(t);
                for (int g = 0; g < deck.GradeCount; g++)
                {
                    SpriteRenderer box = deck.CrateBox(g);
                    Assert.IsNotNull(box, $"grade {g} has a crate");
                    Vector2 at = box.transform.position;
                    string where = $"crate {g} at {at}, heading {pose.HeadingDegrees:0.0} ({pose.Stage}), hull at {boat}";
                    Assert.IsTrue(InsideOrOnEdge(drawnOutline, at, EdgeToleranceMeters),
                                  $"{where}: outside her drawn cockpit");
                    Assert.That(Quaternion.Angle(box.transform.rotation, Quaternion.identity), Is.LessThan(0.01f), $"{where}: upright");
                    Assert.That((box.transform.lossyScale - Vector3.one).magnitude, Is.LessThan(1e-4f), $"{where}: at the art's own pixel size");
                }
                Assert.That((deck.InHand.transform.lossyScale - Vector3.one).magnitude, Is.LessThan(1e-4f), "the hand's catch is never rescaled");
            }
        }

        static bool InsideOrOnEdge(Vector2[] poly, Vector2 p, float tolerance)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            if (inside) return true;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i], ab = b - a;
                float f = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                if ((a + ab * f - p).magnitude <= tolerance) return true;
            }
            return false;
        }
    }
}
