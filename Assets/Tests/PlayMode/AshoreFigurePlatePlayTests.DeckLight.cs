using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// A boat's own lamps used to turn the people on her deck the deck's colour, and in the widest view speckled
    /// them black. Each of them is now his own paint times ONE light. These frames shoot him with her lamps' glow
    /// and without it: the two pictures differ by the same factor on every pixel of him.
    /// </summary>
    public partial class AshoreFigurePlatePlayTests
    {
        /// <summary>From the dory with her lantern to the lobster carrier.</summary>
        static readonly string[] LitBoats =
            { "Dory", "ConsoleSkiff", "CapeIslander", "LobsterInshoreHardtopNewfoundland", "LobsterCarrier" };

        static readonly int GlowCount = Shader.PropertyToID("_HHBoatGlowCount");

        /// <summary>How far one pixel's own factor may lie from his median and still be the same light.</summary>
        const float OneLightTolerance = .06f;

        [UnityTest, Timeout(900000)]
        public IEnumerator DeckLight_TheCrewKeepTheirOwnColours([Values(900, 1800)] int lines)
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return Arrive(StPetersScene, Night);
            var wrong = new List<string>();
            int lit = 0;
            for (int b = 0; b < LitBoats.Length; b++)
            {
                yield return MoorForLight(LitBoats[b], b);
                Vector2 at = _skipper.position;
                yield return _stage.FrameOn(at + Vector2.up, lines);
                _stage.Camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                foreach (IsoCharacterFigureRenderer who in CrewDrawn())
                {
                    OneLight seen = MeasureOneLight(who);
                    Debug.Log($"[decklight] {LitBoats[b]} {lines} {who.transform.parent.name}: {seen}");
                    if (seen.Pixels < 60) wrong.Add($"{LitBoats[b]}: only {seen.Pixels} pixels of him in the frame");
                    if (seen.Odd > seen.Pixels * .03f) wrong.Add($"{LitBoats[b]}: {seen}");
                    if (seen.Factor > 1.05f) lit++;
                }
                InEveryPoseAndAlongTheDeck(LitBoats[b], lines, wrong);
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            Assert.Greater(lit, 0, "no lamp lit anybody, so these frames show nothing");
        }

        /// <summary>Hauling, at the wheel, seated and walking; and brighter near her lamp than away from it.</summary>
        void InEveryPoseAndAlongTheDeck(string boat, int lines, List<string> wrong)
        {
            IsoCharacterFigureRenderer man = CrewDrawn()[0];
            BoatLampGlowSystem glow = Resources.FindObjectsOfTypeAll<BoatLampGlowSystem>().First(g => g.isActiveAndEnabled);
            foreach (string clip in new[] { "haul", "drive", "sitIdle", "walk" })
            {
                Assert.IsTrue(man.SetPose(clip, 2), clip);
                OneLight seen = MeasureOneLight(man);
                if (seen.Pixels < 60 || seen.Odd > seen.Pixels * .03f) wrong.Add($"{boat} {clip}: {seen}");
            }
            // Where along her deck (metres from his place) her lamp is near, and where it is far. The skiff carries
            // no lamp that reaches her deck; the lobster boat's deck rises aft of him before her light falls a step,
            // and a man slid along it without being lifted sinks to his boots.
            (float near, float far) step;
            switch (boat)
            {
                case "Dory": step = (2.1f, 0f); break;
                case "CapeIslander": step = (2.1f, 0f); break;
                case "LobsterCarrier": step = (0f, -2.1f); break;
                default: return;
            }
            Vector3 home = man.transform.localPosition;
            OneLight At(float metres)
            {
                man.transform.localPosition = home + Vector3.up * metres;
                glow.PublishFrame(_stage.Camera);
                OneLight seen = MeasureOneLight(man);
                if (seen.Odd > seen.Pixels * .03f) wrong.Add($"{boat} at {metres} m: {seen}");
                return seen;
            }
            OneLight near = At(step.near), far = At(step.far);
            man.transform.localPosition = home;
            glow.PublishFrame(_stage.Camera);
            Debug.Log($"[decklight] {boat} {lines} near her lamp {near}, away from it {far}");
            if (near.Factor < far.Factor * 1.5f) wrong.Add($"{boat}: x{near.Factor:0.0} near her lamp, x{far.Factor:0.0} away from it");
        }

        struct OneLight
        {
            public int Pixels, Odd;
            public float Factor;
            public override string ToString() => $"{Odd} of {Pixels} pixels not his own paint times one light (x{Factor:0.0})";
        }

        IEnumerator MoorForLight(string hull, int slot)
        {
            BoatOwnerDef owner = null;
            foreach (string g in AssetDatabase.FindAssets("t:BoatOwnerDef", new[] { OwnersFolder }))
            {
                var o = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(g));
                if (o != null && o.IsPresentable() && o.Skipper != null && o.AboardCount() > 0) { owner = o; break; }
            }
            Assert.IsNotNull(owner, "no owner with a skipper");
            BoatHullDef boat = AssetDatabase.FindAssets($"{hull} t:BoatHullDef")
                .Select(g => AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(g)))
                .First(d => d.name == hull);
            owner = Object.Instantiate(owner);
            owner.Id = "owner.light_" + hull.ToLowerInvariant();
            owner.Boat = boat;
            owner.HullPaint = null;
            Time.timeScale = 1f;
            yield return Moor(owner, new Vector2(214f + 34f * slot, -46f), StPetersBuilder.DoryMooredHeadingDegrees);
            for (int f = 0; f < 6; f++) yield return null;
        }

        IsoCharacterFigureRenderer[] CrewDrawn() => _boat.GetComponentsInChildren<Transform>(true)
            .Select(t => t.GetComponent<IsoCharacterFigureRenderer>()).Where(f => f != null && f.isActiveAndEnabled && f.Visible).ToArray();

        OneLight MeasureOneLight(IsoCharacterFigureRenderer who)
        {
            float[] with = ReadLinear();
            float count = Shader.GetGlobalFloat(GlowCount);
            Shader.SetGlobalFloat(GlowCount, 0f);
            float[] without = ReadLinear();
            Shader.SetGlobalFloat(GlowCount, count);
            who.Visible = false;
            float[] gone = ReadLinear();
            who.Visible = true;

            int w = _stage.Width, h = _stage.Height;
            var his = new bool[w * h];
            for (int p = 0; p < his.Length; p++)
                for (int c = 0; c < 3; c++)
                    his[p] |= Mathf.Abs(with[p * 4 + c] - gone[p * 4 + c]) > .02f * Mathf.Max(with[p * 4 + c], 1e-4f);
            his = Erode(his, w, h, Mathf.Max(1, h / 900));

            var odd = new bool[his.Length];
            float factor = 0f;
            for (int c = 0; c < 3; c++)
            {
                var ratios = new List<float>();
                for (int p = 0; p < his.Length; p++)
                    if (his[p] && without[p * 4 + c] > 2e-5f) ratios.Add(with[p * 4 + c] / without[p * 4 + c]);
                if (ratios.Count == 0) continue;
                ratios.Sort();
                float one = ratios[ratios.Count / 2];
                factor = Mathf.Max(factor, one);
                for (int p = 0; p < his.Length; p++)
                    if (his[p] && without[p * 4 + c] > 2e-5f)
                        odd[p] |= Mathf.Abs(with[p * 4 + c] / without[p * 4 + c] - one) > OneLightTolerance * one;
            }
            return new OneLight { Pixels = Count(his), Odd = Count(odd), Factor = factor };
        }

        float[] ReadLinear()
        {
            _stage.Camera.Render();
            RenderTexture from = _stage.Camera.targetTexture, was = RenderTexture.active;
            RenderTexture.active = from;
            var tex = new Texture2D(from.width, from.height, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0);
            float[] data = tex.GetRawTextureData<float>().ToArray();
            RenderTexture.active = was;
            Object.DestroyImmediate(tex);
            return data;
        }
    }
}
