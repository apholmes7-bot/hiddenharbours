using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>THE PICTURE OF TWO HANDS</b> — owner playtest 2026-12-05: "player animation should grab the correct
    /// item with the free hand, same goes for rods". The MESH figure (the one the game draws) holding a
    /// shovel in one hand and a clam bucket in the other, and the rod with the bucket, at south, east and
    /// west, at the game's native 32 px per metre and as a 4x crop.
    ///
    /// <para><b>Opt-in and GPU-only</b>, like the other plate probes: it needs a graphics device and an
    /// output folder in <c>HH_TWO_HANDS_PLATES</c>, and is skipped otherwise. The hand rules themselves are
    /// pinned headless in <c>TwoHandsFreeHandTests</c>; this is for looking at.</para>
    ///
    /// <para>Built from the SHIPPED fisher, shovel, rod, bucket art and game config, standing on nothing
    /// (no region is loaded), so what is on the plate is the figure and what she holds.</para>
    /// </summary>
    public class TwoHandsCarryPlatePlayTests
    {
        internal const string EnvOutput = "HH_TWO_HANDS_PLATES";
        private const string FisherVisualPath = "Assets/_Project/Data/Characters/FisherIso.asset";
        private const string CarryAnchorsPath = "Assets/_Project/Data/Characters/FisherCarryAnchors.asset";
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private const string ShovelPath = "Assets/_Project/Data/Tools/Shovel.asset";
        private const string RodPath = "Assets/_Project/Data/Tools/Rod.asset";
        private const string RodTier = "cane";

        /// <summary>The game's art scale: 32 pixels to the metre.</summary>
        private const int PxPerMetre = 32;
        /// <summary>Native plate: 96 x 96 px is 3 m square about her.</summary>
        private const int PlatePx = 96;
        private const int CropScale = 4;
        private const float LiftMetres = 0.85f;

        private static readonly (string name, float heading)[] Facings =
        {
            ("south", 180f), ("east", 90f), ("west", 270f), ("southeast", 135f), ("southwest", 225f),
            ("north", 0f), ("northeast", 45f), ("northwest", 315f),
        };

        private readonly List<Object> _spawned = new List<Object>();
        private Camera _cam;
        private RenderTexture _rt;
        private string _out;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            for (int i = _spawned.Count - 1; i >= 0; i--)
                if (_spawned[i] != null) Object.DestroyImmediate(_spawned[i]);
            _spawned.Clear();
            Interactables.Clear();
            GameServices.Reset();
        }

        private static T Load<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            var a = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Assert.Ignore($"SKIPPED, NOT VERIFIED — {path} is not in this tree.");
            return a;
#else
            Assert.Ignore("SKIPPED, NOT VERIFIED — needs the editor's asset database.");
            return null;
#endif
        }

        internal sealed class Fisher
        {
            public GameObject Go;
            public IsoCharacterSprite Character;
            public DeckRiderVisual Rider;
            public CarryHands Hands;
            public GameConfig Config;
        }

        internal Fisher BuildFisher(Vector2 at)
        {
            GameConfig config = Object.Instantiate(Load<GameConfig>(ConfigPath)); _spawned.Add(config);
            config.MeshCharacter = true;
            config.MeshCharacterAshore = true;
            GameServices.Config = config;

            var f = new Fisher { Config = config };
            f.Go = new GameObject("Fisher"); _spawned.Add(f.Go);
            f.Go.transform.position = at;
            SpriteRenderer body = f.Go.AddComponent<SpriteRenderer>();
            f.Character = f.Go.AddComponent<IsoCharacterSprite>();
            f.Character.Configure(Load<CharacterVisualDef>(FisherVisualPath));

            var riderGo = new GameObject("DeckRider");
            riderGo.transform.SetParent(f.Go.transform, false);
            var riderSr = riderGo.AddComponent<SpriteRenderer>();
            riderSr.enabled = false;
            f.Rider = f.Go.AddComponent<DeckRiderVisual>();
            f.Rider.Configure(riderSr, body, f.Character);

            f.Go.AddComponent<PlayerFishingAnimator>();
            var fight = f.Go.AddComponent<RodFightPresenter>();
#if UNITY_EDITOR
            RodStateVisual[] states = HiddenHarbours.App.Editor.RodKitImporter.BuildRodStates(RodTier, out int[] behind);
            fight.Configure(states, behind, null, null, null, null, 0, null, null);
#endif
            f.Hands = f.Go.AddComponent<CarryHands>();
            f.Hands.ConfigureCarryAnchors(Load<CarryAnchorTableDef>(CarryAnchorsPath));
            GameServices.Hands = f.Hands;
            GameServices.CatchHands = f.Hands;
            return f;
        }

        internal CarriableTool Tool(string path, Vector2 at)
        {
            ToolDef def = Load<ToolDef>(path);
            var go = new GameObject($"Tool({def.Id})"); _spawned.Add(go);
            go.transform.position = at;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, go.AddComponent<SpriteRenderer>(), $"{def.Id}#two-hands-plate");
            return tool;
        }

        internal CarriableBucket ClamBucket(Vector2 at, int clams)
        {
#if UNITY_EDITOR
            GameObject go = HiddenHarbours.App.Editor.DevBucketBuilder.Place(null, at, "container.bucket#two-hands-plate");
            _spawned.Add(go);
            var bucket = go.GetComponent<CarriableBucket>();
            for (int i = 0; i < clams; i++)
                bucket.TryAdd(new CatchItem("fish.soft_shell_clam", "Soft-shell Clam", FishCategory.Shellfish,
                                            0.1f, 2, 0.5f, 0.5f, new FreshnessState(1f, 0d, StorageMode.Ambient)));
            EventBus.Publish(new FishCaught(bucket.Items[0]));
            return bucket;
#else
            Assert.Ignore("SKIPPED — needs the editor builders.");
            return null;
#endif
        }

        internal bool PlatesWanted()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED — the two-hands plate needs a graphics device.");
            _out = System.Environment.GetEnvironmentVariable(EnvOutput);
            if (string.IsNullOrEmpty(_out))
                Assert.Ignore($"opt-in plate: set {EnvOutput} to an output folder in the editor's launch shell");
            Directory.CreateDirectory(_out);
            return true;
        }

        internal static IEnumerator Settle(int frames = 4)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        internal void Shoot(Vector2 centre, string name)
        {
            if (_cam == null)
            {
                _rt = new RenderTexture(PlatePx, PlatePx, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
                var camGo = new GameObject("PlateCam"); _spawned.Add(camGo);
                _cam = camGo.AddComponent<Camera>();
                _cam.orthographic = true;
                _cam.orthographicSize = PlatePx * 0.5f / PxPerMetre;
                _cam.nearClipPlane = 1f;
                _cam.farClipPlane = 400f;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0.56f, 0.62f, 0.52f, 1f);
                _cam.allowHDR = false;
                _cam.allowMSAA = false;
                _cam.targetTexture = _rt;
            }
            _cam.transform.position = new Vector3(centre.x, centre.y + LiftMetres, -100f);
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlatePx, PlatePx, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, PlatePx, PlatePx), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                Color[] px = tex.GetPixels();
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = px[i];
                    c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = 1f;
                    px[i] = c.gamma;
                }
                tex.SetPixels(px);
                tex.Apply();
            }
            File.WriteAllBytes(Path.Combine(_out, name + ".png"), tex.EncodeToPNG());

            var big = new Texture2D(PlatePx * CropScale, PlatePx * CropScale, TextureFormat.RGBA32, false);
            Color32[] src = tex.GetPixels32();
            var dst = new Color32[big.width * big.height];
            for (int y = 0; y < big.height; y++)
                for (int x = 0; x < big.width; x++)
                    dst[y * big.width + x] = src[(y / CropScale) * PlatePx + x / CropScale];
            big.SetPixels32(dst);
            big.Apply();
            File.WriteAllBytes(Path.Combine(_out, name + "-4x.png"), big.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(big);
            Debug.Log($"[two-hands-plate] wrote {name} into {_out}");
        }

        private IEnumerator ShootEveryFacing(Fisher f, string prefix, List<string> notes)
        {
            foreach ((string name, float heading) in Facings)
            {
                f.Character.HoldHeading(heading);
                yield return Settle();
                notes.Add($"{prefix}-{name}: slots L={f.Hands.Slots.Left?.DefId ?? "-"} R={f.Hands.Slots.Right?.DefId ?? "-"} " +
                          $"pail mesh {(f.Hands.PailMesh != null && f.Hands.PailMesh.Drawing)} " +
                          $"tool mesh {(f.Hands.ToolMesh != null && f.Hands.ToolMesh.Drawing)} " +
                          $"rod socket {f.Hands.HeldFightRodSocket ?? "-"}" + RodNote(f));
                if (f.Hands.HeldFightRodSocket != null)
                {
                    HeldRodMesh rod = f.Go.GetComponent<RodFightPresenter>().MeshRod;
                    Assert.IsNotNull(rod, $"{prefix}-{name}: no rod mesh");
                    Assert.IsTrue(rod.Drawing, $"{prefix}-{name}: the rod is drawn");
                    Assert.IsFalse(rod.Stowed, $"{prefix}-{name}: the rod is in his hand, not slung on his back");
                }
                Shoot(f.Go.transform.position, $"{prefix}-{name}");
            }
        }

        private static string RodNote(Fisher f)
        {
            HeldRodMesh rod = f.Go.GetComponent<RodFightPresenter>()?.MeshRod;
            if (rod == null) return "";
            DeckRiderMeshPresenter p = f.Go.GetComponent<DeckRiderMeshPresenter>();
            Transform facet = p != null && p.AshoreFigure != null ? p.AshoreFigure.FacetTransform : null;
            string frame = facet == null ? "" : $" facet up {facet.TransformVector(Vector3.forward)} fwd {facet.TransformVector(Vector3.up)}";
            return $" rod drawn {rod.Drawing} stowed {rod.Stowed} carried {rod.Carried} pitch {rod.LastCarriedPitch} flipped {rod.PairYawFlipped} handOut {rod.LastHandOutX:F3} tip-feet {(rod.TipWorld - (Vector2)f.Go.transform.position)}{frame}";
        }

        [UnityTest]
        public IEnumerator Plate_ShovelAndClamBucket_AndRodAndClamBucket_SouthEastWest()
        {
            PlatesWanted();
            var notes = new List<string>();

            Fisher f = BuildFisher(Vector2.zero);
            CarriableTool shovel = Tool(ShovelPath, new Vector2(0.2f, 0f));
            CarriableBucket bucket = ClamBucket(new Vector2(0.3f, 0f), clams: 8);
            yield return Settle();

            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(shovel), "she takes the shovel");
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(bucket), "and the bucket in the other hand");
            yield return Settle();
            Assert.IsNotNull(f.Go.GetComponent<DeckRiderMeshPresenter>(), "the mesh figure draws her ashore");
            yield return ShootEveryFacing(f, "A-shovel-right-bucket-left", notes);

            // The other way round: the bucket first, so it takes the right hand and the shovel the left.
            f.Hands.TryPlace(shovel);
            f.Hands.TryPlace(bucket);
            yield return Settle();
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(bucket));
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(shovel));
            yield return ShootEveryFacing(f, "B-bucket-right-shovel-left", notes);

            // The rod with the bucket (rod first: right hand), and the rod taken into the free left hand.
            f.Hands.TryPlace(shovel);
            f.Hands.TryPlace(bucket);
            shovel.gameObject.SetActive(false);
            CarriableTool rod = Tool(RodPath, new Vector2(0.2f, 0f));
            yield return Settle();
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(rod));
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(bucket));
            yield return ShootEveryFacing(f, "C-rod-right-bucket-left", notes);

            f.Hands.TryPlace(rod);
            f.Hands.TryPlace(bucket);
            yield return Settle();
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(bucket));
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(rod));
            yield return ShootEveryFacing(f, "D-bucket-right-rod-left", notes);

            File.WriteAllLines(Path.Combine(_out, "notes.txt"), notes);
        }

        /// <summary>
        /// At the helm and at the oars his hands are on the wheel and the looms, so what he carries is put
        /// away (<see cref="GameConfig.CarriedStowModes"/>): the shovel and the bucket are not drawn, the rod
        /// rides his back. Then free again, each is back in the hand it was in.
        /// </summary>
        [UnityTest]
        public IEnumerator Plate_HelmAndOars_PutTheHeldThingsAway_AndGiveThemBack()
        {
            PlatesWanted();
            var notes = new List<string>();

            Fisher f = BuildFisher(Vector2.zero);
            CarriableTool shovel = Tool(ShovelPath, new Vector2(0.2f, 0f));
            CarriableBucket bucket = ClamBucket(new Vector2(0.3f, 0f), clams: 8);
            yield return Settle();
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(shovel));
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(bucket));
            CarryHandSide shovelHand = f.Hands.Slots.SideOf(shovel), bucketHand = f.Hands.Slots.SideOf(bucket);
            yield return Settle();

            yield return ShootStance(f, CharacterStance.Helm, "E-helm-shovel-bucket", notes);
            yield return ShootStance(f, CharacterStance.Oars, "F-oars-shovel-bucket", notes);
            Assert.AreEqual(shovelHand, f.Hands.Slots.SideOf(shovel), "the shovel is back in the same hand");
            Assert.AreEqual(bucketHand, f.Hands.Slots.SideOf(bucket), "the bucket is back in the same hand");

            f.Hands.TryPlace(shovel);
            shovel.gameObject.SetActive(false);
            CarriableTool rod = Tool(RodPath, new Vector2(0.2f, 0f));
            yield return Settle();
            Assert.AreEqual(CarryRefusal.None, f.Hands.TryPickUp(rod));
            yield return ShootStance(f, CharacterStance.Helm, "G-helm-rod-bucket", notes);
            yield return ShootStance(f, CharacterStance.Oars, "H-oars-rod-bucket", notes);

            File.WriteAllLines(Path.Combine(_out, "notes-helm-oars.txt"), notes);
        }

        private IEnumerator ShootStance(Fisher f, CharacterStance stance, string prefix, List<string> notes)
        {
            foreach ((string name, float heading) in Facings)
            {
                f.Character.Stance = stance;
                f.Character.HoldHeading(heading);
                yield return Settle();
                f.Character.Stance = stance;
                yield return null;
                Assert.IsTrue(f.Hands.HeldItemsStowed, $"{prefix}-{name}: the {stance} stows what he holds");
                notes.Add($"{prefix}-{name}: stowed {f.Hands.HeldItemsStowed} drawn stance {f.Character.DrawnStance} " +
                          $"slots L={f.Hands.Slots.Left?.DefId ?? "-"} R={f.Hands.Slots.Right?.DefId ?? "-"} " +
                          $"pail mesh {(f.Hands.PailMesh != null && f.Hands.PailMesh.Drawing)} " +
                          $"tool mesh {(f.Hands.ToolMesh != null && f.Hands.ToolMesh.Drawing)}");
                Shoot(f.Go.transform.position, $"{prefix}-{name}");
            }
            f.Character.Stance = CharacterStance.Free;
            yield return Settle();
            Assert.IsFalse(f.Hands.HeldItemsStowed, $"{prefix}: free again");
        }
    }
}
