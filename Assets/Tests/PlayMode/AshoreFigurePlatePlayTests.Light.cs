using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Under a lamp a mesh is lit by its faces (<c>HHLampFaceRatio</c>), read from the hull depth. A figure is
    /// not in that depth, so whoever stood in front of a truck took the truck's dark side and looked
    /// see-through. These frames shoot her with the thing behind her and without it: her own pixels keep
    /// their colours either way. They need a graphics device.
    /// </summary>
    public partial class AshoreFigurePlatePlayTests
    {
        /// <summary>A pixel of hers may move this much in linear light before it counts: rounding, and no more.</summary>
        const float ShadeTolerance = .12f;

        // 900 lines is one screen pixel per art pixel (she is drawn with the hulls); 1800 is two (her own target).
        [UnityTest]
        public IEnumerator Light_TheTruckBehindHerLendsHerNoShade_NineMileCreekNight([Values(900, 1800)] int lines)
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return Arrive(NineMileCreekScene, Night);
            yield return HerColoursHoldInFrontOf(TheDually(out _, out _), "light-truck-ninemile-night", lines);
        }

        [UnityTest]
        public IEnumerator Light_TheQuadBehindHerLendsHerNoShade_StPetersNight([Values(900, 1800)] int lines)
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return Arrive(StPetersScene, Night);
            TheMachineRow(out _, out _, out _);
            yield return HerColoursHoldInFrontOf(GameObject.Find(StPetersMachines.QuadName), "light-quad-stpeters-night", lines);
        }

        IEnumerator HerColoursHoldInFrontOf(GameObject behind, string key, int lines)
        {
            Vector2 middle = behind.transform.position;
            yield return StandHer(middle, middle, 8f, $"'{behind.name}'");
            yield return Feet(behind);
            yield return LampAt(_foot + new Vector2(-1.5f, -.9f));
            yield return _stage.FrameOn(_foot + Vector2.up, lines);
            PutHerAt(_foot, withBody: false);
            QuietTheFlicker();
            yield return null;
            HerColoursHoldWithout(behind, $"{key}-{lines}");
        }

        Vector2 _foot;

        /// <summary>The ground just this side of the thing, read off its picture: its bounds hold more than it draws.</summary>
        IEnumerator Feet(GameObject thing)
        {
            Renderer[] parts = thing.GetComponentsInChildren<Renderer>().Where(Shown).ToArray();
            byte[] with = _stage.Capture();
            foreach (Renderer r in parts) r.forceRenderingOff = true;
            byte[] gone = _stage.Capture();
            foreach (Renderer r in parts) r.forceRenderingOff = false;
            bool[] m = Changed(with, gone);
            int w = _stage.Width, h = _stage.Height, x0 = w, x1 = 0, low = h;
            for (int p = 0; p < m.Length; p++)
            {
                if (!m[p]) continue;
                x0 = Mathf.Min(x0, p % w); x1 = Mathf.Max(x1, p % w); low = Mathf.Min(low, p / w);
            }
            Assert.Less(low, h, $"'{thing.name}' is not in the frame");
            Vector3 at = _stage.Camera.ViewportToWorldPoint(new Vector3((x0 + x1) * .5f / w, low / (float)h, 10f));
            _foot = new Vector2(at.x, at.y - .1f);
            yield return null;
        }

        IEnumerator LampAt(Vector2 at)
        {
            var host = _stage.Track(new GameObject("LightPlateLamp"));
            var site = LampPosts.OnGround(LampPosts.DecorFamily, LampPosts.LanternPost, at, SouthDegrees, "plate lamp");
            Assert.AreEqual(1, LampPosts.Place(host.transform, new[] { site }, null, 0f, $"[{PlateDir}]"), "the plate lamp");
            for (int f = 0; f < 4; f++) yield return null;
            QuietTheFlicker();
        }

        void ShowHerMesh()
        {
            Assert.IsTrue(_figure.EnterAshore(_sprite), "no figure id was free for her");
            _figure.SetAshoreYaw(_skin.AzimuthCounterClockwise ? -SouthDegrees : SouthDegrees);
            _figure.Visible = true;
            _sprite.forceRenderingOff = true;
        }

        void HerColoursHoldWithout(GameObject behind, string key)
        {
            ShowHerMesh();
            // No bloom: a machine under a lamp glows over whoever is near it, and that is not her shade.
            _stage.Camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            Renderer[] parts = behind.GetComponentsInChildren<Renderer>().Where(Shown).ToArray();
            byte[] both = _stage.Capture();
            float faces = Shader.GetGlobalFloat(FaceCount);
            Shader.SetGlobalFloat(FaceCount, 0f);
            byte[] asGround = _stage.Capture();
            Shader.SetGlobalFloat(FaceCount, faces);
            _figure.Visible = false;
            byte[] without = _stage.Capture();
            foreach (Renderer r in parts) r.forceRenderingOff = true;
            byte[] ground = _stage.Capture();
            _figure.Visible = true;
            byte[] alone = _stage.Capture();
            foreach (Renderer r in parts) r.forceRenderingOff = false;
            _stage.SavePlate(key + ".png", both);
            _stage.SavePlate(key + "-alone.png", alone);

            // Her: what she changes in both pictures, in from her edge, and over the thing behind her.
            int w = _stage.Width, h = _stage.Height;
            bool[] her = Erode(And(Changed(both, without), Changed(alone, ground)), w, h, 1);
            bool[] over = And(her, Changed(without, ground));
            int seen = 0, shaded = 0, byFace = 0;
            for (int p = 0; p < her.Length; p++)
                if (her[p] && Shaded(both, asGround, p)) byFace++;
            for (int p = 0; p < over.Length; p++)
            {
                if (!over[p]) continue;
                double a = WharfNightStage.LumaLinear(both, p), b = WharfNightStage.LumaLinear(alone, p);
                if (System.Math.Max(a, b) < .002) continue;     // too dark for eight bits to tell
                seen++;
                if (Shaded(both, alone, p)) shaded++;
            }
            Debug.Log($"[light] {key} {seen} px of her over '{behind.name}', {shaded} shaded by it; {byFace} of {Count(her)} lit by face; lamps {faces}");
            Assert.Greater(faces, 0f, $"{key}: no lamp lights a mesh by its faces here, so this frame shows nothing");
            Assert.Greater(seen, 100, $"{key}: she does not stand over '{behind.name}' in this frame");
            Assert.LessOrEqual(shaded, seen * .02f, $"{key}: '{behind.name}' behind her shades her own pixels");
            Assert.LessOrEqual(byFace, Count(her) * .02f, $"{key}: a lamp lights her face by face, not as the ground she stands on");
        }

        static readonly int FaceCount = Shader.PropertyToID("_HHLampFaceCount");

        static bool Shaded(byte[] x, byte[] y, int p)
        {
            double a = WharfNightStage.LumaLinear(x, p), b = WharfNightStage.LumaLinear(y, p), most = System.Math.Max(a, b);
            return most >= .002 && System.Math.Abs(a - b) > ShadeTolerance * most;
        }
    }
}
