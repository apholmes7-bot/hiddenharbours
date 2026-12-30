using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    public static class VehicleDashImport
    {
        public const string Source = "docs/art/rigs/ui/vehicle-dashes-1/";
        public const string Art = "Assets/_Project/Art/UI/Vehicles/";
        const string Data = "Assets/_Project/Data/Vehicles/Dashes/";
        const string Ledger = "Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/";

        [MenuItem("Hidden Harbours/Art/Import store vehicle dashes")]
        public static void Run()
        {
            Directory.CreateDirectory(Data);
            foreach (var machine in StPetersMachines.Row)
            {
                var vehicle = AssetDatabase.LoadAssetAtPath<VehicleDef>(machine.DefPath);
                string key = vehicle.Id.Split('.')[1];
                string folder = Art + Path.GetFileNameWithoutExtension(machine.DefPath) + "/";
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
                var record = Read("dashes/" + key);
                var dash = Asset<VehicleDashDef>((string)record["id"]);
                dash.Id = (string)record["id"];
                dash.Size = Point(record["size"]);
                dash.FullScaleMetersPerSecond = (float)record["speed_full_scale"];
                var stack = new List<DashLayer>();
                foreach (var item in record["stack"])
                {
                    if ((string)item["layer"] == "wet") continue;
                    string id = (string)item["piece"];
                    var json = Read("pieces/" + id.Split('.')[1]);
                    var piece = Asset<DashPieceDef>(id);
                    piece.Id = id;
                    piece.Size = Point(json["size"]);
                    piece.Body = json["body"] is JObject body ? Sheet(folder, body) : null;
                    piece.Parts = json["parts"].SelectMany(p => Parts(folder, p)).ToArray();
                    EditorUtility.SetDirty(piece);
                    stack.Add(new DashLayer
                    {
                        Piece = piece, At = Point(item["at"]),
                        AtSteer = item["at_steer"]?.Select(Point).ToArray() ?? Array.Empty<Vector2Int>()
                    });
                }
                dash.Stack = stack.ToArray();
                EditorUtility.SetDirty(dash);
                if (vehicle.Dash != dash)
                {
                    vehicle.Dash = dash;
                    EditorUtility.SetDirty(vehicle);
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static JObject Read(string key) => JObject.Parse(File.ReadAllText(Source + key + ".json"));
        static Vector2Int Point(JToken a) => new Vector2Int((int)a[0], (int)a[1]);

        static T Asset<T>(string id) where T : ScriptableObject
        {
            string path = Data + id + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            string guid = AssetDatabase.AssetPathToGUID(path);
            var identity = new JObject { ["Type"] = typeof(T).FullName, ["Guid"] = guid, ["Id"] = id };
            File.WriteAllText(Ledger + guid + ".json", identity.ToString() + System.Environment.NewLine);
            return asset;
        }

        static Texture2D Sheet(string folder, JToken part)
        {
            string source = Source + (string)part["sheet"];
            string path = folder + Path.GetFileName(source);
            File.Copy(source, path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            // The initial PNG import can auto-slice the strip. Single mode leaves those cuts
            // and both name maps serialized even though the dash samples the whole texture.
            using (var settings = new SerializedObject(importer))
            {
                settings.FindProperty("m_SpriteSheet.m_Sprites").ClearArray();
                settings.FindProperty("m_SpriteSheet.m_NameFileIdTable").ClearArray();
                settings.FindProperty("m_InternalIDToNameTable").ClearArray();
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static IEnumerable<DashPart> Parts(string folder, JToken part)
        {
            var strip = new HelmPiecePart
            {
                Name = (string)part["name"], Sheet = Sheet(folder, part),
                Frames = (int)part["frames"], Columns = (int)part["columns"],
                StateRows = part["rows"].Count(), LinesPerState = (int)part["lines_per_state"],
                Cell = Point(part["cell"])
            };
            if (part["lamps"] is JArray lamps)
            {
                foreach (var lamp in lamps)
                {
                    strip.At = Point(lamp["at"]);
                    yield return new DashPart
                    {
                        Strip = strip, Drive = Drive(lamp), LampFrame = (int)lamp["frame"]
                    };
                }
                yield break;
            }
            strip.At = Point(part["at"]);
            if (part["paints"] is JArray paints)
            {
                strip.FrameNames = new string[strip.Frames];
                foreach (var paint in paints)
                    strip.FrameNames[(int)paint["frame"]] = (string)paint["schemes"].Single();
            }
            yield return new DashPart { Strip = strip, Drive = Drive(part) };
        }

        static DashDrive Drive(JToken part) =>
            (DashDrive)Enum.Parse(typeof(DashDrive), (string)part["value"]["value"], true);
    }
}
