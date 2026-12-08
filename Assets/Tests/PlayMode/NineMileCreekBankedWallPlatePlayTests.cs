using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        /// <summary>
        /// Nine Mile Creek's banked walls (024 to 045, 088) at noon, mean water: the stripe in the meadow and two other
        /// places along the same bank, each at the game's normal camera and a 3x crop, so the bank can be judged with
        /// and without its walls. <c>HH_PLATE_TAG</c> names the run (before / after). Evidence only: it needs a GPU.
        /// </summary>
        [UnityTest] public IEnumerator NineMileCreek_BankedWalls_Plates()
        {
            RequireAGraphicsDevice();
            var clockBefore = GameServices.Clock; var configBefore = GameServices.Config;
            var envBefore = GameServices.Environment; var walletBefore = GameServices.Wallet;
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("NineMileCreek", UnityEngine.SceneManagement.LoadSceneMode.Single);
            for (int i = 0; i < 30; i++) yield return null;
            if (GameServices.Clock == null) GameServices.Clock = clockBefore;
            if (GameServices.Config == null) GameServices.Config = configBefore;
            if (GameServices.Environment == null) GameServices.Environment = envBefore;
            if (GameServices.Wallet == null) GameServices.Wallet = walletBefore;
            _follow = Object.FindAnyObjectByType<HiddenHarbours.App.CameraFollow>();
            if (_follow == null) Assert.Ignore("SKIPPED: Nine Mile Creek has no CameraFollow to shoot through.");
            _cam = _follow.GetComponent<Camera>();
            HoldTheMood();

            string tag = System.Environment.GetEnvironmentVariable("HH_PLATE_TAG");
            if (string.IsNullOrEmpty(tag)) tag = "now";
            string folder = Path.GetFullPath("Evidence~/nmc-banked-walls/plates"); Directory.CreateDirectory(folder);
            var places = new List<KeyValuePair<string, Vector2>>
            {
                new KeyValuePair<string, Vector2>("stripe-030-033", new Vector2(35.14936f, 8.52920151f)),
                new KeyValuePair<string, Vector2>("south-024-088", new Vector2(36.4569664f, -28.6568623f)),
                new KeyValuePair<string, Vector2>("north-041-044", new Vector2(37.9f, 24.5f)),
            };
            void Save(string name)
            {
                var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                try { image.LoadRawTextureData(Capture()); image.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG()); }
                finally { Object.DestroyImmediate(image); }
            }
            var held = GameServices.Environment;
            yield return PinTheHour(12f, ClearRunSeconds);
            yield return LandingPropsTide(held, 0f);
            foreach (var p in places)
            {
                yield return ShadersReady(); LandingPropsCamera(p.Value, CameraFollowHeight); yield return null;
                Save($"{tag}-{p.Key}-1x");
                yield return ShadersReady(); LandingPropsCamera(p.Value, CameraFollowHeight / 3f); yield return null;
                Save($"{tag}-{p.Key}-3x");
            }
            GameServices.Environment = held; LandingPropsReleaseCamera();
        }
#endif
    }
}
