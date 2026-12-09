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
    // Villagers moved to rig 12, batch 1 (2026-12-09): each villager's rig 10 skin (the one it wore until this
    // batch, still in Data/Characters/Skin) beside the rig 12 skin its visual def now names, on the St Peters
    // landing at 12:30, standing and in two walk frames seen side-on, at game zoom (32 px/m) and a 3x close-up.
    // Every other figure in the scene is hidden while the plates are taken, so only the pairs are in frame.
    // A plate, not a gate: it writes PNGs and one stacked sheet under Evidence~ (never committed) and asserts
    // only that every figure drew from the def it names and that the villager's visual names the rig 12 skin.
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        const string VillagersRig12Batch1Plates = "Evidence~/villagers-rig12-batch-1/plates";

        [UnityTest] public IEnumerator StPeters_VillagersRig12Batch1_OldBesideNew()
        {
            RequireAGraphicsDevice(); yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            string folder = Path.GetFullPath(VillagersRig12Batch1Plates); Directory.CreateDirectory(folder);
            string numbers = Path.Combine(folder, "figures-numbers.txt"); File.WriteAllText(numbers, "");
            var held = GameServices.Environment;

            // Pairs, rig 10 then rig 12, left to right; each villager's visual must already name the rig 12 skin.
            var villagers = new[]
            {
                new { Key = "eileen_doiron", Visual = "EileenDoironIso" },
                new { Key = "rose_macisaac", Visual = "RoseMacIsaacIso" },
            };   // Junior Poirier was taken out of batch 1: rig 12's skin shading read as a darker person on him.
            var skins = new List<CharacterSkinDef>(); var order = new List<string>();
            foreach (var v in villagers)
            {
                var visual = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>($"Assets/_Project/Data/Characters/{v.Visual}.asset");
                Assert.IsNotNull(visual, v.Visual);
                var old = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"Assets/_Project/Data/Characters/Skin/{v.Key}.asset");
                Assert.IsNotNull(old, v.Key + " rig 10 skin");
                Assert.AreEqual("10.3", old.SourceRigRevision, v.Key);
                Assert.IsNotNull(visual.Skin, v.Visual + " names no skin");
                Assert.AreEqual($"charskin.{v.Key}_rig12", visual.Skin.Id, v.Visual + " does not name the rig 12 skin");
                Assert.AreEqual("12.4", visual.Skin.SourceRigRevision, v.Key);
                skins.Add(old); order.Add(v.Key + "10.3");
                skins.Add(visual.Skin); order.Add(v.Key + "12.4");
            }

            var tyres = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(x => x.name == "Fitting_tyre" && x.gameObject.scene.name == StPeters)
                .OrderBy(x => x.transform.position.x).ToArray();
            Assert.GreaterOrEqual(tyres.Length, 2, "the pier carries fender strings at both ends of its face");
            float inset = HiddenHarbours.App.Editor.StPetersLandingLayout.StandingInset;
            Vector3 mid = (tyres[0].transform.position + tyres[tyres.Length - 1].transform.position) / 2;
            const float pairSpacing = 2.2f, withinPair = 0.9f, figureHeight = 1.8f;
            const float gameHeight = 14f, closeUp = 3f;   // 448 px over 14 m is the game's 32 px/m

            var figures = new IsoCharacterFigureRenderer[skins.Count];
            var hidden = new List<GameObject>();
            var sheet = new List<Texture2D>();
            void Save(string name)
            {
                var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                image.LoadRawTextureData(Capture()); image.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                sheet.Add(image);
            }
            // Every figure that is not one of the pairs (the scene's own villagers on their routines) leaves the
            // frame while the plates are taken, and comes back after.
            void HideTheBystanders()
            {
                foreach (var f in Object.FindObjectsByType<IsoCharacterFigureRenderer>(FindObjectsSortMode.None))
                    if (System.Array.IndexOf(figures, f) < 0 && f.gameObject.activeSelf)
                    {
                        f.gameObject.SetActive(false); hidden.Add(f.gameObject);
                    }
                foreach (var p in Object.FindObjectsByType<CharacterFigurePresenter>(FindObjectsSortMode.None))
                    if (p.gameObject.activeSelf && !_spawned.Contains(p.gameObject))
                    {
                        p.gameObject.SetActive(false); hidden.Add(p.gameObject);
                    }
                // The scene's own placed figures (the landing's angler is an IsoCharacterSprite).
                foreach (var s in Object.FindObjectsByType<IsoCharacterSprite>(FindObjectsSortMode.None))
                    if (s.gameObject.activeSelf && !_spawned.Contains(s.gameObject))
                    {
                        s.gameObject.SetActive(false); hidden.Add(s.gameObject);
                    }
            }
            try
            {
                for (int i = 0; i < skins.Count; i++)
                {
                    int pair = i / 2, side = i % 2;
                    var go = new GameObject("Rig12VillagerFigure_" + skins[i].Id); _spawned.Add(go);
                    go.transform.position = new Vector3(mid.x + (pair - (villagers.Length - 1) / 2f) * pairSpacing + (side - 0.5f) * withinPair,
                                                        mid.y + inset, 0);
                    var renderer = go.AddComponent<SpriteRenderer>(); renderer.sortingOrder = tyres[0].sortingOrder + 1;
                    figures[i] = go.AddComponent<IsoCharacterFigureRenderer>(); figures[i].Configure(skins[i]);
                    Assert.IsTrue(figures[i].EnterAshore(renderer), skins[i].Id + " enters ashore");
                    File.AppendAllText(numbers, $"{skins[i].Id} rig={skins[i].SourceRigRevision} at={go.transform.position:R} materials={skins[i].Materials.Length} reach={skins[i].ReachPx:R}\n");
                }
                Vector2 centre = new Vector2(mid.x, mid.y + inset + figureHeight / 2);
                yield return LandingPropsTide(held, 1.0f);
                yield return PinTheHour(12.5f, ClearRunSeconds);
                foreach (var zoom in new[] { new { Name = "game", Height = gameHeight }, new { Name = "close3x", Height = gameHeight / closeUp } })
                foreach (var pose in new[]
                         {
                             new { Name = "standing", State = "idle", Frame = 0, Yaw = 180f },
                             new { Name = "walk-f0-side", State = "walk", Frame = 0, Yaw = 90f },
                             new { Name = "walk-f4-side", State = "walk", Frame = 4, Yaw = 90f },
                         })
                {
                    for (int i = 0; i < figures.Length; i++)
                    {
                        Assert.IsTrue(figures[i].SetPose(pose.State, pose.Frame), skins[i].Id + " " + pose.State);
                        figures[i].SetAshoreYaw(pose.Yaw);
                    }
                    HideTheBystanders();
                    yield return ShadersReady(); LandingPropsCamera(centre, zoom.Height); yield return null; yield return null;
                    HideTheBystanders();
                    Save($"day-1230-{zoom.Name}-{pose.Name}");
                    File.AppendAllText(numbers, $"day-1230-{zoom.Name}-{pose.Name} hour={GameServices.Clock.HourOfDay:R} state={pose.State} frame={pose.Frame} yaw={pose.Yaw:R} size={_w}x{_h} height={zoom.Height:R}m hidden={hidden.Count} order={string.Join(",", order)}\n");
                }

                // One sheet: the plates stacked top to bottom in the order taken, with a 4 px dark rule between them.
                const int rule = 4;
                int w = sheet[0].width, h = sheet.Sum(t => t.height) + rule * (sheet.Count - 1);
                var stacked = new Texture2D(w, h, TextureFormat.RGBA32, false);
                stacked.SetPixels32(Enumerable.Repeat(new Color32(20, 20, 24, 255), w * h).ToArray());
                int y = h;
                foreach (Texture2D t in sheet)
                {
                    y -= t.height;
                    stacked.SetPixels32(0, y, t.width, t.height, t.GetPixels32());
                    y -= rule;
                }
                stacked.Apply();
                File.WriteAllBytes(Path.Combine(folder, "villagers-rig12-batch-1.png"), stacked.EncodeToPNG());
                File.AppendAllText(numbers, $"sheet {w}x{h} plates={sheet.Count}\n");
                Object.DestroyImmediate(stacked);
            }
            finally
            {
                foreach (var t in sheet) Object.DestroyImmediate(t);
                foreach (var figure in figures) if (figure != null) figure.LeaveAshore();
                foreach (var go in hidden) if (go != null) go.SetActive(true);
                GameServices.Environment = held; LandingPropsReleaseCamera();
            }
        }
#endif
    }
}
