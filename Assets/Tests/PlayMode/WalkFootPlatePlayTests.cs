#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
        // Fixed camera. Measure both contacts of a complete stride at 60 Hz, including
        // motion between keys. The ankle is a rigid point on the boot. Use the actual
        // drawn matrix (including pixel snap), projected back to 32 art pixels/metre.
        [UnityTest]
        public IEnumerator StPeters_WalkFootDrift()
        {
            RequireAGraphicsDevice();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            HoldTheMood();
            var held = GameServices.Environment;
            var tyres = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(x => x.name == "Fitting_tyre" && x.gameObject.scene.name == StPeters)
                .OrderBy(x => x.transform.position.x).ToArray();
            Assert.GreaterOrEqual(tyres.Length, 2);
            Vector3 mid = (tyres.First().transform.position + tyres.Last().transform.position) / 2;
            mid.y += HiddenHarbours.App.Editor.StPetersLandingLayout.StandingInset;
            mid.z = 0;
            string folder = Path.GetFullPath("Evidence~/walk-foot");
            Directory.CreateDirectory(folder);
            string csv = Path.Combine(folder, "drift.csv");
            File.WriteAllText(csv, "skin,mode,heading,metresPerSecond,leftPx,rightPx\n");
            string[] ids = { "fisher", "aunt_ginny", "basil", "rose_macisaac" };
            float[] speeds = { 3f, 1f, 0.95f, 1.2f };
            var figures = new IsoCharacterFigureRenderer[ids.Length];
            var bodies = new SpriteRenderer[ids.Length];
            var skins = new CharacterSkinDef[ids.Length];
            try
            {
                yield return LandingPropsTide(held, 1f);
                yield return PinTheHour(12.5f, ClearRunSeconds);
                LandingPropsCamera(mid + Vector3.up * 0.7f, 3.5f);
                for (int i = 0; i < ids.Length; ++i)
                {
                    var skin = skins[i] = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(
                        $"Assets/_Project/Data/Characters/Skin/{ids[i]}.asset");
                    var go = new GameObject(ids[i]);
                    _spawned.Add(go);
                    var body = bodies[i] = go.AddComponent<SpriteRenderer>();
                    body.sortingOrder = tyres[0].sortingOrder + 1;
                    var figure = figures[i] = go.AddComponent<IsoCharacterFigureRenderer>();
                    figure.IsCastFigure = true;
                    figure.Configure(skin);
                    Assert.IsTrue(figure.EnterAshore(body));
                    foreach (string mode in new[] { "walk", "slow", "carry" })
                    for (int heading = 0; heading < 360; heading += 45)
                    {
                        float speed = mode == "slow" ? 0.6f : mode == "carry" ? 0.8f : speeds[i];
                        string state = mode == "carry" ? "walk_buckets" : "walk";
                        Assert.IsTrue(skin.TryGetClip(state, out var clip));
                        Vector3 direction = Quaternion.AngleAxis(-heading, Vector3.forward) * Vector3.up;
                        direction.y *= IsoGround.GroundDepthScale;
                        figure.SetAshoreYaw(-heading);
                        int previous = -1, contacts = 0;
                        var drift = new float[2];
                        Vector2 start = default;
                        for (int tick = 0; tick < 600; tick++)
                        {
                            double t = tick / 60d;
                            go.transform.position = mid + direction * (speed * (float)t);
                            figure.EnterAshore(body);
                            int frame = WalkSample(figure, clip, t);
                            if (previous != frame && FootPlants.IsPlantFrame(frame, clip.FrameCount, out bool left)
                                && (contacts > 0 || left))
                            {
                                if (++contacts == 3) break;
                                start = Ankle(left);
                            }
                            previous = frame;
                            if (contacts > 0)
                                drift[contacts - 1] = Mathf.Max(drift[contacts - 1],
                                    (Ankle(contacts == 1) - start).magnitude);
                        }
                        Assert.AreEqual(3, contacts);
                        File.AppendAllText(csv, System.FormattableString.Invariant(
                            $"{ids[i]},{mode},{heading},{speed},{drift[0]:F4},{drift[1]:F4}\n"));

                        Vector2 Ankle(bool left)
                        {
                            int bone = skin.IndexOfBone(left ? RowingPoseSolver.FootLId : RowingPoseSolver.FootRId);
                            Assert.IsTrue(figure.TryBonePoint(bone, out var point));
                            Vector3 p = figure.FacetRenderer.transform.TransformPoint(point);
                            return (Vector2)_cam.WorldToViewportPoint(p) * new Vector2(_cam.aspect, 1f)
                                * (_cam.orthographicSize * 2 * FigurePixelGrid.ArtPixelsPerMetre);
                        }
                    }
                }

                yield return ShadersReady();
                for (int tick = 0; tick <= 24; tick++)
                {
                    double t = tick / 20d;
                    for (int i = 0; i < ids.Length; i++)
                    {
                        var figure = figures[i];
                        figure.transform.position = mid + Vector3.right * ((i - 1.5f) * 1.45f + 0.6f * ((float)t - 0.6f));
                        figure.EnterAshore(bodies[i]);
                        figure.SetAshoreYaw(-90f);
                        skins[i].TryGetClip("walk", out var clip);
                        WalkSample(figure, clip, t);
                    }
                    yield return null;
                    yield return null;
                    yield return null;
                    var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                    image.LoadRawTextureData(Capture());
                    image.Apply();
                    File.WriteAllBytes(Path.Combine(folder, $"east-{tick:D2}.png"), image.EncodeToPNG());
                    Object.DestroyImmediate(image);
                }
            }
            finally
            {
                foreach (var f in figures) if (f) f.LeaveAshore();
                GameServices.Environment = held;
                LandingPropsReleaseCamera();
            }
        }

        static int WalkSample(IsoCharacterFigureRenderer figure, CharacterSkinDef.SkinClip clip, double t)
        {
            int frame = CharacterSkinPose.FrameFor(clip, 0, t, 0d);
            Assert.IsTrue(figure.SetLocomotionPose(clip.StateKey, ref frame, default, t));
            return frame;
        }
    }
}
#endif
