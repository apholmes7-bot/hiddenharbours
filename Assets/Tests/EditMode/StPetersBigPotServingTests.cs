using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The Big Pot, the first lesson: where every bowl is, what a guest asks and pays, and Ginny's own rounds.</summary>
    public partial class StPetersBigPotTests
    {
        static CafeService Morning(out CafeDef def)
        {
            def = Def();
            return new CafeService(def.Serving, def.SeatCount);
        }

        static void Does(CafeService s, CafeDeed deed, ref CafeThing held, ref int coins, int seat = -1) =>
            Assert.IsTrue(s.Do(deed, ref held, ref coins, seat, true), $"{deed} with {held} in hand");

        [Test]
        public void Serving_OneGuest_FromTheStackToTheStack()
        {
            CafeService s = Morning(out CafeDef def);
            CafeThing held = CafeThing.None;
            int coins = 0;
            s.Sit(3);
            Does(s, CafeDeed.TakeBowl, ref held, ref coins);
            Assert.IsFalse(s.Can(CafeDeed.Serve, held, 3), "an empty bowl is no breakfast");
            Does(s, CafeDeed.Fill, ref held, ref coins);
            Assert.IsFalse(s.Can(CafeDeed.Serve, held, 2), "nobody sits there");
            Does(s, CafeDeed.Serve, ref held, ref coins, 3);
            Assert.AreEqual(CafeGuest.Eating, s.GuestAt(3));
            Assert.AreEqual(0, s.CoinsAt(3), "he pays before he has eaten");
            s.Step(def.Serving.EatSeconds * 0.6f);
            Assert.AreEqual(CafeThing.HalfBowl, s.BowlShownAt(3), "the bowl empties while he eats");
            s.Step(def.Serving.EatSeconds * 0.4f + 0.1f);
            Assert.AreEqual(CafeGuest.Paying, s.GuestAt(3));
            Assert.AreEqual(0, s.CoinsAt(3), "his coins lie there before his hand has laid them");
            Assert.IsFalse(s.Can(CafeDeed.Clear, held, 3), "his bowl goes from under his hand");
            s.Step(def.Serving.Pay.Seconds + 0.1f);
            Assert.AreEqual(CafeGuest.Finished, s.GuestAt(3));
            Assert.AreEqual(def.Serving.ChowderPrice, s.CoinsAt(3));
            Does(s, CafeDeed.TakeCoins, ref held, ref coins, 3);
            Does(s, CafeDeed.PutInTill, ref held, ref coins);
            Assert.AreEqual(def.Serving.ChowderPrice, s.Takings);
            Does(s, CafeDeed.Clear, ref held, ref coins, 3);
            Does(s, CafeDeed.Wash, ref held, ref coins);
            Assert.AreEqual(CafeThing.None, held, "a washed bowl goes on the others");
            Assert.AreEqual(def.Serving.Bowls, s.CleanBowls);
            Assert.AreEqual(1, s.ServedByPlayer);
        }

        /// <summary>Whoever served somebody gets a bowl too: once, set on the counter by her, when the breakfasts are about over.</summary>
        [Test]
        public void WhoeverHelped_FindsAHotBowlOnTheCounter_Once()
        {
            CafeService s = Morning(out CafeDef def);
            var g = new CafeKeeper(def.Serving, s, def.Tables);
            float[] leaves = Enumerable.Repeat(200f, def.SeatCount).ToArray();
            void Runs(float seconds) { for (float t = 0f; t < seconds; t += 1f / 30f) { s.Step(1f / 30f); g.Step(1f / 30f, true, false, true, leaves); } }
            s.MealTime = true;
            Runs(40f);
            Assert.IsFalse(s.MealSet, "nobody helped yet");
            s.MealTime = false;
            CafeThing held = CafeThing.None;
            int coins = 0;
            s.Sit(3);
            Does(s, CafeDeed.TakeBowl, ref held, ref coins);
            Does(s, CafeDeed.Fill, ref held, ref coins);
            Assert.IsFalse(s.Can(CafeDeed.Eat, held), "the guests first");
            Does(s, CafeDeed.Serve, ref held, ref coins, 3);
            Runs(40f);
            Assert.IsFalse(s.MealSet, "not before the breakfasts are about over");
            s.MealTime = true;
            Runs(25f);
            Assert.IsTrue(s.MealOnCounter, "she set him no bowl");
            Assert.AreEqual(def.Serving.Bowls, s.BowlsLaid);
            Does(s, CafeDeed.TakeMeal, ref held, ref coins);
            Does(s, CafeDeed.Eat, ref held, ref coins);
            Assert.IsFalse(s.Can(CafeDeed.Eat, held), "one bowl a day");
            held = CafeThing.EatenBowl;
            Does(s, CafeDeed.Wash, ref held, ref coins);
            Runs(40f);
            Assert.IsFalse(s.MealOnCounter);
        }

        [Test]
        public void TheLines_AreAsTheOwnerReadThem_AndTheMealIsFood()
        {
            CafeDef def = Def();
            CafeLines l = def.Lines;
            Assert.AreEqual("Watch me do this one. Bowl, pot, table. The next one's yours, if you like.", l.WatchMe);
            Assert.AreEqual("There. Hot, and not a drop on the floor.", l.FirstServed);
            Assert.AreEqual("I got that one. No harm done.", l.ServedForHim);
            Assert.AreEqual("Sit down a minute. Nobody works here on an empty stomach.", l.HisMeal);
            Assert.AreEqual("That'll do me till supper.", l.Of("npc.paul_landry"));
            Assert.AreEqual("Ginny's got you working, eh? Good soup.", l.Of("npc.rene_chiasson"));
            Assert.AreEqual("Smells better than my boat.", l.Of("npc.dougie_macneil"));
            Assert.AreEqual("Thank you, dear. Set it right there.", l.Of("npc.theresa_gillis"));
            Assert.AreEqual("Kind of you.", l.Of("npc.angus_gillis"));
            Assert.AreEqual(6, def.Serving.ChowderPrice);
            FoodDef meal = FoodBook.FromResources().FindByItem(def.Serving.MealItem);
            Assert.IsTrue(meal != null && meal.EdibleRaw && meal.HungerRelief > 0.5f, "his bowl feeds nobody");
            Assert.IsTrue(HiddenHarbours.World.BubbleFace.Face.HasCharacter('\u00E9'), "the face cannot write Ren\u00E9");
            Assert.AreEqual("Ren\u00E9 Chiasson", UnityEditor.AssetDatabase.LoadAssetAtPath<NpcDef>("Assets/_Project/Data/NPCs/ReneChiasson.asset").DisplayName);
        }

        [Test]
        public void Serving_ASlowServer_LosesNothing()
        {
            CafeService s = Morning(out CafeDef def);
            s.Sit(0);
            s.Step(600f);
            Assert.AreEqual(CafeGuest.Waiting, s.GuestAt(0), "he waits as long as his morning lets him");
            s.Rise(0);
            Assert.AreEqual(0, s.Takings);
            Assert.AreEqual(def.Serving.Bowls, s.BowlsLaid);
            CafeThing held = CafeThing.None;
            int coins = 0;
            Does(s, CafeDeed.TakeBowl, ref held, ref coins);
            Does(s, CafeDeed.Fill, ref held, ref coins);
            Does(s, CafeDeed.PourBack, ref held, ref coins);
            Does(s, CafeDeed.PutBowlBack, ref held, ref coins);
            Assert.AreEqual(def.Serving.SoupBowls, s.SoupLeft);
        }

        [Test]
        public void Ginny_ServesEveryGuest_ClearsUpAfterThem_AndNoBowlIsLost()
        {
            CafeService s = Morning(out CafeDef def);
            var g = new CafeKeeper(def.Serving, s, def.Tables);
            var leaves = new float[def.SeatCount];
            int[] seats = { 3, 6, 4, 0 };
            float[] comes = { 2f, 12f, 30f, 48f };
            const float stays = 70f, step = 1f / 30f;
            var served = new HashSet<int>();
            for (float t = 0f; t < 260f; t += step)
            {
                for (int i = 0; i < seats.Length; i++)
                {
                    leaves[seats[i]] = comes[i] + stays - t;
                    if (t >= comes[i] && t < comes[i] + stays) { s.Sit(seats[i]); s.LeavesIn(seats[i], leaves[seats[i]]); } else s.Rise(seats[i]);
                    if (s.GuestAt(seats[i]) == CafeGuest.Finished) served.Add(seats[i]);
                }
                s.Step(step);
                g.Step(step, false, false, true, leaves);
                bool carries = g.Held != CafeThing.None && g.Held != CafeThing.Coins;
                Assert.AreEqual(def.Serving.Bowls, s.BowlsLaid + (carries ? 1 : 0), $"a bowl is in two places or none at {t:0.0} s");
            }
            CollectionAssert.AreEquivalent(seats, served);
            Assert.AreEqual(4 * def.Serving.ChowderPrice, s.Takings);
            Assert.AreEqual(def.Serving.Bowls, s.CleanBowls);
            Assert.IsTrue(g.AtRest && Vector2.Distance(g.Feet, def.Serving.KeeperHome) < 0.01f, "she is not back behind the counter");
        }

        [Test]
        public void Ginny_LeavesAGuestToWhoeverHelps_ButNobodyGoesWithout()
        {
            CafeService s = Morning(out CafeDef def);
            var g = new CafeKeeper(def.Serving, s, def.Tables);
            var leaves = new float[def.SeatCount];
            s.Sit(4);
            const float stays = 60f, step = 1f / 30f;
            float wentFor = -1f;
            bool ate = false;
            for (float t = 0f; t < stays; t += step)
            {
                leaves[4] = stays - t;
                s.LeavesIn(4, leaves[4]);
                s.Step(step);
                g.Step(step, true, false, true, leaves);
                if (wentFor < 0f && g.Deed == CafeDeed.TakeBowl) wentFor = t;
                ate |= s.GuestAt(4) == CafeGuest.Eating;
            }
            Assert.That(wentFor, Is.GreaterThan(30f), "she does not leave the player the time to serve him");
            Assert.IsTrue(ate, "he went without");
            Assert.AreEqual(CafeGuest.Finished, s.GuestAt(4));
        }

        [Test]
        public void Ginny_WhoIsForestalled_BringsHerBowlBack()
        {
            CafeService s = Morning(out CafeDef def);
            var g = new CafeKeeper(def.Serving, s, def.Tables);
            var leaves = Enumerable.Repeat(200f, def.SeatCount).ToArray();
            s.Sit(6);
            for (int i = 0; i < 900 && g.Held != CafeThing.FullBowl; i++) { s.Step(1f / 30f); g.Step(1f / 30f, false, false, true, leaves); }
            CafeThing held = CafeThing.None;
            int coins = 0;
            Does(s, CafeDeed.TakeBowl, ref held, ref coins);
            Does(s, CafeDeed.Fill, ref held, ref coins);
            Does(s, CafeDeed.Serve, ref held, ref coins, 6);
            for (int i = 0; i < 150; i++) { s.Step(1f / 30f); g.Step(1f / 30f, true, false, true, leaves); if (g.Held == CafeThing.None) break; }
            for (int i = 0; i < 300; i++) g.Step(1f / 30f, true, false, true, leaves);
            Assert.AreEqual(def.Serving.Bowls, s.BowlsLaid, "her bowl did not come back");
            Assert.AreEqual(def.Serving.SoupBowls - 1, s.SoupLeft, "she poured it away");
        }

        /// <summary>Everywhere she goes with a bowl is over floor that nothing stands on, as the built room has it.</summary>
        [Test]
        public void GinnysWays_AreClearOfTheFurniture_AndHerHandReachesTheThing()
        {
            CafeHouse house = Stand();
            CafeDef def = house.Def;
            CafeServing.Rules r = def.Serving;
            Props(house).gameObject.SetActive(true);
            Physics2D.SyncTransforms();
            BoxCollider2D[] things = Props(house).GetComponentsInChildren<BoxCollider2D>(true);
            Assert.That(things.Length, Is.GreaterThan(8));
            var posts = new List<(string name, Vector2 at)>
                { ("counter", r.KeeperHome), ("bowls", r.Stack.Stand), ("sink", r.Sink.Stand), ("pot", r.Pot.Stand), ("till", r.Till.Stand), ("his bowl", r.Counter.Stand) };
            int seat = 0;
            foreach (CafeTable t in def.Tables)
                foreach (CafeSeat c in t.Seats)
                {
                    CafePlaces.SeatPost(r, def.Tables, seat, out Vector2 stand, out _);
                    // The two chairs against the kitchen side have no guest yet.
                    if (!(t.Id == "big" && c.FromTable.y > 0f)) posts.Add(($"{t.Id} {seat}", stand));
                    Assert.That(Vector2.Distance(CafePlaces.Bowl(r, def.Tables, seat), t.Position), Is.LessThan(0.55f), "the bowl is off the table");
                    seat++;
                }
            foreach (CafePost p in new[] { r.Stack, r.Sink, r.Pot, r.Till, r.Counter }) Assert.That(Vector2.Distance(p.Stand, p.At), Is.InRange(0.3f, 0.85f));
            var way = new Vector2[16];
            foreach (var a in posts)
                foreach (var b in posts)
                {
                    int n = CafePlaces.WriteWay(r.Lane, a.at, b.at, way);
                    for (int i = 1; i < n; i++)
                        for (float f = 0f; f <= 1f; f += 0.02f)
                        {
                            Vector2 m = Vector2.Lerp(way[i - 1], way[i], f), w = Feet(house, m.x, m.y);
                            BoxCollider2D hit = things.FirstOrDefault(c => c.OverlapPoint(w + Vector2.down * StPetersTavernKit.WalkerFootBelowPivotMetres));
                            Assert.IsNull(hit, $"from {a.name} to {b.name} she walks through the {(hit != null ? hit.name : "")} at {m}");
                        }
                }
        }

        [Test]
        public void TheServing_HasItsPictures_ItsWords_AndOneStationForEveryChair()
        {
            CafeDef def = Def();
            Assert.IsTrue(def.Serving.On);
            Assert.IsNotNull(def.Serving.CleanBowl); Assert.IsNotNull(def.Serving.FullBowl);
            Assert.IsNotNull(def.Serving.EatenBowl); Assert.IsNotNull(def.Serving.Coins);
            Assert.IsNotNull(def.Serving.HalfBowl); Assert.IsNotNull(def.Serving.Spoon); Assert.IsNotNull(def.Serving.SinkClear); Assert.IsNotNull(def.Serving.PotLadleOut);
            Assert.AreEqual(def.Serving.Bowls, def.Serving.Stacks.Count(x => x != null), "a picture for every stack there can be");
            Assert.AreEqual(def.SeatCount, def.ServingStations.Seats.Distinct().Count());
            foreach (CafeDeed deed in System.Enum.GetValues(typeof(CafeDeed)))
                if (deed == CafeDeed.None || deed == CafeDeed.SetMeal) Assert.IsNull(def.Words.For(deed), deed + " is nobody's to press");
                else Assert.IsFalse(string.IsNullOrEmpty(def.Words.For(deed)), deed + " has no words");
        }

        /// <summary>Whoever serves or eats there has the movement for it, and its moment falls within it.</summary>
        [Test]
        public void EverybodyAtTheCafe_HasTheMovements()
        {
            CafeServing.Rules r = Def().Serving;
            HandActDef acts = HandActDef.Shipped;
            CharacterSkinDef Skin(string who) => UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"Assets/_Project/Data/Characters/SkinNext/{who}_rig13.asset");
            void Has(CharacterSkinDef skin, string clip, float seconds)
            {
                Assert.IsTrue(skin.DrawsAsMesh(clip) && skin.TryGetClip(clip, out _), $"{skin.name} has no {clip}");
                skin.TryGetClip(clip, out CharacterSkinDef.SkinClip c);
                Assert.That(c.FrameCount / c.FramesPerSecond, Is.EqualTo(seconds).Within(0.02f), clip);
            }
            foreach (string way in new[] { r.TakeWay, r.LiftWay, r.SetWay, r.SetUpWay, r.LadleWay, r.WashWay })
            {
                Assert.IsTrue(acts.TryWay(way, out HandActDef.Row row), way);
                Assert.That(row.ContactSeconds, Is.GreaterThan(0f).And.LessThan(row.FreeSeconds), way);
                Assert.LessOrEqual(row.FreeSeconds, row.LengthSeconds, way);
                Has(Skin("aunt_ginny"), row.ClipRight, row.LengthSeconds);
                foreach (CharacterBuildDef build in CharacterBuilderDef.LoadShipped().Builds) Has(build.Visual.Skin, row.ClipRight, row.LengthSeconds);
                if (!row.ClipShowsIt) continue;
                Assert.IsTrue(Skin("aunt_ginny").TryGetClipProps(row.ClipRight, out _), way + " shows no bowl");
                foreach (CharacterBuildDef build in CharacterBuilderDef.LoadShipped().Builds)
                    Assert.IsTrue(build.Visual.Skin.TryGetClipProps(row.ClipRight, out _), $"{build.Preset}: {way} shows no bowl");
            }
            foreach (CafeClip c in new[] { r.CoinsTake, r.CoinsGive }) Has(Skin("aunt_ginny"), c.State, c.Seconds);
            foreach (string who in new[] { "angus_gillis", "rene_chiasson", "dougie_macneil", "theresa_gillis", "paul_landry" })
                foreach (CafeClip c in new[] { r.SpoonUp, r.Eat, r.Rest, r.SpoonDown, r.Pay }) Has(Skin(who), c.State, c.Seconds);
        }

        [Test]
        public void HisOwnMeal_IsSpoonedByHisArm_AndTheBowlIsEmptyWhenTheMealIsOver()
        {
            CafeServing.Rules r = Def().Serving;
            Assert.IsTrue(HandActDef.Shipped.TryWay(r.EatWay, out HandActDef.Row row));
            Assert.IsTrue(row.ClipShowsIt && !row.ComesToIt && row.BothHands);
            Assert.AreEqual(row.ContactSeconds, row.FreeSeconds, "from the first spoonful on he may walk off");
            float empty = row.ContactSeconds + r.MealSeconds;
            Assert.Less(empty, row.LengthSeconds);
            foreach (CharacterBuildDef build in CharacterBuilderDef.LoadShipped().Builds)
            {
                CharacterSkinDef skin = build.Visual.Skin;
                Assert.IsTrue(skin.TryGetClip(row.ClipRight, out CharacterSkinDef.SkinClip clip), build.Preset);
                Assert.IsTrue(skin.TryGetClipProps(row.ClipRight, out ClipPropTrack held), build.Preset);
                Assert.That(clip.FrameCount / clip.FramesPerSecond, Is.EqualTo(row.LengthSeconds).Within(0.02f));
                string Bowl(float seconds)
                {
                    int frame = Mathf.FloorToInt(seconds / row.LengthSeconds * clip.FrameCount + 0.05f);
                    return held.Pieces[held.Keys[frame * ClipPropTrack.SlotsPerFrame].Piece].Id;
                }
                Assert.AreEqual("heldprop.cafe_bowl_full", Bowl(0f));
                Assert.AreEqual("heldprop.cafe_bowl_half", Bowl(row.ContactSeconds + r.MealSeconds * r.HalfEatenAt01 + 0.11f), build.Preset);
                Assert.AreEqual("heldprop.cafe_bowl_used", Bowl(empty), build.Preset);
                Assert.IsTrue(skin.TryGetClipProps("ladleBowl", out ClipPropTrack ladle) && System.Array.Exists(ladle.Pieces, p => p.Id == "heldprop.cafe_bowl_pour"), build.Preset + ": no soup runs from the ladle");
            }
        }

        [Test]
        public void AMeal_GoesFromTheSpoonToTheCoins_WithoutAGap()
        {
            CafeServing.Rules r = Def().Serving;
            var seen = new List<string>();
            for (float t = 0f; t < r.EatSeconds; t += 1f / 30f)
            {
                Assert.IsTrue(CafeMeal.TryClip(r, CafeGuest.Eating, t, out string state, out float at), $"nothing at {t:0.0}");
                Assert.That(at, Is.InRange(0f, 1f));
                if (seen.Count == 0 || seen[seen.Count - 1] != state) seen.Add(state);
            }
            CollectionAssert.AreEqual(new[] { r.SpoonUp.State, r.Eat.State, r.Rest.State, r.Eat.State, r.SpoonDown.State }, seen);
            Assert.IsFalse(CafeMeal.TryClip(r, CafeGuest.Waiting, 3f, out _, out _));
        }

        private sealed class OneSave : ISaveService
        {
            public SaveData Current { get; set; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [Test]
        public void AfterALoad_ThePotTheTillTheLessonAndHisMeal_AreAsTheyWere()
        {
            ISaveService before = GameServices.Save;
            var one = new OneSave();
            GameServices.Save = one;
            try
            {
                CafeService s = Morning(out CafeDef def);
                int full = s.SoupLeft;
                var notes = new CafeNotes(def.Id);
                notes.TakeUp(s, 4);
                notes.Keep(s, 4);
                Assert.IsEmpty(one.Current.Numbers, "nothing has happened yet");
                CafeThing held = CafeThing.None;
                int coins = 0;
                s.Sit(3);
                Does(s, CafeDeed.TakeBowl, ref held, ref coins);
                Does(s, CafeDeed.Fill, ref held, ref coins);
                Does(s, CafeDeed.Serve, ref held, ref coins, 3);
                notes.Reached(2);
                notes.Reached(1);
                s.Step(def.Serving.EatSeconds + 0.1f);
                s.Step(def.Serving.Pay.Seconds + 0.1f);
                Does(s, CafeDeed.TakeCoins, ref held, ref coins, 3);
                Does(s, CafeDeed.PutInTill, ref held, ref coins);
                s.MealTime = true;
                Does(s, CafeDeed.TakeBowl, ref held, ref coins);
                Does(s, CafeDeed.Fill, ref held, ref coins);
                Does(s, CafeDeed.Eat, ref held, ref coins);
                notes.Keep(s, 4);
                notes.Keep(s, 4);

                one.Current = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(one.Current));
                CafeService Loaded(int day) { CafeService t = Morning(out _); new CafeNotes(def.Id).TakeUp(t, day); return t; }
                Assert.AreEqual(full - 2, Loaded(4).SoupLeft);
                Assert.IsTrue(Loaded(4).MealEaten, "one hot meal a day");
                Assert.AreEqual(full, Loaded(5).SoupLeft, "a fresh pot each day");
                Assert.IsFalse(Loaded(5).MealEaten);
                Assert.AreEqual(2, new CafeNotes(def.Id).Lesson);
                string jar = SaveNumberKeys.CafeJar(def.Id);
                Assert.AreEqual(def.Serving.ChowderPrice, SaveNumbers.Get(one.Current, jar, 0d));

                // Another day's coins come on top of these.
                CafeService next = Loaded(5);
                var nextNotes = new CafeNotes(def.Id);
                nextNotes.TakeUp(next, 5);
                next.BringHome(CafeThing.Coins, 6);
                nextNotes.Keep(next, 5);
                Assert.AreEqual(def.Serving.ChowderPrice + 6, SaveNumbers.Get(one.Current, jar, 0d));
            }
            finally { GameServices.Save = before; }
        }

        [Test]
        public void NoCupAppearsByItself_AtACafeChair()
        {
            var sit = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcSeatedActivityDef>("Assets/_Project/Data/NPCs/Activities/BigPotSeatActivity.asset");
            Assert.IsEmpty(sit.DrinkRestState ?? "");
            Assert.IsEmpty(sit.Rotation.SipState ?? "");
            Assert.IsFalse(sit.Rotation.Clips.Any(c => c.StateKey == "drinkSeated" || c.StateKey == "sitDrink"));
        }
    }
}
