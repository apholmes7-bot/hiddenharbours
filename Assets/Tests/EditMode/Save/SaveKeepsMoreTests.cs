using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The rod skill through a save file, and the keys the save files things under: one per machine the player may
    /// take, none for a machine that runs by the clock, and one met note per person with something to say.
    /// </summary>
    public sealed class SaveKeepsMoreTests
    {
        const string Scenes = "Assets/_Project/Scenes/";
        const string SkillPath = "Assets/_Project/Data/Resources/RodSkill/RodSkill.asset";
        string _path;

        [SetUp] public void SetUp() => _path = Path.Combine(Path.GetTempPath(), "hh-keeps-more-" + System.Guid.NewGuid().ToString("N") + ".json");
        [TearDown] public void TearDown()
        {
            foreach (string f in new[] { _path, _path + ".tmp", _path + ".bak" }) if (File.Exists(f)) File.Delete(f);
        }

        [Test]
        public void RodSkill_IsKeptByTheSave_AndEachGameHasItsOwn()
        {
            var def = AssetDatabase.LoadAssetAtPath<RodSkillDef>(SkillPath);
            SaveData game = SaveMigration.NewGame();
            var book = new RodSkillBook(() => game, () => def);
            Assert.AreEqual(0, book.For(RodSkillBook.LocalPlayerKey).Experience, "a new game starts at zero");
            for (int i = 0; i < 20; i++) book.For(RodSkillBook.LocalPlayerKey).RecordLanded(1f);
            book.For("player.peer_2").RecordLanded(1f);
            int xp = book.For(RodSkillBook.LocalPlayerKey).Experience, level = book.For(RodSkillBook.LocalPlayerKey).Level;
            int peer = book.For("player.peer_2").Experience;
            Assert.Greater(level, 0);

            SaveStore.Write(game, _path);
            game = SaveMigration.NewGame();
            Assert.AreEqual(0, book.For(RodSkillBook.LocalPlayerKey).Experience, "another game has its own");
            game = SaveStore.Read(_path);
            Assert.AreEqual(xp, book.For(RodSkillBook.LocalPlayerKey).Experience);
            Assert.AreEqual(level, book.For(RodSkillBook.LocalPlayerKey).Level);
            Assert.AreEqual(peer, book.For("player.peer_2").Experience, "each player his own");
            book.For(RodSkillBook.LocalPlayerKey).RecordLanded(1f);
            Assert.Greater(PlayerSkillRows.Experience(game, RodSkillBook.LocalPlayerKey, def.Id), xp, "and goes on from there");
        }

        [Test]
        public void EveryMachineThePlayerMayTake_HasAKeyOfItsOwn_AndATripHasNone()
        {
            var keys = new Dictionary<string, string>();
            foreach (var region in new[] { ("StPeters", "region.st_peters", 3), ("NineMileCreek", "region.nine_mile_creek", 12),
                                           ("FinnigansLanding", "region.finnigans_landing", 1) })
            {
                SceneYaml scene = SceneYaml.Parse(File.ReadAllText(Scenes + region.Item1 + ".unity"));
                int kept = 0;
                foreach (var go in scene.Docs.Where(d => d.ClassId == 1))
                {
                    var parts = scene.ComponentsOf(go).ToArray();
                    var parked = parts.FirstOrDefault(d => d.IsScript("HiddenHarbours.Vehicles.ParkedVehicle"));
                    if (parked == null || parked.Field("_drivable") != "1") continue;
                    string name = go.Field("m_Name"), id = parked.Field("_instanceId");
                    if (parts.Any(d => d.IsScript("HiddenHarbours.Vehicles.ScheduledTrip")))
                    {
                        Assert.IsTrue(string.IsNullOrEmpty(id), name + " goes by the clock and is not saved");
                        continue;
                    }
                    Assert.That(id, Does.Match("^vehicle\\.[a-z0-9_]+$"), region.Item1 + " " + name);
                    Assert.AreEqual(region.Item2, parked.Field("_region"), name);
                    Assert.IsFalse(keys.ContainsKey(id), id + " is " + (keys.TryGetValue(id, out string other) ? other : "") + "'s too");
                    keys[id] = name;
                    kept++;
                }
                Assert.AreEqual(region.Item3, kept, region.Item1);
            }
        }

        [Test]
        public void TheBuildersGiveTheSameKeysAsTheScenes()
        {
            var made = new List<GameObject>();
            try
            {
                var parent = new GameObject("row");
                made.Add(parent);
                StPetersMachines.Place(parent.transform);
                foreach (Transform t in parent.transform) Same("StPeters", t.gameObject);
                Assert.AreEqual(3, parent.transform.childCount);
                foreach (var go in new[] { NineMileCreekTruckPark.Place(), NineMileCreekTruckPark.PlaceModern3500(), NineMileCreekOtterLanding.Place() })
                {
                    made.Add(go);
                    Same("NineMileCreek", go);
                }
            }
            finally { foreach (var go in made) if (go != null) Object.DestroyImmediate(go); }
        }

        static void Same(string sceneName, GameObject built)
        {
            SceneYaml scene = SceneYaml.Parse(File.ReadAllText(Scenes + sceneName + ".unity"));
            var parked = scene.ComponentsOf(scene.Docs.Single(d => d.ClassId == 1 && d.Field("m_Name") == built.name))
                              .Single(d => d.IsScript("HiddenHarbours.Vehicles.ParkedVehicle"));
            var fresh = new SerializedObject(built.GetComponent<HiddenHarbours.Vehicles.ParkedVehicle>());
            Assert.IsNotEmpty(fresh.FindProperty("_instanceId").stringValue, built.name);
            Assert.AreEqual(parked.Field("_instanceId"), fresh.FindProperty("_instanceId").stringValue, built.name);
            Assert.AreEqual(parked.Field("_region"), fresh.FindProperty("_region").stringValue, built.name);
        }

        /// <summary>Nobody with something to say is forgotten, and nobody shares another's note.</summary>
        [Test]
        public void EverybodyToTalkTo_HasAMetNoteOfTheirOwn()
        {
            var notes = new Dictionary<string, string>();
            foreach (string guid in AssetDatabase.FindAssets("t:NpcDef", new[] { "Assets/_Project/Data" }))
            {
                var npc = AssetDatabase.LoadAssetAtPath<NpcDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (npc == null || npc.Kind != InteractKind.Talk || !npc.HasDialogue || npc.PasserBy) continue;
                Assert.IsNotEmpty(npc.CompletionFlag ?? "", npc.Id + " is met anew every load");
                Assert.IsFalse(notes.ContainsKey(npc.CompletionFlag), npc.CompletionFlag + " is shared by " + npc.Id);
                notes[npc.CompletionFlag] = npc.Id;
            }
            Assert.Greater(notes.Count, 20);
        }
    }
}
