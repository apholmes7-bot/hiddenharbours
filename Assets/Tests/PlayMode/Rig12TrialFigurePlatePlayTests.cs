using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    // The character rig 12 trial (2026-12-09): the shipped fisher, nan and boy (rig 10.3) each beside their
    // trial skin from rig 12.4 (Data/Characters/SkinNext/*_rig12), in the game's own view on the St Peters
    // landing, at noon and just before sunset, standing and mid-stride, at game zoom (32 px/m) and a 3x
    // close-up. A plate, not a gate: it writes PNGs and one stacked sheet under Evidence~ (never committed)
    // and asserts only that all six figures drew from the defs it names. Temporary figures only; no scene,
    // placement, table or production consumer is changed, so who anyone is in the game stays as it is.
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        [UnityTest] public IEnumerator StPeters_Rig13DistanceWalk()
        {
            RequireAGraphicsDevice();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            HoldTheMood();
            bool live = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-castActivities") >= 0;
            string folder = Path.GetFullPath(live ? "Evidence~/character-rig-13-live" : "Evidence~/character-rig-13-walk");
            Directory.CreateDirectory(folder);
            var tyres = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(x => x.name == "Fitting_tyre" && x.gameObject.scene.name == StPeters)
                .OrderBy(x => x.transform.position.x).ToArray();
            Assert.GreaterOrEqual(tyres.Length, 2);
            Vector3 mid = (tyres[0].transform.position + tyres[^1].transform.position) * .5f;
            mid.y += HiddenHarbours.App.Editor.StPetersLandingLayout.StandingInset;
            var held = GameServices.Environment;
            var figures = new List<(IsoCharacterFigureRenderer body, Vector3 origin, Vector3 direction, float step)>();
            try
            {
                yield return LandingPropsTide(held, 1f);
                yield return PinTheHour(12f, ClearRunSeconds);
                int column = 0;
                var subjects = live ? new[] { "fisher", "bernadette_pitre", "lionel_cormier" }
                                    : new[] { "fisher", "nan", "boy" };
                foreach (string preset in subjects)
                foreach (int rig in new[] { 12, 13 })
                {
                    var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(
                        $"Assets/_Project/Data/Characters/SkinNext/{preset}_rig{rig}.asset");
                    var cycle = new WalkCycle(skin, new RowingPoseSolver(skin.Bones), new Matrix4x4[skin.BoneCount]);
                    for (int i = 0; i < 8; i++)
                    {
                        var go = new GameObject("Stride " + skin.Id);
                        _spawned.Add(go);
                        var sprite = go.AddComponent<SpriteRenderer>();
                        sprite.sortingOrder = tyres[0].sortingOrder + 1;
                        var body = go.AddComponent<IsoCharacterFigureRenderer>();
                        body.Configure(skin);
                        Assert.IsTrue(body.EnterAshore(sprite));
                        float angle = i * 45f;
                        body.SetAshoreYaw(angle);
                        Vector3 direction = Quaternion.AngleAxis(angle, Vector3.forward) * Vector3.up;
                        direction.y *= IsoGround.GroundDepthScale;
                        Vector3 origin = mid + new Vector3((i % 4 - 1.5f) * 6f + (column - 2.5f) * .82f,
                            (i < 4 ? 1 : -1) * .9f + .36f, 0);
                        figures.Add((body, origin, direction, cycle.StepMetres));
                    }
                    column++;
                }
                yield return ShadersReady();
                LandingPropsCamera(mid + Vector3.up * .8f, 14f);
                // Enter on the half step. Advance by one eighth of the loop per sample.
                for (int tick = 0; tick < 7; tick++)
                {
                    foreach (var f in figures)
                    {
                        f.body.transform.position = f.origin + f.direction * (f.step * ((tick - 4) / 4f));
                        int frame = 0;
                        Assert.IsTrue(f.body.SetLocomotionPose("walk", ref frame, default, tick * .11d));
                    }
                    yield return null; yield return null; yield return null;
                    if (tick < 2) continue;
                    var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                    image.LoadRawTextureData(Capture()); image.Apply();
                    File.WriteAllBytes(Path.Combine(folder, $"stride-{tick - 2}.png"), image.EncodeToPNG());
                    Object.DestroyImmediate(image);
                }
            }
            finally
            {
                foreach (var f in figures) f.body.LeaveAshore();
                GameServices.Environment = held;
                LandingPropsReleaseCamera();
            }
        }

        [UnityTest] public IEnumerator StPeters_Rig13TrialFigures_BesideRig12() =>
            TrialFigures(true);

        const string Rig12TrialPlates = "Evidence~/character-rig-12-trial/plates";

        [UnityTest] public IEnumerator StPeters_Rig12TrialFigures_ShippedBesideTrial() =>
            TrialFigures(false);

        IEnumerator TrialFigures(bool rig13)
        {
            RequireAGraphicsDevice(); yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            string folder = Path.GetFullPath(rig13 ? "Evidence~/character-rig-13-trial/plates" : Rig12TrialPlates); Directory.CreateDirectory(folder);
            string numbers = Path.Combine(folder, "figures-numbers.txt"); File.WriteAllText(numbers, "");
            var held = GameServices.Environment;

            // Pairs, shipped then trial, left to right.
            string[] presets = { "fisher", "nan", "boy" };
            var paths = new List<string>(); var revisions = new List<string>();
            foreach (string p in presets)
            {
                if (!rig13)
                {
                    paths.Add($"Assets/_Project/Data/Characters/Skin/{p}.asset"); revisions.Add("10.3");
                }
                paths.Add($"Assets/_Project/Data/Characters/SkinNext/{p}_rig12.asset"); revisions.Add("12.4");
                if (rig13)
                {
                    paths.Add($"Assets/_Project/Data/Characters/SkinNext/{p}_rig13.asset"); revisions.Add("13.0");
                }
            }
            var skins = paths.Select(p => AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(p)).ToArray();
            for (int i = 0; i < skins.Length; i++)
            {
                Assert.IsNotNull(skins[i], paths[i]);
                Assert.AreEqual(revisions[i], skins[i].SourceRigRevision, paths[i]);
            }

            var tyres = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(x => x.name == "Fitting_tyre" && x.gameObject.scene.name == StPeters)
                .OrderBy(x => x.transform.position.x).ToArray();
            Assert.GreaterOrEqual(tyres.Length, 2, "the pier carries fender strings at both ends of its face");
            float inset = HiddenHarbours.App.Editor.StPetersLandingLayout.StandingInset;
            Vector3 mid = (tyres[0].transform.position + tyres[tyres.Length - 1].transform.position) / 2;
            const float pairSpacing = 2.2f, withinPair = 0.9f, figureHeight = 1.8f;
            float gameHeight = 14f, closeUp = rig13 ? 4f : 3f;   // 448 px over 14 m is the game's 32 px/m
            var daylight = DaylightHours.Shared;
            float sunset = (daylight != null ? daylight.SunsetHour : DaylightHours.DefaultSunsetHour) - 0.25f;

            var figures = new IsoCharacterFigureRenderer[skins.Length];
            var sheet = new List<Texture2D>();
            void Save(string name)
            {
                var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                image.LoadRawTextureData(Capture()); image.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                sheet.Add(image);
            }
            try
            {
                for (int i = 0; i < skins.Length; i++)
                {
                    int pair = i / 2, side = i % 2;
                    var go = new GameObject("TrialFigure_" + skins[i].Id); _spawned.Add(go);
                    go.transform.position = new Vector3(mid.x + (pair - 1) * pairSpacing + (side - 0.5f) * withinPair,
                                                        mid.y + inset, 0);
                    var renderer = go.AddComponent<SpriteRenderer>(); renderer.sortingOrder = tyres[0].sortingOrder + 1;
                    figures[i] = go.AddComponent<IsoCharacterFigureRenderer>(); figures[i].Configure(skins[i]);
                    Assert.IsTrue(figures[i].EnterAshore(renderer), skins[i].Id + " enters ashore");
                    File.AppendAllText(numbers, $"{skins[i].Id} rig={skins[i].SourceRigRevision} at={go.transform.position:R} key={skins[i].KeyScreen:R} reach={skins[i].ReachPx:R}\n");
                }
                Vector2 centre = new Vector2(mid.x, mid.y + inset + figureHeight / 2);
                yield return LandingPropsTide(held, 1.0f);
                foreach (var board in new[] { new { Name = rig13 ? "noon" : "day-1230", Hour = rig13 ? 12f : 12.5f }, new { Name = "sunset", Hour = sunset } })
                {
                    yield return PinTheHour(board.Hour, ClearRunSeconds);
                    foreach (var zoom in new[] { new { Name = "game", Height = gameHeight }, new { Name = rig13 ? "close4x" : "close3x", Height = gameHeight / closeUp } })
                    foreach (var pose in new[] { new { Name = "standing", State = "idle", Frame = 0, Yaw = 180f }, new { Name = "walking", State = "walk", Frame = 2, Yaw = 135f } })
                    {
                        for (int i = 0; i < figures.Length; i++)
                        {
                            Assert.IsTrue(figures[i].SetPose(pose.State, pose.Frame), skins[i].Id + " " + pose.State);
                            figures[i].SetAshoreYaw(pose.Yaw);
                        }
                        yield return ShadersReady(); LandingPropsCamera(centre, zoom.Height); yield return null; yield return null; yield return null;
                        Save($"{board.Name}-{zoom.Name}-{pose.Name}");
                        File.AppendAllText(numbers, $"{board.Name}-{zoom.Name}-{pose.Name} hour={GameServices.Clock.HourOfDay:R} state={pose.State} frame={pose.Frame} yaw={pose.Yaw:R} size={_w}x{_h} height={zoom.Height:R}m order={string.Join(",", skins.Select(s => s.Id))}\n");
                    }
                }

                // One sheet: the plates stacked top to bottom in the order taken (day then sunset; game zoom
                // then 3x; standing then walking), with a 4 px dark rule between them.
                const int rule = 4;
                int w = sheet[0].width, h = sheet.Sum(t => t.height) + rule * (sheet.Count - 1);
                var stacked = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var dark = Enumerable.Repeat(new Color32(20, 20, 24, 255), w * h).ToArray();
                stacked.SetPixels32(dark);
                int y = h;
                foreach (Texture2D t in sheet)
                {
                    y -= t.height;
                    stacked.SetPixels32(0, y, t.width, t.height, t.GetPixels32());
                    y -= rule;
                }
                stacked.Apply();
                File.WriteAllBytes(Path.Combine(folder, rig13 ? "characters-rig13-trial.png" : "characters-rig12-trial.png"), stacked.EncodeToPNG());
                File.AppendAllText(numbers, $"sheet {w}x{h} plates={sheet.Count}\n");
                Object.DestroyImmediate(stacked);
                Assert.IsTrue(HiddenHarbours.Core.ShellFlow.AtTitle);
            }
            finally
            {
                foreach (var t in sheet) Object.DestroyImmediate(t);
                foreach (var figure in figures) if (figure != null) figure.LeaveAshore();
                GameServices.Environment = held; LandingPropsReleaseCamera();
            }
        }
#endif
    }
}
