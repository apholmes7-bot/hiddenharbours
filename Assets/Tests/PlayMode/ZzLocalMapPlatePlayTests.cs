#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The notebook's map, seen</b>: opened in all four regions at 1280 x 720 as the game opens it, on foot, in a
    /// house, on a machine, aboard at the wharf and away from it, and leafed with a gamepad. Beside each map stands
    /// the ground from above. Writes only when <c>LOCAL_MAP_EVIDENCE</c> names a folder, and needs a graphics card.
    /// </summary>
    public class ZzLocalMapPlatePlayTests
    {
        internal sealed class MemorySave : ISaveService
        {
            private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool LoadedExistingSave => false;
            public bool GetFlag(string key) => _flags.TryGetValue(key, out bool value) && value;
            public void SetFlag(string key, bool value) => _flags[key] = value;
            public void Save() { }
        }

        private static readonly Vector2Int Screen720 = new Vector2Int(1280, 720);
        private string _folder;
        private Gamepad _pad;
        private InputSettings _original, _temporary;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            if (_original != null) InputSystem.settings = _original;
            if (_temporary != null) Object.Destroy(_temporary);
            _pad = null;
            _original = _temporary = null;
            yield return PutAway();
        }

        internal static IEnumerator PutAway()
        {
            NotebookPresenter book = NotebookPresenter.Instance;
            if (book != null)
            {
                book.Close();
                book.ScreenPixelsOverride = null;
            }
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            yield return null;

            // The regions go too: left loaded, their raised sea lifts the hulls of the next test, their walls stand in its way.
            Scene clean = SceneManager.GetSceneByName(AfterTheMap);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(AfterTheMap);
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene left = SceneManager.GetSceneAt(i);
                if (left == clean || !left.isLoaded || left.name.StartsWith("InitTestScene")) continue;
                yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(left);
            }
            Assert.IsFalse(DisplacedSea.TryGet(out _), "no region's sea is left behind");
        }

        private const string AfterTheMap = "AfterTheNotebooksMap";

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheMapInTheBook()
        {
            _folder = System.Environment.GetEnvironmentVariable("LOCAL_MAP_EVIDENCE");
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore("Set LOCAL_MAP_EVIDENCE to a folder to take the plates.");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("The plates need a graphics device.");
            Directory.CreateDirectory(_folder);
            LogAssert.ignoreFailingMessages = true;      // the regions log complaints of their own

            var save = new MemorySave();
            yield return AtHome(save);

            _original = InputSystem.settings;
            _temporary = Object.Instantiate(_original);
            _temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _temporary.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _temporary;
            _pad = InputSystem.AddDevice<Gamepad>();

            var switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            LocalMapDef home = Map("region.st_peters");
            Vector2 store = At(home, "LeBlanc's Store");
            yield return Stand(store + Vector2.down * 6f);
            yield return Plate("st-peters-1-on-foot");
            yield return Above("st-peters", home, 0);

            var room = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                             .OrderBy(r => Vector2.Distance(r.transform.position, At(home, "The Dory & Lantern"))).First();
            yield return Stand((Vector2)room.transform.position + Vector2.up * 1.5f);
            yield return Plate("st-peters-2-indoors");

            VehicleDoor quad = GameObject.Find(StPetersMachines.QuadName).GetComponent<VehicleDoor>();
            yield return Stand(quad.DoorWorldPosition);
            switcher.BeginInteract();
            yield return Until(() => switcher.Mode == ControlMode.Driving);
            Assert.AreEqual(ControlMode.Driving, switcher.Mode);
            yield return Plate("st-peters-3-on-the-quad");
            switcher.LeaveDriving();
            yield return Frames(20);

            yield return Travel("region.nine_mile_creek", "NineMileCreek");
            LocalMapDef creek = Map("region.nine_mile_creek");
            for (int n = 0; n < creek.Sheets.Length; n++) yield return Above("nine-mile-creek", creek, n);
            Assert.AreEqual(ControlMode.OnFoot, switcher.Mode);
            yield return Stand(At(creek, "Wharf Market") + Vector2.down * 4f);
            yield return Plate("nine-mile-creek-1-the-market");
            yield return Stand(At(creek, "Restaurant and bar") + Vector2.down * 9f);
            yield return Plate("nine-mile-creek-2-main-street");
            yield return Leafed("nine-mile-creek-3-main-street-leafed-by-gamepad");
            yield return Stand(At(creek, "Route 91 Service Station") + Vector2.down * 12f);
            yield return Plate("nine-mile-creek-4-the-crossroads");
            yield return Stand(At(creek, "Campground") + Vector2.down * 4f);
            yield return Plate("nine-mile-creek-5-the-campground");
            yield return Stand(At(creek, "Wharf Pumps") + new Vector2(20f, 3f));
            yield return Plate("nine-mile-creek-6-the-wharf");

            yield return Travel("region.rice_point", "RicePoint");
            LocalMapDef rice = Map("region.rice_point");
            yield return Stand(At(rice, "Net loft") + new Vector2(8f, -3f));
            yield return Plate("rice-point-1-on-foot");
            yield return Above("rice-point", rice, 0);

            yield return Travel("region.cumberland", "Cumberland");
            LocalMapDef town = Map("region.cumberland");
            for (int n = 0; n < town.Sheets.Length; n++) yield return Above("cumberland", town, n);
            yield return Stand(At(town, "Church") + Vector2.down * 6f);
            yield return Plate("cumberland-1-the-church");
            yield return Stand(At(town, "Lodge") + Vector2.down * 14f);
            yield return Plate("cumberland-2-the-lodge");
            yield return Stand(At(town, "") + Vector2.left * 8f);
            yield return Plate("cumberland-3-the-shut-store");
            foreach (string been in new[] { "st_peters", "nine_mile_creek", "rice_point", "cumberland" })
                Assert.IsTrue(save.GetFlag("region_reached.region." + been), been);
            yield return Leafed("cumberland-4-leafed-on-by-gamepad");

        }

        /// <summary>The island at eleven on her fourth day, with the clock stopped.</summary>
        internal static IEnumerator AtHome(MemorySave save)
        {
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            GameServices.Save = save;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return Frames(3);
            ShellFlow.ContinueGame();
            yield return new WaitForSecondsRealtime(1f);
            GameServices.Clock.SeekTo((3 + 11.0 / 24.0) * GameServices.Config.SecondsPerDay);
            GameServices.Clock.TimeScale = 0f;
        }

        internal static LocalMapDef Map(string region) => AssetDatabase.FindAssets("t:LocalMapDef")
            .Select(g => AssetDatabase.LoadAssetAtPath<LocalMapDef>(AssetDatabase.GUIDToAssetPath(g))).First(m => m.RegionId == region);

        internal static Vector2 At(LocalMapDef map, string name)
        {
            foreach (LocalMapDef.Sheet sheet in map.Sheets)
                foreach (LocalMapDef.Sign sign in sheet.Signs)
                    if (sign.Name == name) return sign.At;
            Assert.Fail($"{map.Id} has no sign '{name}'");
            return default;
        }

        internal static IEnumerator Frames(int n) { while (n-- > 0) yield return null; }

        internal static IEnumerator Until(System.Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 60f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            yield return Frames(30);
        }

        internal static void Put(GameObject boat, Vector3 at)
        {
            boat.transform.position = new Vector3(at.x, at.y, boat.transform.position.z);
            var body = boat.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; body.angularVelocity = 0f; }
        }

        internal static IEnumerator Stand(Vector2 at)
        {
            Transform player = GameServices.PlayerTransform;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            player.position = new Vector3(at.x, at.y, player.position.z);
            yield return new WaitForSecondsRealtime(1.5f);
        }

        internal static IEnumerator Travel(string regionId, string sceneName)
        {
            RegionDef there = AssetDatabase.FindAssets("t:RegionDef")
                .Select(g => AssetDatabase.LoadAssetAtPath<RegionDef>(AssetDatabase.GUIDToAssetPath(g))).First(r => r.Id == regionId);
            Assert.IsTrue(Object.FindFirstObjectByType<RegionSceneLoader>().Travel(there), "the game declined to travel to " + regionId);
            float until = Time.realtimeSinceStartup + 240f;
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);
            yield return new WaitForSecondsRealtime(3f);
            GameServices.Clock.TimeScale = 0f;
        }

        private IEnumerator Plate(string name) => Plate(_folder, name);

        internal static IEnumerator Plate(string folder, string name)
        {
            NotebookPresenter book = OpenAtTheMap();
            LocalMapSpot spot = book.Whereabouts.Now();
            Debug.Log($"[map plates] {name}: at {spot.At} in {spot.Region}, facing {spot.Facing}, {spot.Standing}; " +
                      $"spread {book.SpreadIndex + 1} of {book.Spreads.Count}, words '{book.MapWords}'");
            yield return ZzNotebookPagesPlatePlayTests.Plate(Camera.main, book, Screen720, 1, Path.Combine(folder, name + ".png"));
            book.Close();
            yield return null;
        }

        internal static NotebookPresenter OpenAtTheMap()
        {
            NotebookPresenter book = NotebookPresenter.Instance;
            book.ScreenPixelsOverride = Screen720;
            book.Open();
            int tab = book.TabIndexOf(NotebookContent.TabMap);
            Assert.GreaterOrEqual(tab, 0, "the book has a map here");
            book.SelectTab(tab);
            return book;
        }

        private IEnumerator Leafed(string name)
        {
            NotebookPresenter book = OpenAtTheMap();
            yield return Frames(3);
            int before = book.SpreadIndex;
            _pad.MakeCurrent();
            InputSystem.QueueStateEvent(_pad, new GamepadState(book.HasNextSpread ? GamepadButton.DpadRight : GamepadButton.DpadLeft));
            yield return Frames(4);
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return Frames(4);
            Debug.Log($"[map plates] leafed by gamepad from {before} to {book.SpreadIndex}");
            Assert.AreNotEqual(before, book.SpreadIndex, "the d-pad leafs the sheets");
            yield return ZzNotebookPagesPlatePlayTests.Plate(Camera.main, book, Screen720, 1, Path.Combine(_folder, name + ".png"));
            book.Close();
            yield return null;
        }

        /// <summary>The ground one sheet shows, from above, as it is drawn in the game.</summary>
        private IEnumerator Above(string name, LocalMapDef map, int n)
        {
            LocalMapDef.Sheet sheet = map.Sheets[n];
            int width = sheet.Width * 3, height = sheet.Height * 3;
            var go = new GameObject("MapPlateAbove");
            var eye = go.AddComponent<Camera>();
            eye.CopyFrom(Camera.main);
            eye.ResetWorldToCameraMatrix();
            eye.ResetProjectionMatrix();
            eye.orthographic = true;
            eye.orthographicSize = sheet.Height * sheet.MetresPerPixel * 0.5f;
            go.transform.position = new Vector3(sheet.Origin.x + sheet.Width * sheet.MetresPerPixel * 0.5f, sheet.Origin.y + eye.orthographicSize, -50f);
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            eye.targetTexture = target;
            yield return Frames(6);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = before;
            File.WriteAllBytes(Path.Combine(_folder, $"above-{name}-{n + 1}.png"), picture.EncodeToPNG());
            eye.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(picture);
            Object.Destroy(go);
            yield return null;
        }
    }
}
#endif