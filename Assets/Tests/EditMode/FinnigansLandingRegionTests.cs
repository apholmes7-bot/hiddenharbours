using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The main port city's data: her ground, berths, bridges, the scow over from the Point, and the saved scene.</summary>
    public sealed class FinnigansLandingRegionTests
    {
        static LandScenePlanDef Plan => FinnigansLandingBuilder.LoadPlan();
        static Json Source => Json.Parse(Plan.Source.text, Plan.Source.name);
        static Vector2 Point(Json v) => new(v.Items[0].Float("plan"), v.Items[1].Float("plan"));
        static float LowTide => Plan.Region.TideMeanLevel - Plan.Region.TideAmplitude;
        static float HighTide => Plan.Region.TideMeanLevel + Plan.Region.TideAmplitude;

        [Test]
        public void TheRegion_IsData_AndItsGroundIsTheCommittedRaster()
        {
            var plan = Plan;
            plan.Validate();
            Assert.That(plan.Region.Id, Is.EqualTo("region.finnigans_landing"));
            Assert.That(plan.Region.SceneName, Is.EqualTo("FinnigansLanding"));
            var next = AssetDatabase.LoadAssetAtPath<RegionDef>("Assets/_Project/Data/Regions/Cumberland.asset");
            Assert.That(plan.Region.TideAmplitude, Is.EqualTo(next.TideAmplitude));
            Assert.That(plan.Region.TidePhaseHours, Is.EqualTo(next.TidePhaseHours), "one tide on both sides of the seam");
            var source = GroundFileIntake.ReadFinnigansFolder(FinnigansLandingBuilder.GroundFolder);
            var field = plan.Ground.Field;
            float worst = 0f;
            for (int row = 0; row < source.Height; row += 3)
                for (int col = row % 3; col < source.Width; col += 3)
                    worst = Mathf.Max(worst, Mathf.Abs(field.ElevationAt(field.TexelToWorld(col, source.Height - 1 - row))
                        - (float)source.Decode(source.Heights[row * source.Width + col])));
            Assert.That(worst, Is.LessThan(0.001f));
        }

        [Test]
        public void EveryBerth_FloatsItsBoat_AtTheLowestTide()
        {
            var berths = Source.Get("berths").Items;
            Assert.That(berths.Count(), Is.GreaterThan(200));
            var aground = berths.Where(b => LowTide - Plan.Ground.Field.ElevationAt(Point(b)) < b.Items[2].Float("draft"))
                .Select(b => Point(b).ToString()).ToArray();
            Assert.That(aground, Is.Empty);
        }

        [Test]
        public void TheQuays_StandDry_WithDeepWaterAlongside()
        {
            var ground = Plan.Ground.Field;
            foreach (var line in Source.Get("quays").Items)
            {
                var points = line.Items.Select(Point).ToArray();
                for (int i = 1; i < points.Length; i++)
                {
                    Vector2 middle = (points[i - 1] + points[i]) / 2f, off = Vector2.Perpendicular((points[i] - points[i - 1]).normalized) * 2f;
                    float a = ground.ElevationAt(middle + off), b = ground.ElevationAt(middle - off);
                    Assert.That(Mathf.Max(a, b), Is.GreaterThan(HighTide), "the quay at " + middle);
                    Assert.That(Mathf.Min(a, b), Is.LessThan(LowTide - 1f), "the water at " + middle);
                }
            }
        }

        [Test]
        public void BothBridges_MeetTheirStreets_AndClearASailUnderTheMiddle()
        {
            var def = AssetDatabase.LoadAssetAtPath<RoadBridgeDef>(FinnigansLandingWays.BridgeDef);
            Assert.That(def.Deck, Is.Not.Null);
            Assert.That(def.NearParapet, Is.Not.Null);
            Assert.That(def.ElevationAt(def.HalfLength), Is.EqualTo(def.StreetElevation).Within(0.001f));
            Assert.That(def.ElevationAt(0f) - HighTide, Is.GreaterThan(5f), "headroom at the highest tide");
            Assert.That(Source.Get("bridges").Items.Count(), Is.EqualTo(2));
            foreach (var row in Source.Get("bridges").Items)
            {
                Vector2 middle = Point(row.Get("at"));
                foreach (int side in new[] { -1, 1 })
                    Assert.That(Plan.Ground.Field.ElevationAt(middle + Vector2.right * side * (def.HalfLength + 1f)),
                        Is.EqualTo(def.StreetElevation).Within(0.25f), row.Get("id").Text + " foot " + side);
                for (float x = -def.OpenSpanHalf + 1f; x < def.OpenSpanHalf; x += 1f)
                    Assert.That(Plan.Ground.Field.ElevationAt(middle + Vector2.right * x), Is.LessThan(LowTide - 1.5f), "the channel at " + x);
            }
        }

        [Test]
        public void EveryQuayWall_HasItsPicture_AndReachesBelowTheLowestTide()
        {
            var cells = Json.Parse(System.IO.File.ReadAllText(FinnigansLandingWays.Art + "FinnigansCells.json"), "cells").Get("cells");
            Assert.That(Source.Get("walls").Items.Count(), Is.GreaterThan(60));
            var shade = Resources.Load<HiddenHarbours.Art.SunCasterRules>("SunCasterRules");
            foreach (var row in Source.Get("walls").Items)
            {
                string cell = "Finnigans" + string.Concat(row.Get("cell").Text.Split('_').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
                var picture = AssetDatabase.LoadAssetAtPath<Sprite>(FinnigansLandingWays.Art + cell + ".png");
                Assert.That(picture, Is.Not.Null, cell);
                float lip = cells.Get(cell).Get("lipPx").Float("cells");
                float face = (lip + picture.pivot.y) / picture.pixelsPerUnit / IsoGround.HeightScale;
                Assert.That(3.2f - face, Is.LessThan(LowTide), cell + " stops short of the lowest water");
                Assert.That(shade.IsExcludedSprite(picture), cell + " hangs below the ground and must cast no sun shadow on it");
            }
            foreach (string dock in new[] { "FinnigansCrossingDockNorth", "FinnigansCrossingDockSouth" })
                Assert.That(shade.IsExcludedSprite(AssetDatabase.LoadAssetAtPath<Sprite>(FinnigansLandingWays.Art + dock + ".png")), dock + " lies flat and must cast no standing shadow");
        }

        [Test]
        public void TheBridgesRise_HasNoStep_AndItsWallsLeaveTheSpanOpen()
        {
            var def = AssetDatabase.LoadAssetAtPath<RoadBridgeDef>(FinnigansLandingWays.BridgeDef);
            for (float x = -def.HalfLength; x < def.HalfLength; x += 0.25f)
                Assert.That(Mathf.Abs(def.RiseAt(x + 0.25f) - def.RiseAt(x)), Is.LessThan(0.03f), "at " + x);
            foreach (int side in new[] { -1, 1 })
                foreach (int edge in new[] { -1, 1 })
                {
                    var wall = def.Wall(side, edge);
                    Assert.That(wall.Min(p => Mathf.Abs(p.x)), Is.EqualTo(def.OpenSpanHalf).Within(0.001f));
                    Assert.That(wall.Max(p => Mathf.Abs(p.x)), Is.EqualTo(def.HalfLength).Within(0.001f));
                }
        }

        [Test]
        public void TheScow_FollowsTheClock_WaitsAtBothDocks_AndNeverJumps()
        {
            var def = AssetDatabase.LoadAssetAtPath<HarbourScowDef>(FinnigansLandingWays.ScowDef);
            foreach (float run in new[] { 20f, 43.6f, 90f }) OneCycle(def, run);
        }

        static void OneCycle(HarbourScowDef def, float run)
        {
            float cycle = 2f * (def.WaitSeconds + def.RunSeconds(run)), last = def.ShareAt(0d, run, out bool north);
            Assert.That(last, Is.EqualTo(0f));
            Assert.That(north, Is.True);
            float still = 0f, fastest = 0f;
            for (float t = 0.02f; t <= cycle; t += 0.02f)
            {
                float now = def.ShareAt(t, run, out _), step = Mathf.Abs(now - last) * run;
                if (step < 1e-5f) still += 0.02f;
                fastest = Mathf.Max(fastest, step / 0.02f);
                last = now;
            }
            Assert.That(still, Is.GreaterThan(2f * def.WaitSeconds - 1f));
            Assert.That(fastest, Is.EqualTo(def.Speed).Within(0.1f));
            float leg = def.WaitSeconds + def.RunSeconds(run);
            Assert.That(def.HeadingAt(leg - 0.01f, run) % 360f, Is.EqualTo(0f).Within(0.1f), "bow in at the north dock");
            Assert.That(def.HeadingAt(leg + 1f, run) % 360f, Is.EqualTo(0f).Within(0.1f), "and she lies so");
            Assert.That(def.HeadingAt(2f * leg - 0.01f, run), Is.EqualTo(180f).Within(0.1f), "bow in at the south dock");
            foreach (float t in new[] { 1f, def.WaitSeconds + 5f, leg + def.WaitSeconds + 7f })
                Assert.That(def.ShareAt(t + 1000d * cycle, run, out _), Is.EqualTo(def.ShareAt(t, run, out _)).Within(0.002f), "the same place every round");
        }

        [Test]
        public void TheWater_HasTheColourOfItsOwnBottom()
        {
            var colour = AssetDatabase.LoadAssetAtPath<Texture2D>(FinnigansLandingBuilder.SeaFloorPath);
            Assert.That(colour, Is.Not.Null);
            Assert.That(new Vector2(colour.width, colour.height), Is.EqualTo(Plan.Region.WorldSizeMeters * 2f), "no silent downsize");
            Assert.That(colour.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(FinnigansLandingBuilder.SeaFloorPath)).textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(colour.mipmapCount, Is.EqualTo(1));
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(Plan.ScenePath);
            try
            {
                var water = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HiddenHarbours.Art.WaterSurface>(true)).Single();
                Assert.That(water.SeabedTexture, Is.SameAs(colour));
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void TheSavedScene_HoldsItsBridgesScowAndStreetFloor()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(Plan.ScenePath);
            try { Assert.That(FinnigansLandingWays.Check(scene), Is.EqualTo("2 bridges, 1 scow, 15 walls, 124 lamps, 22 marks, 1 barrier")); }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == Plan.ScenePath && s.enabled), Is.True);
        }
    }
}
