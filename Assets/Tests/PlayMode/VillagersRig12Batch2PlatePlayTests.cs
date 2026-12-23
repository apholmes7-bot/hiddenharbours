using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    // Villagers moved to rig 12, batch 2 (2026-12-11): for each villager, its rig 10 skin (still in
    // Data/Characters/Skin) on the left beside the rig 12 skin its visual def now names on the right, on the St Peters
    // landing at 12:30, one villager at a time. Standing in four facings and walking (frames 0 and 4) seen from the
    // front and from the side, at a 3x close-up and at game zoom (32 px/m), cropped around the pair into one sheet per
    // villager. Then one in-play frame per villager: the scene's own figure on its routine in daylight, at game zoom.
    // A plate, not a gate: it writes PNGs under Evidence~ (never committed) and asserts only that every figure drew
    // from the def it names and that the villager's visual names the rig 12 skin.
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        const string VillagersRig12Batch2Plates = "Evidence~/villagers-rig12-batch-2/plates";

        [UnityTest] public IEnumerator StPeters_VillagersRig12Batch2_OldBesideNew()
        {
            RequireAGraphicsDevice(); yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            string folder = Path.GetFullPath(VillagersRig12Batch2Plates); Directory.CreateDirectory(folder);
            string numbers = Path.Combine(folder, "figures-numbers.txt"); File.WriteAllText(numbers, "");
            var held = GameServices.Environment;

            // Each villager's in-play hour: a daylight hour when its routine has it out of doors in St Peters.
            var villagers = new[]
            {
                new { Key = "hubert", Visual = "HubertIso", InPlayHour = 9.0f },
                new { Key = "basil", Visual = "BasilIso", InPlayHour = 13.0f },
                new { Key = "aunt_ginny", Visual = "AuntGinnyIso", InPlayHour = 13.0f },
                new { Key = "odile_marchand", Visual = "OdileMarchandIso", InPlayHour = 13.0f },
            };
            var pairs = new List<CharacterSkinDef[]>();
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
                pairs.Add(new[] { old, visual.Skin });
            }

            var tyres = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(x => x.name == "Fitting_tyre" && x.gameObject.scene.name == StPeters)
                .OrderBy(x => x.transform.position.x).ToArray();
            Assert.GreaterOrEqual(tyres.Length, 2, "the pier carries fender strings at both ends of its face");
            float inset = HiddenHarbours.App.Editor.StPetersLandingLayout.StandingInset;
            Vector3 mid = (tyres[0].transform.position + tyres[tyres.Length - 1].transform.position) / 2;
            const float withinPair = 0.9f, figureHeight = 1.8f;
            const float gameHeight = 14f, closeUp = 3f;   // 448 px over 14 m is the game's 32 px/m
            // Crop around the pair (plate px) and the nearest-neighbour scale each crop is drawn at in the sheet,
            // so both rows come out the same size: the close-up's 240 px at 2x, game zoom's 120 px at 4x.
            const int closeCrop = 240, closeScale = 2, gameCrop = 120, gameScale = 4, cell = closeCrop * closeScale;
            const int rule = 4, inPlayScale = 2;
            var poses = new[]
            {
                new { Name = "stand-front", State = "idle", Frame = 0, Yaw = 180f },
                new { Name = "stand-three-quarter", State = "idle", Frame = 0, Yaw = 135f },
                new { Name = "stand-side", State = "idle", Frame = 0, Yaw = 90f },
                new { Name = "stand-back", State = "idle", Frame = 0, Yaw = 0f },
                new { Name = "walk-f0-front", State = "walk", Frame = 0, Yaw = 180f },
                new { Name = "walk-f4-front", State = "walk", Frame = 4, Yaw = 180f },
                new { Name = "walk-f0-side", State = "walk", Frame = 0, Yaw = 90f },
                new { Name = "walk-f4-side", State = "walk", Frame = 4, Yaw = 90f },
            };

            var hidden = new List<GameObject>();
            var figures = new IsoCharacterFigureRenderer[2];
            Color32[] Grab()
            {
                var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                try { image.LoadRawTextureData(Capture()); image.Apply(); return image.GetPixels32(); }
                finally { Object.DestroyImmediate(image); }
            }
            // A centred crop of a plate, scaled up by whole pixels (nearest neighbour).
            Color32[] Crop(Color32[] plate, int size, int scale)
            {
                int x0 = (_w - size) / 2, y0 = (_h - size) / 2, n = size * scale;
                var o = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    o[y * n + x] = plate[(y0 + y / scale) * _w + x0 + x / scale];
                return o;
            }
            void WritePng(string name, int width, int height, Color32[] pixels)
            {
                var t = new Texture2D(width, height, TextureFormat.RGBA32, false);
                try { t.SetPixels32(pixels); t.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG()); }
                finally { Object.DestroyImmediate(t); }
            }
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
                foreach (var s in Object.FindObjectsByType<IsoCharacterSprite>(FindObjectsSortMode.None))
                    if (s.gameObject.activeSelf && !_spawned.Contains(s.gameObject))
                    {
                        s.gameObject.SetActive(false); hidden.Add(s.gameObject);
                    }
            }
            void ShowTheBystanders()
            {
                foreach (var go in hidden) if (go != null) go.SetActive(true);
                hidden.Clear();
            }

            try
            {
                yield return LandingPropsTide(held, 1.0f);
                for (int v = 0; v < villagers.Length; v++)
                {
                    // The pair, rig 10 on the left and rig 12 on the right.
                    for (int side = 0; side < 2; side++)
                    {
                        CharacterSkinDef skin = pairs[v][side];
                        var go = new GameObject("Rig12VillagerFigure_" + skin.Id); _spawned.Add(go);
                        go.transform.position = new Vector3(mid.x + (side - 0.5f) * withinPair, mid.y + inset, 0);
                        var renderer = go.AddComponent<SpriteRenderer>(); renderer.sortingOrder = tyres[0].sortingOrder + 1;
                        figures[side] = go.AddComponent<IsoCharacterFigureRenderer>(); figures[side].Configure(skin);
                        Assert.IsTrue(figures[side].EnterAshore(renderer), skin.Id + " enters ashore");
                        File.AppendAllText(numbers, $"{skin.Id} rig={skin.SourceRigRevision} at={go.transform.position:R} materials={skin.Materials.Length} reach={skin.ReachPx:R}\n");
                    }
                    Vector2 centre = new Vector2(mid.x, mid.y + inset + figureHeight / 2);
                    yield return PinTheHour(12.5f, ClearRunSeconds);

                    int sheetW = poses.Length * cell + (poses.Length - 1) * rule, sheetH = 2 * cell + rule;
                    var sheet = Enumerable.Repeat(new Color32(20, 20, 24, 255), sheetW * sheetH).ToArray();
                    for (int row = 0; row < 2; row++)
                    for (int p = 0; p < poses.Length; p++)
                    {
                        var pose = poses[p];
                        for (int i = 0; i < 2; i++)
                        {
                            Assert.IsTrue(figures[i].SetPose(pose.State, pose.Frame), pairs[v][i].Id + " " + pose.State);
                            figures[i].SetAshoreYaw(pose.Yaw);
                        }
                        float height = row == 0 ? gameHeight / closeUp : gameHeight;
                        HideTheBystanders();
                        yield return ShadersReady(); LandingPropsCamera(centre, height); yield return null; yield return null;
                        HideTheBystanders();
                        Color32[] crop = row == 0 ? Crop(Grab(), closeCrop, closeScale) : Crop(Grab(), gameCrop, gameScale);
                        // The sheet's rows run top to bottom (close-up first); Texture2D rows run bottom-up.
                        int ox = p * (cell + rule), oy = (1 - row) * (cell + rule);
                        for (int y = 0; y < cell; y++)
                            System.Array.Copy(crop, y * cell, sheet, (oy + y) * sheetW + ox, cell);
                        File.AppendAllText(numbers, $"{villagers[v].Key} {(row == 0 ? "close3x" : "game")} {pose.Name} column={p} hour={GameServices.Clock.HourOfDay:R} state={pose.State} frame={pose.Frame} yaw={pose.Yaw:R} plate={_w}x{_h} height={height:R}m hidden={hidden.Count}\n");
                    }
                    WritePng($"{villagers[v].Key}-rig10-left-rig12-right", sheetW, sheetH, sheet);
                    File.AppendAllText(numbers, $"sheet {villagers[v].Key} {sheetW}x{sheetH} columns={string.Join(",", poses.Select(x => x.Name))} rows=close3x(crop {closeCrop}px x{closeScale}),game(crop {gameCrop}px x{gameScale})\n");

                    foreach (var figure in figures) if (figure != null) { figure.LeaveAshore(); Object.DestroyImmediate(figure.gameObject); }
                    figures[0] = figures[1] = null;
                    ShowTheBystanders();

                    // In play: the scene's own villager (the sprite whose visual is this villager's), on its routine
                    // in daylight. The camera goes to it first: its mesh figure is presented where it is seen.
                    yield return PinTheHour(villagers[v].InPlayHour, ClearRunSeconds);
                    yield return new WaitForSecondsRealtime(VillagerRoutine.ShelterCheckSeconds * 2f);
                    string wanted = pairs[v][1].Id;
                    string visualPath = $"Assets/_Project/Data/Characters/{villagers[v].Visual}.asset";
                    var sprite = Object.FindObjectsByType<IsoCharacterSprite>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .FirstOrDefault(s => s.gameObject.scene.name == StPeters && s.Visual != null &&
                                             AssetDatabase.GetAssetPath(s.Visual) == visualPath);
                    if (sprite == null || !sprite.gameObject.activeInHierarchy)
                    {
                        File.AppendAllText(numbers, $"inplay {villagers[v].Key} hour={GameServices.Clock.HourOfDay:R}: " +
                                                    $"{(sprite == null ? "no sprite wears " + villagers[v].Visual : sprite.name + " is not out (indoors or hidden)")}\n");
                        continue;
                    }
                    Vector3 at = sprite.transform.position;
                    LandingPropsCamera(new Vector2(at.x, at.y + figureHeight / 2), gameHeight);
                    Time.timeScale = 1f; for (int i = 0; i < 30; i++) yield return null; Time.timeScale = 0f;
                    var presenter = sprite.GetComponent<CharacterFigurePresenter>();
                    var own = presenter != null ? presenter.AshoreFigure : null;
                    string drawn = own != null && own.SkinDef != null ? own.SkinDef.Id : "(no mesh figure)";
                    at = sprite.transform.position;
                    yield return ShadersReady(); LandingPropsCamera(new Vector2(at.x, at.y + figureHeight / 2), gameHeight); yield return null; yield return null;
                    Color32[] plate = Grab();
                    int iw = _w * inPlayScale, ih = _h * inPlayScale;
                    var big = new Color32[iw * ih];
                    for (int y = 0; y < ih; y++)
                    for (int x = 0; x < iw; x++)
                        big[y * iw + x] = plate[(y / inPlayScale) * _w + x / inPlayScale];
                    WritePng($"{villagers[v].Key}-inplay-day", iw, ih, big);
                    File.AppendAllText(numbers, $"inplay {villagers[v].Key} hour={GameServices.Clock.HourOfDay:R} at={at:R} villager={sprite.name} drawn={drawn} wanted={wanted} plate={_w}x{_h} x{inPlayScale}\n");
                    Assert.AreEqual(wanted, drawn, $"{sprite.name} in play does not draw its rig 12 skin");
                }
            }
            finally
            {
                foreach (var figure in figures) if (figure != null) figure.LeaveAshore();
                ShowTheBystanders();
                GameServices.Environment = held; LandingPropsReleaseCamera();
            }
        }
#endif
    }
}
