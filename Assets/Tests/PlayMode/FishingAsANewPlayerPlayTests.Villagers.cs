using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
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
        private IEnumerator WatchHer(string film, Component who, float until, System.Func<CarriedByHand> hands, System.Func<SpriteRenderer[]> things, float most, System.Func<Vector2> between = null)
        {
            Vector2 wentAt = default;   // where a thing was last seen that is drawn no more, and when
            int wentIn = -10;
            float wentSize = 1f;
            var was = new System.Collections.Generic.Dictionary<SpriteRenderer, Vector2>();
            var order = new System.Collections.Generic.Dictionary<SpriteRenderer, float>();
            float worst = 0f;
            string worstAt = "";
            string resized = "";
            var size = new System.Collections.Generic.Dictionary<SpriteRenderer, float>();
            Vector2 left = default, right = default;
            Vector2 stood = who.transform.position;
            _filmOf = who.transform;
            _close = CloseMeters;
            FilmClose(film);
            int frame = 0;
            if (_runner == null) _runner = new GameObject("FilmRunner").AddComponent<FilmRunner>();   // no film asked for: still watched
            _runner.Watch = () =>
            {
                Vector2 feet = who.transform.position;
                Vector2 wasLeft = left, wasRight = right;
                if (hands() != null) { left = hands().LeftHand; right = hands().RightHand; }
                else if (between != null) left = right = between();
                foreach (SpriteRenderer t in things())
                {
                    if (t == null) continue;
                    if (!t.gameObject.activeInHierarchy || !t.enabled) { if (was.Remove(t, out Vector2 last)) { wentAt = last; wentIn = frame; wentSize = size.TryGetValue(t, out float held) ? held : 1f; Say($"  {frame} {t.name}: put away at {wentAt}"); } continue; }
                    Vector2 now = t.transform.position;
                    if (!was.TryGetValue(t, out Vector2 then))
                    {
                        string from = "";
                        if (frame - wentIn <= 1)
                        {
                            float leap = Vector2.Distance(now, wentAt);
                            from = $", {leap:0.00} m from where the other was drawn, {t.transform.lossyScale.x / wentSize:0.00} times its size";
                            if (Mathf.Abs(t.transform.lossyScale.x / wentSize - 1f) > 0.02f) resized = t.name;
                            if (leap > worst) { worst = leap; worstAt = $"{t.name} in {frame}, changing places"; }
                        }
                        Say($"  {frame} {t.name}: appears at {now}, {now - feet} from her feet{from}");
                    }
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
                    size[t] = t.transform.lossyScale.x;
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
            Assert.IsEmpty(resized, film + ": it changed size as it changed hands");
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

        /// <summary>Raymond digs beside his son with a bucket of his own: set down, and taken home again.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator Seen_RaymondsBucket()
        {
            yield return Begin(onTheSlip: true);
            VillagerRoutine raymond = Villager("routine.raymond_poirier");
            yield return AtHour(0, 14f);
            RoutinePlan plan = raymond.Today;
            int dig = -1;
            for (int b = 0; b < plan.BlockCount; b++) if (plan.DoingAt(b) is NpcChoreographyActivityDef) dig = b;
            Assert.GreaterOrEqual(dig, 0);
            CarriedByHand His() => raymond.GetComponent<NpcChoreographyProps>().Hands;
            SpriteRenderer[] Things()
            {
                var p = raymond.GetComponent<NpcChoreographyProps>();
                return p == null ? new SpriteRenderer[0] : p.Pictures.Append(p.Small).ToArray();
            }
            float from = plan.ArrivalHour(dig, PerHour);
            yield return AtHour(0, from - 3f / PerHour);
            yield return WatchHer("raymond-comes", raymond, from + 22f / PerHour, His, Things, MostOfItself);
            float home = plan.DepartureHours[(dig + 1) % plan.BlockCount];
            yield return AtHour(0, home - 9f / PerHour);
            yield return WatchHer("raymond-goes", raymond, home + 2f / PerHour, His, Things, MostOfItself);
        }

        /// <summary>Theresa and two fish: out of the box, under the knife on the table, along to the barrel and salted under.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator Seen_TheresasFish()
        {
            yield return Begin(onTheSlip: true);
            VillagerRoutine theresa = Villager("routine.theresa_gillis");
            yield return AtHour(0, 9f);
            NpcChoreographyProps hers = theresa.GetComponent<NpcChoreographyProps>();
            Assert.IsNotNull(hers, "she has her table and barrel");
            RoutinePlan plan = theresa.Today;
            int work = -1;
            for (int b = 0; b < plan.BlockCount; b++) if (plan.DoingAt(b) is NpcChoreographyActivityDef) work = b;
            Assert.GreaterOrEqual(work, 0);
            float from = plan.ArrivalHour(work, PerHour);
            yield return AtHour(0, from - 1f / PerHour);
            bool fish = false;
            SpriteRenderer[] Things()
            {
                fish |= hers.Pictures.Any(p => p.name.EndsWith("prop.salt_fish") && p.gameObject.activeInHierarchy);
                return hers.Pictures.ToArray();
            }
            yield return WatchHer("theresa-splits", theresa, from + 30f / PerHour, () => hers.Hands, Things, MostOfItself);
            Assert.IsTrue(fish, "a fish came out of the box");
        }

        /// <summary>Dougie and Theresa talk about the whistle from where their work has them, within a few steps.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator Seen_TheWhistle()
        {
            yield return Begin(onTheSlip: true);
            VillagerRoutine theresa = Villager("routine.theresa_gillis"), dougie = Villager("routine.dougie_macneil");
            yield return AtHour(0, 13.3f);
            yield return StandAt(new Vector2(194.2f, 3.6f));
            NpcConversationDirector director = NpcConversationDirector.Instance;
            Assert.IsNotNull(director);
            bool Talking() => director.Running != null && director.Running.Id == "conversation.the_whistle";
            for (float t = 0f; t < 120f && !Talking(); t += Time.deltaTime) yield return null;
            Assert.IsTrue(Talking(), "they talk while he stands by");
            float apart = Vector2.Distance(theresa.transform.position, dougie.transform.position);
            Say($"Theresa at {(Vector2)theresa.transform.position}, Dougie at {(Vector2)dougie.transform.position}, {apart:0.0} m apart");
            Assert.Less(apart, 5f, "near enough for words");
            Film("the-whistle");
            for (float t = 0f; t < 40f && Talking(); t += Time.deltaTime) yield return null;
            StopFilm();
        }

        /// <summary>Monique's first crate of the day: up off the wharf, along it in her arms, and down at the buyer's.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator Seen_MoniquesCrate()
        {
            const string boat = "potday.stp_landry_monique";
            yield return Begin(onTheSlip: true);
            NpcPotBoats boats = NpcPotBoats.Instance;
            NpcPotBoats.AutoBind = true;   // held off for the other cases; the game always has it on
            yield return Frames(60);
            Assert.IsTrue(boats.IsBound(boat), "her boat works its day");
            double day = GameServices.Config.SecondsPerDay;
            double up = -1.0, down = -1.0;
            int on = 0;
            for (; on < 4 && up < 0.0; on++)
            {
                yield return AtHour(on, 12f);
                NpcPotLanding plan = boats.LandingOf(boat);
                if (plan == null || !plan.HasLanding) continue;
                for (double t = plan.StartSeconds; t < plan.EndSeconds && down < 0.0; t += 0.1)
                {
                    if (up < 0.0 && plan.MomentAt(t).Step == NpcLandingStep.LiftingOnWharf) up = t;
                    if (up >= 0.0 && plan.AtCounterAt(t) > 0) down = t;
                }
            }
            Assert.Greater(down, up, "she lands nothing in four days");
            Say($"day {on - 1}: up at {up / day % 1.0 * 24.0:0.00} h, down at {down / day % 1.0 * 24.0:0.00} h");
            GameServices.Clock.SeekTo(up - 4.0);
            yield return Frames(20);
            NpcPotLandingWalk walk = boats.LandingWalkOf(boat);
            SpriteRenderer[] things = walk.Body.transform.parent.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(r => r.name.StartsWith("Crate")).ToArray();
            yield return WatchHer("monique-crate", walk.Body, (float)((down + 3.0) / day % 1.0 * 24.0), () => null, () => things, MostOfItself, () => walk.HandsAt);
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
