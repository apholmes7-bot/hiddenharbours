using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A lamp inside a room throws a short shadow</b> (recording fault, 2026-12-13: thin dark diagonal
    /// streaks across the barroom at night). The tavern's wall sconces hang at 2 m and light seated people
    /// a couple of metres along their wall; under the outdoor cap the ground shear laid each figure over
    /// by nearly two of its heights, a body-wide sliver up the wall and across the booths. Indoors the
    /// cap is the profile's own <see cref="LampShadowProfile.IndoorMaxLength"/>; outdoors nothing changes.
    /// </summary>
    public class LampShadowIndoorCapTests
    {
        private const string ProfilePath = "Assets/_Project/Resources/LampShadowProfile.asset";

        [Test]
        public void TheBarroomStreakCase_IsShortIndoors_AndUnchangedOutdoors()
        {
            LampShadowProfile p = Shipped();
            // The recorded pair: the east wall lamp (2 m) and Eileen seated 2.19 m along the wall.
            float elevation = LampShadowMath.LampElevation(2f, 2.19f, p.MinLampHeightMeters);

            float outdoor = LampShadowMath.ShadowLengthMultiple(elevation, p.LengthAtNoon, p.LengthAtHorizon,
                LampShadowMath.MaxLengthFor(false, p.MaxLength, p.IndoorMaxLength));
            float indoor = LampShadowMath.ShadowLengthMultiple(elevation, p.LengthAtNoon, p.LengthAtHorizon,
                LampShadowMath.MaxLengthFor(true, p.MaxLength, p.IndoorMaxLength));
            float before = LampShadowMath.ShadowLengthMultiple(elevation, p.LengthAtNoon, p.LengthAtHorizon, p.MaxLength);

            Assert.AreEqual(before, outdoor, 1e-6f, "an outdoor lamp's shadow is exactly what it was");
            Assert.Greater(outdoor, 1.5f, "premise: under the outdoor cap the figure lies over by more than its height");
            Assert.LessOrEqual(indoor, p.IndoorMaxLength + 1e-6f, "indoors it is held at the room's cap");
            Assert.Less(indoor, 1f, "short: shorter than the figure is tall");
        }

        [Test]
        public void TheIndoorCap_CanOnlyShorten()
        {
            Assert.AreEqual(3f, LampShadowMath.MaxLengthFor(true, 3f, 9f), 1e-6f, "never longer than the outdoor cap");
            Assert.AreEqual(0.6f, LampShadowMath.MaxLengthFor(true, 7f, 0.6f), 1e-6f);
            Assert.AreEqual(7f, LampShadowMath.MaxLengthFor(false, 7f, 0.6f), 1e-6f, "outdoors the indoor cap is ignored");
        }

        [Test]
        public void TheShippedProfile_CapsRoomsBelowTheOutdoorCap()
        {
            LampShadowProfile p = Shipped();
            Assert.Greater(p.IndoorMaxLength, 0f, "a room's lamps still throw a shadow");
            Assert.Less(p.IndoorMaxLength, p.MaxLength, "and a shorter one than the harbour's");
        }

        private static LampShadowProfile Shipped()
        {
            var p = UnityEditor.AssetDatabase.LoadAssetAtPath<LampShadowProfile>(ProfilePath);
            Assert.IsNotNull(p, ProfilePath + " must exist");
            return p;
        }
    }
}
