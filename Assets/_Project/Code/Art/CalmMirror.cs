using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The calm mirror's arithmetic, kept pure so EditMode tests can hold it without a camera.
    /// </summary>
    public static class CalmMirrorMath
    {
        /// <summary>1 on calm water, 0 once the sea reaches <see cref="WaterMirrorSettings.SeaFadeEnd"/>.</summary>
        public static float SeaFade(float seaState01, in WaterMirrorSettings s)
            => 1f - Smooth(s.SeaFadeStart, s.SeaFadeEnd, seaState01);

        /// <summary>0 on a flat sea, 1 at <see cref="WaterMirrorSettings.SeaFadeEnd"/>: drives the ripple and the breaks.</summary>
        public static float Roughness(float seaState01, in WaterMirrorSettings s)
            => Smooth(0f, s.SeaFadeEnd, seaState01);

        /// <summary>The strength the mirror is laid at: the owner's dial, faded out as the sea gets up.</summary>
        public static float EffectiveStrength(float dial, float seaState01, in WaterMirrorSettings s)
            => Mathf.Clamp01(dial) * SeaFade(seaState01, s);

        /// <summary>
        /// The share of the water's own object reflection the mirror takes over (0 = the water keeps all of
        /// it, today's look). While the mirror runs it owns the calm part, so the meshes never reflect twice;
        /// as the sea gets up the water has its reflection back. Dial 0 hands nothing over.
        /// </summary>
        public static float Handover(float dial, float seaState01, in WaterMirrorSettings s)
            => dial > 0f ? SeaFade(seaState01, s) : 0f;

        /// <summary>
        /// The hull reflection's fade length (metres above the waterline it takes to be gone) while the mirror
        /// owns <paramref name="handover"/> of the calm water. The fade belongs to the water's own streaky
        /// reflection (the sunset rowing clip, 11-22); the mirror reads the same picture as a TRUE reflection,
        /// where a dory's topsides and the crew aboard must reach the water whole. So the fade stretches as
        /// the mirror takes over: the given length at handover 0 (rough water, the water's look), no fade at
        /// all (0) at handover 1 (calm water, the mirror's). A length of 0 or less (no fade) stays as it is.
        /// </summary>
        public static float HullFadeMeters(float fadeMeters, float handover)
        {
            if (fadeMeters <= 0f || handover <= 0f) return fadeMeters;
            return handover >= 1f - 1e-3f ? 0f : fadeMeters / (1f - handover);
        }

        /// <summary>
        /// Pack every standable deck with a drawn outline (<see cref="IStandableOutline"/>) that touches
        /// <paramref name="view"/> into convex quads for the mirror's deck test: corners 0 and 1 in
        /// <paramref name="a"/>, 2 and 3 in <paramref name="b"/>, and in <paramref name="h"/>.x the height on
        /// screen (world units) of the face under the deck's front edge: its freeboard above
        /// <paramref name="waterLevel"/> at the lowest drawn corner, times <see cref="IsoGround.HeightScale"/>.
        /// A polygon is fanned into quads (a triangle repeats its last corner). Returns how many quads were
        /// written, never more than the shortest buffer. No allocation: the caller owns every buffer.
        /// </summary>
        public static int PackTops(IReadOnlyList<IStandableSurface> surfaces, Rect view, float waterLevel,
                                   Vector2[] outline, float[] elevation, Vector4[] a, Vector4[] b, Vector4[] h)
        {
            Texture2D atlas = null;
            return PackTops(surfaces, view, waterLevel, outline, elevation, a, b, h, null, ref atlas);
        }

        /// <summary>
        /// The same packing, and each quad's UNDERSIDE (<see cref="IReflectedUnderside"/>): <paramref name="h"/>.y
        /// its fascia rows, <paramref name="h"/>.z 1 when it has one (0 = none: the face band and open gaps,
        /// exactly as before), <paramref name="h"/>.w how far the deck's picture runs on past its outline
        /// (<see cref="UndersideDef.DrawnPastDeckMetres"/>, 0 = not at all), and in <paramref name="u"/> its cell (texels: x, y, width, height).
        /// <paramref name="atlas"/> is the one sheet every laid underside shares: the one passed in, or else the
        /// first usable piece's; a piece on any other sheet is not laid. <paramref name="u"/> may be null (no
        /// undersides at all). No allocation.
        /// </summary>
        public static int PackTops(IReadOnlyList<IStandableSurface> surfaces, Rect view, float waterLevel,
                                   Vector2[] outline, float[] elevation, Vector4[] a, Vector4[] b, Vector4[] h,
                                   Vector4[] u, ref Texture2D atlas)
        {
            if (surfaces == null || outline == null || elevation == null || a == null || b == null || h == null) return 0;
            int max = Mathf.Min(a.Length, Mathf.Min(b.Length, h.Length));
            if (u != null) max = Mathf.Min(max, u.Length);
            int n = 0;
            for (int s = 0; s < surfaces.Count && n < max; s++)
            {
                if (!(surfaces[s] is IStandableOutline source)) continue;
                int k = source.GetDrawnOutline(outline, elevation);
                if (k < 3) continue;
                float xMin = outline[0].x, xMax = xMin, yMin = outline[0].y, yMax = yMin;
                int low = 0;
                for (int i = 1; i < k; i++)
                {
                    Vector2 p = outline[i];
                    if (p.x < xMin) xMin = p.x; else if (p.x > xMax) xMax = p.x;
                    if (p.y < yMin) { yMin = p.y; low = i; } else if (p.y > yMax) yMax = p.y;
                }
                if (xMax < view.xMin || xMin > view.xMax || yMax < view.yMin || yMin > view.yMax) continue;
                float face = Mathf.Max(0f, elevation[low] - waterLevel) * IsoGround.HeightScale;
                Vector4 cell = Vector4.zero;
                float fascia = 0f, laid = 0f, runOn = 0f;
                if (u != null && surfaces[s] is IReflectedUnderside reflected)
                {
                    UndersideDef under = reflected.Underside;
                    if (under != null && under.IsUsable && (atlas == null || atlas == under.Atlas))
                    {
                        atlas = under.Atlas;
                        cell = new Vector4(under.Cell.x, under.Cell.y, under.Cell.width, under.Cell.height);
                        fascia = under.FasciaRows;
                        laid = 1f;
                        runOn = Mathf.Max(0f, under.DrawnPastDeckMetres);
                    }
                }
                for (int i = 1; i + 1 < k && n < max; i += 2)
                {
                    int j = Mathf.Min(i + 2, k - 1);
                    a[n] = new Vector4(outline[0].x, outline[0].y, outline[i].x, outline[i].y);
                    b[n] = new Vector4(outline[i + 1].x, outline[i + 1].y, outline[j].x, outline[j].y);
                    h[n] = new Vector4(face, fascia, laid, runOn);
                    if (u != null) u[n] = cell;
                    n++;
                }
            }
            return n;
        }

        /// <summary>How many bases one water pixel may try (HH_MAX_BASES in HiddenHarboursCalmMirror.shader).</summary>
        public const int MaxBases = 3;

        /// <summary>The shader's pixel classes, read off the colour target's alpha.</summary>
        public static bool IsStanding(float a) => a > 0.75f;
        public static bool IsMesh(float a) => a > 0.80f && a < 0.95f;
        public static bool IsSolid(float a) => IsStanding(a) && !IsMesh(a);
        public static float StandShare(float a) => Mathf.Clamp01((a - 0.75f) * 8f + 0.5f);
        public static float WaterShare(float a) => Mathf.Clamp01(1f - a * 4f);

        /// <summary>
        /// Twin of the calm mirror's FLIP search (HiddenHarboursCalmMirror.shader, step 2), decks and ripple left
        /// out: which base the water pixel at <paramref name="pixelRow"/> mirrors, or -1 when the flip shows nothing
        /// there. <paramref name="column"/> is one screen column's class alpha by screen row, counted UP the screen
        /// (rows past its end are off screen). <paramref name="sampleRow"/> is the row whose picture the pixel shows.
        /// The taps sit on a grid of rows (multiples of <paramref name="stepPx"/>), a base must have
        /// <paramref name="minStandPixels"/> + 1 solid art pixels among the 2 x (that) above it, meshes are looked
        /// through, and a thing whose flip misses is walked past unless it stands on land.
        /// Change one, change BOTH in the same PR.
        /// </summary>
        public static int PickFlip(float[] column, int pixelRow, int stepPx, int artPx, float minStandPixels,
                                   int maxPx, out int sampleRow)
            => PickFlip(column, null, null, pixelRow, stepPx, artPx, minStandPixels, maxPx, out sampleRow);

        /// <summary>The same, with the art columns either side (<paramref name="left"/>, <paramref name="right"/>;
        /// null = nothing solid there), which place the axis: the first art row, at most 3 x (MinStandPixels + 1)
        /// art pixels above the base, where all three columns are solid two art rows deep (the waterline of a
        /// dissolved foot). A thing too thin for that keeps its first solid row.</summary>
        public static int PickFlip(float[] column, float[] left, float[] right, int pixelRow, int stepPx, int artPx,
                                   float minStandPixels, int maxPx, out int sampleRow)
        {
            sampleRow = -1;
            stepPx = Mathf.Max(stepPx, 1);
            artPx = Mathf.Max(artPx, 1);
            float need = minStandPixels + 1f;
            float At(int d) { int r = pixelRow + d; return r >= 0 && r < column.Length ? column[r] : 0f; }
            bool On(int d) => pixelRow + d < column.Length;
            float Solid(int b)
            {
                float n = 0f;
                for (int k = 0; k < 2f * need; k++)
                {
                    if (!On(b + k * artPx)) break;
                    if (IsSolid(At(b + k * artPx))) n++;
                }
                return n;
            }

            bool SolidIn(float[] c, int d) { int r = pixelRow + d; return c != null && r >= 0 && r < c.Length && IsSolid(c[r]); }
            bool SolidBlock(int b)
            {
                for (int j = 0; j < 2; j++)
                {
                    int y = b + j * artPx;
                    if (!On(y) || !SolidIn(left, y) || !SolidIn(column, y) || !SolidIn(right, y)) return false;
                }
                return true;
            }

            int d0 = stepPx - (pixelRow % stepPx + stepPx) % stepPx;
            int last = 0, bases = 0;
            for (int d = d0; d <= maxPx && bases < MaxBases; d += stepPx)
            {
                if (!On(d)) break;
                if (!IsSolid(At(d))) { last = d; continue; }
                int b = d;
                for (int r = last + 1; r < d; r++) if (IsSolid(At(r))) { b = r; break; }
                float solid = Solid(b);
                if (solid < need && b < d) { b = d; solid = Solid(b); }
                last = d;
                if (solid < need) continue;
                for (int ka = 0; ka < 3f * need; ka++)
                    if (SolidBlock(b + ka * artPx)) { b += ka * artPx; break; }
                bases++;
                int s = 2 * b - 1;   // the base pixel's lower edge is the axis
                if (!On(s)) return -1;   // the picture is off screen: nothing shown, and nothing behind it either
                float m = At(s);
                if (!IsSolid(m) && On(s + artPx) && IsSolid(At(s + artPx)) && IsSolid(At(s - artPx))) { m = At(s + artPx); s += artPx; }
                if (!IsMesh(m) && StandShare(m) > 0f) { sampleRow = pixelRow + s; return b; }
                int e = d + stepPx;
                for (; e <= maxPx && On(e); e += stepPx) if (!IsStanding(At(e))) break;
                if (e > maxPx || !On(e) || WaterShare(At(e)) <= 0f) return -1;
                last = e;
                d = e;
            }
            return -1;
        }

        internal static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(b - a, 1e-4f));
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>
    /// The calm mirror (the owner, 2026-11-23: calm water shows a TRUE reflection). Driven from
    /// <see cref="IsoFacetHullFeature.AddRenderPasses"/> once per camera per frame.
    ///
    /// <para>Dial 0 (<see cref="GameConfig.WaterMirrorStrength"/>; the ship default is 0.6): the two globals it
    /// owns stay 0, which is also their unset value, the camera is never touched and no pass is recorded,
    /// so every pixel is today's.</para>
    ///
    /// <para>Dial above 0, on a game camera: the camera clears its alpha to 0.5 (the "ground" class), the
    /// hull and figure overlay tags mesh pixels (<c>_HHCalmMirrorMeshTag</c>), the water hands its object
    /// reflection share over (<c>_HHCalmMirrorHandover</c>), figures ashore join the mesh mirror pass
    /// (<see cref="HullMeshReflection"/>), and one full-screen pass lays the mirror over the water.</para>
    /// </summary>
    internal static class CalmMirror
    {
        internal static readonly int HandoverId = Shader.PropertyToID("_HHCalmMirrorHandover");
        internal static readonly int MeshTagId = Shader.PropertyToID("_HHCalmMirrorMeshTag");
        static readonly int ParamsId = Shader.PropertyToID("_CalmMirrorParams");
        static readonly int Params2Id = Shader.PropertyToID("_CalmMirrorParams2");
        static readonly int RectId = Shader.PropertyToID("_CalmMirrorRect");
        static readonly int TexelId = Shader.PropertyToID("_CalmMirrorTexel");
        static readonly int ReachId = Shader.PropertyToID("_CalmMirrorReach");
        static readonly int TopAId = Shader.PropertyToID("_CalmMirrorTopA");
        static readonly int TopBId = Shader.PropertyToID("_CalmMirrorTopB");
        static readonly int TopHId = Shader.PropertyToID("_CalmMirrorTopH");
        static readonly int TopsId = Shader.PropertyToID("_CalmMirrorTops");
        static readonly int BandId = Shader.PropertyToID("_CalmMirrorBand");
        static readonly int TopUId = Shader.PropertyToID("_CalmMirrorTopU");
        static readonly int UnderTexId = Shader.PropertyToID("_CalmMirrorUnderTex");
        static readonly int UnderId = Shader.PropertyToID("_CalmMirrorUnder");
        internal const string ShaderName = "Hidden/HiddenHarbours/CalmMirror";

        /// <summary>The most deck quads the mirror tests per frame: the length of the shader's arrays
        /// (HH_MAX_TOPS in HiddenHarboursCalmMirror.shader). A view holds a handful; a deck past the cap is
        /// mirrored the plain way, never dropped from the picture.</summary>
        internal const int MaxTops = 24;
        // The largest outline one surface hands over (a polygon past it is cut to its first corners).
        const int MaxOutlineCorners = 16;
        static readonly Vector4[] s_TopA = new Vector4[MaxTops], s_TopB = new Vector4[MaxTops], s_TopH = new Vector4[MaxTops];
        // Each quad's underside cell in the one underside sheet (texels: x, y, width, height).
        static readonly Vector4[] s_TopU = new Vector4[MaxTops];
        static readonly Vector2[] s_Outline = new Vector2[MaxOutlineCorners];
        static readonly float[] s_OutlineElevation = new float[MaxOutlineCorners];

        /// <summary>Looks only: how many deck quads the last recorded frame tested.</summary>
        internal static int LastTopCount { get; private set; }

        /// <summary>The camera alpha that marks a pixel nobody drew over as ground.</summary>
        internal const float GroundAlpha = 0.5f;

        /// <summary>True while the camera being set up runs the mirror. Read by the mesh mirror pass to
        /// take figures ashore in.</summary>
        internal static bool Active { get; private set; }

        /// <summary>The handover published for the camera being set up (0 while the mirror is off). Read by
        /// the mesh mirror pass to stretch the hull fade (<see cref="CalmMirrorMath.HullFadeMeters"/>).</summary>
        internal static float Handover { get; private set; }

        /// <summary>Looks only: 1 shows the pixel classes, 2 the true layer's coverage. Never saved.</summary>
        internal static float DebugView;
        /// <summary>Looks only: a sea state to use instead of the weather's (below 0 = the weather's).</summary>
        internal static float SeaStateOverride = -1f;

        static Camera s_Camera;
        static float s_CameraAlpha;
        static Material s_Material;
        static Pass s_Pass;

        /// <summary>Per camera, before the feature's own early returns.</summary>
        internal static void AddTo(ScriptableRenderer renderer, Camera camera)
        {
            float dial = GameServices.WaterMirrorStrength;
            bool run = dial > 0f && camera != null && camera.cameraType == CameraType.Game && camera.orthographic
                       && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            WaterMirrorSettings s = GameServices.WaterMirror;
            float sea = SeaState();
            Handover = run ? CalmMirrorMath.Handover(dial, sea, s) : 0f;
            Publish(Handover, run ? 1f : 0f);
            Active = run;
            if (!run)
            {
                if (s_Camera == camera) RestoreCamera();
                return;
            }
            if (s_Camera != camera)
            {
                RestoreCamera();
                s_Camera = camera;
                s_CameraAlpha = camera.backgroundColor.a;
            }
            Color bg = camera.backgroundColor;
            if (bg.a != GroundAlpha) { bg.a = GroundAlpha; camera.backgroundColor = bg; }
            if (s_Material == null)
            {
                Shader shader = Shader.Find(ShaderName);
                if (shader == null || !shader.isSupported) return;
                s_Material = CoreUtils.CreateEngineMaterial(shader);
            }
            // The pass copies the camera colour, so it needs a texture it can describe: without an intermediate
            // texture the active colour is the back buffer or the camera's own target, which has no descriptor,
            // and reading one throws inside the render graph and loses the camera's whole frame.
            s_Pass ??= new Pass { renderPassEvent = RenderPassEvent.AfterRenderingTransparents, requiresIntermediateTexture = true };
            s_Pass.Material = s_Material;
            s_Pass.Strength = CalmMirrorMath.EffectiveStrength(dial, sea, s);
            s_Pass.Roughness = CalmMirrorMath.Roughness(sea, s);
            s_Pass.Settings = s;
            renderer.EnqueuePass(s_Pass);
        }

        /// <summary>The feature is going away: lower everything, give the camera its alpha back.</summary>
        internal static void Release()
        {
            Publish(0f, 0f);
            Active = false;
            Handover = 0f;
            RestoreCamera();
            CoreUtils.Destroy(s_Material);
            s_Material = null;
        }

        static float SeaState()
        {
            if (SeaStateOverride >= 0f) return Mathf.Clamp01(SeaStateOverride);
            return GameServices.Environment != null ? GameServices.Environment.Sample().SeaState01 : 0f;
        }

        // Globals are written only when they differ from what is bound, so dial 0 never writes one
        // (both read 0 unset, the value that leaves the water and the overlay as they were).
        static void Publish(float handover, float meshTag)
        {
            if (Shader.GetGlobalFloat(HandoverId) != handover) Shader.SetGlobalFloat(HandoverId, handover);
            if (Shader.GetGlobalFloat(MeshTagId) != meshTag) Shader.SetGlobalFloat(MeshTagId, meshTag);
        }

        static void RestoreCamera()
        {
            if (s_Camera != null)
            {
                Color bg = s_Camera.backgroundColor;
                bg.a = s_CameraAlpha;
                s_Camera.backgroundColor = bg;
            }
            s_Camera = null;
        }

        sealed class PassData
        {
            public TextureHandle Source;
            public Material Material;
        }

        sealed class Pass : ScriptableRenderPass
        {
            public Material Material;
            public float Strength, Roughness;
            public WaterMirrorSettings Settings;
            static readonly Vector4 NoScaleBias = new Vector4(1f, 1f, 0f, 0f);

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                TextureHandle target = resources.activeColorTexture;
                if (!target.IsValid() || Material == null || resources.isActiveTargetBackBuffer) return;
                TextureDesc desc = graph.GetTextureDesc(target);
                // The classes ride the alpha channel; a target without one has nothing to read.
                if (!GraphicsFormatUtility.HasAlphaChannel(desc.format) || desc.width <= 0 || desc.height <= 0) return;
                Camera camera = cameraData.camera;

                float h = camera.orthographicSize * 2f, w = h * camera.aspect;
                Vector3 c = camera.transform.position;
                float pxPerMetre = desc.height / h;
                float ppm = FigurePixelGrid.ArtPixelsPerMetre;
                float pxPerArt = pxPerMetre / ppm;
                WaterMirrorSettings s = Settings;
                float t = GameServices.Clock != null ? (float)(GameServices.Clock.FlowSeconds % 3600.0) : Time.time;
                Material.SetVector(ParamsId, new Vector4(Strength,
                    Mathf.Lerp(s.RippleCalmMetres, s.RippleRoughMetres, Roughness),
                    Mathf.Lerp(s.BreakCalm, s.BreakRough, Roughness), t));
                // The flip is gone past ReachEndMetres, so the search never walks further than that.
                Material.SetVector(Params2Id, new Vector4(Mathf.Min(s.MaxMetres, Mathf.Max(s.ReachEndMetres, 0f)) * pxPerMetre,
                    Mathf.Max(1f, Mathf.Round(s.StepPixels * pxPerArt)), s.Darken, DebugView));
                Material.SetVector(RectId, new Vector4(c.x - w * 0.5f, c.y - h * 0.5f, w, h));
                Material.SetVector(TexelId, new Vector4(1f / desc.width, 1f / desc.height, ppm, Roughness));
                Material.SetVector(ReachId, new Vector4(s.ReachStartMetres * pxPerMetre, s.ReachEndMetres * pxPerMetre,
                    s.MinStandPixels, s.RippleBandPixels));

                // Decks: tops are never mirrored, faces mirror about the real waterline (DeckAware).
                int tops = 0;
                Texture2D underAtlas = null;
                if (s.DeckAware && StandableSurfaces.Count > 0)
                {
                    IEnvironmentService env = GameServices.Environment;
                    float level = env != null ? env.WaterLevelAt(GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0) : 0f;
                    var view = new Rect(c.x - w * 0.5f - 1f, c.y - h * 0.5f - 1f, w + 2f, h + 2f);
                    tops = CalmMirrorMath.PackTops(StandableSurfaces.Active, view, level, s_Outline, s_OutlineElevation,
                                                   s_TopA, s_TopB, s_TopH, s_TopU, ref underAtlas);
                }
                LastTopCount = tops;
                Material.SetVectorArray(TopAId, s_TopA);
                Material.SetVectorArray(TopBId, s_TopB);
                Material.SetVectorArray(TopHId, s_TopH);
                // Undersides: one sheet for every deck in view (UndersideDef); x the share laid, 0 = none at all.
                Material.SetVectorArray(TopUId, s_TopU);
                Material.SetTexture(UnderTexId, underAtlas != null ? underAtlas : Texture2D.blackTexture);
                Material.SetVector(UnderId, new Vector4(underAtlas != null ? Mathf.Clamp01(s.UndersideShare) : 0f, 0f, 0f, 0f));
                Material.SetVector(TopsId, new Vector4(tops, Mathf.Max(0f, s.FaceSnapMetres) * IsoGround.HeightScale,
                    Mathf.Max(0f, s.FaceFeatherMetres) * IsoGround.HeightScale, Mathf.Clamp01(s.FaceBandShare)));
                // w: one art pixel in world units, the slack the deck test allows the drawn art past its outline.
                Vector4 band = (Vector4)s.FaceBandColour;
                band.w = 1f / ppm;
                Material.SetVector(BandId, band);

                desc.name = "_HHCalmMirrorCopy";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                TextureHandle copy = graph.CreateTexture(desc);
                graph.AddBlitPass(target, copy, Vector2.one, Vector2.zero, passName: "HH Calm Mirror Copy");

                using var builder = graph.AddRasterRenderPass<PassData>("HH Calm Mirror", out var data);
                data.Source = copy;
                data.Material = Material;
                builder.UseTexture(copy, AccessFlags.Read);
                builder.SetRenderAttachment(target, 0, AccessFlags.Write);
                // The true layer reads the mesh mirror pass's target through its global.
                builder.UseAllGlobalTextures(true);
                builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd, d.Source, NoScaleBias, d.Material, 0));
            }
        }
    }
}
