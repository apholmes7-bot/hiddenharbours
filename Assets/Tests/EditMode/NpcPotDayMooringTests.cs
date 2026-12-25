using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A pot boat that lies to a swing mooring.</b> The creek's three boats lie at their berths all night and
    /// their days are exactly the days they were before the mooring existed (a fingerprint of every pose, taken
    /// on the code before the change). A Def that lies to a mooring rests there, comes alongside her berth before
    /// she casts off for long enough to take a hand aboard, lands alongside, and goes back to the mooring, all a
    /// pure function of the seed and the clock.
    /// </summary>
    public class NpcPotDayMooringTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const double Day = GameConfig.DefaultSecondsPerDay;
        private static readonly int[] Seeds = { 0, 1, 4242, 987654321 };
        private static readonly int[] Days = { -1, 0, 3, 21, 70 };
        private const double SampleSeconds = 7.0;

        /// <summary>Fingerprints of the creek's days, by Def id, from their berths at the drawn foot of the wall.</summary>
        private static readonly Dictionary<string, ulong> CreekFingerprints = new Dictionary<string, ulong>
        {
            { "potday.nmc_arsenault_leo", 6006532131537142476UL },
            { "potday.nmc_doiron_yvette", 3846440648363248578UL },
            { "potday.nmc_gallant_marie", 9305570660254427904UL },
        };

        private static List<NpcPotDayDef> CreekDefs()
        {
            var defs = new List<NpcPotDayDef>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(NpcPotDayDef)}", new[] { DataRoot }))
            {
                var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def != null && def.RegionSceneName == "NineMileCreek") defs.Add(def);
            }
            defs.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return defs;
        }

        /// <summary>Every pose of every sampled day, quantised to the millimetre and the hundredth of a degree.</summary>
        private static ulong Fingerprint(NpcPotDayDef def)
        {
            ulong h = 14695981039346656037UL;
            void Fold(long v) { unchecked { h = (h ^ (ulong)v) * 1099511628211UL; } }
            foreach (int seed in Seeds)
            foreach (int day in Days)
            {
                NpcPotDay d = NpcPotDay.Build(def, seed, day, Day);
                Fold((long)System.Math.Round(d.DepartSeconds * 1000.0));
                Fold((long)System.Math.Round(d.ReturnSeconds * 1000.0));
                for (double t = d.DayStartSeconds; t < d.DayStartSeconds + Day; t += SampleSeconds)
                {
                    NpcPotBoatPose p = d.PoseAt(t);
                    Fold(Mathf.RoundToInt(p.Position.x * 1000f));
                    Fold(Mathf.RoundToInt(p.Position.y * 1000f));
                    Fold(Mathf.RoundToInt(p.HeadingDegrees * 100f));
                    Fold((long)p.Stage);
                    Fold(p.PotIndex);
                }
            }
            return h;
        }

        [Test]
        public void TheCreekBoats_KeepExactlyTheDaysTheyHad()
        {
            List<NpcPotDayDef> defs = CreekDefs();
            Assert.That(defs.Count, Is.EqualTo(3), "the creek works three pot boats");
            var report = new System.Text.StringBuilder();
            foreach (NpcPotDayDef def in defs) report.Append($"{{ \"{def.Id}\", {Fingerprint(def)}UL }},\n");
            if (CreekFingerprints.Count == 0) Assert.Inconclusive("FINGERPRINTS\n" + report);
            foreach (NpcPotDayDef def in defs)
            {
                Assert.IsTrue(CreekFingerprints.TryGetValue(def.Id, out ulong was), def.Id);
                Assert.That(Fingerprint(def), Is.EqualTo(was), $"{def.Id}: her day changed\n{report}");
            }
        }
    }
}
