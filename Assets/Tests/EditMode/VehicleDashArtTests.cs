using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public sealed class VehicleDashArtTests
    {
        [TestCase(StPetersMachines.QuadDefPath, 9)]
        [TestCase(StPetersMachines.TrikeDefPath, 8)]
        [TestCase(StPetersMachines.EnduroDefPath, 7)]
        public void DryStackMatchesRigAndMachine(string path, int expected)
        {
            var vehicle = AssetDatabase.LoadAssetAtPath<VehicleDef>(path);
            var dash = vehicle.Dash;
            Assert.IsNotNull(dash);
            Assert.AreEqual(vehicle.Id.Replace("vehicle.", "vehicle_dash."), dash.Id);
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
                Assert.AreEqual(32, importer.spritePixelsPerUnit);
                Assert.AreEqual(FilterMode.Point, importer.filterMode);
                Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
                Assert.IsFalse(importer.isReadable || importer.mipmapEnabled);
            }
        }
    }
}
