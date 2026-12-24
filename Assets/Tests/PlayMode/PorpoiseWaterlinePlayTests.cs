using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>Test-only cross section, overlapping a real dory sprite on purpose to test occlusion.
    /// No fixture sprite or height texture is saved in the player.</summary>
    public class PorpoiseWaterlinePlayTests
    {
        readonly List<Object> _made = new List<Object>();
        T Keep<T>(T o) where T : Object { _made.Add(o); return o; }

        Texture2D Cell(Color32 tint, bool heights)
        {
            var tex = Keep(new Texture2D(60, 58, TextureFormat.RGBA32, false, heights));
            tex.filterMode = FilterMode.Point;
            var pixels = new Color32[60 * 58];
            for (int y = 0; y < 58; y++)
                for (int x = 0; x < 60; x++)
                {
                    float u = (x - 30) / 25f, v = (y - 41) / 6f;
                    bool fin = x >= 25 && x <= 32 && y >= 44 && y <= 51 - (x - 25);
                    if (u*u + v*v > 1 && !fin) continue;
                    byte red = (byte)Mathf.RoundToInt(255 * (1 + (y - 41) / (32 * IsoGround.HeightScale)) / 1.6f);
                    pixels[y * 60 + x] = heights ? new Color32(red, 0, 0, 255) : tint;
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        Sprite Coat(Color32 tint) => Keep(Sprite.Create(Cell(tint, false), new Rect(0, 0, 60, 58),
            new Vector2(.5f, 41f / 58), 32, 0, SpriteMeshType.FullRect));

        // How high the game draws a swell over deep water: by the rule of the hulls and of the animals,
        // not by the tide's. The island's own sea says it where the island is loaded.
        static float Lift(float swell)
        {
            if (!DisplacedSea.TryGet(out DisplacedSeaState sea))
                sea = new DisplacedSeaState(AssetDatabase.LoadAssetAtPath<GameConfig>(
                    "Assets/_Project/Data/Config/GameConfig.asset").WaveExaggeration, ShoreFadeMath.MinBandMeters);
            return ShoreFadeMath.DisplacedHeight(swell, float.MaxValue, sea.ShoreFadeBandMeters, sea.Exaggeration);
        }

        [UnityTest]
        public IEnumerator RollAgainstDory()
        {
            string output = System.Environment.GetEnvironmentVariable("HH_SWIM_PLATES");
            bool grab = !string.IsNullOrEmpty(output) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            Camera cam = null;
            RenderTexture target = null;
            Vector2 centre = new Vector2(245, -66);
            if (grab)
            {
                Directory.CreateDirectory(output);
                yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
                for (int i = 0; i < 5; i++) yield return null;
                Assert.IsTrue(WildlifePresences.IsOpen("region.st_peters"), "The island anchor must open its swimming route");
                var follow = Object.FindAnyObjectByType<CameraFollow>();
                cam = follow != null ? follow.GetComponent<Camera>() : Camera.main;
                Assert.IsNotNull(cam);
                if (follow != null) follow.enabled = false;
                if (cam.TryGetComponent(out PixelPerfectCamera ppc)) ppc.enabled = false;
                cam.transform.position = new Vector3(centre.x, centre.y, -10);
                cam.orthographicSize = 5.625f;
                target = Keep(new RenderTexture(640, 360, 24));
                target.Create();
                cam.targetTexture = target;
                if (GameServices.Clock != null)
                {
                    GameServices.Clock.SeekTo(750);
                    GameServices.Clock.IsPaused = true;
                }
            }

            var root = Keep(new GameObject("Swimmer plate"));
            var dory = root.AddComponent<SpriteRenderer>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Boats/DoryIso.png"))
                if (o is Sprite s && s.name == "DoryIso_0") dory.sprite = s;
            Assert.IsNotNull(dory.sprite);
            dory.sortingOrder = SwimmerPicture.Order(centre.y);
            var shader = Resources.Load<Shader>("SwimmerWaterline");
            var picture = new SwimmerPicture(root.transform, Keep(new Material(shader)), 0);
            var frame = new SwimFrame
            {
                Above = Coat(new Color32(44, 51, 62, 255)), Under = Coat(new Color32(53, 113, 124, 255)),
                Height = Cell(default, true), Zero = -1, Range = 1.6f
            };
            Debug.Log($"[waterline] a swell of 30 cm is drawn {100 * Lift(.3f):F0} cm high, the island's sea {DisplacedSea.IsActive}");
            var clip = Resources.Load<SeaMammalDef>("SeaMammals/HarbourPorpoise").Roll;
            foreach (float wave in new[] { 0f, .3f, .6f })
                for (int f = -1; f < clip.Depth.Length; f++)
                {
                    float swell = wave * Mathf.Cos((f - 3) * Mathf.PI / 8);
                    Vector2 rise = Vector2.up * Lift(swell);
                    root.transform.position = centre + rise;
                    Vector2 plan = centre + new Vector2(3 + f * .25f, 0);
                    if (f < 0) picture.Hide();
                    else
                    {
                        picture.Draw(frame, plan, plan + rise, (float)clip.Depth[f]);
                        Assert.AreEqual(-3, picture.Under.sortingOrder);
                        Assert.AreEqual(160, ((Color32)picture.Under.color).a);
                        Assert.AreEqual(dory.sortingOrder, picture.Back.sortingOrder);
                        Assert.AreEqual(plan.y + rise.y + SwimmerPicture.Shift((float)clip.Depth[f], 0),
                            picture.Back.transform.position.y, .0001);
                    }
                    if (grab) yield return Grab(target, Path.Combine(output,
                        $"roll-{Mathf.RoundToInt(wave*100):00}cm-" + (f < 0 ? "before" : $"frame-{f}") + ".png"));
                }

            foreach (int tide in new[] { -2, 0, 2 })
                foreach (int side in new[] { -1, 0, 1 })
                {
                    var plan = centre + new Vector2(side == 0 ? 3 : .5f, side * .5f);
                    var lift = Vector2.up * TidalRide.ScreenRise(tide, 0);
                    root.transform.position = centre + lift;
                    picture.Draw(frame, plan, plan + lift, 0);
                    Assert.AreEqual(dory.sortingOrder - 2 * side, picture.Back.sortingOrder);
                    Assert.AreEqual(plan.y - centre.y, picture.Back.transform.position.y - root.transform.position.y, .0001);
                    if (grab) yield return Grab(target, Path.Combine(output, $"tide-{tide}-offset-{side}.png"));
                }
            picture.Hide();
            var animal = Resources.Load<SeaMammalDef>("SeaMammals/HarbourPorpoise");
            foreach (float wave in new[] { 0f, .3f, .6f })
            {
                picture.Hide();
                for (int f = -1; f <= 9; f++)
                {
                    float swell = wave * Mathf.Cos((f - 3) * Mathf.PI / 8);
                    Vector2 lift = Vector2.up * Lift(swell);
                    root.transform.position = centre + lift;
                    if (f >= 0)
                    {
                        bool roll = f < 8;
                        var stroke = roll ? animal.Roll : animal.Travel;
                        int index = roll ? f : f - 8;
                        var pose = new SwimPose
                        {
                            Position = new SwimPoint(centre.x + 5 + f * animal.Cruise * .175, centre.y),
                            Stroke = roll ? SwimStroke.Roll : SwimStroke.Travel,
                            Depth = stroke.Depth[index], Heading = System.Math.PI * .5, Frame = index,
                            Left = stroke.Seconds - index * .175
                        };
                        picture.DrawAnimal(animal, pose, pose.Position.World + lift, f * .175);
                        Assert.AreEqual(roll, picture.Back.enabled);
                        Assert.IsNotNull(picture.Under.sprite);
                        Assert.AreEqual(centre.y + lift.y, picture.Under.transform.position.y, .001);
                    }
                    if (grab && (wave < .6f || f == 3))
                        yield return Grab(target, Path.Combine(output, $"porpoise-{wave*100:00}cm-{f}.png"));
                }
            }
            picture.Hide();
            root.transform.position = centre;
            foreach (int side in new[] { -1, 1 })
            {
                var plan = centre + new Vector2(.65f, side * .5f);
                picture.Draw(clip.Picture(System.Math.PI * .5, 3), plan, plan, (float)clip.Depth[3]);
                Assert.AreEqual(dory.sortingOrder - side * 2, picture.Back.sortingOrder);
                if (grab) yield return Grab(target, Path.Combine(output, side < 0 ? "in-front.png" : "behind.png"));
            }
            if (cam != null) cam.targetTexture = null;
        }

        internal static IEnumerator Grab(RenderTexture target, string path)
        {
            for (int wait = 0; wait < 3; wait++) yield return null;
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            Object.DestroyImmediate(pixels);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (var obj in _made) if (obj != null) Object.DestroyImmediate(obj);
            _made.Clear();
            var scene = SceneManager.GetSceneByName("StPeters");
            if (scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Swimmer cleanup"));
                yield return SceneSettle.Unload(scene);
                GameServices.Reset();
            }
        }
    }
}
