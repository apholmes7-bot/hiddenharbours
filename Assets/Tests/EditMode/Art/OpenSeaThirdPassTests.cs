using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's third pass: crest lips, the storm lanes the caps leave, faces in ordinary weather,
    /// rain and spray on the art grid, no dust motes over water, and the moon's facets. Arithmetic and source text
    /// only; how each LOOKS is a plate and an eyeball.
    /// </summary>
    public class OpenSeaThirdPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath);
        static string Mat() => File.ReadAllText(WaterMatPath);

        // St Peters' shipped crest knobs (WhitecapCrestTests pins them in the material)
        static readonly Vector4 Crest = new Vector4(1f, 0.7f, 0.38f, 1f);
        static readonly Vector4 Tear = new Vector4(0.8f, 0.7f, 0.5f, 0.35f);
        const float StormOnset = 0.4f, Span = 0.25f, Soft = 0.05f;
        static readonly Vector4 Lip = new Vector4(1f, 3f, 0.8f, 0.06f);
        static readonly Vector4 LipShape = new Vector4(2.5f, 0.2f, 0.15f, 0.2f);

        // [lips] ---- crest lips ---------------------------------------------------------------------------------

        [Test]
        public void ALip_IsFreshAtItsCore_AndOlderAtItsFoot()
        {
            WhitecapCrestMath.Lip(1f, 0f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float coreCover, out float coreAge);
            float footHn = StormOnset + Span * LipShape.x * WhitecapCrestMath.LipFoot * 0.5f;
            WhitecapCrestMath.Lip(footHn, 0f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float footCover, out float footAge);
            Assert.Greater(coreCover, 0.9f, "the lip's core is whole");
            Assert.Greater(footCover, 0.3f, "its foot is still on: a lip is the band's whole, not its top");
            Assert.Less(coreAge, 0.12f, "fresh white inside the foam walk's white hold");
            Assert.Greater(footAge, coreAge + 0.1f, "the foot is older: the white walks into the mid tones");
        }

        [Test]
        public void ALip_JoinsWhatTheCapLeftAsFlakes()
        {
            // a point low on the band, where the cap's top-of-crest flake is thin, is whole in a lip
            float hn = StormOnset + Span * 0.2f;
            WhitecapCrestMath.Cap(hn, 0f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, out float cap, out _);
            WhitecapCrestMath.Lip(hn, 0f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float lip, out _);
            Assert.Greater(lip, cap * 2f);
        }

        [Test]
        public void TheResidual_WalksPastTheCapsReach_IntoTheSheetsHoles()
        {
            float hn = StormOnset * 0.8f;   // under the onset, half way down the back
            WhitecapCrestMath.Lip(hn, 1f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float cover, out float age);
            Assert.Greater(cover, 0f, "the residual is on behind the crest");
            Assert.Greater(age, Tear.w, "older than any cap: the sheet's age tear opens it");
        }

        [Test]
        public void TheThresholdDrop_HelpsABuildingSea_NotAStorm()
        {
            var noDrop = new Vector4(Lip.x, Lip.y, Lip.z, 0f);
            float field = 0.78f;   // just under the Moderate threshold
            float hn = 0.95f;
            WhitecapCrestMath.Lip(hn, 0f, field, field, Soft, 0.475f, Crest, StormOnset, Tear, Span, Lip, LipShape, out float with, out _);
            WhitecapCrestMath.Lip(hn, 0f, field, field, Soft, 0.475f, Crest, StormOnset, Tear, Span, noDrop, LipShape, out float without, out _);
            Assert.Greater(with, without, "Moderate gets a few more lips");
            WhitecapCrestMath.Lip(hn, 0f, field, field, Soft, 1f, Crest, StormOnset, Tear, Span, Lip, LipShape, out float sWith, out _);
            WhitecapCrestMath.Lip(hn, 0f, field, field, Soft, 1f, Crest, StormOnset, Tear, Span, noDrop, LipShape, out float sWithout, out _);
            Assert.AreEqual(sWithout, sWith, 0f, "a full storm keeps its own count");
        }

        [Test]
        public void TheShader_MirrorsTheLipTwin()
        {
            string src = Shader();
            StringAssert.Contains("#define CAP_LIP_FOOT 0.15", src);
            StringAssert.Contains("float thr = lerp(_CapTear.x, _CapTear.y, sea) - _CapLip.w * (1.0 - sea);", src);
            StringAssert.Contains("float up = saturate((hn - onset) / max(_CapCrestSpan * _CapLipShape.x, 1e-3));", src);
            StringAssert.Contains("float body = torn * smoothstep(0.0, CAP_LIP_FOOT, up) * on;", src);
            StringAssert.Contains("float lipAge = (1.0 - up) * _CapLipShape.z + behind * _CapLipShape.w;", src);
            StringAssert.Contains("float oldAge = lerp(saturate(_CapTear.w * 2.0), _CapLipShape.z + _CapLipShape.w, down);", src);
            StringAssert.Contains("[branch] if (_CapLip.x > 0.0)", src, "share 0 skips the lips: bit-exact");
            StringAssert.Contains("ccCover = lerp(ccCover, lipCover, saturate(_CapLip.x));", src);
            StringAssert.Contains("crestDir = trains[j].xy;", src, "the lip lies along the winning train's crest");
            StringAssert.Contains("- _CapLip: {r: 1, g: 3, b: 0.8, a: 0.06}", Mat());
            StringAssert.Contains("- _CapLipShape: {r: 2.5, g: 0.2, b: 0.15, a: 0.2}", Mat());
            Assert.AreEqual(WhitecapCrestMath.LipFoot, 0.15f, 0f);
        }

        // [end]
    }
}
