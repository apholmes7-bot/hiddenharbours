using System.Collections.Generic;
using System.Text;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// A boat the player leaves stays where she lies, and the villagers' boats at St Peters keep to paths of their own
    /// that do not give way to her. So none of those paths may cross the places where a boat is usually left: the pier
    /// head, the slip, the ferry's landing and the beaches beside them. The island boat's own berth is hers.
    /// </summary>
    public class VillagersBoatsAndLeftBoatsTests
    {
        const string Day = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";
        const string Fleet = "Assets/_Project/Data/Boats/StPetersAmbientFleet.asset";
        const string Config = "Assets/_Project/Data/Config/GameConfig.asset";
        const string HerHull = "Assets/_Project/Data/Boats/LobsterInshoreHardtopNorthumberland.asset";
        const string HisHull = "Assets/_Project/Data/Boats/Punt.asset";
        const float RoomMetres = 0.5f;
        const int Days = 28;

        static readonly (string Name, Vector2 At, float Heading)[] Places =
        {
            ("the dory's place at the pier head", new Vector2(237.5f, 7.502202f), 270f),
            ("the sailing dinghy's place beside the slip", new Vector2(202.25f, -5.8f), 180f),
            ("the ferry's landing", new Vector2(202f, -18.9f), 0f),
        };

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        static List<(string Name, HullFootprint Lies)> WhereBoatsAreLeft(TidalTerrain ground)
        {
            var his = Load<BoatHullDef>(HisHull);
            HullFootprint At(Vector2 at, float heading) =>
                HullFootprint.FromHeading(at, heading, his.LengthMeters, HullPresence.HalfBeamOf(his));
            var places = new List<(string, HullFootprint)>();
            foreach ((string name, Vector2 at, float heading) in Places) places.Add((name, At(at, heading)));
            foreach (string guid in AssetDatabase.FindAssets("t:PlayerBerth"))
            {
                var berth = AssetDatabase.LoadAssetAtPath<PlayerBerth>(AssetDatabase.GUIDToAssetPath(guid));
                if (berth.RegionId == "region.st_peters") places.Add((berth.name, At(berth.Centre(his), berth.Heading)));
            }
            // The ground beside the slip that dries and floods again, north and south of the wharf.
            int beach = 0;
            for (float x = 150f; x <= 260f; x += 4f)
                for (float y = -70f; y <= 70f; y += 4f)
                {
                    float high = ground.ElevationAt(new Vector2(x, y));
                    if (high < -1.5f || high > 1.5f) continue;
                    places.Add(($"the beach at {x}, {y}", At(new Vector2(x, y), 0f)));
                    beach++;
                }
            Assert.Greater(beach, 20, "there are beaches beside the slip");
            return places;
        }

        [Test]
        public void NoVillagersPath_CrossesAPlaceWhereABoatIsLeft()
        {
            var go = new GameObject("Ground");
            try
            {
                var ground = go.AddComponent<TidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(ground);
                float day = Load<GameConfig>(Config).SecondsPerDay;
                var nearest = new Dictionary<string, (float Gap, string When)>();
                List<(string Name, HullFootprint Lies)> places = WhereBoatsAreLeft(ground);

                void Pass(HullFootprint boat, string who)
                {
                    foreach ((string name, HullFootprint lies) in places)
                    {
                        if (Vector2.Distance(boat.Center, lies.Center) > 25f) continue;
                        float gap = boat.SignedGapTo(lies);
                        if (!nearest.TryGetValue(name, out var before) || gap < before.Gap) nearest[name] = (gap, who);
                    }
                }

                var potDay = Load<NpcPotDayDef>(Day);
                var hers = Load<BoatHullDef>(HerHull);
                for (int d = 0; d < Days; d++)
                {
                    NpcPotDay today = NpcPotDay.Build(potDay, 12345, d, day);
                    for (double t = d * (double)day; t < (d + 1) * (double)day; t += 0.5)
                    {
                        NpcPotBoatPose pose = today.PoseAt(t);
                        Pass(HullFootprint.FromHeading(pose.Position, pose.HeadingDegrees, hers.LengthMeters, HullPresence.HalfBeamOf(hers)),
                             $"{potDay.Id}, day {d}, {(t / day - d) * 24.0:0.0} h, at {pose.Position}");
                    }
                }

                var fleet = Load<AmbientFleetDef>(Fleet);
                var water = AmbientFleetWater.For(fleet, ground.ElevationAt, StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude);
                for (int d = 0; d < Days; d++)
                    foreach (Vector2[] spots in AmbientFleetPlan.PlanFleetDay(fleet, water, 12345, d, fleet.BoatCount, day, new float[fleet.BoatCount]))
                        for (int k = 0; spots != null && k + 1 < spots.Length; k++)
                        {
                            Vector2 leg = spots[k + 1] - spots[k];
                            for (float m = 0f; m <= leg.magnitude; m += 1f)
                                Pass(HullFootprint.FromBowDirection(spots[k] + leg.normalized * m, leg.normalized, 5.2f, 1f),
                                     $"{fleet.Id}, day {d}");
                        }

                var crossed = new StringBuilder();
                var all = new StringBuilder("Nearest a villager's boat comes:\n");
                foreach (var n in nearest)
                {
                    if (!n.Key.StartsWith("the beach") || n.Value.Gap < 3f)
                        all.AppendLine($"  {n.Key}: {n.Value.Gap:0.0} m ({n.Value.When})");
                    if (n.Value.Gap < RoomMetres) crossed.AppendLine($"{n.Key}: {n.Value.Gap:0.0} m, {n.Value.When}");
                }
                TestContext.WriteLine(all.ToString());
                Assert.IsEmpty(crossed.ToString(), all.ToString());
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
