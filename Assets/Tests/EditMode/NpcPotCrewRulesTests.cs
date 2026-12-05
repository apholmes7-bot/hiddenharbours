using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The rules of riding a skipper's pot boat as her hand (<see cref="NpcPotCrewRules"/>), the data every
    /// shipped pot day needs for it, and the guard that the rider never moves a hull (rule 5: her day is the
    /// clock's whether he is aboard or not).
    /// </summary>
    public class NpcPotCrewRulesTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string RideSource = "Assets/_Project/Code/App/NpcPotCrewRide.cs";
        private const string HandRole = "role.deckhand";

        [Test]
        public void OnAndOff_OnlyAtHerBerth()
        {
            foreach (NpcPotBoatStage stage in Enum.GetValues(typeof(NpcPotBoatStage)))
            {
                bool berth = stage == NpcPotBoatStage.AtBerth;
                Assert.That(NpcPotCrewRules.MayBoard(stage), Is.EqualTo(berth), $"board at {stage}");
                Assert.That(NpcPotCrewRules.MayStepAshore(stage), Is.EqualTo(berth), $"step ashore at {stage}");
            }
        }

        [Test]
        public void SignedOn_NeedsAPlayerOnHerRoster()
        {
            Assert.That(NpcPotCrewRules.IsSignedOn(null, null), Is.False);
            Assert.That(NpcPotCrewRules.IsSignedOn(Array.Empty<CrewMember>(), null), Is.False);

            var skipperOnly = new List<CrewMember> { CrewMember.Hand("npc.skipper", "role.skipper") };
            Assert.That(NpcPotCrewRules.IsSignedOn(skipperOnly, null), Is.False, "an NPC hand is not the player");

            var withPlayer = new List<CrewMember>
            {
                CrewMember.Hand("npc.skipper", "role.skipper"),
                CrewMember.Player("p.one", HandRole),
            };
            Assert.That(NpcPotCrewRules.IsSignedOn(withPlayer, null), Is.True, "blank acting id: any player counts");
            Assert.That(NpcPotCrewRules.IsSignedOn(withPlayer, ""), Is.True);
            Assert.That(NpcPotCrewRules.IsSignedOn(withPlayer, "p.one"), Is.True);
            Assert.That(NpcPotCrewRules.IsSignedOn(withPlayer, "p.two"), Is.False, "co-op: another player is not him");
        }

        [Test]
        public void Landing_IsTheTopOfHerLadder_ElseWhereHeBoardedFrom()
        {
            var route = new[] { new Vector2(3f, 4f), new Vector2(9f, 9f) };
            Assert.That(NpcPotCrewRules.TryLanding(route, true, new Vector2(1f, 1f), out Vector2 a), Is.True);
            Assert.That(a, Is.EqualTo(route[0]));

            Assert.That(NpcPotCrewRules.TryLanding(Array.Empty<Vector2>(), true, new Vector2(1f, 2f), out Vector2 b), Is.True);
            Assert.That(b, Is.EqualTo(new Vector2(1f, 2f)));

            Assert.That(NpcPotCrewRules.TryLanding(null, false, Vector2.zero, out _), Is.False,
                        "no ladder and no boarding spot: no way ashore that would not put him in the water");
        }

        [Test]
        public void Step_TakesAtLeastTheAuthoredTime_AndLongerForALongStep()
        {
            float near = NpcPotCrewRules.StepSeconds(0.1f, 2.5f, 0.35f, 0.55f);
            float far = NpcPotCrewRules.StepSeconds(12f, 2.5f, 0.35f, 0.55f);
            Assert.That(near, Is.GreaterThanOrEqualTo(0.55f));
            Assert.That(far, Is.GreaterThan(near));
            Assert.That(NpcPotCrewRules.StepSeconds(0f, 0f, 0f, 0f),
                        Is.GreaterThanOrEqualTo(NpcPotCrewRules.MinimumStepSeconds), "a zero step still ends");
        }

        [Test]
        public void Hop_LeavesAndLandsWithNoJump_AndPeaksAtItsHeight()
        {
            var from = new Vector3(0f, 0f, 2f);
            var to = new Vector3(4f, 2f, 2f);
            Assert.That(Vector3.Distance(NpcPotCrewRules.HopAt(from, to, 0f, 0.4f), from), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(NpcPotCrewRules.HopAt(from, to, 1f, 0.4f), to), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(NpcPotCrewRules.HopAt(from, to, 7f, 0.4f), to), Is.LessThan(1e-5f), "clamped past the end");
            Vector3 mid = NpcPotCrewRules.HopAt(from, to, 0.5f, 0.4f);
            Assert.That(mid.y, Is.EqualTo(1f + 0.4f).Within(1e-4f), "half way along, lifted by the full hop");
        }

        [Test]
        public void BoardReach_IsHalfHerLengthPlusTheBoardingReach()
        {
            Assert.That(NpcPotCrewRules.BoardReach(10f, 3.5f), Is.EqualTo(8.5f).Within(1e-5f));
            Assert.That(NpcPotCrewRules.BoardReach(-1f, -1f), Is.EqualTo(0f));
        }

        /// <summary>Every shipped pot day gives a hand a way ashore (the top of her ladder) and sane crew tunables,
        /// so a Def added for another region (St Peters) is covered the day it lands.</summary>
        [Test]
        public void EveryShippedPotDay_GivesAHandAWayAshore()
        {
            int seen = 0;
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(NpcPotDayDef)}", new[] { DataRoot }))
            {
                var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null) continue;
                seen++;
                Assert.That(def.LandingRoute, Is.Not.Null.And.Not.Empty, $"{def.Id}: no landing route, so no ladder top for a hand");
                Assert.That(def.CrewStepSeconds, Is.GreaterThan(0f), def.Id);
                Assert.That(def.CrewStepHopMeters, Is.GreaterThanOrEqualTo(0f), def.Id);
                Assert.That(def.CrewDeckWalkMetersPerSecond, Is.GreaterThan(0f), def.Id);
            }
            Assert.That(seen, Is.GreaterThan(0), "no NpcPotDayDef found under Data/");
        }

        /// <summary>The rider seats the player and never the boat: no write to a hull's position, rotation or way,
        /// so her path is a function of (worldSeed, clock) with him aboard exactly as without him.</summary>
        [Test]
        public void TheRider_NeverMovesAHull()
        {
            string code = Regex.Replace(File.ReadAllText(RideSource), @"/\*[\s\S]*?\*/|//[^\r\n]*", "");
            Assert.That(code, Does.Not.Match(@"_hullRoot\s*\.\s*(position|rotation|localPosition|localRotation)\s*="));
            Assert.That(code, Does.Not.Match(@"_hull\s*\.\s*transform\s*\.\s*(position|rotation)\s*="));
            Assert.That(code, Does.Not.Contain("SetWay("));
            Assert.That(code, Does.Not.Contain("Unbind("));
        }

        /// <summary>The pose he rides is the day's pure function: the same seed and day give the same track.</summary>
        [Test]
        public void HerTrack_IsTheSameForTheSameSeedAndDay()
        {
            string guid = AssetDatabase.FindAssets($"t:{nameof(NpcPotDayDef)}", new[] { DataRoot })[0];
            var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
            double day = GameConfig.DefaultSecondsPerDay;
            NpcPotDay a = NpcPotDay.Build(def, 4242, 2, day);
            NpcPotDay b = NpcPotDay.Build(def, 4242, 2, day);
            for (double t = a.DepartSeconds; t < a.ReturnSeconds; t += (a.ReturnSeconds - a.DepartSeconds) / 97.0)
            {
                NpcPotBoatPose pa = a.PoseAt(t), pb = b.PoseAt(t);
                Assert.That(pb.Position, Is.EqualTo(pa.Position));
                Assert.That(pb.HeadingDegrees, Is.EqualTo(pa.HeadingDegrees));
                Assert.That(pb.Stage, Is.EqualTo(pa.Stage));
            }
        }
    }
}
