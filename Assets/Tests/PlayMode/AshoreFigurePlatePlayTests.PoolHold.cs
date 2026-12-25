using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;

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
