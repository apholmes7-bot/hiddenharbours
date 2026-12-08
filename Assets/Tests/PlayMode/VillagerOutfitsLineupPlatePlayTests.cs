using System.Collections;
using System.Collections.Generic;
using System.Text;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The 25 villagers in their own outfits, at the game camera</b>: St Peters at noon, every villager build
    /// stood in two rows on the wharf deck through the shipped path (an <see cref="IsoCharacterSprite"/> wearing the
    /// build's visual, the <see cref="NpcFigureStand"/> that asks for the mesh figure, and
    /// <see cref="CastFigureColours"/> where the villager-outfits step would place it), Basil and Hubert at the end
    /// of the second row for reference. One plate at the game's own zoom, and each row cropped and scaled 3x.
    ///
    /// <para><b>Opt-in.</b> Runs only with <c>HH_VILLAGER_OUTFIT_PLATES=1</c> in the editor's launch shell (and a
    /// graphics device); otherwise it is ignored before its first yield. Plates land in
    /// <c>temporaryCachePath/villager-outfits-lineup/</c>. St Peters is the start scene, so the shell is cleared
    /// with <see cref="ShellFlow.Reset"/>, never <c>StartNewGame()</c>.</para>
    /// </summary>
    public class VillagerOutfitsLineupPlatePlayTests
    {
        private const string EnvGate = "HH_VILLAGER_OUTFIT_PLATES";
        private const string PlateDir = "villager-outfits-lineup";
        private const string BuildsFolder = "Assets/_Project/Data/Characters/VillagerBuilds";
        private const float NoonHour = 12f;
        /// <summary>The rows stand on the wharf deck the player starts on: west of him, where the deck runs on, and close
        /// enough together that both rows fit between its edges.</summary>
        private static readonly Vector2 FromPlayerMetres = new Vector2(-6f, -0.2f);
        private const float SpacingMetres = 1.2f, RowGapMetres = 1.7f;
        private const int SettleFrames = 45;

        /// <summary>The audit's order (docs/art/villager-outfit-audit.md), Hubert's row left out: he is the reference.</summary>
        private static readonly string[] RowA =
        {
            "AuntGinny", "HectorBernard", "RoseMacIsaac", "MargueriteLeBlanc", "EileenDoiron", "JuniorPoirier",
            "MoniqueLandry", "AngusGillis", "TheresaGillis", "DougieMacNeil", "ReneChiasson", "PaulLandry", "AlbanDoucet",
        };
        private static readonly string[] RowB =
        {
            "OdileMarchand", "WendellArsenault", "ClaudetteBoudreau", "LionelCormier", "BernadettePitre", "LeoArsenault",
            "YvetteDoiron", "MarieGallant", "CelesteBernard", "AlmaBoudreau", "RossMacDonald", "DanPeters",
        };
        /// <summary>The references, after a gap: the two cast outfits main already carries.</summary>
        private static readonly (string Name, string Build)[] References =
        {
            ("Basil", "Assets/_Project/Data/Characters/Builds/BasilBuild.asset"),
            ("Hubert", "Assets/_Project/Data/Characters/Builds/HubertBuild.asset"),
        };

        private WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        [UnityTest]
        public IEnumerator Plate_TheVillagersInTheirOwnOutfits_StPetersNoon()
        {
            if (System.Environment.GetEnvironmentVariable(EnvGate) != "1")
                Assert.Ignore($"opt-in plate: set {EnvGate}=1 in the editor's launch shell to take it");
            WharfNightStage.RequireAGraphicsDevice();

            _stage = new WharfNightStage("StPeters", PlateDir);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            yield return _stage.SetNight(NoonHour);
            Time.timeScale = 1f;

            var walk = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk, "harness: no player in St Peters");
            Vector2 centre = (Vector2)walk.transform.position + FromPlayerMetres;

            var log = new StringBuilder();
            var stood = new List<(string name, NpcFigureStand stand, Vector2 at)>();
            void Row(IList<(string name, CharacterBuildDef build)> people, float y, float extraGapAt = -1f)
            {
                float width = (people.Count - 1) * SpacingMetres + (extraGapAt >= 0f ? SpacingMetres : 0f);
                float x = centre.x - width * 0.5f;
                for (int i = 0; i < people.Count; i++)
                {
                    if (i == (int)extraGapAt) x += SpacingMetres;
                    var at = new Vector2(x + i * SpacingMetres, y);
                    stood.Add((people[i].name, Stand(people[i].name, people[i].build, at, log), at));
                }
            }

            var a = new List<(string, CharacterBuildDef)>();
            foreach (string n in RowA) a.Add((n, Load(BuildsFolder + "/" + n + "Build.asset")));
            var b = new List<(string, CharacterBuildDef)>();
            foreach (string n in RowB) b.Add((n, Load(BuildsFolder + "/" + n + "Build.asset")));
            foreach (var r in References) b.Add((r.Name, Load(r.Build)));
            Row(a, centre.y + RowGapMetres * 0.5f);
            Row(b, centre.y - RowGapMetres * 0.5f, RowB.Length);

            for (int i = 0; i < SettleFrames; i++) yield return null;
            yield return _stage.FrameOn(centre);

            int meshes = 0;
            foreach (var s in stood)
            {
                var presenter = s.stand.GetComponent<CharacterFigurePresenter>();
                IsoCharacterFigureRenderer fig = presenter != null ? presenter.AshoreFigure : null;
                bool drawn = fig != null && fig.isActiveAndEnabled && fig.IsConfigured;
                if (drawn) meshes++;
                log.AppendLine($"{s.name}: mesh {(drawn ? fig.SkinDef.Id : "NONE")}");
            }

            byte[] frame = _stage.Capture();
            SavePng("lineup-game-zoom.png", frame, _stage.Width, _stage.Height);

            // Each row cropped round its figures from the same frame, then 3x nearest-neighbour.
            Camera cam = _stage.Camera;
            float ppm = _stage.Height / (2f * cam.orthographicSize);
            foreach (var (rowName, first, count) in new[] { ("row-a", 0, RowA.Length), ("row-b", RowA.Length, stood.Count - RowA.Length) })
            {
                Vector3 l = cam.WorldToScreenPoint(stood[first].at), r = cam.WorldToScreenPoint(stood[first + count - 1].at);
                int x0 = Mathf.Clamp(Mathf.RoundToInt(l.x - ppm * 0.8f), 0, _stage.Width - 1);
                int x1 = Mathf.Clamp(Mathf.RoundToInt(r.x + ppm * 0.8f), x0 + 1, _stage.Width);
                int y0 = Mathf.Clamp(Mathf.RoundToInt(l.y - ppm * 0.4f), 0, _stage.Height - 1);
                int y1 = Mathf.Clamp(Mathf.RoundToInt(l.y + ppm * 2.4f), y0 + 1, _stage.Height);
                byte[] crop = Crop(frame, _stage.Width, x0, y0, x1 - x0, y1 - y0);
                SavePng($"lineup-{rowName}-3x.png", Scale(crop, x1 - x0, y1 - y0, 3), (x1 - x0) * 3, (y1 - y0) * 3);
            }
            Debug.Log($"[{PlateDir}] {stood.Count} figures, {meshes} drawn as meshes, {ppm:0.0} px/m at the game zoom:\n{log}");
            Assert.AreEqual(stood.Count, meshes, "a villager is not drawn as a mesh:\n" + log);
        }

        private static CharacterBuildDef Load(string path)
        {
            var build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>(path);
            Assert.IsNotNull(build, "harness: no build at " + path);
            Assert.IsNotNull(build.Visual, "harness: " + path + " has no visual");
            return build;
        }

        private NpcFigureStand Stand(string name, CharacterBuildDef build, Vector2 at, StringBuilder log)
        {
            var go = _stage.Track(new GameObject("Lineup_" + name));
            go.SetActive(false);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = YSortSprite.OrderFor(at.y, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                                                   SortingBands.DecorFloor, SortingBands.DecorCeiling);
            var iso = go.AddComponent<IsoCharacterSprite>();
            iso.Configure(build.Visual);
            string over = StPetersLayerRefresh.EditorVillagerOutfitAssets.RepaintBaseFor(build);
            if (over != null) go.AddComponent<CastFigureColours>().Configure(build, over);
            var stand = go.AddComponent<NpcFigureStand>();
            log.AppendLine($"{name}: build {build.Id}, preset {build.Preset}, visual {build.Visual.Id}" +
                           (over != null ? $", paints over {over}" : "") + $" at ({at.x:0.00}, {at.y:0.00})");
            go.SetActive(true);
            return stand;
        }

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

        private static void SavePng(string name, byte[] rgbaBottomLeft, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgbaBottomLeft);
            tex.Apply();
            // HH_VILLAGER_OUTFIT_PLATE_DIR sends the plates to a folder of the run's own: temporaryCachePath is
            // shared by every worktree of the project.
            string dir = System.Environment.GetEnvironmentVariable("HH_VILLAGER_OUTFIT_PLATE_DIR") is string d && d.Length > 0
                ? d : System.IO.Path.Combine(Application.temporaryCachePath, PlateDir);
            System.IO.Directory.CreateDirectory(dir);
            string path = System.IO.Path.Combine(dir, name);
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[{PlateDir}] plate written: {path}");
        }
    }
}
