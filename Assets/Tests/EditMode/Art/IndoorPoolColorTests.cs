using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>A lamp in a room lights the room in the room's own colours.</b> The ground pool scales what the
    /// frame already holds, and at dusk the frame holds the evening tint: a lamp that multiplied the tinted
    /// frame by one number for all three channels kept the tint's orange however bright it made the room.
    /// <see cref="LightMath.IndoorPoolColor"/> gives a lamp marked as being in a room a per-channel colour
    /// that takes the tint's hue back out of the light it adds, so what the lamp adds is the surface's own
    /// colour under the lamp's own colour, and the room keeps the evening's warmth only in its ambient part.
    /// </summary>
    public class IndoorPoolColorTests
    {
        private const float Eps = 1e-4f;
        private const float MaxLift = 4f;

        // The 21:00 village tint the shipped profile publishes (sRGB, as the global holds it).
        private static readonly Color DuskTint = new Color(0.69f, 0.37f, 0.32f, 1f);
        // A deep-night blue tint.
        private static readonly Color NightTint = new Color(0.05f, 0.07f, 0.14f, 1f);
        private static readonly Color Floodlight = new Color(0.95f, 0.97f, 1f, 1f);

        private static float Lin(float c) => Mathf.GammaToLinearSpace(c);

        /// <summary>What the frame holds at one channel after the overlay and one pool: albedo × tint ×
        /// (1 + gain × pool colour), all linear — the overlay's DstColor·Zero and the pool's DstColor·One.</summary>
        private static float Frame(float albedo, float tintSrgb, float gain, float poolSrgb)
            => albedo * Lin(tintSrgb) * (1f + gain * Lin(poolSrgb));

        [Test]
        public void OwnColourZero_IsTheLampsColour_BitForBit()
        {
            Color c = LightMath.IndoorPoolColor(Floodlight, DuskTint, 0f, MaxLift, true);
            Assert.AreEqual(Floodlight, c, "a weight of 0 must hand the lamp's colour back untouched");
        }

        [Test]
        public void NoCycleRunning_IsTheLampsColour()
        {
            Color c = LightMath.IndoorPoolColor(Floodlight, Color.black, 1f, MaxLift, true);
            Assert.AreEqual(Floodlight, c, "a black (unset) tint has no hue to take out");
        }

        [Test]
        public void AGreyTint_LeavesTheLampsColour()
        {
            Color c = LightMath.IndoorPoolColor(Floodlight, new Color(0.4f, 0.4f, 0.4f, 1f), 1f, MaxLift, true);
            Assert.AreEqual(Floodlight.r, c.r, Eps);
            Assert.AreEqual(Floodlight.g, c.g, Eps);
            Assert.AreEqual(Floodlight.b, c.b, Eps);
            Assert.AreEqual(Floodlight.a, c.a, 0f, "alpha is the lamp's");
        }

        /// <summary>
        /// <b>The light a lamp adds at dusk is the surface's own colour.</b> On a grey wall the part of the
        /// frame the pool adds (frame minus the tinted wall) has the lamp's own channel ratios, not the
        /// tint's — the room's colours come back under the lamp.
        /// </summary>
        [Test]
        public void AtDusk_WhatTheLampAdds_HasTheLampsOwnHue()
        {
            const float albedo = 0.6f, gain = 1.5f;
            Color pool = LightMath.IndoorPoolColor(Floodlight, DuskTint, 1f, MaxLift, true);
            float addR = Frame(albedo, DuskTint.r, gain, pool.r) - albedo * Lin(DuskTint.r);
            float addG = Frame(albedo, DuskTint.g, gain, pool.g) - albedo * Lin(DuskTint.g);
            float addB = Frame(albedo, DuskTint.b, gain, pool.b) - albedo * Lin(DuskTint.b);
            Assert.AreEqual(Lin(Floodlight.g) / Lin(Floodlight.r), addG / addR, 1e-3f, "green against red is the lamp's");
            Assert.AreEqual(Lin(Floodlight.b) / Lin(Floodlight.r), addB / addR, 1e-3f, "blue against red is the lamp's");

            // The unmarked lamp, for contrast: what it adds keeps the tint's orange.
            float oldR = Frame(albedo, DuskTint.r, gain, Floodlight.r) - albedo * Lin(DuskTint.r);
            float oldB = Frame(albedo, DuskTint.b, gain, Floodlight.b) - albedo * Lin(DuskTint.b);
            Assert.Less(oldB / oldR, 0.5f * (addB / addR), "an unmarked lamp's light is the tint's orange");
        }

        /// <summary>
        /// <b>The room is no brighter and no darker for it.</b> The luminance of what the lamp adds is the
        /// same marked or unmarked (a neutral lamp, Rec. 709 weights): the change is the hue, not the amount.
        /// </summary>
        [Test]
        public void TheLampAddsTheSameLight_OnlyItsHueChanges()
        {
            Color white = Color.white;
            const float albedo = 0.5f, gain = 1.2f;
            foreach (Color tint in new[] { DuskTint, NightTint })
            {
                Color pool = LightMath.IndoorPoolColor(white, tint, 1f, MaxLift, true);
                float marked = Added(albedo, tint, gain, pool), unmarked = Added(albedo, tint, gain, white);
                Assert.AreEqual(unmarked, marked, 1e-3f * Mathf.Max(unmarked, 1e-3f) + 1e-6f, $"tint {tint}");
            }
        }

        private static float Added(float albedo, Color tint, float gain, Color pool)
        {
            float r = Frame(albedo, tint.r, gain, pool.r) - albedo * Lin(tint.r);
            float g = Frame(albedo, tint.g, gain, pool.g) - albedo * Lin(tint.g);
            float b = Frame(albedo, tint.b, gain, pool.b) - albedo * Lin(tint.b);
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }

        [Test]
        public void HalfTheWeight_IsHalfWayInEveryChannel()
        {
            Color full = LightMath.IndoorPoolColor(Floodlight, DuskTint, 1f, MaxLift, true);
            Color half = LightMath.IndoorPoolColor(Floodlight, DuskTint, 0.5f, MaxLift, true);
            // Halfway in the LINEAR ratio each channel is scaled by.
            for (int ch = 0; ch < 3; ch++)
            {
                float l = Lin(Floodlight[ch]);
                float fullRatio = Lin(full[ch]) / l, halfRatio = Lin(half[ch]) / l;
                Assert.AreEqual(0.5f * (1f + fullRatio), halfRatio, 1e-3f, $"channel {ch}");
            }
        }

        [Test]
        public void NoChannelIsLiftedPastTheCap()
        {
            // A tint with an almost-empty blue asks for a huge blue lift; the cap holds it.
            Color tint = new Color(0.9f, 0.6f, 0.01f, 1f);
            Color c = LightMath.IndoorPoolColor(Floodlight, tint, 1f, MaxLift, true);
            Assert.LessOrEqual(Lin(c.b) / Lin(Floodlight.b), MaxLift + Eps);
        }

        [Test]
        public void GammaSpace_ScalesTheColourDirectly()
        {
            Color c = LightMath.IndoorPoolColor(Floodlight, DuskTint, 1f, MaxLift, false);
            float reference = 0.2126f * DuskTint.r + 0.7152f * DuskTint.g + 0.0722f * DuskTint.b;
            Assert.AreEqual(Floodlight.r * reference / DuskTint.r, c.r, Eps);
            Assert.AreEqual(Floodlight.g * reference / DuskTint.g, c.g, Eps);
            Assert.AreEqual(Floodlight.b * reference / DuskTint.b, c.b, Eps);
        }

        [Test]
        public void SameInputs_SameColour()
        {
            Color a = LightMath.IndoorPoolColor(Floodlight, DuskTint, 0.8f, MaxLift, true);
            Color b = LightMath.IndoorPoolColor(Floodlight, DuskTint, 0.8f, MaxLift, true);
            Assert.AreEqual(a, b);
        }

        // ---- the lamp's mark and the profile's dials --------------------------------------------------

        [Test]
        public void ALampIsNotMarkedAsInARoom_UntilItIsTold()
        {
            var go = new GameObject("lamp");
            try
            {
                var light = go.AddComponent<SceneLight>();
                Assert.IsFalse(light.Indoor, "every lamp that exists today must keep its pool exactly as it was");
                light.Indoor = true;
                Assert.IsTrue(light.Indoor);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheProfile_ShipsTheIndoorDials_InRange()
        {
            var shipped = Resources.Load<LampShadowProfile>("LampShadowProfile");
            Assert.IsNotNull(shipped, "Resources/LampShadowProfile.asset");
            Assert.That(shipped.IndoorPoolOwnColour, Is.InRange(0f, 1f));
            Assert.GreaterOrEqual(shipped.IndoorPoolMaxChannelLift, 1f);

            var def = LampShadowProfile.CreateDefault();
            try
            {
                Assert.AreEqual(shipped.IndoorPoolOwnColour, def.IndoorPoolOwnColour, "asset and built-in default agree");
                Assert.AreEqual(shipped.IndoorPoolMaxChannelLift, def.IndoorPoolMaxChannelLift);
                def.IndoorPoolOwnColour = 2f;
                Assert.AreEqual(1f, def.IndoorPoolOwnColour, "clamped to 0..1");
                def.IndoorPoolMaxChannelLift = 0.2f;
                Assert.AreEqual(1f, def.IndoorPoolMaxChannelLift, "never below 1");
            }
            finally { Object.DestroyImmediate(def); }
        }
    }
}
