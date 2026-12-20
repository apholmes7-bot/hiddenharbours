using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The joined water's second look pass, pinned where it was judged.</b> Two picture judges held the
    /// joined beach, harbour and open-sea water back for: cast shadows too faint on still water and on the
    /// harbour, a rough sea that did not read rough, an empty breeze, a solid mid-tide breaker and lifeless
    /// sheltered water. Each answer is a tunable on the shipped water material or the shadow profile; these
    /// checks keep a later edit from quietly walking one back. They pin the direction of the judgment, not
    /// the owner's exact numbers: he may still tune inside these bounds.
    /// </summary>
    public class WaterJoinedLookTests
    {
        const string WaterMat = "Assets/_Project/Art/Materials/Water.mat";
        const string ShadowProfile = "Assets/_Project/Resources/SpriteShadowProfile.asset";

        static Material Water()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(WaterMat);
            Assert.IsNotNull(m, WaterMat + " is missing");
            return m;
        }

        [Test]
        public void StillWater_KeepsMostOfItsCastShade()
        {
            var m = Water();
            // 0.56 / 3 took the tree shadows on the ponds nearly away under a breeze sky.
            Assert.LessOrEqual(m.GetFloat("_PondShadowRelief"), 0.2f, "still water lifts no more than a fifth of a cast shade");
            Assert.LessOrEqual(m.GetFloat("_PondShadowWeather"), 1.5f, "a clear breeze sky does not thin the pond shade");
        }

        [Test]
        public void AShadowOnWater_KeepsItsStrengthOnTheBrighterHarbour()
        {
            var p = AssetDatabase.LoadAssetAtPath<SpriteShadowProfile>(ShadowProfile);
            Assert.IsNotNull(p, ShadowProfile + " is missing");
            // 0.7 left the pilings' shade at ~9% on the lighter sheltered water (main's darker water read ~12%).
            Assert.GreaterOrEqual(p.WaterAlpha, 0.8f, "the harbour's cast shade stays as readable as it was");
            Assert.Less(p.WaterAlpha, 1f, "a shadow on water is still fainter than one on ground");
        }

        [Test]
        public void ARoughSea_BreaksIntoManyCapsAndShortLanes()
        {
            var m = Water();
            Vector4 cap = m.GetVector("_CapCrest");
            // (1, 0.7, 0.38, 1) left a rough sea with a few long ribbons and broad empty water between.
            Assert.AreEqual(1f, cap.x, 1e-4f, "the crest caps keep their full share");
            Assert.LessOrEqual(cap.y, 0.5f, "caps start on lower crests, so more of them break across the frame");
            Vector4 lane = m.GetVector("_StormLaneVary");
            Assert.LessOrEqual(lane.w, 0.3f, "most storm lanes are kept: broken groups everywhere, not a few strips");
            Vector4 form = m.GetVector("_StormFoamLaneForm");
            Assert.LessOrEqual(form.z, 0.5f, "the lanes break into more separate pieces");
            Assert.LessOrEqual(form.w, 2.5f, "the lanes rise with roughness sooner than its cube");
        }
    }
}
