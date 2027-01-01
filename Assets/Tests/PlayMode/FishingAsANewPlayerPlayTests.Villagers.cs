using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>What the villagers of the first week lift, carry and set down: it goes with their hands, never by itself.</summary>
    public partial class FishingAsANewPlayerPlayTests
    {
        private Transform _filmOf;   // whom the film follows instead of the player

        private static VillagerRoutine Villager(string routine)
        {
            VillagerRoutine v = Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(r => r.Routine != null && r.Routine.Id == routine && !r.IsVisitor);
            Assert.IsNotNull(v, routine);
            return v;
        }

        private static float PerHour => GameServices.Config.SecondsPerDay / 24f;

        private IEnumerator AtHour(int day, float hour)
        {
            GameServices.Clock.SeekTo((day + hour / 24.0) * GameServices.Config.SecondsPerDay);
            yield return Frames(20);
        }

        // From one hour to another at the game's own pace, each of the things watched in every frame.
        private IEnumerator WatchHer(string film, VillagerRoutine who, float until, System.Func<CarriedByHand> hands, System.Func<SpriteRenderer[]> things, float most)
        {
            var body = who.GetComponent<SpriteRenderer>();
            var was = new System.Collections.Generic.Dictionary<SpriteRenderer, Vector2>();
            var order = new System.Collections.Generic.Dictionary<SpriteRenderer, float>();
            float worst = 0f;
            string worstAt = "";
            Vector2 left = default, right = default;
            Vector2 stood = who.transform.position;
            _filmOf = who.transform;
            _close = CloseMeters;
            FilmClose(film);
            int frame = 0;
            _runner.Watch = () =>
            {
                Vector2 feet = who.transform.position;
                Vector2 wasLeft = left, wasRight = right;
                if (hands() != null) { left = hands().LeftHand; right = hands().RightHand; }
                foreach (SpriteRenderer t in things())
                {
                    if (t == null) continue;
                    if (!t.gameObject.activeInHierarchy) { if (was.Remove(t)) Say($"  {frame} {t.name}: put away"); continue; }
                    Vector2 now = t.transform.position;
                    if (!was.TryGetValue(t, out Vector2 then)) Say($"  {frame} {t.name}: appears at {now}, {now - feet} from her feet");
                    else
                    {
                        float step = Vector2.Distance(now, then) - Vector2.Distance(feet, stood);
                        if (step > 0.02f && hands() != null) Say($"  {frame} {t.name}: moves {now - then}, now {now - feet} from her feet; hands {hands().LeftHand - feet} {hands().RightHand - feet}");
                        // Gone along with the hands that have it, whichever way they turned, it made no step of its own.
                        float Beside(Vector2 hand, Vector2 before) => Vector2.Distance(now - hand, then - before);
                        step = Mathf.Min(step, Mathf.Min(Beside((left + right) * 0.5f, (wasLeft + wasRight) * 0.5f), Mathf.Min(Beside(left, wasLeft), Beside(right, wasRight))));
                        if (step > worst) { worst = step; worstAt = $"{t.name} in {frame}"; }
                    }
                    was[t] = now;
                }
                stood = feet;
                frame++;
            };
            while (GameServices.Clock.HourOfDay < until) yield return null;
            _runner.Watch = null;
            StopFilm();
            _filmOf = null;
            _close = 0f;
            Say($"{film}: {frame} frames, the longest step a thing made of its own {worst:0.00} m ({worstAt})");
            Assert.LessOrEqual(worst, most, film + ": something leapt");
        }

        /// <summary>Junior and his clam bucket: up from beside the barrel, down on the sand, clams into it, and away with it.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator Seen_JuniorsBucket()
        {
            yield return Begin(onTheSlip: true);
            VillagerRoutine junior = Villager("routine.junior_poirier");
            yield return AtHour(0, 12f);
            RoutinePlan plan = junior.Today;
            int am = -1, pm = -1;
            for (int b = 0; b < plan.BlockCount; b++)
                if (plan.DoingAt(b) is NpcChoreographyActivityDef) { if (am < 0) am = b; else pm = b; }
            Assert.Greater(pm, am);
            CarriedByHand His() => junior.GetComponent<NpcChoreographyProps>().Hands;
            SpriteRenderer[] Things()
            {
                var p = junior.GetComponent<NpcChoreographyProps>();
                return p == null ? new SpriteRenderer[0] : p.Pictures.Append(p.Small).ToArray();
            }
            float from = plan.ArrivalHour(am, PerHour);
            yield return AtHour(0, from - 1f / PerHour);
            yield return WatchHer("junior-morning", junior, from + 27f / PerHour, His, Things, MostOfItself);
            float home = plan.DepartureHours[pm + 1];
            yield return AtHour(0, home - 9f / PerHour);
            yield return WatchHer("junior-evening", junior, home + 2f / PerHour, His, Things, MostOfItself);
        }

        // What a thing may move in one frame beyond what its carrier walked: as fast as a hand, no faster.
        private const float MostOfItself = 0.2f;

        /// <summary>Marguerite and the store's goods: out in the morning, in at closing.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator Seen_TheStoresGoods([Values(true, false)] bool opening)
        {
            yield return Begin(onTheSlip: true);
            VillagerRoutine keeper = Villager("routine.marguerite_leblanc");
            StoreFront front = Object.FindObjectsByType<StoreFront>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(f => f.Def != null && f.Def.Id == "storefront.st_peters_general");
            yield return AtHour(1, 12f);
            RoutinePlan plan = keeper.Today;
            int block = -1;
            for (int b = 0; b < plan.BlockCount; b++)
                if (plan.DoingAt(b) is NpcChoreographyActivityDef work && work.TurnsToOpen == opening) block = b;
            Assert.GreaterOrEqual(block, 0);
            SpriteRenderer[] goods = front.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(s => s.name == "front.potato_crate" || s.name == "front.bucket_stand" || s.name == "front.buoy_rack").ToArray();
            Assert.AreEqual(3, goods.Length);
            float from = opening ? plan.ArrivalHour(block, PerHour) : plan.DepartureHours[(block + 1) % plan.BlockCount] - 30f / PerHour;
            yield return AtHour(1, from);
            yield return WatchHer("store-" + (opening ? "opening" : "closing"), keeper, from + 30f / PerHour, () => front.KeepersHands, () => goods, MostOfItself);
        }
    }
}
