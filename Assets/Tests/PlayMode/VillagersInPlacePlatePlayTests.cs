using System.Collections;
using System.Collections.Generic;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The placed villagers in their own outfits, where the scene puts them</b>: St Peters and Nine Mile Creek at
    /// noon, the game camera parked on each villager the villager-outfits step dressed, one plate each at the game's
    /// zoom and a 3x crop round the figure. Nothing is moved or stood in: the villager is wherever the region and its
    /// routine have him at that hour.
    ///
    /// <para><b>Opt-in.</b> Runs only with <c>HH_VILLAGERS_IN_PLACE_PLATES=1</c> in the editor's launch shell (and a
    /// graphics device). Plates land in <c>HH_VILLAGER_OUTFIT_PLATE_DIR</c> when it is set, else in
    /// <c>temporaryCachePath/villagers-in-place/</c>.</para>
    /// </summary>
    public class VillagersInPlacePlatePlayTests
    {
        private const string EnvGate = "HH_VILLAGERS_IN_PLACE_PLATES";
        private const string PlateDir = "villagers-in-place";
        private const float NoonHour = 12f;
        private const int SettleFrames = 30;
        /// <summary>The 3x crop round a villager, metres either side and above his feet.</summary>
        private const float CropHalfWidthMetres = 2f, CropBelowMetres = 0.8f, CropAboveMetres = 2.6f;
        /// <summary>Where the player is stood, from the villager: a step to his right and a little in front.</summary>
        private static readonly Vector2 PlayerBesideMetres = new Vector2(1.1f, -0.5f);

        private static readonly string[] StPeters =
            { "MargueriteLeBlanc", "EileenDoiron", "JuniorPoirier", "RoseMacIsaac", "AuntGinny", "AlbanDoucet" };
        private static readonly string[] NineMileCreek =
            { "WendellArsenault", "HectorBernard", "LionelCormier", "BernadettePitre" };

        private WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;
            Time.timeScale = 1f;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        [UnityTest]
        public IEnumerator Plate_StPetersVillagers_InPlace_Noon()
        {
            if (System.Environment.GetEnvironmentVariable(EnvGate) != "1")
                Assert.Ignore($"opt-in plate: set {EnvGate}=1 in the editor's launch shell to take it");
            WharfNightStage.RequireAGraphicsDevice();
            yield return Plates("StPeters", "st-peters", StPeters);
        }

        [UnityTest]
        public IEnumerator Plate_NineMileCreekVillagers_InPlace_Noon()
        {
            if (System.Environment.GetEnvironmentVariable(EnvGate) != "1")
                Assert.Ignore($"opt-in plate: set {EnvGate}=1 in the editor's launch shell to take it");
            WharfNightStage.RequireAGraphicsDevice();
            yield return Plates("NineMileCreek", "nine-mile-creek", NineMileCreek);
        }

        private IEnumerator Plates(string scene, string key, string[] names)
        {
            _stage = new WharfNightStage(scene, PlateDir);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            yield return _stage.SetNight(NoonHour);
            Time.timeScale = 1f;
            for (int i = 0; i < SettleFrames; i++) yield return null;

            var log = new StringBuilder($"{scene} at {GameServices.Clock.HourOfDay:0.00} h\n");
            var missing = new List<string>();
            bool framed = false;
            foreach (string name in names)
            {
                GameObject go = Find(name);
                if (go == null) { missing.Add(name); log.AppendLine($"{name}: NOT FOUND"); continue; }
                Vector2 at = go.transform.position;
                // The player is stood a step beside him, so a villager indoors is seen through the room's own
                // cutaway, as the player would see him on walking in.
                var walk = Object.FindFirstObjectByType<HiddenHarbours.Player.PlayerWalkController>();
                if (walk != null)
                {
                    walk.transform.position = new Vector3(at.x + PlayerBesideMetres.x, at.y + PlayerBesideMetres.y, walk.transform.position.z);
                    Time.timeScale = 1f;
                    for (int i = 0; i < SettleFrames; i++) yield return null;
                }
                if (!framed) { yield return _stage.FrameOn(at); framed = true; }
                else yield return _stage.ReFrameOn(at);

                var presenter = go.GetComponent<CharacterFigurePresenter>();
                IsoCharacterFigureRenderer fig = presenter != null ? presenter.AshoreFigure : null;
                bool mesh = fig != null && fig.isActiveAndEnabled && fig.IsConfigured;
                var iso = go.GetComponent<IsoCharacterSprite>();
                bool colours = go.GetComponent<CastFigureColours>() != null;
                log.AppendLine($"{name}: active {go.activeInHierarchy}, at ({at.x:0.00}, {at.y:0.00}), " +
                               $"mesh {(mesh ? fig.SkinDef.Id : "NONE")}, visual {(iso != null && iso.Visual != null ? iso.Visual.Id : "none")}" +
                               (colours ? ", person colours" : ""));

                byte[] frame = _stage.Capture();
                Save($"{key}-{name}-game-zoom.png", frame, _stage.Width, _stage.Height);
                Camera cam = _stage.Camera;
                float ppm = _stage.Height / (2f * cam.orthographicSize);
                Vector3 s = cam.WorldToScreenPoint(new Vector3(at.x, at.y, 0f));
                int x0 = Mathf.Clamp(Mathf.RoundToInt(s.x - ppm * CropHalfWidthMetres), 0, _stage.Width - 2);
                int x1 = Mathf.Clamp(Mathf.RoundToInt(s.x + ppm * CropHalfWidthMetres), x0 + 1, _stage.Width);
                int y0 = Mathf.Clamp(Mathf.RoundToInt(s.y - ppm * CropBelowMetres), 0, _stage.Height - 2);
                int y1 = Mathf.Clamp(Mathf.RoundToInt(s.y + ppm * CropAboveMetres), y0 + 1, _stage.Height);
                byte[] crop = Crop(frame, _stage.Width, x0, y0, x1 - x0, y1 - y0);
                Save($"{key}-{name}-3x.png", Scale(crop, x1 - x0, y1 - y0, 3), (x1 - x0) * 3, (y1 - y0) * 3);
            }
            WriteLog($"{key}.txt", log.ToString());
            Debug.Log($"[{PlateDir}] {log}");
            Assert.IsEmpty(missing, "a dressed villager is not in the scene:\n" + log);
        }

        /// <summary>The placed villager: the scene names his GameObject after his NpcDef asset. Inactive ones count.</summary>
        private static GameObject Find(string name)
        {
            foreach (IsoCharacterSprite iso in Object.FindObjectsByType<IsoCharacterSprite>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (iso != null && iso.gameObject.name == name) return iso.gameObject;
            return null;
        }

        private static string Dir()
        {
            string dir = System.Environment.GetEnvironmentVariable("HH_VILLAGER_OUTFIT_PLATE_DIR") is string d && d.Length > 0
                ? d : System.IO.Path.Combine(Application.temporaryCachePath, PlateDir);
            System.IO.Directory.CreateDirectory(dir);
            return dir;
        }

        private static void WriteLog(string name, string text) => System.IO.File.WriteAllText(System.IO.Path.Combine(Dir(), name), text);

        private static byte[] Crop(byte[] rgba, int width, int x0, int y0, int w, int h)
        {
            var o = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                System.Buffer.BlockCopy(rgba, ((y0 + y) * width + x0) * 4, o, y * w * 4, w * 4);
            return o;
        }

        private static byte[] Scale(byte[] rgba, int w, int h, int k)
        {
            var o = new byte[w * k * h * k * 4];
            for (int y = 0; y < h * k; y++)
                for (int x = 0; x < w * k; x++)
                    System.Buffer.BlockCopy(rgba, ((y / k) * w + x / k) * 4, o, (y * w * k + x) * 4, 4);
            return o;
        }

        private static void Save(string name, byte[] rgbaBottomLeft, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgbaBottomLeft);
            tex.Apply();
            string path = System.IO.Path.Combine(Dir(), name);
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
