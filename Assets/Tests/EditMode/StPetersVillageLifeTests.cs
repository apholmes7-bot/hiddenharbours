using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The village's evening, as promo clip 2 asked for it</b>: the named step that put the scene there is settled
    /// on the committed scene (a second apply changes no byte), the walk to the tavern comes in clear of its yard
    /// pieces and never runs on past the door, and the tavern's evening blocks are appointments, sat down at.
    /// </summary>
    public class StPetersVillageLifeTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string ActivitiesFolder = "Assets/_Project/Data/NPCs/Activities";

        [Test]
        public void TheVillageLifeStep_IsSettledOnTheCommittedScene_AndASecondApplyIsByteIdentical()
        {
            string text = File.ReadAllText(ScenePath);
            Assert.That(StPetersLayerRefresh.VillageLifeIsSettled(text), Is.True,
                        "the committed scene is not the one the village-life step plans; run its dry run to see which part");
            Assert.That(StPetersLayerRefresh.PlanVillageLife(text, null, writePatches: false), Is.EqualTo(text));
        }

        /// <summary>The walk in from the green comes along the road's sea side and up to the door: every point of it at least two
        /// walker foot radii off each yard piece's foot in front of the house (two kegs, the crate, the bench).</summary>
        [Test]
        public void TheWalkToTheTavernDoor_PassesClearOfItsYardPieces()
        {
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            int tavern = t.IndexOf(StPetersRoutines.LaneTavern);
            int green = t.IndexOf(StPetersRoutines.LaneGreen);
            var path = new[] { t.Positions[tavern] }
                .Concat(Enumerable.Range(t.ViaStart[tavern], t.ViaCount[tavern]).Select(k => t.Via[k]))
                .Concat(new[] { t.Positions[green] }).ToArray();
            Assert.That(t.Parents[tavern], Is.EqualTo(green));

            Vector2 site = StPetersTavern.Site;
            var pieces = new[]
            {
                site + StPetersTavern.YardKegOffset, site + StPetersTavern.YardKeg2Offset,
                site + StPetersTavern.YardCrateOffset, site + StPetersTavern.BenchOffset,
            };
            foreach (Vector2 piece in pieces)
                for (int k = 1; k < path.Length; k++)
                    Assert.That(Segment(piece, path[k - 1], path[k]), Is.GreaterThanOrEqualTo(2f * StPetersTavernKit.WalkerFootRadiusMetres),
                                $"the walk in from {path[k - 1]} to {path[k]} passes through the yard piece at {piece}");
        }

        /// <summary>The flats (and the beach off them) hang off the tavern's door yard, so a walker off the flats for
        /// the tavern stops at its door rather than walking on to the green and back.</summary>
        [Test]
        public void FromTheFlats_TheTavernIsOnTheWayInNotPastIt()
        {
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            Assert.That(t.Parents[t.IndexOf(StPetersRoutines.LaneFlatsHead)], Is.EqualTo(t.IndexOf(StPetersRoutines.LaneTavern)));
            var path = new int[t.Count * 2 + 2];
            int n = RoutineLaneTree.WriteNodePath(t.Parents, t.IndexOf(StPetersRoutines.LaneFlatsHead),
                                                  t.IndexOf(StPetersRoutines.LaneTavern), path);
            Assert.That(path.Take(n).ToArray(), Has.No.Member(t.IndexOf(StPetersRoutines.LaneGreen)),
                        "from the flats to the tavern by way of the green is the overshoot");
        }

        static NpcSeatedActivityDef[] Seats() => new[] { "BarStoolSeatActivity", "BoothSeatActivity", "RoundTableSeatActivity" }
            .Select(n => AssetDatabase.LoadAssetAtPath<NpcSeatedActivityDef>($"{ActivitiesFolder}/{n}.asset")).ToArray();

        /// <summary>Every tavern block of an evening is an appointment (arrive-by), and the seats name a seated
        /// activity, so the villagers sit as soon as their skins carry the seated clip it names.</summary>
        [Test]
        public void TheTavernsEveningBlocks_AreArriveBy_AndNameASeat()
        {
            foreach (NpcSeatedActivityDef s in Seats())
            {
                Assert.That(s, Is.Not.Null);
                Assert.That(s.Id, Does.StartWith(NpcActivityDef.IdPrefix));
                Assert.That(s.PoseState, Is.Not.Empty);
                Assert.That(s.PoseState, Does.Not.StartWith("drive_helm_"),
                            "a borrowed helm pose reads as somebody gripping a wheel, not sat at a table");
            }

            int evening = 0, sat = 0;
            foreach (RoutineDef r in StPetersRoutines.LoadRoutines())
                foreach (RoutineEntry e in r.Entries)
                {
                    if (System.Array.IndexOf(StPetersRoutines.TavernStationIds, e.StationId) < 0) continue;
                    // The keeper's work (behind the bar, and his turns at the hearth) is not an appointment.
                    if (System.Array.IndexOf(StPetersRoutines.TavernKeeperWorkStationIds, e.StationId) >= 0 || e.StartHour < 17f) continue;
                    evening++;
                    Assert.That(e.ArriveByStartHour, Is.True, $"{r.Id} at {e.StartHour} is not an appointment");
                    if (e.Doing is NpcSeatedActivityDef) sat++;
                }
            Assert.That(evening, Is.GreaterThanOrEqualTo(5));
            // The door table's two sit (the booth's two, before the stage took its wall); the bar's drinkers stand at
            // the counter (its places are standing places).
            Assert.That(sat, Is.GreaterThanOrEqualTo(2), "the door table's drinkers have their seat named");
        }

        /// <summary>The seated pose is shown only on a skin that draws the seat's own clip: a skin without it (every
        /// skin, until the seated clips are drawn) keeps the villager standing, and one that has it sits.</summary>
        [Test]
        public void ASeatIsSatOnOnlyByASkinThatDrawsItsClip()
        {
            foreach (NpcSeatedActivityDef s in Seats())
            {
                Assert.That(s.DrawsOn(null), Is.False);
                foreach (string guid in AssetDatabase.FindAssets("t:CharacterSkinDef"))
                {
                    var skin = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(AssetDatabase.GUIDToAssetPath(guid));
                    if (skin == null) continue;
                    bool has = skin.MeshStates != null && System.Array.IndexOf(skin.MeshStates, s.PoseState) >= 0 &&
                               skin.TryGetClip(s.PoseState, out _);
                    Assert.That(s.DrawsOn(skin), Is.EqualTo(has), $"{s.Id} on {skin.name}");
                }

                // A seat naming a clip a skin has is sat on: the path the drawn clips drop into.
                var borrowed = Object.Instantiate(s);
                try
                {
                    var marguerite = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.CharacterSkinDef>(
                        "Assets/_Project/Data/Characters/Skin/marguerite_leblanc.asset");
                    Assert.That(marguerite, Is.Not.Null);
                    borrowed.PoseState = "idle";
                    Assert.That(borrowed.DrawsOn(marguerite), Is.True);
                }
                finally { Object.DestroyImmediate(borrowed); }
            }
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
