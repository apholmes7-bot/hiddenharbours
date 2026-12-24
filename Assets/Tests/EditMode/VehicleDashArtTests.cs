using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public sealed class VehicleDashArtTests
    {
        static JObject Record(string kind, string id) => JObject.Parse(File.ReadAllText(
            VehicleDashImport.Source + kind + "/" + id.Split('.')[1] + ".json"));

        static Vector2Int Point(JToken pair) => new Vector2Int((int)pair[0], (int)pair[1]);

        static void CheckStack(VehicleDashDef dash)
        {
            var record = Record("dashes", dash.Id);
            Assert.AreEqual((string)record["id"], dash.Id);
            Assert.AreEqual(Point(record["size"]), dash.Size, dash.Id);
            Assert.AreEqual((float)record["speed_full_scale"], dash.FullScaleMetersPerSecond, dash.Id);
            var layers = record["stack"].Where(l => (string)l["layer"] != "wet").ToArray();
            Assert.AreEqual(layers.Length, dash.Stack.Length, dash.Id);
            for (int i = 0; i < layers.Length; i++)
            {
                var expected = layers[i];
                var layer = dash.Stack[i];
                var piece = layer.Piece;
                Assert.AreEqual((string)expected["piece"], piece.Id, $"{dash.Id} layer {i}");
                Assert.AreEqual(Point(expected["at"]), layer.At, piece.Id);
                CollectionAssert.AreEqual((expected["at_steer"] ?? new JArray()).Select(Point),
                    layer.AtSteer, piece.Id);

                var source = Record("pieces", piece.Id);
                Assert.AreEqual((string)source["id"], piece.Id);
                Assert.AreEqual(Point(source["size"]), piece.Size, piece.Id);
                if (source["body"] is JObject body)
                {
                    Assert.AreEqual(Point(body["cell"]), piece.Size, piece.Id);
                    Assert.AreEqual(Path.GetFileName((string)body["sheet"]),
                        Path.GetFileName(AssetDatabase.GetAssetPath(piece.Body)), piece.Id);
                }
                else Assert.IsNull(piece.Body, piece.Id);
                CheckParts(source, piece.Parts);
            }
        }

        static void CheckParts(JObject source, DashPart[] parts)
        {
            int index = 0;
            foreach (var row in source["parts"])
            {
                // The rig shares one strip across lamps. Each socket has its own drive and cell index.
                var sockets = row["lamps"] as JArray;
                for (int i = 0; i < (sockets?.Count ?? 1); i++)
                {
                    var socket = sockets == null ? row : sockets[i];
                    string label = $"{source["id"]} part {index}";
                    Assert.Less(index, parts.Length, label);
                    var part = parts[index++];
                    var strip = part.Strip;
                    Assert.AreEqual((string)row["name"], strip.Name, label);
                    Assert.AreEqual(Path.GetFileName((string)row["sheet"]),
                        Path.GetFileName(AssetDatabase.GetAssetPath(strip.Sheet)), label);
                    Assert.AreEqual(Point(socket["at"]), strip.At, label);
                    Assert.AreEqual(Point(row["cell"]), strip.Cell, label);
                    Assert.AreEqual((int)row["frames"], strip.Frames, label);
                    Assert.AreEqual((int)row["columns"], strip.Columns, label);
                    Assert.AreEqual((int)row["lines_per_state"], strip.LinesPerState, label);
                    Assert.AreEqual(row["rows"].Count(), strip.StateRows, label);
                    StringAssert.AreEqualIgnoringCase((string)socket["value"]["value"],
                        part.Drive.ToString(), label + " drive");
                    Assert.AreEqual((int?)socket["frame"] ?? 0, part.LampFrame, label);
                    if (row["paints"] is JArray paints)
                    {
                        Assert.AreEqual(strip.Frames, paints.Count, label);
                        Assert.AreEqual(strip.Frames, strip.FrameNames.Length, label);
                        foreach (var paint in paints)
                            Assert.AreEqual((string)paint["schemes"].Single(),
                                strip.FrameNames[(int)paint["frame"]], label);
                    }
                }
            }
            Assert.AreEqual(index, parts.Length, (string)source["id"]);
        }

        [Test]
        public void DrawingRecordRejectsSwappedLampDrives()
        {
            var quad = AssetDatabase.LoadAssetAtPath<VehicleDef>(StPetersMachines.QuadDefPath);
            var lamps = quad.Dash.Stack.Single(l => l.Piece.Parts.Any(p => p.Drive == DashDrive.Brake)).Piece;
            var record = Record("pieces", lamps.Id);
            var copy = (DashPart[])lamps.Parts.Clone();
            (copy[0].Drive, copy[1].Drive) = (copy[1].Drive, copy[0].Drive);
            var error = Assert.Throws<AssertionException>(() => CheckParts(record, copy));
            StringAssert.Contains("part 0 drive", error.Message);
            CheckParts(record, lamps.Parts);
        }

        [TestCase(StPetersMachines.QuadDefPath, 9)]
        [TestCase(StPetersMachines.TrikeDefPath, 8)]
        [TestCase(StPetersMachines.EnduroDefPath, 7)]
        public void DryStackMatchesRigAndMachine(string path, int expected)
        {
            var vehicle = AssetDatabase.LoadAssetAtPath<VehicleDef>(path);
            var dash = vehicle.Dash;
            Assert.IsNotNull(dash);
            Assert.AreEqual(vehicle.Id.Replace("vehicle.", "vehicle_dash."), dash.Id);
            CheckStack(dash);
            Assert.GreaterOrEqual(dash.FullScaleMetersPerSecond, vehicle.MaxSpeedMetersPerSecond);
            Assert.GreaterOrEqual(dash.FullScaleMetersPerSecond, vehicle.MaxReverseSpeedMetersPerSecond);
            var folder = VehicleDashImport.Art + Path.GetFileNameWithoutExtension(path) + "/";
            var sheets = new HashSet<Texture2D>();
            bool hasPaint = false;
            foreach (var layer in dash.Stack)
            {
                var piece = layer.Piece;
                if (piece.Body != null)
                    Check(piece.Body, new Vector2Int(piece.Size.x * HelmPieceDef.StateCells, piece.Size.y));
                foreach (var part in piece.Parts)
                {
                    Check(part.Strip.Sheet, part.Strip.SheetSizeNeeded);
                    if (part.Drive != DashDrive.Paint) continue;
                    hasPaint = true;
                    CollectionAssert.AreEquivalent(vehicle.PaintSchemes.Select(p => p.Id), part.Strip.FrameNames);
                }
            }
            Assert.IsTrue(hasPaint);
            Assert.AreEqual(expected, sheets.Count);
            Assert.AreEqual(expected, Directory.GetFiles(folder, "*.png").Length);

            void Check(Texture2D sheet, Vector2Int size)
            {
                Assert.IsNotNull(sheet);
                if (!sheets.Add(sheet)) return;
                var file = AssetDatabase.GetAssetPath(sheet);
                StringAssert.StartsWith(folder, file);
                CollectionAssert.AreEqual(File.ReadAllBytes(VehicleDashImport.Source + "sheets/" + Path.GetFileName(file)),
                    File.ReadAllBytes(file));
                Assert.AreEqual(size, new Vector2Int(sheet.width, sheet.height), file);
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, file);
                using (var settings = new SerializedObject(importer))
                {
                    Assert.Zero(settings.FindProperty("m_SpriteSheet.m_Sprites").arraySize, file);
                    Assert.Zero(settings.FindProperty("m_SpriteSheet.m_NameFileIdTable").arraySize, file);
                    Assert.Zero(settings.FindProperty("m_InternalIDToNameTable").arraySize, file);
                }
                Assert.AreEqual(32, importer.spritePixelsPerUnit);
                Assert.AreEqual(FilterMode.Point, importer.filterMode);
                Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
                Assert.IsFalse(importer.isReadable || importer.mipmapEnabled);
            }
        }
    }
}
