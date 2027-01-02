using System.Collections.Generic;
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
    /// <b>The St Peters households, batch 1</b> (<see cref="StPetersFamilies"/>): every placed person has a day on the
    /// clock and an asset that matches it, every day resolves the same way twice from the same seed and time, the
    /// places stand where the scene's rooms and deck are, and the scene step is settled on the committed scene.
    /// </summary>
    public class StPetersFamiliesTests
    {
        const string Routines = "Assets/_Project/Data/Routines/";
        const string Npcs = "Assets/_Project/Data/NPCs/";

        static IEnumerable<string> Placed => StPetersFamilies.Placed.Select(p => p.npcAsset);

        static RoutineDef RoutineOf(string npcAsset) =>
            AssetDatabase.LoadAssetAtPath<RoutineDef>(Routines + npcAsset + "Routine.asset");

        [Test]
        public void EveryHouseholdMemberHasADayInTheRoster_AndItsAssetMatchesIt()
        {
            foreach (string name in Placed)
            {
                RoutineDefsBuilder.Day day = RoutineDefsBuilder.Roster.SingleOrDefault(d => d.NpcAsset == name);
                Assert.That(day.NpcAsset, Is.EqualTo(name), name + " has no day in the roster.");
                RoutineDef def = RoutineOf(name);
                Assert.That(def, Is.Not.Null, name + " has no routine asset.");
                Assert.That(def.Id, Is.EqualTo(day.RoutineId));
                Assert.That(def.Npc, Is.EqualTo(AssetDatabase.LoadAssetAtPath<NpcDef>(Npcs + name + ".asset")));
                Assert.That(def.Entries.Select(e => (e.StartHour, e.StationId)),
                            Is.EqualTo(day.Blocks.Select(e => (e.StartHour, e.StationId))), name + "'s asset is not its roster day.");
                Assert.That(def.WeeklyDays.Select(w => (w.Weekday, string.Join(" ", w.Entries.Select(e => e.StartHour + e.StationId)))),
                            Is.EqualTo(day.Weekly.Select(w => (w.Weekday, string.Join(" ", w.Entries.Select(e => e.StartHour + e.StationId))))),
                            name + "'s asset carries weekday differences the table does not author.");
            }
        }

        [Test]
        public void EveryHouseholdDay_ResolvesTheSameTwice_FromTheSameSeedAndHour()
        {
            foreach (string name in Placed)
            {
                RoutineDef def = RoutineOf(name);
                foreach (RoutineEntry[] entries in new[] { def.Entries }.Concat(def.WeeklyDays.Select(w => w.Entries)))
                {
                    float[] hours = entries.Select(e => e.StartHour).ToArray();
                    for (int i = 1; i < hours.Length; i++)
                        Assert.That(hours[i], Is.GreaterThan(hours[i - 1]), $"{def.Id}: blocks out of order.");
                    foreach (int worldSeed in new[] { 1, 20261219 })
                    {
                        uint seed = RoutineSchedule.RoutineSeed(worldSeed, def.Id);
                        float[] a = hours.Select((_, i) => RoutineSchedule.DepartureHour(hours, i, seed, def.ScheduleJitterMinutes)).ToArray();
                        float[] b = hours.Select((_, i) => RoutineSchedule.DepartureHour(hours, i, RoutineSchedule.RoutineSeed(worldSeed, def.Id), def.ScheduleJitterMinutes)).ToArray();
                        Assert.That(a, Is.EqualTo(b), $"{def.Id}: departures differ for one seed.");
                        for (int q = 0; q < 96; q++)
                        {
                            float hour = q * 0.25f;
                            int first = RoutineSchedule.BlockIndexAt(hour, a), again = RoutineSchedule.BlockIndexAt(hour, b);
                            Assert.That(again, Is.EqualTo(first), $"{def.Id}: {hour:0.00} resolves two ways.");
                            Assert.That(entries[first].StationId, Is.Not.Empty);
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryPlaceTheHouseholdsAreSentIsDeclared()
        {
            var declared = new HashSet<string>(StPetersRoutines.AllStationIds);
            foreach (string name in Placed)
            {
                RoutineDef def = RoutineOf(name);
                foreach (RoutineEntry e in def.Entries.Concat(def.WeeklyDays.SelectMany(w => w.Entries)))
                    Assert.That(declared, Contains.Item(e.StationId), $"{def.Id} names an undeclared station.");
            }
            Assert.That(StPetersFamilies.IndoorRows().Count + StPetersFamilies.OutdoorRows().Count,
                        Is.EqualTo(StPetersFamilies.AllStationIds.Length), "every declared place is built once.");
        }

        [Test]
        public void TheHouseDooryards_AreMeasuredOffTheRoomsTheSceneStands()
        {
            var scene = StPetersLayerRefresh.SceneYaml.Parse(File.ReadAllText(StPetersLayerRefresh.ScenePath));
            foreach (string key in new[] { "creamSaltbox", "harbourGable", "whiteGable" })
            {
                Vector2 code = StPetersFamilies.HouseFootprint(key).DoorWorld;
                Vector2 stood = StPetersLayerRefresh.SceneRoom(scene, key, out _).DoorWorld;
                Assert.That((code - stood).magnitude, Is.LessThan(0.05f), $"{key}: the code's door is not the scene's.");
            }
        }

        [Test]
        public void TheWharfStage_IsOnTheDeck_AndTheGardenPlacesAreInTheGarden()
        {
            Rect deck = StPetersWharf.DeckFootprint();
            for (int i = 0; i < StPetersFamilies.WharfStageAlong.Length; i++)
                Assert.That(deck.Contains(StPetersFamilies.WharfStage(i)), Is.True, $"stage place {i} is off the planks.");
            var commons = AssetDatabase.LoadAssetAtPath<CommonsDef>(StPetersFamilies.WestGardenPath);
            Vector2 min = new Vector2(commons.Outline.Min(p => p.x), commons.Outline.Min(p => p.y));
            Vector2 max = new Vector2(commons.Outline.Max(p => p.x), commons.Outline.Max(p => p.y));
            foreach (Vector2 p in new[] { StPetersFamilies.GardenRowsA, StPetersFamilies.GardenRowsB, StPetersFamilies.WestGardenYard })
                Assert.That(p.x > min.x && p.x < max.x && p.y > min.y && p.y < max.y, Is.True, $"{p} is outside the west garden.");
        }

        [Test]
        public void TheHouseholdsStep_IsSettledOnTheCommittedScene()
        {
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            var scene = StPetersLayerRefresh.SceneYaml.Parse(text);
            Assert.That(StPetersLayerRefresh.PlanFamiliesRoutines(scene).IsEmpty, Is.True, "the households' stations and junctions are not settled");
            Assert.That(StPetersLayerRefresh.PlanFamiliesVillagers(scene, new StPetersLayerRefresh.EditorTavernKeeperAssets()).IsEmpty,
                        Is.True, "the household villagers are not settled");
            Assert.That(StPetersLayerRefresh.RegisterFamilies(scene).IsEmpty, Is.True, "the interactor does not list them all");
            Assert.That(StPetersLayerRefresh.PlanBasilHouseRoutines(text).IsEmpty, Is.True, "Basil's junction step is not settled after them");
        }
    }
}
