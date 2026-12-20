#if UNITY_EDITOR
using System.Collections;
using System.IO;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class RaymondDigsPlatePlayTests
    {
        // Add -rig12SkinPairs to the Raymond plate command for stills instead of a movie.
        // Keep the full stepped distance check. The contact sheets use unscaled game-camera
        // crops, rig 10 on top and the currently linked visual below.
        const string Characters = "Assets/_Project/Data/Characters/";

        IEnumerator CompareSkins(string output, float digHour, VillagerRoutine raymond)
        {
            yield return Seek(0, 12f);
            Vector2 feet = _flats + new Vector2(0.8f, 1f);
            Aim(feet + Vector2.up * 0.72f);
            foreach (var (name, key, stem) in new[] {
                ("Raymond", "raymond_poirier", "RaymondPoirier"),
                ("Wendell", "wendell_arsenault", "WendellArsenault") })
            {
                var visual = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>($"{Characters}{stem}Iso.asset");
                var before = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"{Characters}Skin/{key}.asset");
                Assert.AreEqual($"charskin.{key}_rig12", visual.Skin.Id);
                foreach (var (zoom, scale) in new[] { ("game", 1), ("close", 3) })
                {
                    yield return Lens(1f / scale);
                    const int columns = 4;
                    int w = 88 * scale, h = 140 * scale;
                    int gutter = 2 * scale;
                    var sheet = new Texture2D(columns * w + (columns - 1) * gutter, h * 2 + gutter, TextureFormat.RGBA32, false);
                    var background = new Color32[sheet.width * sheet.height];
                    System.Array.Fill(background, new Color32(35, 37, 41, 255));
                    sheet.SetPixels32(background);
                    foreach (var skin in new[] { before, visual.Skin })
                    {
                        var go = new GameObject(name);
                        go.transform.position = feet;
                        var sprite = go.AddComponent<SpriteRenderer>();
                        sprite.sortingOrder = 100;
                        var figure = go.AddComponent<IsoCharacterFigureRenderer>();
                        try
                        {
                            figure.Configure(skin);
                            Assert.IsTrue(figure.EnterAshore(sprite), skin.Id);
                            figure.Visible = true;
                            Assert.IsTrue(figure.SetPose("idle", 0), skin.Id);
                            for (int i = 0; i < columns; i++)
                            {
                                figure.SetAshoreYaw(180f + i * 90f);
                                for (int j = 0; j < SettleFrames; j++) yield return null;
                                TickLight();
                                sheet.SetPixels(i * (w + gutter), skin == before ? h + gutter : 0, w, h, CentreCrop(w, h));
                            }
                        }
                        finally
                        {
                            figure.LeaveAshore();
                            Object.DestroyImmediate(go);
                        }
                    }
                    SavePlate(sheet, output, $"{name}-{zoom}-four-facings-10-above-12");
                }
            }

            // Temporarily rebind the real digger in memory. The presenter must actually
            // switch meshes at this clock sample, while both buckets remain in play.
            var art = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>($"{Characters}RaymondPoirierIso.asset");
            var original = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"{Characters}Skin/raymond_poirier.asset");
            var current = art.Skin;
            Aim(_flats + Vector2.up * 0.95f);
            try
            {
                foreach (var (when, skin) in new[] { ("before-10", original), ("after-12", current) })
                {
                    art.Skin = skin;
                    yield return Seek(0, digHour);
                    foreach (var (zoom, scale) in new[] { ("game", 1), ("close", 3) })
                    {
                        yield return Lens(1f / scale);
                        for (int j = 0; j < SettleFrames; j++) yield return null;
                        TickLight();
                        var drawn = raymond.GetComponent<CharacterFigurePresenter>().AshoreFigure;
                        Assert.AreSame(skin, drawn.SkinDef);
                        TestContext.WriteLine($"{when} {zoom} {drawn.SkinDef.Id} {drawn.DrawnStateKey} {drawn.DrawnFrame}");
                        int w = 344 * scale, h = 234 * scale;
                        var image = new Texture2D(w, h, TextureFormat.RGBA32, false);
                        image.SetPixels(CentreCrop(w, h));
                        SavePlate(image, output, $"Flats-Raymond-and-Junior-{zoom}-{when}");
                    }
                }
            }
            finally { art.Skin = current; }
        }

        void Aim(Vector2 at) => _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);

        Color[] CentreCrop(int width, int height)
        {
            var frame = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            frame.LoadRawTextureData(_stage.Capture());
            var crop = frame.GetPixels((_stage.Width - width) / 2, (_stage.Height - height) / 2, width, height);
            Object.DestroyImmediate(frame);
            return crop;
        }

        static void SavePlate(Texture2D image, string output, string name)
        {
            image.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }
    }
}
#endif
