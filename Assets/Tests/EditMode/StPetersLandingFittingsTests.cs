using System;
using System.Globalization;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The landing's coiled line and its two tyre fenders stand in the committed St Peters scene once each, the steps
    /// that place them have nothing left to change, the tyres hang at the rub band over water, and the line lies on the
    /// deck clear of the ladder and the mooring fittings.
    /// </summary>
    public sealed class StPetersLandingFittingsTests
    {
        const string WaterlineType = "HiddenHarbours.Art.TidalFaceWaterline";
        static readonly string[] TyreIds = { "prop.stp_landing_tyre_west", "prop.stp_landing_tyre_east" };
        const string RopeId = "prop.stp_landing_rope";
        /// <summary>Unity's class ids for a GameObject and a SpriteRenderer document.</summary>
        const int GameObjectClassId = 1, SpriteRendererClassId = 212;

        static SceneYaml _scene;
        static SceneYaml Committed() => _scene ??= SceneYaml.Parse(File.ReadAllText(ScenePath));
        static float Num(string v) => float.Parse(v, CultureInfo.InvariantCulture);

        static Vector2 WorldOf(SceneYaml scene, Doc go)
        {
            Vector2 at = Vector2.zero;
            for (Doc t = scene.TransformOf(go); t != null; t = scene.Get(t.FieldRef("m_Father")))
                at += (Vector2)ParseVec3(t.Field("m_LocalPosition"));
            return at;
        }

        static Doc[] Named(SceneYaml scene, string name) =>
            scene.Docs.Where(d => d.ClassId == GameObjectClassId && !d.Stripped && d.Field("m_Name") == name).ToArray();

        static string SpriteYaml(Sprite sprite)
        {
            Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long id), sprite?.name);
            return $"m_Sprite: {{fileID: {id}, guid: {guid}, type: 3}}";
        }

        [Test]
        public void EachFitting_StandsOnce_InItsOwnPicture()
        {
            SceneYaml scene = Committed();
            foreach (LandingTyrePlacement t in PlanLandingTyres())
            {
                Doc[] found = Named(scene, t.Id);
                Assert.AreEqual(1, found.Length, t.Id + " stands once");
                Doc renderer = scene.ComponentsOf(found[0]).Single(d => d.ClassId == SpriteRendererClassId);
                StringAssert.Contains(SpriteYaml(t.Def.SpriteFor(t.Frame)), renderer.Text, t.Id + ": its own facing");
                Assert.AreEqual(t.Hanger.x, WorldOf(scene, found[0]).x, 1e-3f, t.Id + " x");
                Assert.AreEqual(t.Hanger.y, WorldOf(scene, found[0]).y, 1e-3f, t.Id + " y");
                Doc face = scene.ComponentsOf(found[0]).Single(d => d.IsScript(WaterlineType));
                Assert.AreEqual(t.HangerElevation, Num(face.Field("_lipElevation")), 1e-4f, t.Id + ": cut from its hanger");
                Assert.AreEqual(-t.HangerElevation, ParseVec3(face.Field("_heightDecode")).z, 1e-4f, t.Id + ": heights read down from its hanger");
                StringAssert.DoesNotContain("_heightTexture: {fileID: 0}", face.Text, t.Id + ": cut by its own height map");
            }
            CollectionAssert.AreEquivalent(TyreIds, PlanLandingTyres().Select(t => t.Id), "the table hangs the two drawn tyres");

            Doc[] rope = Named(scene, RopeId);
            Assert.AreEqual(1, rope.Length, "the coiled line stands once");
            SetPieceDef ropeDef = LandingTyreDef(LandingRecipeKeys[RopeId]);
            Assert.AreEqual(RopeId, ropeDef.Id);
            Doc ropeRenderer = scene.ComponentsOf(rope[0]).Single(d => d.ClassId == SpriteRendererClassId);
            StringAssert.Contains(SpriteYaml(ropeDef.SpriteFor(SetPieceDef.FrameForRigDir(4))), ropeRenderer.Text, "the line in its own drawing");
        }

        [Test]
        public void TheSteps_HaveNothingLeftToDo_OnTheCommittedScene()
        {
            SceneYaml scene = Committed();
            LayerPatch tyres = LandingTyres(scene);
            Assert.IsTrue(tyres.IsEmpty, "the tyres step still has work:\n" + tyres.Summary());
            LayerPatch keys = KeyScenePieces(scene, LoadStPetersKeyScenes(), new EditorKeySceneAssets());
            Assert.IsTrue(keys.IsEmpty, "the key-scene step still has work:\n" + keys.Summary());
            var fresh = SceneYaml.Parse(File.ReadAllText(ScenePath));
            Assert.AreEqual(File.ReadAllText(ScenePath), LandingTyres(fresh).ApplyTo(File.ReadAllText(ScenePath)),
                "applying again leaves the file byte-identical");
        }

        [Test]
        public void EachTyre_HangsAtTheRubBand_OverWater()
        {
            WharfFenderRunDef run = StPetersWharf.FenderRun();
            var temp = new GameObject("LandingTyresTerrain");
            try
            {
                var terrain = temp.AddComponent<TidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(terrain);
                foreach (LandingTyrePlacement t in PlanLandingTyres())
                {
                    var o = JsonUtility.FromJson<Band>(t.Def.BakedOptionsJson);
                    Assert.GreaterOrEqual(t.BodyBottom, o.lowWater - 1e-4f, t.Id + ": above spring low");
                    Assert.LessOrEqual(t.HangerElevation, o.highWater + run.FreeboardMetres + 1e-4f, t.Id + ": hung no higher than the band's top");
                    Assert.Less(t.BodyBottom, o.highWater, t.Id + ": wet at high water, where a hull lying alongside rubs");
                    Assert.Less(t.HangerElevation, StPetersLandingLayout.DatumElevation, t.Id + ": on the face, under the deck");
                    float ground = terrain.ElevationAt(t.GroundPoint);
                    Assert.Less(ground, t.BodyBottom, $"{t.Id}: hangs over water, not on the bed (ground {ground} m)");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(temp); }
        }

        [Serializable] sealed class Band { public float lowWater, highWater; }

        [Test]
        public void TheLine_LiesOnTheDeck_ClearOfTheLadderAndTheMooringFittings()
        {
            KeyScenePiece row = LoadStPetersKeyScenes().SelectMany(k => k.Pieces).Single(p => p.Id == RopeId);
            SetPieceDef def = LandingTyreDef(LandingRecipeKeys[RopeId]);
            Assert.AreEqual("ground", def.Mount);
            Rect floor = StPetersLandingLayout.Floor;
            var foot = Rect.MinMaxRect(row.At.x + def.BoundsMin.x, row.At.y + def.BoundsMin.y, row.At.x + def.BoundsMax.x, row.At.y + def.BoundsMax.y);
            Assert.IsTrue(floor.Contains(foot.min) && floor.Contains(foot.max), "the line lies on the deck: " + foot);
            Vector2 ladder = StPetersWharf.LadderPosition();
            Assert.IsFalse(ladder.x >= foot.xMin && ladder.x <= foot.xMax, "the line is not at the ladder head");
            foreach (var f in StPetersWharf.MooringFittings())
                Assert.IsFalse(foot.Contains(f.Position), "the line is clear of the " + f.Name + " at " + f.Position);
            Assert.IsFalse(foot.Contains(StPetersLandingLayout.Basil), "the line is clear of where Basil stands");
            Assert.IsFalse(foot.Contains(StPetersLandingLayout.Entry), "the line is clear of the landing's entry");
        }
    }
}
