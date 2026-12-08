using System;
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

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The villager-outfits layer refresh: what it changes on a placed villager, that it touches nothing
    /// else, that a second plan is empty, and that the real scenes plan cleanly.</summary>
    public class VillagerOutfitsRefreshTests
    {
        const string OldVisual = "{fileID: 11400000, guid: 0000000000000000000000000000aaaa, type: 2}";
        static readonly ObjRef AngusVisual = new ObjRef(11400000, "000000000000000000000000000a1111", 2);
        static readonly ObjRef RoseVisual = new ObjRef(11400000, "000000000000000000000000000b2222", 2);
        static readonly ObjRef AngusBuild = new ObjRef(11400000, "000000000000000000000000000a3333", 2);
        const string AngusNpc = "0000000000000000000000000000a001", RoseNpc = "0000000000000000000000000000b001",
                     HectorNpc = "0000000000000000000000000000c001";

        static string Cls<T>() => typeof(T).Assembly.GetName().Name + "::" + typeof(T).FullName;

        static string Villager(long go, string name, string npcGuid, bool painted)
        {
            long tr = go + 1, sr = go + 2, iso = go + 3, talk = go + 4, paint = go + 5;
            return $"--- !u!1 &{go}\nGameObject:\n  m_Component:\n  - component: {{fileID: {tr}}}\n  - component: {{fileID: {sr}}}\n" +
                   $"  - component: {{fileID: {iso}}}\n  - component: {{fileID: {talk}}}\n" +
                   (painted ? $"  - component: {{fileID: {paint}}}\n" : "") +
                   $"  m_Layer: 0\n  m_Name: {name}\n" +
                   $"--- !u!4 &{tr}\nTransform:\n  m_GameObject: {{fileID: {go}}}\n  m_Children: []\n  m_Father: {{fileID: 11}}\n" +
                   $"--- !u!212 &{sr}\nSpriteRenderer:\n  m_GameObject: {{fileID: {go}}}\n" +
                   "  m_Sprite: {fileID: 1, guid: 0000000000000000000000000000ffff, type: 3}\n  m_Size: {x: 2, y: 2.875}\n" +
                   $"--- !u!114 &{iso}\nMonoBehaviour:\n  m_GameObject: {{fileID: {go}}}\n  m_EditorClassIdentifier: {Cls<IsoCharacterSprite>()}\n" +
                   $"  _visual: {OldVisual}\n  _initialHeadingDegrees: 180\n" +
                   $"--- !u!114 &{talk}\nMonoBehaviour:\n  m_GameObject: {{fileID: {go}}}\n" +
                   $"  m_EditorClassIdentifier: {Cls<HiddenHarbours.World.Interactable>()}\n" +
                   $"  _npc: {{fileID: 11400000, guid: {npcGuid}, type: 2}}\n" +
                   (painted
                       ? $"--- !u!114 &{paint}\nMonoBehaviour:\n  m_GameObject: {{fileID: {go}}}\n" +
                         $"  m_EditorClassIdentifier: {Cls<HiddenHarbours.Art.CastFigureColours>()}\n  _build: {{fileID: 0}}\n  _basePreset: cutter\n"
                       : "");
        }

        static string Scene() =>
            "%YAML 1.1\n" +
            "--- !u!1 &10\nGameObject:\n  m_Component:\n  - component: {fileID: 11}\n  m_Name: Islanders\n" +
            "--- !u!4 &11\nTransform:\n  m_GameObject: {fileID: 10}\n  m_Children:\n  - {fileID: 21}\n  - {fileID: 31}\n  - {fileID: 41}\n" +
            "  m_Father: {fileID: 0}\n" +
            Villager(20, "AngusGillis", AngusNpc, false) + Villager(30, "RoseMacIsaac", RoseNpc, true) +
            Villager(40, "HectorBernard", HectorNpc, false);

        sealed class Fake : IVillagerOutfitAssets
        {
            public bool KeepsTheCell;
            public bool Draws(ObjRef visual, ObjRef sprite) => KeepsTheCell;
            public IReadOnlyList<VillagerDress> Villagers() => new[]
            {
                new VillagerDress { Name = "AngusGillis", NpcGuid = AngusNpc, Visual = AngusVisual, Build = AngusBuild, RepaintOver = "fisher" },
                new VillagerDress { Name = "RoseMacIsaac", NpcGuid = RoseNpc, Visual = RoseVisual, Build = default, RepaintOver = null },
            };
            public SpriteRef Seed(ObjRef visual, float headingDegrees) =>
                new SpriteRef(new ObjRef(21300000, visual.Guid, 3), new Vector2(2.5f, 3.25f));
            public ScriptRef ScriptFor(Type type) =>
                new ScriptRef(new ObjRef(11500000, "0000000000000000000000000000cafe", 3), type.Assembly.GetName().Name + "::" + type.FullName);
        }

        [Test]
        public void ADressedVillager_WearsItsOutfit_PaintsWhereItsBuildSays_AndNothingElseMoves()
        {
            string before = Scene();
            SceneYaml scene = SceneYaml.Parse(before);
            List<LayerPatch> patches = PlanVillagerOutfits(scene, "test", new Fake());
            Assert.AreEqual(1, patches.Count, "one patch per root that holds a villager to dress");
            string after = patches[0].ApplyTo(before);
            SceneYaml done = SceneYaml.Parse(after);

            Assert.AreEqual(AngusVisual.Yaml, done.Require(23, "Angus iso").Field("_visual"));
            Assert.AreEqual(RoseVisual.Yaml, done.Require(33, "Rose iso").Field("_visual"));
            Assert.AreEqual("{fileID: 21300000, guid: " + AngusVisual.Guid + ", type: 3}", done.Require(22, "Angus sr").Field("m_Sprite"));
            Assert.AreEqual("{x: 2.5, y: 3.25}", done.Require(22, "Angus sr").Field("m_Size"));

            Doc angus = done.Require(20, "Angus");
            Doc paint = done.ComponentsOf(angus).Single(d => d.IsScript(typeof(HiddenHarbours.Art.CastFigureColours).FullName));
            Assert.AreEqual(AngusBuild.Yaml, paint.Field("_build"));
            Assert.AreEqual("fisher", paint.Field("_basePreset"));
            Assert.AreEqual("{fileID: 20}", paint.Field("m_GameObject"));

            Assert.IsFalse(done.Contains(35), "Rose's build paints nothing over her outfit, so she loses the component");
            Assert.IsFalse(done.Require(30, "Rose").FieldRefs("m_Component").Contains(35));

            foreach (long id in new long[] { 10, 11, 21, 24, 31, 34, 40, 41, 42, 43, 44 })
                Assert.AreEqual(scene.Require(id, "before").Text, done.Require(id, "after").Text, $"&{id} is not the step's to change");
        }

        [Test]
        public void ASecondPlan_IsEmpty_AndApplyingTwiceChangesNothing()
        {
            string before = Scene();
            List<LayerPatch> first = PlanVillagerOutfits(SceneYaml.Parse(before), "test", new Fake());
            string after = first[0].ApplyTo(before);
            Assert.AreEqual(after, first[0].ApplyTo(after));
            List<LayerPatch> second = PlanVillagerOutfits(SceneYaml.Parse(after), "test", new Fake());
            Assert.IsTrue(second.All(p => p.IsEmpty), string.Join("\n", second.Select(p => p.Summary())));
        }

        [Test]
        public void ACellTheOutfitAlreadyDraws_IsKept()
        {
            string before = Scene();
            List<LayerPatch> patches = PlanVillagerOutfits(SceneYaml.Parse(before), "test", new Fake { KeepsTheCell = true });
            SceneYaml done = SceneYaml.Parse(patches[0].ApplyTo(before));
            Assert.AreEqual(AngusVisual.Yaml, done.Require(23, "Angus iso").Field("_visual"));
            Assert.AreEqual(SceneYaml.Parse(before).Require(22, "sr").Text, done.Require(22, "sr").Text,
                            "an outfit draws its base's sheets: the cell the villager holds stays");
        }

        [Test]
        public void AKeeperIsLeftToTheKeepersStep()
        {
            string before = Scene().Replace("m_Name: Islanders", "m_Name: " + KeepersRootName);
            Assert.IsEmpty(PlanVillagerOutfits(SceneYaml.Parse(before), "test", new Fake()));
        }

        [Test]
        public void AVillagerWithNoIsoBody_IsRefused()
        {
            string broken = Scene().Replace($"  - component: {{fileID: 23}}\n", "");
            Assert.Throws<Refusal>(() => PlanVillagerOutfits(SceneYaml.Parse(broken), "test", new Fake()));
        }

        /// <summary>The real scenes: the step (with the keepers step on St Peters) plans without a refusal, the planned
        /// scene plans empty, and the keepers step has nothing left to write on it.</summary>
        [Test]
        public void TheRealScenes_PlanCleanly_AndASecondPlanIsEmpty()
        {
            var assets = new EditorVillagerOutfitAssets();
            foreach (var (key, path, _) in VillagerOutfitsRefresh.Scenes)
            {
                string before = File.ReadAllText(path);
                List<LayerPatch> patches = VillagerOutfitsRefresh.Plan(SceneYaml.Parse(before), key, assets);
                string after = before;
                foreach (LayerPatch p in patches) after = p.ApplyTo(after);
                List<LayerPatch> again = VillagerOutfitsRefresh.Plan(SceneYaml.Parse(after), key, assets);
                Assert.IsTrue(again.All(p => p.IsEmpty), key + ":\n" + string.Join("\n", again.Select(p => p.Summary())));
                if (path == StPetersLayerRefresh.ScenePath)
                {
                    LayerPatch keepers = Keepers(SceneYaml.Parse(after), LoadKeeperPosts(), new EditorKeeperAssets());
                    Assert.IsTrue(keepers.IsEmpty, "the keepers step after the refresh:\n" + keepers.Summary());
                }
            }
        }

        /// <summary>A villager outfit keeps its base's person, so painting the villager's build over the outfit's
        /// skin may change only person colours (skin, hair, eyes, trim), never a garment the outfit baked.</summary>
        [Test]
        public void EveryVillagerOutfitBuild_PaintsOverItsSkin_OnlyInPersonColours()
        {
            var person = new HashSet<string>(StringComparer.Ordinal) { "skin", "hair", "eyes", "apronCol" };
            CharacterBuilderDef builder = CharacterBuilderDef.LoadShipped();
            var core = new HashSet<string>(CharacterBuildsBuilder.Presets.Select(p => p.preset), StringComparer.Ordinal);
            var outfits = HiddenHarbours.Tools.RigBaking.CharacterOutfits.All.Where(o => !core.Contains(o.Key))
                .ToDictionary(o => o.Key, StringComparer.Ordinal);
            int checkedBuilds = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:NpcDef", new[] { EditorVillagerOutfitAssets.NpcFolder }))
            {
                CharacterBuildDef build = AssetDatabase.LoadAssetAtPath<NpcDef>(AssetDatabase.GUIDToAssetPath(guid))?.Build;
                if (build == null || !outfits.TryGetValue(build.Preset ?? "", out var outfit)) continue;
                checkedBuilds++;
                CharacterSkinDef skin = build.Visual.Skin;
                Assert.IsTrue(CharacterBuilder.TryRepaint(builder, skin, outfit.BasePreset, build, out Color32[][] colours, out string why),
                              build.Id + ": " + why);
                for (int m = 0; m < colours.Length; m++)
                {
                    if (Same(colours[m], skin.Materials[m].Colors)) continue;
                    CharacterPaintRule rule = builder.Contract.Rule(skin.Materials[m].Name);
                    IEnumerable<string> fields = rule.Source == CharacterPaintSource.Axis ? new[] { rule.Field } : rule.TableFields;
                    Assert.IsTrue(fields.All(person.Contains),
                                  $"{build.Id} repaints '{skin.Materials[m].Name}', which is not a person colour");
                }
            }
            Assert.Greater(checkedBuilds, 0, "no NpcDef wears a villager outfit");
        }

        static bool Same(Color32[] a, Color32[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b || a[i].a != b[i].a) return false;
            return true;
        }
    }
}
