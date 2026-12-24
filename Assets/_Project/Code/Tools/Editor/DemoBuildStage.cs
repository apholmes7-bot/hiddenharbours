using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Tools.Editor
{
    // Only PlayerBuild's synchronous demo build enters this scope. Keep recoverable originals
    // outside Assets, including each moved importer's meta, even if the editor is interrupted.
    internal sealed class DemoBuildStage : IDisposable
    {
        const string Backup = "DemoBuildStage~";
        const string Project = "Assets/_Project/";
        readonly Stack<Action> _restore = new();
        internal static bool Active { get; private set; }
        bool _entered;

        internal static void CheckClean()
        {
            if (Directory.Exists(Backup))
                throw new BuildFailedException("Interrupted demo build. Restore the original Assets tree from " +
                    Backup + " and move the backup aside before building.");
        }

        internal void Prepare()
        {
            CheckClean();
            Directory.CreateDirectory(Backup);
            _entered = true;
            Active = true;
            // Filter actual object references, never serialized text or positions in a roster.
            Filter("Resources/CoopSpike/Settings.asset", "Roster");
            // Keep the ambient punt without the mainland yard's purchase variants.
            Filter("Data/Boats/Punt.asset", "PurchaseVariants");
            Filter("Resources/FuelSpeedProfileLibrary.asset", "Profiles");
            Filter("Data/Resources/Boats/BoatVoyageLibrary.asset", "Voyages");
            Filter("Data/Resources/Catalog/Boats/LobsterPotStack.asset", "Stowages");
            Filter("Resources/BirdHauntLibrary.asset", "Haunts");
            Filter("Resources/NpcPotDayLibrary.asset", "Days");
            Filter("Data/Traps/PotDeckWork.asset", "Seasons");
            Filter("Data/Resources/WorldMap.asset", "Regions",
                path => !DemoBuild.IncludesScene(true, Path.GetFileNameWithoutExtension(path), DemoBuild.ScenePaths()));

            foreach (string path in AssetDatabase.GetAllAssetPaths())
                if (path.StartsWith(Project, StringComparison.Ordinal) && path.Contains("/Resources/") &&
                    File.Exists(path) && DemoPayload.Excluded(path))
                    SetAside(path);

            const string roads = "Assets/StreamingAssets/RoadFloor/NineMileCreek";
            if (Directory.Exists(roads)) SetAside(roads);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        void Filter(string relative, string field, Func<string, bool> exclude = null)
        {
            string path = Project + relative;
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (!asset || EditorUtility.IsDirty(asset))
                throw new BuildFailedException("Missing or unsaved demo input " + path);
            using var data = new SerializedObject(asset);
            var entries = data.FindProperty(field);
            if (entries == null || !entries.isArray) throw new BuildFailedException(path + " lacks " + field);
            FilterReferences(entries, path, field, exclude);
            if (!data.hasModifiedProperties) return;
            string original = Backup + "/" + path;
            Directory.CreateDirectory(Path.GetDirectoryName(original));
            File.Copy(path, original);
            _restore.Push(() =>
            {
                File.Copy(original, path, true);
                if (!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(original)))
                    throw new IOException("Failed to restore " + path);
                File.Delete(original);
            });
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        internal static void FilterReferences(SerializedProperty entries, string path, string field,
            Func<string, bool> exclude)
        {
            exclude ??= DemoPayload.Excluded;
            for (int i = entries.arraySize - 1; i >= 0; i--)
            {
                var item = entries.GetArrayElementAtIndex(i);
                string target = AssetDatabase.GetAssetPath(item.objectReferenceValue);
                if (string.IsNullOrEmpty(target)) throw new BuildFailedException(path + " has a missing " + field);
                if (!exclude(target)) continue;
                item.objectReferenceValue = null;
                entries.DeleteArrayElementAtIndex(i);
            }
        }

        void SetAside(string path)
        {
            string dest = Backup + "/" + path;
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            File.Move(path + ".meta", dest + ".meta");
            _restore.Push(() => File.Move(dest + ".meta", path + ".meta"));
            if (Directory.Exists(path))
            {
                Directory.Move(path, dest);
                _restore.Push(() => Directory.Move(dest, path));
            }
            else
            {
                File.Move(path, dest);
                _restore.Push(() => File.Move(dest, path));
            }
        }

        public void Dispose()
        {
            if (!_entered) return;
            Active = false;
            _entered = false;
            var errors = new List<Exception>();
            while (_restore.Count > 0)
            {
                try { _restore.Pop()(); }
                catch (Exception error) { errors.Add(error); }
            }
            if (errors.Count > 0) throw new AggregateException("Recover demo inputs from " + Backup, errors);
            foreach (string dir in Directory.GetDirectories(Backup, "*", SearchOption.AllDirectories)
                         .OrderByDescending(d => d.Length))
                Directory.Delete(dir);
            Directory.Delete(Backup);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
    }

    // Never edit a source scene. The F-key picker is disabled by DEMO_BUILD but its serialized
    // roster would otherwise make the build retain the whole fleet even with filtered Resources.
    internal sealed class DemoSceneFilter : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || !BuildPipeline.isBuildingPlayer || !DemoBuildStage.Active) return;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var picker in root.GetComponentsInChildren<DevBoatPicker>(true))
            {
                using var data = new SerializedObject(picker);
                data.FindProperty("_roster").ClearArray();
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
