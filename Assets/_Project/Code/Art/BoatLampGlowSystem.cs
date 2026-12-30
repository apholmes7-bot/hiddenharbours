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

        internal const float CycleActiveLuminance = 0.001f;

        private static readonly int IdCount  = Shader.PropertyToID("_HHBoatGlowCount");
        private static readonly int IdPlane  = Shader.PropertyToID("_HHBoatGlowPlane");
        private static readonly int IdScale  = Shader.PropertyToID("_HHBoatGlowScale");
        private static readonly int IdParams = Shader.PropertyToID("_HHBoatGlowParams");
        private static readonly int IdLamp   = Shader.PropertyToID("_HHBoatGlowLamp");
        private static readonly int IdColor  = Shader.PropertyToID("_HHBoatGlowColor");
        private static readonly int IdAim    = Shader.PropertyToID("_HHBoatGlowAim");
        private static readonly int IdSurface = Shader.PropertyToID("_HHBoatGlowSurface");
        private static readonly int IdFalloff = Shader.PropertyToID("_HHBoatGlowFalloff");
        private static readonly int IdFigureCount = Shader.PropertyToID("_HHDeckFigureCount");
        private static readonly int IdFigure = Shader.PropertyToID("_HHDeckFigure");
        private static readonly int IdFigureLight = Shader.PropertyToID("_HHDeckFigureLight");
        private static readonly int IdOwner = Shader.PropertyToID("_HHBoatGlowOwner");
        private static readonly int IdCloth = Shader.PropertyToID("_HHBoatGlowCloth");
        private static readonly int IdDayNightTint = Shader.PropertyToID("_DayNightTint");

        private static readonly Vector4[] s_Lamp = new Vector4[MaxLamps];
        private static readonly Vector4[] s_Color = new Vector4[MaxLamps];
        private static readonly Vector4[] s_Aim = new Vector4[MaxLamps];
        // Whose lamp each is: (hull id, fore-block base, fore-block span, 0), over 255 as the overlay reads ids.
        // A boat's lamps light HER: a neighbour moored alongside is not washed by them.
        private static readonly Vector4[] s_Owner = new Vector4[MaxLamps];
        private static Vector4 s_BoatOwner;
        // How far above each lamp her sail begins, metres (0 = she carries none): light passes through cloth.
        private static readonly float[] s_Cloth = new float[MaxLamps];

        /// <summary>The shader's "no cone" (a cone cosine under -1).</summary>
        private const float NoCone = -2f;
        private static readonly float[] s_DistSq = new float[MaxLamps];

        // No static handle on the system itself: it holds no state but the last frame's published lamps, read
        // below by tests (one-player assumptions census).
        private static int s_Count;

        /// <summary>How many lamps the last frame handed the shader. Tests and the cost plate.</summary>
        public static int LiveCount => s_Count;

        /// <summary>Lamp <paramref name="i"/> of the last frame: (x, ground y, height, reach). Tests.</summary>
        public static Vector4 LampAt(int i) => s_Lamp[i];

        /// <summary>Lamp <paramref name="i"/>'s colour and gain. Tests.</summary>
        public static Vector4 ColorAt(int i) => s_Color[i];

        /// <summary>Lamp <paramref name="i"/>'s shape: (axis x stretch, cone cosine). Tests.</summary>
        public static Vector4 AimAt(int i) => s_Aim[i];

        /// <summary>
        /// What the overlay's flat-band glow gives one surface point from one lamp, before colour and gain: the
        /// C# statement of <c>HHBoatGlowAdd</c>'s per-lamp level (HiddenHarboursIsoFacetOverlay.shader), so a
        /// test can pin what a lamp reaches. All vectors in the pool frame; <paramref name="normal"/> a unit
        /// face normal; <paramref name="aim"/> axis x stretch and cone cosine as published. 0 = no light.
        /// </summary>
        public static float LevelAt(Vector3 point, Vector3 normal, Vector4 lamp, Vector4 aim, BoatLampGlowLook look)
        {
            Vector3 fromL = point - (Vector3)lamp;
            float dTrue = fromL.magnitude;
            float reach = Mathf.Max(lamp.w, 1e-4f);
            if (dTrue <= look.LensRadiusMetres) return 1f;
            Vector3 a = new Vector3(aim.x, aim.y, aim.z);
            float stretch = a.magnitude;
            Vector3 axis = stretch > 1e-4f ? a / stretch : Vector3.zero;
            if (aim.w >= -1f && Vector3.Dot(fromL / dTrue, axis) < aim.w) return 0f;
            Vector3 shaped = fromL;
            float along = Vector3.Dot(fromL, axis);
            if (stretch > 1f && along > 0f) shaped -= axis * (along * (1f - 1f / stretch));
            float d = shaped.magnitude;
            if (d >= reach) return 0f;
            float nl = Vector3.Dot(normal, -fromL / dTrue);
            if (nl <= 0f) return 0f;
            float wrap = look.FacingWrap;
            float facing = Mathf.Clamp01((Vector3.Dot(normal, -shaped / Mathf.Max(d, 1e-5f)) + wrap) / (1f + wrap));
            float t = Mathf.Pow(Mathf.Clamp01(1f - d / reach), look.FalloffPower) * facing;
            if (t <= 0f) return 0f;
            int bands = look.Bands;
            return Mathf.Pow(Mathf.Ceil(t * bands - 1e-3f) / bands, look.BandCurve);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var host = new GameObject("BoatLampGlowSystem") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<BoatLampGlowSystem>();
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(IdCount, 0f);
            s_Count = 0;
        }

        private void LateUpdate() => PublishFrame(ResolveCamera());

        /// <summary>One frame: choose the lamps and publish them. Public so a fixture can drive a frame.</summary>
        public void PublishFrame(Camera camera)
        {
            s_Count = 0;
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
                int fore = hull.ForeHullId;
                s_BoatOwner = new Vector4(hull.HullId / 255f, fore / 255f, fore == 0 ? 0f : hull.ForeHullIdTop - fore + 1, 0f);
                HiddenHarbours.Core.HullLamp[] lamps = boat.Lamps;
                SceneLight[] lights = boat.Lights;
                if (lights != null)
                {
                    float screenCos = Mathf.Cos(look.ScreenHalfAngleDegrees * Mathf.Deg2Rad);
                    for (int i = 0; i < lights.Length && i < lamps.Length; i++)
                    {
                        // A screened lamp (a sidelight outboard, the stern light aft) lights only its own side of
                        // its screen: never the house inboard of it, nor the other side's fitting across her deck.
                        Vector3 lensRig = hull.LampLens(i);
                        Vector3 lens = posed.TransformPoint(lensRig);
                        Vector3 screen = BoatLampGlowLook.ScreenAxis(lamps[i].Kind, lensRig, hull.LampNormal(i));
                        Vector4 aim = Vector4.zero;
                        float cone = NoCone;
                        if (screen != Vector3.zero)
                        {
                            aim = PoolAxis(lens, posed.TransformPoint(lensRig + screen), plane, scale, 1f);
                            if (aim != Vector4.zero) cone = screenCos;
                        }
                        Consider(lights[i], look.For(lamps[i].Kind), look.SpillFor(lamps[i].Kind, lights[i] != null ? lights[i].Color : Color.white),
                                 boat.ShownShare(i), lens, aim, cone, look, luma, cycleActive, ambient, plane, scale, eye);
                    }
                }
                HiddenHarbours.Core.BoatLampFittingSet.WorkLight[] work = hull.WorkLights;
                for (int w = 0; w < work.Length; w++)
                {
                    if (!boat.WorkLightOn(work[w].Kind)) continue;
                    BoatLampGlowLook.Glow g = look.ForWork(work[w].Kind, out Color wc);
                    float ownReach = hull.WorkLightReach(w);   // the owner's table, per hull (0 = the look's)
                    if (ownReach > 0f) g.ReachMetres = ownReach;
                    float ownStrength = hull.WorkLightStrength(w);
                    if (ownStrength > 0f) g.Strength = ownStrength;
                    float wgate = LightMath.NightGateWithFallback(luma, look.WorkGateThreshold, look.WorkGateSoftness, cycleActive, 1f);
                    // A deck light's and a pole flood's pools are drawn out aft (rig -y) along her length; a lantern's is round.
                    Vector3 lens = posed.TransformPoint(work[w].LensMetres);
                    Vector4 aim = Vector4.zero;
                    if (work[w].Kind == HiddenHarbours.Core.BoatLampFittingSet.WorkLightKind.DeckLight ||
                        work[w].Kind == HiddenHarbours.Core.BoatLampFittingSet.WorkLightKind.RigFlood)
                        aim = PoolAxis(lens, posed.TransformPoint(work[w].LensMetres + Vector3.down), plane, scale, look.DeckLightAftStretch);
                    else if (work[w].Kind == HiddenHarbours.Core.BoatLampFittingSet.WorkLightKind.PoleFlood)
                        aim = PoolAxis(lens, posed.TransformPoint(work[w].LensMetres + Vector3.down), plane, scale, look.PoleFloodAftStretch);
                    Add(g, wc, wgate, lens, aim, NoCone, look, ambient, plane, scale, eye,
                        beside: work[w].Kind == HiddenHarbours.Core.BoatLampFittingSet.WorkLightKind.Lantern,
                        cloth: hull.WorkLightCloth(w));
                }
                // A lit cabin's windows: warm light out of each glazed wall the camera sees, onto her side deck and
                // rail below it, in the same steps; only out of the glass, so the wall it is set in takes none.
                BoatWindowGlow windows = boat.Windows;
                SceneLight[] spills = windows != null ? windows.Spills : null;
                HiddenHarbours.Core.HullWall[] walls = windows != null ? windows.SpillWalls : null;
                if (spills != null && walls != null)
                {
                    float windowCos = Mathf.Cos(look.WindowSpillHalfAngleDegrees * Mathf.Deg2Rad);
                    for (int s = 0; s < spills.Length && s < walls.Length; s++)
                    {
                        if (spills[s] == null || !spills[s].enabled) continue;
                        if (!windows.TryWallGlass(walls[s], out Vector3 glass, out Vector3 outward)) continue;
                        Vector4 aim = PoolAxis(glass, glass + outward, plane, scale, 1f);
                        if (aim == Vector4.zero) continue;
                        Consider(spills[s], look.WindowSpill, look.SpillColor, 1f, glass, aim, windowCos,
                                 look, luma, cycleActive, ambient, plane, scale, eye);
                    }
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
            Shader.SetGlobalVectorArray(IdOwner, s_Owner);
            Shader.SetGlobalFloatArray(IdCloth, s_Cloth);
            Shader.SetGlobalVector(IdPlane, plane);
            Shader.SetGlobalFloat(IdScale, scale);
            Shader.SetGlobalVector(IdParams, new Vector4(look.Bands, look.LensRadiusMetres, look.LensGainMultiple, look.BandCurve));
            Shader.SetGlobalVector(IdFalloff, new Vector4(look.FalloffPower, look.FacingWrap, look.ThroughClothShare, 0f));
            Shader.SetGlobalVector(IdSurface, new Vector4(look.SurfaceHueTakenOut, look.SurfaceFloor, look.TintHueCompensation,
                                                          HiddenHarbours.Core.FigurePixelGrid.ArtPixelsPerMetre));
            Shader.SetGlobalFloat(IdCount, s_Count);
            PublishFigures(look, ambient, plane, scale, eye);
        }

        /// <summary>The most people on lit decks the overlay reads: the shader's HH_DECK_FIGURE_MAX.</summary>
        public const int MaxFigures = 32;
        private static readonly Vector4[] s_Figure = new Vector4[MaxFigures];
        private static readonly Vector4[] s_FigureLight = new Vector4[MaxFigures];
        private static readonly float[] s_FigureDistSq = new float[MaxFigures];
        private static int s_Figures;

        /// <summary>How many people on lit decks the last frame handed the shader, and one of them: (feet x, feet y,
        /// hull id / 255) and the light it takes. Tests.</summary>
        public static int FigureCount => s_Figures;
        public static Vector4 FigureAt(int i) => s_Figure[i];
        public static Vector4 FigureLightAt(int i) => s_FigureLight[i];

        // One light for each person aboard a boat with a lamp lit, nearest the camera first. No allocation.
        private static void PublishFigures(BoatLampGlowLook look, float ambient, Vector4 plane, float scale, Vector2 eye)
        {
            s_Figures = 0;
            IReadOnlyList<IsoCharacterFigureRenderer> all = HullMeshReflection.Figures;
            for (int i = 0; s_Count > 0 && i < all.Count; i++)
            {
                IsoCharacterFigureRenderer figure = all[i];
                IsoFacetHullRenderer hull = figure != null && figure.Visible && !figure.IsAshore ? figure.Hull : null;
                if (hull == null) continue;
                float id = hull.HullId / 255f;
                Vector3 feet = figure.transform.position;
                Vector3 light = Vector3.zero;
                bool lit = false;
                Vector3 point = LightMath.HullPoint(feet.x, feet.y, feet.z, plane, scale);
                for (int k = 0; k < s_Count; k++)
                {
                    if (Mathf.Abs(s_Owner[k].x - id) * 255f >= 0.5f) continue;
                    lit = true;
                    float level = s_Owner[k].w > 0.5f ? BesideLevelAt(point, s_Lamp[k], s_Aim[k], look)
                                                      : LevelAt(point, Vector3.forward, s_Lamp[k], s_Aim[k], look);
                    light += (Vector3)s_Color[k] * (s_Color[k].w * level);
                }
                if (!lit) continue;
                light = FigureLight(light, ambient, look.FigureMostLight);

                float distSq = ((Vector2)feet - eye).sqrMagnitude;
                int at = s_Figures;
                while (at > 0 && s_FigureDistSq[at - 1] > distSq) at--;
                if (at >= MaxFigures) continue;
                for (int k = Mathf.Min(s_Figures, MaxFigures - 1); k > at; k--)
                {
                    s_Figure[k] = s_Figure[k - 1];
                    s_FigureLight[k] = s_FigureLight[k - 1];
                    s_FigureDistSq[k] = s_FigureDistSq[k - 1];
                }
                s_Figure[at] = new Vector4(feet.x, feet.y, id, 0f);
                s_FigureLight[at] = light;
                s_FigureDistSq[at] = distSq;
                if (s_Figures < MaxFigures) s_Figures++;
            }
            Shader.SetGlobalVectorArray(IdFigure, s_Figure);
            Shader.SetGlobalVectorArray(IdFigureLight, s_FigureLight);
            Shader.SetGlobalFloat(IdFigureCount, s_Figures);
        }

        /// <summary>What a lantern standing on a thwart gives somebody sitting along from it: it is no higher than
        /// they are, so it lights their side, measured at the chest and square to the lamp. Measured as the deck at
        /// their feet is, a lantern that low would leave them dark two metres off.</summary>
        public static float BesideLevelAt(Vector3 feet, Vector4 lamp, Vector4 aim, BoatLampGlowLook look)
        {
            Vector3 chest = feet + new Vector3(0f, 0f, look.LanternChestMetres);
            return LevelAt(chest, ((Vector3)lamp - chest).normalized, lamp, aim, look);
        }

        /// <summary>The lamps' summed light on one person, held under <paramref name="most"/> of full day once the
        /// night (<paramref name="ambient"/>) has multiplied it: dimmed whole, so its colour holds.</summary>
        public static Vector3 FigureLight(Vector3 light, float ambient, float most)
        {
            float strongest = Mathf.Max(light.x, Mathf.Max(light.y, light.z)) * Mathf.Max(ambient, 0f);
            return strongest > most ? light * (most / strongest) : light;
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
                         BoatLampGlowLook look, float ambient, Vector4 plane, float scale, Vector2 eye, bool beside = false,
                         float cloth = 0f)
        {
            if (gate <= 0f || glow.Strength <= 0f || glow.ReachMetres <= 0f) return;
            float distSq = ((Vector2)lensWorld - eye).sqrMagnitude;

            // Nearest the camera win the slots (insertion into a fixed array, no allocation).
            int at = s_Count;
            while (at > 0 && s_DistSq[at - 1] > distSq) at--;
            if (at >= MaxLamps) return;
            int last = Mathf.Min(s_Count, MaxLamps - 1);
            for (int k = last; k > at; k--) { s_Lamp[k] = s_Lamp[k - 1]; s_Color[k] = s_Color[k - 1]; s_Aim[k] = s_Aim[k - 1]; s_Owner[k] = s_Owner[k - 1]; s_Cloth[k] = s_Cloth[k - 1]; s_DistSq[k] = s_DistSq[k - 1]; }

            // The colours are authored as seen (sRGB); the array is a plain vector, which Unity hands the shader
            // as it is, so it is taken to linear here, as SetGlobalColor would (else a warm amber arrives pale).
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            Vector3 p = LightMath.HullPoint(lensWorld.x, lensWorld.y, lensWorld.z, plane, scale);
            float gain = LightMath.PoolBaseGain(glow.Strength, 1f, gate, ambient, look.MaxGain);
            s_Lamp[at] = new Vector4(p.x, p.y, p.z, glow.ReachMetres);
            s_Color[at] = new Vector4(c.r, c.g, c.b, gain);
            s_Aim[at] = new Vector4(aim.x, aim.y, aim.z, cone);
            s_Owner[at] = s_BoatOwner;
            s_Owner[at].w = beside ? 1f : 0f;   // the shader reads x, y and z; this is for the people (PublishFigures)
            s_Cloth[at] = cloth;
            s_DistSq[at] = distSq;
            if (s_Count < MaxLamps) s_Count++;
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
