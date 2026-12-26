using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Rendering.Universal;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The hold over the lamp pools draws every outdoor pool with one quad, each pixel worked out
    /// once. The picture must be the one the pools make each with a quad of its own, held by the same rule.
    /// </summary>
    public partial class AshoreFigurePlatePlayTests
    {
        const string HallFirePit = "light.st_peters.fire_pit_square";

        [UnityTest, Timeout(600000)]
        public IEnumerator PoolHold_OnePassDrawsWhatPoolByPoolDraws()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return Arrive(StPetersScene, 22.5f);
            LampShadowProfile p = Resources.Load<LampShadowProfile>("LampShadowProfile");
            float hold = p.PoolHoldAt, ease = p.PoolHoldEase;
            try
            {
                yield return _stage.FrameOn(new Vector2(5.6f, 13.6f), 900);
                Assert.AreEqual(1.3f, hold, 1e-6f, "the hold is on as shipped");
                Assert.AreEqual(1f, ease, 1e-6f);
                Time.timeScale = 0f;
                for (int f = 0; f < 40; f++) yield return null;

                MeshRenderer held = PoolQuad("LampPool_held");
                Assert.IsNotNull(held, "no shared quad with the hold on");
                Assert.IsTrue(held.enabled, "the shared quad is off with the hold on");
                byte[] one = _stage.Capture();
                PoolByPool(held, true);
                byte[] each = _stage.Capture();
                PoolByPool(held, false);
                Assert.Greater(LampPoolSystem.Instance.ActivePoolCount, 8, "too few pools to show anything");
                int most = 0, off = 0;
                for (int i = 0; i < one.Length; i++)
                {
                    int by = Mathf.Abs(one[i] - each[i]);
                    most = Mathf.Max(most, by);
                    if (by > 1) off++;
                }
                Debug.Log($"[poolhold] one pass against pool by pool: at most {most} of 255 apart, {off} channels more than 1 apart");
                Assert.LessOrEqual(most, 3, "the one pass is not the same picture");
                Assert.Less(off, one.Length / 2000, "the one pass drifts from the same picture");

                Time.timeScale = 1f;
                yield return _stage.SetNight(12f);
                for (int f = 0; f < 20; f++) yield return null;
                Assert.IsFalse(held.enabled, "the shared quad still draws at noon");
            }
            finally
            {
                p.PoolHoldAt = hold;
                p.PoolHoldEase = ease;
                Time.timeScale = 1f;
            }
        }

        /// <summary>A photograph of the square at night holds the light the game shows there. Drawn into an 8-bit
        /// frame, no place in it could be more than twice as light as with the lamps out.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator PoolHold_APhotographIsLitAsTheGameIs()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return Arrive(StPetersScene, 22.5f);
            LampShadowProfile p = Resources.Load<LampShadowProfile>("LampShadowProfile");
            float strength = p.PoolStrength;
            try
            {
                var square = new Vector2(5.6f, 13.6f);
                yield return _stage.FrameOn(square, 900);
                Time.timeScale = 0f;
                for (int f = 0; f < 40; f++) yield return null;
                PhotoCameraDef def = PhotoCameraDef.Load();
                var frame = new Rect(square.x - def.FrameWidthMetres * .5f, square.y - def.FrameHeightMetres * .5f, def.FrameWidthMetres, def.FrameHeightMetres);
                Color32[] lit = PhotoThumbnail.Decode(PhotoThumbnailCapture.Take(def, frame), out int w, out int h);
                p.PoolStrength = 0f;
                yield return null;
                Color32[] dark = PhotoThumbnail.Decode(PhotoThumbnailCapture.Take(def, frame), out _, out _);
                Assert.AreEqual(def.ThumbnailWidthPx, w);
                Assert.AreEqual(def.ThumbnailHeightPx, h);
                int seen = 0, more = 0;
                for (int i = 0; i < lit.Length; i++)
                {
                    float was = ((Color)dark[i]).linear.r;
                    if (was < .0015f) continue;    // too dark for eight bits to tell
                    seen++;
                    if (((Color)lit[i]).linear.r > 3f * was) more++;
                }
                Debug.Log($"[poolhold] photograph: {more} of {seen} places more than 3 times as light under the lamps");
                Assert.Greater(seen, 100);
                Assert.Greater(more, seen / 10, "the lamps' light is cut in the photograph");
            }
            finally
            {
                p.PoolStrength = strength;
                Time.timeScale = 1f;
            }
        }

        /// <summary>The ground's multiply and what a truck or a hull carries against it are held alike: a side turned
        /// away from every lamp keeps the light of the night, however many stand behind it.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator PoolHold_ASideTurnedFromFiveLamps_KeepsTheLightOfTheNight()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return Arrive(NineMileCreekScene, 22.5f);
            LampShadowProfile p = Resources.Load<LampShadowProfile>("LampShadowProfile");
            float strength = p.PoolStrength;
            try
            {
                GameObject truck = TheDually(out _, out _);
                yield return _stage.FrameOn(truck.transform.position, 900);
                yield return OnlyLampsBehind(truck.transform.position, 5);
                Time.timeScale = 0f;
                _stage.Camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                for (int f = 0; f < 40; f++) yield return null;
                byte[] lit = _stage.Capture();
                Assert.AreEqual(5, LampPoolSystem.Instance.ActivePoolCount);
                bool[] hers = Hers(truck, lit);
                p.PoolStrength = 0f;
                yield return null;
                byte[] night = _stage.Capture();
                int seen = 0, darker = 0;
                for (int i = 0; i < hers.Length; i++)
                {
                    if (!hers[i] || WharfNightStage.LumaLinear(night, i) < .004) continue;
                    seen++;
                    // The ground's own colour is made linear and the one she divides by is not, so a warm lamp behind
                    // her has always cost her a little: up to a third under one lamp. Never the night itself.
                    if (WharfNightStage.LumaLinear(lit, i) < .4 * WharfNightStage.LumaLinear(night, i)) darker++;
                }
                Debug.Log($"[poolhold] five lamps behind the truck: {darker} of {seen} px of her under two fifths of the plain night");
                Assert.Greater(seen, 500);
                Assert.LessOrEqual(darker, seen / 100, "lamps behind her take the night's own light off her");
            }
            finally
            {
                p.PoolStrength = strength;
                Time.timeScale = 1f;
            }
        }

        static readonly Vector2[] Behind =
            { new Vector2(0f, 2.6f), new Vector2(-2f, 2.2f), new Vector2(2f, 2.2f), new Vector2(-1f, 3.3f), new Vector2(1f, 3.3f) };

        /// <summary>So many lantern posts on the far side of the thing, and every other lamp of the region out.</summary>
        IEnumerator OnlyLampsBehind(Vector2 at, int count)
        {
            foreach (SceneLight l in Object.FindObjectsByType<SceneLight>(FindObjectsSortMode.None)) l.enabled = false;
            foreach (Vector2 off in Behind.Take(count)) yield return LampAt(at + off);
        }

        /// <summary>The pixels the thing itself draws.</summary>
        bool[] Hers(GameObject thing, byte[] with)
        {
            Renderer[] parts = thing.GetComponentsInChildren<Renderer>().Where(Shown).ToArray();
            foreach (Renderer r in parts) r.forceRenderingOff = true;
            byte[] gone = _stage.Capture();
            foreach (Renderer r in parts) r.forceRenderingOff = false;
            return Erode(Changed(with, gone), _stage.Width, _stage.Height, 1);
        }

        static MeshRenderer PoolQuad(string called) =>
            Resources.FindObjectsOfTypeAll<MeshRenderer>().FirstOrDefault(r => r.name == called);

        /// <summary>Each drawn pool on a quad of its own, held by the same rule (or back to the shared quad).</summary>
        static void PoolByPool(MeshRenderer held, bool on)
        {
            held.enabled = !on;
            LampPoolSystem pools = LampPoolSystem.Instance;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < pools.ActivePoolCount; i++)
            {
                MeshRenderer own = pools.SlotRenderer(i);
                own.GetPropertyBlock(block);
                Vector4 room = block.GetVector("_PoolRoom");
                own.enabled = on || room.z > room.x;
            }
        }
    }
}
