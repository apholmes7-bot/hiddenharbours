using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>A boat's lamps light the boat around them</b> (owner, 2026-12-15: "should boat lights iluminate the
    /// hull/mesh objects around them? ambient glow"). Each frame this picks the lit boat lamps nearest the
    /// camera, at most <see cref="MaxLamps"/>, and hands them to the hull overlay shader as globals
    /// (HiddenHarboursIsoFacetOverlay.shader, <c>HHBoatGlowAdd</c>): red and green on the skin by the
    /// sidelights, the warm spill (<see cref="BoatLampGlowLook.SpillColor"/>) on the roof and mast by the
    /// masthead, ahead of the searchlight, on the transom and after deck by the stern light, a pool drawn out
    /// aft by the deck light, and a self-lit lens on every lamp that burns. The light is ADDED in the lamp's
    /// colour with the night's hue divided out, so it survives the night tint as lamplight.
    ///
    /// <para><b>Why globals and not lights.</b> No real-time light, no pool quad, no extra draw: the overlay
    /// every mesh hull, fitting, deck prop and figure already draws reads a fixed array. A face is lit by its
    /// own normal (read from the hull depth as the pools' face term reads it), so the far side stays dark, and
    /// the light is cut into flat bands. Because the lamps are taken from their fittings' lenses through the
    /// posed hull each frame (<see cref="BoatLamps"/>), the glow moves with the boat at every heading, heel
    /// and heave.</para>
    ///
    /// <para><b>The darkness rule is the lamps' own:</b> a lamp counts only while its glow is enabled (the
    /// regime) and its night gate is open (<see cref="SceneLight.NightGateNow"/>), so by day the count is 0
    /// and the shader returns every pixel untouched.</para>
    ///
    /// <para>Visual only (rule 5): reads the lamps, the tint and the camera; drives no sim, saves nothing.
    /// No per-frame allocation (rule 7).</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]   // after BoatLamps (-105) has posed every glow this frame
    public sealed class BoatLampGlowSystem : MonoBehaviour
    {
        /// <summary>The most lamps the overlay reads: the shader's HH_BOAT_GLOW_MAX.</summary>
        public const int MaxLamps = 16;

        private const float CycleActiveLuminance = 0.001f;

        private static readonly int IdCount  = Shader.PropertyToID("_HHBoatGlowCount");
        private static readonly int IdPlane  = Shader.PropertyToID("_HHBoatGlowPlane");
        private static readonly int IdScale  = Shader.PropertyToID("_HHBoatGlowScale");
        private static readonly int IdParams = Shader.PropertyToID("_HHBoatGlowParams");
        private static readonly int IdLamp   = Shader.PropertyToID("_HHBoatGlowLamp");
        private static readonly int IdColor  = Shader.PropertyToID("_HHBoatGlowColor");
        private static readonly int IdAim    = Shader.PropertyToID("_HHBoatGlowAim");
        private static readonly int IdSurface = Shader.PropertyToID("_HHBoatGlowSurface");
        private static readonly int IdFalloff = Shader.PropertyToID("_HHBoatGlowFalloff");
        private static readonly int IdDayNightTint = Shader.PropertyToID("_DayNightTint");

        private static readonly Vector4[] s_Lamp = new Vector4[MaxLamps];
        private static readonly Vector4[] s_Color = new Vector4[MaxLamps];
        private static readonly Vector4[] s_Aim = new Vector4[MaxLamps];

        /// <summary>The shader's "no cone" (a cone cosine under -1).</summary>
        private const float NoCone = -2f;
        private static readonly float[] s_DistSq = new float[MaxLamps];

        private static BoatLampGlowSystem s_Instance;
        private int _count;

        /// <summary>The live system (null before install).</summary>
        public static BoatLampGlowSystem Instance => s_Instance;

        /// <summary>How many lamps the last frame handed the shader. Tests and the cost plate.</summary>
        public int LiveCount => _count;

        /// <summary>Lamp <paramref name="i"/> of the last frame: (x, ground y, height, reach). Tests.</summary>
        public static Vector4 LampAt(int i) => s_Lamp[i];

        /// <summary>Lamp <paramref name="i"/>'s colour and gain. Tests.</summary>
        public static Vector4 ColorAt(int i) => s_Color[i];

        /// <summary>Lamp <paramref name="i"/>'s shape: (axis x stretch, cone cosine). Tests.</summary>
        public static Vector4 AimAt(int i) => s_Aim[i];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var host = new GameObject("BoatLampGlowSystem") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<BoatLampGlowSystem>();
        }

        private void Awake() => s_Instance = this;

        private void OnEnable() { if (s_Instance == null) s_Instance = this; }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(IdCount, 0f);
            _count = 0;
            if (s_Instance == this) s_Instance = null;
        }

        private void LateUpdate() => PublishFrame(ResolveCamera());

        /// <summary>One frame: choose the lamps and publish them. Public so a fixture can drive a frame.</summary>
        public void PublishFrame(Camera camera)
        {
            _count = 0;
            BoatLampGlowLook look = BoatLampGlowLook.Current;
            if (look == null || !look.Enabled
                || !DisplacedWaterRegistry.TryGetIsoDepthFrame(out WaterIsoDepthFrame frame))
            {
                Shader.SetGlobalFloat(IdCount, 0f);
                return;
            }

            Color tint = Shader.GetGlobalColor(IdDayNightTint);
            float luma = LightMath.Luminance(tint);
            bool cycleActive = luma >= CycleActiveLuminance;
            float ambient = LightMath.FrameAmbientLuminance(tint, QualitySettings.activeColorSpace == ColorSpace.Linear);
            Vector4 plane = LightMath.HullHeightPlane(frame.ReferenceY, frame.CosElev, frame.SinElev, frame.BaseZ,
                DisplacedWaterMath.HullDepthShear(HiddenHarbours.Core.IsoGround.CameraElevationDegrees));
            float scale = HiddenHarbours.Core.IsoGround.HeightScale;
            Vector2 eye = camera != null ? (Vector2)camera.transform.position : Vector2.zero;

            IReadOnlyList<BoatLamps> boats = BoatLamps.Live;
            for (int b = 0; b < boats.Count; b++)
            {
                BoatLamps boat = boats[b];
                if (boat == null || !boat.isActiveAndEnabled || !boat.LampsOn) continue;
                IsoFacetHullRenderer hull = boat.Hull;
                Transform posed = boat.Posed;
                if (hull == null || posed == null) continue;
                HiddenHarbours.Core.HullLamp[] lamps = boat.Lamps;
                SceneLight[] lights = boat.Lights;
                if (lights != null)
                    for (int i = 0; i < lights.Length && i < lamps.Length; i++)
                        Consider(lights[i], look.For(lamps[i].Kind), look.SpillFor(lamps[i].Kind, lights[i] != null ? lights[i].Color : Color.white),
                                 boat.ShownShare(i), posed.TransformPoint(hull.LampLens(i)), Vector4.zero, NoCone,
                                 look, luma, cycleActive, ambient, plane, scale, eye);
                HiddenHarbours.Core.BoatLampFittingSet.WorkLight[] work = hull.WorkLights;
                for (int w = 0; w < work.Length; w++)
                {
                    if (!boat.WorkLightOn(work[w].Kind)) continue;
                    BoatLampGlowLook.Glow g = look.ForWork(work[w].Kind, out Color wc);
                    float wgate = LightMath.NightGateWithFallback(luma, look.WorkGateThreshold, look.WorkGateSoftness, cycleActive, 1f);
                    // A deck light's pool is drawn out aft (rig -y) along her length; a lantern's is round.
                    Vector3 lens = posed.TransformPoint(work[w].LensMetres);
                    Vector4 aim = Vector4.zero;
                    if (work[w].Kind == HiddenHarbours.Core.BoatLampFittingSet.WorkLightKind.DeckLight)
                        aim = PoolAxis(lens, posed.TransformPoint(work[w].LensMetres + Vector3.down), plane, scale, look.DeckLightAftStretch);
                    Add(g, wc, wgate, lens, aim, NoCone, look, ambient, plane, scale, eye);
                }
                BoatSpotlight beam = boat.Beam;
                if (beam != null && beam.HullMounted)
                {
                    // The searchlight lights only AHEAD of its lens (rig +y, the boat's heading, as its beam).
                    Vector3 lens = posed.TransformPoint(beam.HullMountRigMetres);
                    Vector4 aim = PoolAxis(lens, posed.TransformPoint(beam.HullMountRigMetres + Vector3.up), plane, scale, 1f);
                    float cone = Mathf.Cos(0.5f * look.SearchlightConeDegrees * Mathf.Deg2Rad);
                    Consider(beam.Light, look.For(HiddenHarbours.Core.HullLampKind.Spotlight), look.SpillColor,
                             1f, lens, aim, cone, look, luma, cycleActive, ambient, plane, scale, eye);
                }
            }

            Shader.SetGlobalVectorArray(IdLamp, s_Lamp);
            Shader.SetGlobalVectorArray(IdColor, s_Color);
            Shader.SetGlobalVectorArray(IdAim, s_Aim);
            Shader.SetGlobalVector(IdPlane, plane);
            Shader.SetGlobalFloat(IdScale, scale);
            Shader.SetGlobalVector(IdParams, new Vector4(look.Bands, look.LensRadiusMetres, look.LensGainMultiple, look.BandCurve));
            Shader.SetGlobalVector(IdFalloff, new Vector4(look.FalloffPower, look.FacingWrap, 0f, 0f));
            Shader.SetGlobalVector(IdSurface, new Vector4(look.SurfaceHueTakenOut, look.SurfaceFloor, look.TintHueCompensation,
                                                          HiddenHarbours.Core.FigurePixelGrid.ArtPixelsPerMetre));
            Shader.SetGlobalFloat(IdCount, _count);
        }

        /// <summary>A direction on her, from <paramref name="from"/> toward <paramref name="toward"/> (both world),
        /// in the pool frame the shader measures in, as a unit axis times <paramref name="stretch"/>.</summary>
        private static Vector4 PoolAxis(Vector3 from, Vector3 toward, Vector4 plane, float scale, float stretch)
        {
            Vector3 a = LightMath.HullPoint(from.x, from.y, from.z, plane, scale);
            Vector3 b = LightMath.HullPoint(toward.x, toward.y, toward.z, plane, scale);
            Vector3 d = b - a;
            float m = d.magnitude;
            if (m < 1e-6f) return Vector4.zero;
            d *= Mathf.Max(1f, stretch) / m;
            return new Vector4(d.x, d.y, d.z, 0f);
        }

        private void Consider(SceneLight light, BoatLampGlowLook.Glow glow, Color spill, float shown, Vector3 lensWorld, Vector4 aim,
                              float cone, BoatLampGlowLook look, float luma, bool cycleActive, float ambient,
                              Vector4 plane, float scale, Vector2 eye)
        {
            if (light == null || !light.isActiveAndEnabled) return;
            if (glow.Strength <= 0f || glow.ReachMetres <= 0f) return;
            // A flush sidelight turned from the camera lights nothing the camera can see of her.
            float gate = light.NightGateNow(luma, cycleActive) * shown;
            Add(glow, spill, gate, lensWorld, aim, cone, look, ambient, plane, scale, eye);
        }

        private void Add(BoatLampGlowLook.Glow glow, Color c, float gate, Vector3 lensWorld, Vector4 aim, float cone,
                         BoatLampGlowLook look, float ambient, Vector4 plane, float scale, Vector2 eye)
        {
            if (gate <= 0f || glow.Strength <= 0f || glow.ReachMetres <= 0f) return;
            float distSq = ((Vector2)lensWorld - eye).sqrMagnitude;

            // Nearest the camera win the slots (insertion into a fixed array, no allocation).
            int at = _count;
            while (at > 0 && s_DistSq[at - 1] > distSq) at--;
            if (at >= MaxLamps) return;
            int last = Mathf.Min(_count, MaxLamps - 1);
            for (int k = last; k > at; k--) { s_Lamp[k] = s_Lamp[k - 1]; s_Color[k] = s_Color[k - 1]; s_Aim[k] = s_Aim[k - 1]; s_DistSq[k] = s_DistSq[k - 1]; }

            // The colours are authored as seen (sRGB); the array is a plain vector, which Unity hands the shader
            // as it is, so it is taken to linear here, as SetGlobalColor would (else a warm amber arrives pale).
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            Vector3 p = LightMath.HullPoint(lensWorld.x, lensWorld.y, lensWorld.z, plane, scale);
            float gain = LightMath.PoolBaseGain(glow.Strength, 1f, gate, ambient, look.MaxGain);
            s_Lamp[at] = new Vector4(p.x, p.y, p.z, glow.ReachMetres);
            s_Color[at] = new Vector4(c.r, c.g, c.b, gain);
            s_Aim[at] = new Vector4(aim.x, aim.y, aim.z, cone);
            s_DistSq[at] = distSq;
            if (_count < MaxLamps) _count++;
        }

        private static Camera ResolveCamera()
        {
            Camera cam = Camera.main;
            if (cam != null) return cam;
            Camera[] all = Camera.allCameras;
            return (all != null && all.Length > 0) ? all[0] : null;
        }
    }
}
