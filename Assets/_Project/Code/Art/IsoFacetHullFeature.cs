using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The URP render passes behind mesh hulls (ADR 0022 phase 3) — the answer to the ADR's
    /// "largest remaining unknown" (URP integration). Two RenderGraph raster passes per camera,
    /// recorded through the 2D renderer's own injection system:
    ///
    /// <list type="number">
    /// <item><b>Facet pass</b> — a renderer list of every LightMode <c>HHHullFacet</c> renderer
    /// (the hull meshes), drawn off-screen into a 4-target MRT (facet colour + hull id, RINDEX
    /// darkened colour, keyline colour, true unbiased view depth) with a PRIVATE depth buffer.
    /// Private because the hull genuinely needs a z-buffer (the rig z-buffers everything) but the
    /// scene's shared depth buffer belongs to painter's-algorithm sprites — a mesh writing it
    /// punches holes in every later sprite that z-tests.</item>
    /// <item><b>Keyline resolve pass</b> — the rig's CPU post-pass as a FULLSCREEN shader: darken
    /// the far side of depth discontinuities by two RINDEX ramp steps, flood a 1 px keyline into
    /// empty pixels touching a hull. ⚠️ ADR 0031 (the keyline retirement): the FLOOD half is
    /// production-gated by <see cref="IsoFacetKeylineGate"/> (GameConfig data, ship default OFF —
    /// the outline is retired from the world style); the depth-edge darkening half always runs —
    /// it is what keeps overlapping parts of one boat readable. Output is a persistent screen-size
    /// texture bound globally as <c>_HHHullScreenTex</c>; each hull's in-scene overlay quad
    /// re-composes its own pixels from it, sorted against sprites like any other renderer.</item>
    /// </list>
    ///
    /// <para><b>Injection point.</b> <see cref="ScriptableRenderPass2D"/> with
    /// <c>renderPassEvent2D = BeforeRenderingSprites</c> on the LOWEST sorting layer: that is
    /// inside the 2D renderer's main record (camera matrices ARE set up — the plain
    /// <c>BeforeRendering</c> event is before <c>SetupRenderGraphCameraProperties</c> and is not
    /// usable for drawing with camera matrices) and before any sprite of any layer draws, so the
    /// resolved texture is ready for the first overlay quad. This was probed against URP 17.5's
    /// <c>Renderer2DRendergraph</c> source, not assumed.</para>
    ///
    /// <para><b>Cost when idle: zero.</b> No live <see cref="IsoFacetHullRenderer"/> and no
    /// active <see cref="DisplacedWaterSurface"/> ⇒ <see cref="AddRenderPasses"/> enqueues
    /// nothing.</para>
    ///
    /// <para><b>The displaced water surface (ADR 0023 phase 2)</b> joins this recording as a third
    /// renderer list (LightMode <c>HHWater</c>, filtered to
    /// <see cref="DisplacedWaterRegistry.RenderingLayer"/>): its OWN colour target
    /// (<c>_HHWaterScreenTex</c>, ARGBHalf, alpha = the water's translucency) drawn against the
    /// SAME private depth buffer as the hulls — the shared z-buffer ADR 0023 §(5)/(6) requires for
    /// the phase-3 waterline-on-the-hull. Deliberately NOT a fifth MRT attachment: the facet
    /// buffers' alpha is the hull-id contract, and water pixels inside them would starve the
    /// keyline flood of the empty neighbours it floods into. The keyline resolve is therefore
    /// byte-identical with or without water.</para>
    ///
    /// <para><b>The waterline on the hull (ADR 0023 phase 3, step 1).</b> When the displaced
    /// surface is active the WATER records FIRST and the hulls z-test against it: a hull fragment
    /// below the lifted surface fails the shared depth test, never enters the facet MRT, and the
    /// sea (composed under every boat by the WaterOverlay's sorting slot) shows where the lower
    /// planking used to be — the waterline climbing the planking as swell passes. This only
    /// compares truthfully because both sides share ONE calibrated iso-depth convention,
    /// <c>z = waterPlaneZ + (groundY − _HeightWorldMin.y)·cos(elev) − heightAboveStillWater·sin(elev)</c>:
    /// the water's vertex stage computes it per vertex (HHWaterDisplaced), and
    /// <see cref="IsoFacetHullRenderer"/> translates each hull's whole frame onto it per frame via
    /// <see cref="DisplacedWaterRegistry.TryGetIsoDepthFrame"/> — a per-hull CONSTANT z offset, so
    /// every intra-hull depth relation (facet self-occlusion, the deck contract, the keyline's
    /// depth-difference darkening) is preserved exactly. With no displaced surface there is no
    /// frame and no offset: the water-off recording is byte-identical to before phase 3.</para>
    ///
    /// <para><b>Deck occupants — the depth buffer is a CONTRACT, not an implementation detail
    /// (owner decision, 2026-07-21).</b> The facet pass's private z-buffer stays attached for a
    /// second renderer list drawn between facet and resolve: any renderer whose shader has a
    /// LightMode <c>HHHullDeck</c> pass is depth-tested PER-PIXEL against the hull geometry (and
    /// writes depth back), so a future character-on-deck billboard is occluded by the wheelhouse
    /// in front of it and occludes the gunwale behind it — no sorting-order hacks. A deck pass
    /// must honour the facet MRT contract: SV_Target0 = (colour, carrying hull's id/255),
    /// SV_Target1 = darkened colour, SV_Target2 = keyline colour, SV_Target3 = TRUE unbiased
    /// view depth (world z, metres), clip-space depth biased however the pass likes.
    /// ⚠️ Convention note for phase 4: write plain <c>ZTest LEqual</c> and clear-depth-1
    /// semantics — this is the STANDARD camera-matrices RenderGraph path, where Unity handles
    /// reversed-Z automatically. The spike's hand-built command buffer needed explicit
    /// <c>ZTest GEqual</c> + depth-clear-0; that convention does NOT carry over here (proved by
    /// the deck-occlusion probe in IsoFacetUrpPassTests, which fails loudly both ways if the
    /// z-direction is wrong). ⚠️ Phase-3 corollary: while a displaced surface is active every
    /// hull's frame is translated into the calibrated iso-depth convention (see the waterline
    /// paragraph below), so a deck occupant that wants to interleave with ITS hull must ride the
    /// hull's frame (parent under the hull renderer, or apply the same
    /// <see cref="DisplacedWaterRegistry.TryGetIsoDepthFrame"/> offset) — a raw world-z≈0 deck
    /// renderer would sit far NEARER than a calibrated hull and win everywhere while the sea is
    /// displaced.</para>
    /// </summary>
    public sealed class IsoFacetHullFeature : ScriptableRendererFeature
    {
        [SerializeField, Tooltip("Hidden/HiddenHarbours/IsoFacetResolve (auto-found when null).")]
        private Shader _resolveShader;

        [SerializeField, Tooltip("Hidden/HiddenHarbours/FoamBufferAdvect (auto-found when null) — " +
                                 "ADR 0027 #6's advected foam buffer.")]
        private Shader _foamAdvectShader;

        [SerializeField, Tooltip("ADR 0027 #6: how much sea the foam buffer covers, metres square, " +
                                 "centred on the camera. Must comfortably exceed the widest framing " +
                                 "(33.75 m down-screen, ~60 m across) or wake scrolls out of the " +
                                 "window while still on screen. The texel resolution is DERIVED from " +
                                 "this (extent x FoamBuffer.CellsPerUnit), so one texel is always " +
                                 "exactly one world cell: 96 m -> 768^2 x 4 B x 2 (ping-pong) = 4.5 MB.")]
        [Range(32f, 192f)]
        private float _foamWindowMeters = 96f;

        [SerializeField, Tooltip("ADR 0027 #6: seconds for wake foam to fade to half. The trail's " +
                                 "whole visible lifetime is roughly 3x this (white crosses the " +
                                 "compose threshold at 3.06 half-lives). Exponential, so it is " +
                                 "frame-rate independent. NOTE: until register row 28 this dial did " +
                                 "NOTHING at 60 fps — the 8-bit buffer rounded the decay away — so " +
                                 "any value here is untuned. At 6 s the tail runs 28 m at 3 kn and " +
                                 "75 m at 8 kn, against 48 m of window astern of the camera.")]
        [Range(0.25f, 30f)]
        private float _foamHalfLifeSeconds = 6f;

        [SerializeField, Tooltip("Seconds for churned water to walk HALF-WAY down the sea's colour " +
                                 "ramp (owner ask 2026-08-27). Deliberately SHORTER than the foam " +
                                 "half-life above: the colour walk has to finish while the foam is " +
                                 "still bright enough to see it, or the wake is a white band that " +
                                 "turns blue only after it has faded out — which is exactly the " +
                                 "defect this round fixes. At 4 s the churn holds white for ~0.7 s " +
                                 "(~2 m astern at 3 kn), reaches the shallow blue by ~3.4 s and the " +
                                 "mid blue by ~11 s, across a band that is visible for ~13 s.")]
        [Range(0.25f, 30f)]
        private float _foamAgeHalfLifeSeconds = 4f;

        [SerializeField, Tooltip("The per-face INTERIOR MASK (ADR 0023). On: a guard pass marks " +
                                 "each pixel whose nearest hull surface is an open interior, and " +
                                 "the displaced sea discards there, so water can never draw inside " +
                                 "a boat. Off: the shipped whole-hull watertight clamp instead. " +
                                 "This is the one-boolean rollback — not a balance knob, so it " +
                                 "lives here and not in GameConfig.")]
        private bool _interiorMask = true;

        /// <summary>
        /// Mirror of <c>_interiorMask</c> for the code that cannot see the feature asset — chiefly
        /// <see cref="IsoFacetHullRenderer.ApplyPose"/>, which must BYPASS the whole-hull watertight
        /// clamp when the mask is doing the job instead (running both would re-introduce exactly the
        /// over-drying the mask exists to cure). Written every AddRenderPasses; defaults to false so
        /// a project with no feature instance keeps the shipped clamp behaviour.
        /// </summary>
        public static bool InteriorMaskEnabled { get; private set; }

        private HullPass _pass;
        private Material _resolveMaterial;
        private Material _foamMaterial;
        private Material _foamTransportMaterial;

        public override void Create()
        {
            _pass ??= new HullPass();
            _pass.renderPassEvent2D = RenderPassEvent2D.BeforeRenderingSprites;
            // Also give the classic event a sane value so a non-2D renderer maps it before
            // transparents rather than at the default (AfterRenderingOpaques would be fine too —
            // the pass draws only to its own targets).
            _pass.renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
        }

        /// <summary>
        /// <b>Is there a subject for the facet block?</b> A registered mesh hull, or a figure holding a
        /// facet id with no hull under her (ADR 0044, ashore). The first reader of
        /// <see cref="AddRenderPasses"/>'s gate: false ⇒ the facet block is not recorded, so a scene
        /// with neither pays for it exactly what it paid before figures could draw ashore — nothing.
        /// </summary>
        internal static bool FacetSubjectsLive =>
            IsoFacetHullRegistry.Count > 0 || IsoFacetHullRegistry.FigureCount > 0;

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            // W4-4a: the ground's underwater clip is OFF for this camera until its own water pass
            // raises it (the HH Displaced Water block). Lowered first, before every early return, so a
            // camera without that pass (no displaced sea, a preview, the Null device) never reads a
            // flag the previous camera left raised, nor a coverage texture that is not its own.
            Shader.SetGlobalFloat(IsoFacetShaderIds.TerrainUnderwaterClip, 0f);
            // W4-4c: so is the sea's read of the props under it, raised only by this camera's own
            // under-water pass (below), for the same reason.
            Shader.SetGlobalFloat(UnderWaterShaderIds.UnderWaterLive, 0f);
            // So is the lamp pools' read of the hull depth, raised only by this camera's own resolve.
            // (After the two above: ShallowsFloorTests pins those two as the body's first lines.)
            Shader.SetGlobalFloat(IsoFacetShaderIds.HullDepthLive, 0f);
            Shader.SetGlobalFloat(IsoFacetShaderIds.HullMarksLive, 0f);
            // ADR 0040 B2: so is the sea's curl handoff, raised only by this camera's own curl mask.
            CurlingBreakerPasses.Lower();
            // The figure pixel look's map is per camera: zero (the overlays' untouched path) unless
            // this camera's recording publishes its own. A no-op once zero.
            IsoFacetFigureTarget.Unpublish();
            // The calm mirror (GameConfig.WaterMirrorStrength): at 0 it records nothing and leaves every
            // value it owns at its unset 0. Before the early returns, so its per-camera state is never stale.
            CalmMirror.AddTo(renderer, renderingData.cameraData.camera);
            // The village recedes while a roofed room is shown (LampShadowProfile.RoomRecedeStrength): at 0, or with
            // no room shown, it records nothing. Enqueued after the mirror, so the mirror reads the undimmed frame.
            VillageRecede.AddTo(renderer, renderingData.cameraData.camera);
            // "Hulls" is the facet block: every subject of the HHHullFacet list. A mesh hull is one;
            // a skinned figure standing on NO hull (ADR 0044, ashore) is the other, and only while
            // she holds a figure id. With neither registered this is false and nothing below changes.
            bool hulls = FacetSubjectsLive;
            // ADR 0023 phase 2: the displaced water surface joins this feature's off-screen
            // recording (its own colour target + the SAME private depth buffer). Active only when
            // a DisplacedWaterSurface is toggled on — the A/B's OFF side records nothing extra.
            bool water = DisplacedWaterRegistry.Count > 0;
            // ADR 0027 #8: object REFLECTIONS join as a fourth filtered renderer list, on the same
            // zero-cost-when-idle contract: Count 0 enqueues nothing, so there is no "reflections
            // off" branch to keep byte-identical — only an absent pass. ⚠️ That idle case is what a
            // scene WITHOUT reflectors relies on; it is not a description of the shipped ones.
            // §26.10's activation opted the fleet in (IsoFacetHullPresentationService.Install) and
            // the trees in (DecorPrefabBuilder / AcadianTreeCatalog), so a live harbour records this
            // pass deliberately, and Water.mat ships _ObjectReflectStrength 0.5 to show it.
            IsoFacetHullRegistry.PublishBerthRows();
            bool meshReflect = GameServices.HullMeshReflections;
            HullMeshReflection.SetMode(meshReflect);
            bool reflect = (meshReflect ? ReflectionRegistry.NonHullCount : ReflectionRegistry.Count) > 0;
            bool meshSubjects = meshReflect && HullMeshReflection.HasSubjects;
            if (!reflect && !meshSubjects) ReflectionRegistry.BindIdle();
            // ADR 0027 #6: the advected foam buffer joins as one persistent ping-ponged target, on
            // the same zero-cost-when-idle contract and with BOTH halves of it enforced — no hull is
            // churning water (every FoamInjector unregisters the moment it is off the water) OR the
            // owner has not dialled the look in (_WakeFoamStrength 0), and nothing is recorded at
            // all. So there is no "foam buffer off" branch to keep byte-identical — only an absent
            // pass.
            //
            // ⚠️ That idle case is what a scene with no churning hull (or the dial at 0) relies on;
            // it is NOT a description of the shipped state, and must not be rewritten into one. The
            // reflections comment above was corrected for exactly that drift (#380): it claimed
            // "nothing in the shipped scenes carries a ReflectiveObject", which was true the day it
            // was written and false the day §26.10 opted the fleet in.
            //
            // ⚠️ AND THE SAME CORRECTION IS NOW DUE HERE. Until 2026-08-05 this said no scene carried
            // a FoamInjector and Water.mat shipped _WakeFoamStrength 0 — true when written, and both
            // halves ended together in the foam realness pass: IsoFacetHullPresentationService.Install
            // now fits an injector to every mesh hull it makes (beside MakeReflective, same argument),
            // and all nine water materials carry a live _WakeFoamStrength. So a live harbour DOES
            // record this pass, deliberately. The idle branch below still exists for scenes with no
            // hull on the water — which is a statement about this gate, not about the content.
            bool foam = FoamInjectionRegistry.ShouldRun;
            bool transport = foam && FoamTransport.Requested(FoamInjectionRegistry.TransportStrengths);
            _pass?.ReleaseTransport(!transport);
            if (!transport && _foamTransportMaterial != null)
            {
                CoreUtils.Destroy(_foamTransportMaterial);
                _foamTransportMaterial = null;
            }
            if (!foam)
                FoamInjectionRegistry.BindIdle();   // never leave a frozen wake bound on the sea
            // W4-4c: the props under the water join as one more filtered renderer list, on the same
            // zero-cost-when-idle contract. The switch off (the ship default) or nothing under the
            // water, and nothing is recorded, no target is held, and the sea's read stays lowered:
            // today's pixels.
            bool props = GameServices.ShallowsSubmergedProps && UnderWaterRegistry.Count > 0;
            if (!props)
            {
                UnderWaterRegistry.BindIdle();
                _pass?.ReleaseUnderWater();
            }
            if (!hulls && !water && !reflect && !meshSubjects && !foam && !props)
                return;   // the zero-cost guarantee — scenes without mesh hulls, displaced water, reflectors, churn or props under the water pay nothing
            // CI runs Unity with NO graphics device ("Null Device"), where recording a raster pass
            // can crash the editor outright (exit 1, no results XML) — and phase 4's PlayMode tests
            // legitimately keep a live mesh hull while other fixtures own cameras. Never enqueue
            // there: a null device has no pixels to be right or wrong about.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return;
            if (renderingData.cameraData.cameraType == CameraType.Preview ||
                renderingData.cameraData.cameraType == CameraType.Reflection)
                return;

            if ((hulls || meshSubjects) && _resolveMaterial == null)
            {
                var shader = _resolveShader != null
                    ? _resolveShader
                    : Shader.Find("Hidden/HiddenHarbours/IsoFacetResolve");
                if (shader == null)
                {
                    Debug.LogError("[IsoFacetHullFeature] Resolve shader missing; mesh hulls will not draw.");
                    return;
                }
                _resolveMaterial = CoreUtils.CreateEngineMaterial(shader);
            }

            if (foam && _foamMaterial == null)
            {
                var foamShader = _foamAdvectShader != null
                    ? _foamAdvectShader
                    : Shader.Find("Hidden/HiddenHarbours/FoamBufferAdvect");
                if (foamShader == null)
                {
                    Debug.LogError("[IsoFacetHullFeature] Foam advect shader missing; the ADR 0027 #6 " +
                                   "wake buffer will not fill.");
                    foam = false;
                }
                else
                {
                    _foamMaterial = CoreUtils.CreateEngineMaterial(foamShader);
                }
            }

            if (transport && _foamTransportMaterial == null)
            {
                Shader shader = Shader.Find("Hidden/HiddenHarbours/FoamTransport");
                if (shader != null && shader.isSupported) _foamTransportMaterial = CoreUtils.CreateEngineMaterial(shader);
            }
            _pass.TransportMaterial = _foamTransportMaterial;
            InteriorMaskEnabled = _interiorMask;
            _pass.renderPassSortingLayerID = LowestSortingLayerId();
            _pass.ResolveMaterial = _resolveMaterial;
            // ADR 0031: the owner's keyline dial, re-read every camera every frame so flipping it in
            // the GameConfig inspector during play converts the whole mesh fleet within a frame.
            _pass.KeylineFlood = IsoFacetKeylineGate.Enabled;
            _pass.DrawHulls = hulls;
            _pass.DrawWater = water;
            _pass.ClipTerrain = water && GameServices.TerrainUnderwaterClip;
            _pass.DrawGuard = _interiorMask;
            _pass.DrawReflections = reflect;
            _pass.DrawUnderWater = props;
            _pass.MeshReflections = meshReflect;
            _pass.DrawFoam = foam;
            _pass.FoamMaterial = _foamMaterial;
            _pass.FoamWindowMeters = _foamWindowMeters;
            _pass.FoamHalfLifeSeconds = _foamHalfLifeSeconds;
            _pass.FoamAgeHalfLifeSeconds = _foamAgeHalfLifeSeconds;
            // PR 11b: the injection side has to age its own dispersed deposits on the same clock the
            // colour walk reads, and only this feature knows what that clock is.
            FoamInjectionRegistry.PublishAgeHalfLife(_foamAgeHalfLifeSeconds);
            renderer.EnqueuePass(_pass);
        }

        // SortingLayer.layers allocates an array per call and AddRenderPasses runs per camera per
        // frame, so the lowest id is cached (rule 7). Layers are edit-time data; in the editor the
        // cache refreshes when the set changes, in a player it cannot change at all.
        private static int s_LowestLayerId;
        private static bool s_LowestLayerCached;

        private static int LowestSortingLayerId()
        {
            if (!s_LowestLayerCached)
            {
                var layers = SortingLayer.layers;
                s_LowestLayerId = layers.Length > 0 ? layers[0].id : 0;
                s_LowestLayerCached = true;
            }
            return s_LowestLayerId;
        }

        protected override void Dispose(bool disposing)
        {
            // W4-4a: never leave the ground clipping against a coverage nobody draws any more.
            Shader.SetGlobalFloat(IsoFacetShaderIds.TerrainUnderwaterClip, 0f);
            // W4-4c: nor the sea reading props nobody draws any more.
            Shader.SetGlobalFloat(UnderWaterShaderIds.UnderWaterLive, 0f);
            // Nor the lamp pools reading a hull depth nobody writes any more.
            Shader.SetGlobalFloat(IsoFacetShaderIds.HullDepthLive, 0f);
            Shader.SetGlobalFloat(IsoFacetShaderIds.HullMarksLive, 0f);
            // ADR 0040 B2: nor fading its lip under a curl nobody draws any more.
            CurlingBreakerPasses.Lower();
            CalmMirror.Release();
            VillageRecede.Release();
            _pass?.Dispose();
            _pass = null;
            CoreUtils.Destroy(_resolveMaterial);
            _resolveMaterial = null;
            CoreUtils.Destroy(_foamMaterial);
            _foamMaterial = null;
            CoreUtils.Destroy(_foamTransportMaterial);
            _foamTransportMaterial = null;
        }

        internal sealed class HullPass : ScriptableRenderPass2D
        {
            private static readonly ShaderTagId s_FacetTag = new ShaderTagId("HHHullFacet");
            private static readonly ShaderTagId s_DeckTag = new ShaderTagId("HHHullDeck");
            // ADR 0023 phase 2: the displaced water surface's off-screen pass (the water shader's
            // "HHWaterDisplaced" pass). Drawn against the SAME private depth buffer as the hulls.
            private static readonly ShaderTagId s_WaterTag = new ShaderTagId("HHWater");
            // Its ground point, lift, depth and steps alone, for the sea shaded once per screen pixel.
            private static readonly ShaderTagId s_WaterGroundTag = new ShaderTagId("HHWaterGround");
            // The per-face interior mask's guard pass (ADR 0023) — the facet shader's second pass.
            private static readonly ShaderTagId s_GuardTag = new ShaderTagId("HHHullGuard");
            // ADR 0027 #8: object reflections. The tag says "this renderer KNOWS how to draw a
            // reflection"; ReflectionRegistry.RenderingLayer says "…and it should" (see below).
            private static readonly ShaderTagId s_ReflectTag = new ShaderTagId("HHReflect");
            // W4-4c: the props under the water. The tag says "this renderer KNOWS how to draw under the
            // water"; UnderWaterRegistry.RenderingLayer says "…and it is under it now".
            private static readonly ShaderTagId s_UnderWaterTag = new ShaderTagId("HHUnderWater");

            public Material ResolveMaterial;
            internal bool MeshReflections;
            RTHandle _clearReflectHandle;
            readonly Dictionary<EntityId, HullMeshReflection.CameraState> _meshCameras = new Dictionary<EntityId, HullMeshReflection.CameraState>();
            internal delegate void TargetAllocator(ref RTHandle handle, RenderTextureDescriptor descriptor, string name);
            readonly TargetAllocator _allocateTarget;
            // The figure pixel look (route 1, GameConfig.FigurePixelTarget): records nothing while OFF.
            readonly IsoFacetFigureTarget.Recorder _figureTarget;
            static void AllocateTarget(ref RTHandle handle, RenderTextureDescriptor descriptor, string name)
                => RenderingUtils.ReAllocateHandleIfNeeded(ref handle, descriptor, FilterMode.Point, TextureWrapMode.Clamp, name: name);

            /// <summary>ADR 0027 #6's advect/decay/inject blit material.</summary>
            public Material FoamMaterial;
            public Material TransportMaterial;
            /// <summary>Record the advected foam buffer this frame (a hull churning water AND the
            /// owner's look dial above 0)?</summary>
            public bool DrawFoam;
            /// <summary>Metres of sea the foam buffer window covers (square, camera-centred).</summary>
            public float FoamWindowMeters;
            /// <summary>Half-life of buffered foam, seconds.</summary>
            public float FoamHalfLifeSeconds;
            /// <summary>Half-life of the buffer's FRESHNESS channel (the age clock), seconds.</summary>
            public float FoamAgeHalfLifeSeconds;
            /// <summary>Record the interior-guard pass (the per-face mask)? Only meaningful with
            /// both hulls and water live — with no sea there is nothing to keep out.</summary>
            public bool DrawGuard;
            /// <summary>Record the hull MRT + keyline resolve this frame (any live mesh hull)?</summary>
            public bool DrawHulls;
            /// <summary>ADR 0031: flood the legacy 1 px keyline this frame? From the owner's
            /// GameConfig dial via <see cref="IsoFacetKeylineGate.Enabled"/> — ship default OFF.
            /// Gates only the resolve shader's flood rule; depth-edge darkening always runs.</summary>
            public bool KeylineFlood;
            /// <summary>Record the displaced-water pass this frame (any active DisplacedWaterSurface)?</summary>
            public bool DrawWater;
            /// <summary>W4-4a: raise the ground's underwater clip once the water's coverage is drawn
            /// (<see cref="DrawWater"/> AND <c>GameServices.TerrainUnderwaterClip</c>)?</summary>
            public bool ClipTerrain;
            /// <summary>Record the object-reflection pass this frame (any live ReflectiveObject)?</summary>
            public bool DrawReflections;
            /// <summary>W4-4c: record the under-water pass this frame (<c>GameServices.ShallowsSubmergedProps</c>
            /// AND a renderer under the water)?</summary>
            public bool DrawUnderWater;

            // One persistent resolve target per camera: game view, scene view and any inset view
            // differ in size, and thrashing a single handle between sizes would reallocate every
            // frame. Bounded by the number of live cameras; released in Dispose.
            private readonly Dictionary<EntityId, RTHandle> _resolveTargets = new Dictionary<EntityId, RTHandle>();
            // Reuse the existing dark MRT slot. Retain it through the main overlay so its hull-alpha
            // band weight can be applied after reflection sampling, without another pass or MRT.
            private readonly Dictionary<EntityId, RTHandle> _causticDarkTargets = new Dictionary<EntityId, RTHandle>();
            // The hull DEPTH, kept past the resolve and published as _HHHullDepthTex (ADR 0016, "lamps
            // light what they can see"): the lamp pools read it to light a hull's faces by the way they
            // face the lamp. R32 float, as the facet pass always wrote it; the transient it replaces was
            // the same size, so this costs one screen of R32 per camera kept alive between frames.
            private readonly Dictionary<EntityId, RTHandle> _hullDepthTargets = new Dictionary<EntityId, RTHandle>();
            // The displaced water's persistent per-camera target (same lifetime rules). HDR half
            // float on purpose: the water fragment's night light content is PRE-COMPENSATED far
            // above 1 for the day/night multiply overlay and must survive the round trip through
            // this texture (an 8-bit sRGB target would clamp it and the moon/beam would dim on
            // displaced water only). Alpha carries the water's own translucency.
            private readonly Dictionary<EntityId, RTHandle> _waterTargets = new Dictionary<EntityId, RTHandle>();
            // ADR 0027 #8's persistent per-camera reflection target (same lifetime rules). ARGBHalf
            // for the same reason the water target is: a NIGHT-LIT source writes its colour already
            // divided by the day/night tint (far above 1) so the §11.6 post-grade compensation can
            // recover it, and an 8-bit target would clamp that to nothing.
            private readonly Dictionary<EntityId, RTHandle> _reflectTargets = new Dictionary<EntityId, RTHandle>();
            // W4-4c's persistent per-camera under-water target (same lifetime rules, and released while
            // nothing is under the water). ARGB32 sRGB, as the resolve target: the pass writes unlit
            // albedo, never above 1, so the half float the night-lit targets need would buy nothing.
            private readonly Dictionary<EntityId, RTHandle> _underWaterTargets = new Dictionary<EntityId, RTHandle>();
            // ADR 0027 #6's advected foam buffer: a PING-PONG PAIR plus the world window it is
            // anchored to, per camera. Per camera rather than per world because the game view and the
            // scene view frame different places and pan independently — one shared buffer would have
            // them fighting over the window origin every frame.
            private readonly Dictionary<EntityId, FoamState> _foamStates = new Dictionary<EntityId, FoamState>();

            // The foam buffer's format, asked ONCE per graphics device rather than per camera per
            // frame: SupportsRenderTextureFormat is a native call and GetFoamState runs every frame
            // that foam draws (rule 7 — the budget is a feature). Keyed on the device TYPE so an
            // editor that comes up on Null and later has a device re-asks instead of keeping the
            // answer no device gave it. Register row 28.
            private GraphicsDeviceType _foamFormatProbedOn = GraphicsDeviceType.Null;
            private RenderTextureFormat _foamFormat = RenderTextureFormat.RG16;
            private GraphicsDeviceType _transportProbedOn = GraphicsDeviceType.Null;
            private bool _transportFormats;
            private bool TransportFormats()
            {
                if (_transportProbedOn != SystemInfo.graphicsDeviceType)
                {
                    _transportProbedOn = SystemInfo.graphicsDeviceType;
                    _transportFormats = SystemInfo.SupportsTextureFormat(TextureFormat.RGFloat) &&
                                        SystemInfo.SupportsTextureFormat(TextureFormat.R8);
                }
                return _transportFormats;
            }

            /// <summary>The format <see cref="FoamBuffer.FormatPreference"/> resolves to on this
            /// device, memoized. Never a literal at the descriptor: see <see cref="GetFoamState"/>.</summary>
            private RenderTextureFormat FoamFormat()
            {
                GraphicsDeviceType device = SystemInfo.graphicsDeviceType;
                if (_foamFormatProbedOn != device)
                {
                    _foamFormatProbedOn = device;
                    _foamFormat = FoamBuffer.SelectFormat(SystemInfo.SupportsRenderTextureFormat);
                }
                return _foamFormat;
            }
            // Staging for the registry's collect call, reused every frame so packing the injection
            // slots allocates nothing (rule 7). The GPU-bound copies live per camera on FoamState.
            private readonly FoamInjection[] _foamInjections = new FoamInjection[FoamBuffer.MaxInjectors];

            /// <summary>
            /// One camera's foam buffer: the two targets it ping-pongs between, and — the part that
            /// matters — the WORLD-CELL-SNAPPED window origin and the sub-cell drift remainder that
            /// together make the whole thing a mark on the sea rather than a screen filter.
            /// </summary>
            private sealed class FoamState
            {
                public Camera Owner;
                public FoamTransportField Transport;
                public FoamTransport.Route TransportRoute;
                public int ReportedTransportFaults;
                public float DroppedTransportSeconds;
                public RTHandle A, B;
                public bool ReadIsA = true;
                public Vector2 Origin;          // cell-snapped window corner (world m)
                public Vector2 DriftResidual;   // sub-cell drift banked for a later whole-cell step
                public Vector2Int Drifted;      // whole cells drifted in all, round again after 64 m
                public bool Primed;
                public readonly FoamHistoryInitialization Initialization = new FoamHistoryInitialization();
                public bool NeedsClear => !Initialization.Ready;
                public int LastFrame = -1;
                public int Resolution;
                // The format the pair was actually allocated in (FoamBuffer.SelectFormat). Held so a
                // policy that answers differently — a device probe that only becomes truthful once the
                // graphics device is up — re-allocates rather than keeping a buffer the decay cannot
                // run in. Register row 28.
                public RenderTextureFormat Format = RenderTextureFormat.RG16;
                // This camera's OWN slot arrays — never shared, so a second camera recording between
                // this pass's record and its execute cannot overwrite the deposits.
                public readonly Vector4[] Segments = new Vector4[FoamBuffer.MaxInjectors];
                public readonly Vector4[] Shapes = new Vector4[FoamBuffer.MaxInjectors];
                // PR 11b — the dispersal edge: three arrays of track nodes and one of shape. All
                // zero in an unused slot and at the shipped passthrough, so the block costs nothing.
                public readonly Vector4[] DispTrackA = new Vector4[FoamBuffer.MaxInjectors];
                public readonly Vector4[] DispTrackB = new Vector4[FoamBuffer.MaxInjectors];
                public readonly Vector4[] DispTrackC = new Vector4[FoamBuffer.MaxInjectors];
                public readonly Vector4[] DispShape = new Vector4[FoamBuffer.MaxInjectors];

                public RTHandle Read => ReadIsA ? A : B;
                public RTHandle Write => ReadIsA ? B : A;

                public void Release()
                {
                    ReleaseTransport();
                    A?.Release();
                    B?.Release();
                    A = null;
                    B = null;
                    Initialization.ResetAllocation();
                    ReadIsA = true;
                    LastFrame = -1;
                    Primed = false;
                    Origin = Vector2.zero;
                    DriftResidual = Vector2.zero;
                }
                public void ReleaseTransport()
                {
                    Transport?.Dispose(); Transport = null;
                    TransportRoute = FoamTransport.Route.Legacy;
                    DroppedTransportSeconds = 0;
                }
            }

            internal void ReleaseTransport(bool all)
            {
                foreach (var item in _foamStates)
                    if (all || item.Value.Owner == null) item.Value.ReleaseTransport();
            }

            private FoamTransport.Step PrepareTransport(FoamState state, float extent, Vector2 origin, float dt, bool repeated)
            {
                // A repeated render cannot prepare/upload a new field or advance the previous snapshot.
                if (repeated) return default;
                Vector3 strengths = FoamInjectionRegistry.TransportStrengths;
                state.DroppedTransportSeconds = 0;
                if (!FoamTransport.Requested(strengths)) { state.ReleaseTransport(); return default; }
                var fault = FoamTransport.Availability(state.Format, extent, TransportFormats());
                if (fault != FoamTransport.Fault.None)
                {
                    state.ReleaseTransport(); state.TransportRoute = FoamTransport.Route.Unavailable;
                    ReportTransportFault(state, fault); return default;
                }
                if (dt <= 0) { state.TransportRoute = FoamTransport.Route.Hold; return default; }
                if (TransportMaterial == null || !FoamInjectionRegistry.HasTransportSeaLevel)
                {
                    state.TransportRoute = FoamTransport.Route.Hold;
                    ReportTransportFault(state, TransportMaterial == null ? FoamTransport.Fault.Shader : FoamTransport.Fault.Inputs);
                    return default;
                }
                state.Transport ??= new FoamTransportField(state.Resolution, extent);
                PackedWaveField waves = WaveFieldBridge.ReadPublishedField();
                state.Transport.Prepare(FoamBuffer.DrawOrigin(origin, state.DriftResidual),
                    FoamInjectionRegistry.TransportSeaLevel, FoamInjectionRegistry.DriftVelocity, waves,
                    FoamInjectionRegistry.DrawnWaveScale, strengths, SeabedGlobals.CpuMap, StillWaterGlobals.CpuMap);
                state.TransportRoute = state.Transport.Route;
                if (state.Transport.Fault != FoamTransport.Fault.None)
                    ReportTransportFault(state, state.Transport.Fault);
                if (state.TransportRoute != FoamTransport.Route.Local) return default;
                FoamTransport.Step step = FoamTransport.Substeps(state.Transport.MaxComponent, dt);
                state.DroppedTransportSeconds = step.DroppedSeconds;
                if (step.Count > 0) state.Transport.Upload();
                return step;
            }

            private static void ReportTransportFault(FoamState state, FoamTransport.Fault fault)
            {
                int bit = 1 << (int)fault;
                if ((state.ReportedTransportFaults & bit) != 0) return;
                state.ReportedTransportFaults |= bit;
                Debug.LogWarning($"[FoamTransport] {fault}: " +
                    (state.TransportRoute == FoamTransport.Route.Unavailable
                        ? "F2 unavailable; legacy foam retained."
                        : "movement held; existing foam decay and sources retained.") +
                    (fault == FoamTransport.Fault.Capacity && state.Transport != null
                        ? $" At least {state.Transport.ContactCount} relevant contacts exceed the {FoamTransport.MaxContacts}-contact capacity."
                        : ""));
            }

            private class WaterGroundPassData
            {
                public RendererListHandle Renderers;
            }

            // The displaced mesh once, cheaply: where each screen pixel of the sea lies. Its own depth; the
            // shared hull depth is written with the colour, and only where the sea is really drawn.
            static void RecordWaterGround(RenderGraph renderGraph, UniversalRenderingData renderingData, Camera cam, int w, int h,
                out TextureHandle ground, out TextureHandle steps)
            {
                static TextureHandle Make(RenderGraph g, string name, int w, int h, Color clear)
                    => g.CreateTexture(new TextureDesc(w, h)
                    {
                        name = name, format = GraphicsFormat.R32G32B32A32_SFloat, clearBuffer = true, clearColor = clear,
                        filterMode = FilterMode.Point, msaaSamples = MSAASamples.None,
                    });
                ground = Make(renderGraph, "_HHWaterGround", w, h, new Color(0, 0, 0, -1));
                steps = Make(renderGraph, "_HHWaterSteps", w, h, Color.clear);
                TextureHandle depth = renderGraph.CreateTexture(new TextureDesc(w, h)
                {
                    name = "_HHWaterGroundZ", format = GraphicsFormat.None,
                    depthBufferBits = DepthBits.Depth32, clearBuffer = true, msaaSamples = MSAASamples.None,
                });
                using var builder = renderGraph.AddRasterRenderPass<WaterGroundPassData>("HH Water Ground", out WaterGroundPassData passData);
                var sorting = new SortingSettings(cam) { criteria = SortingCriteria.None };
                var drawing = new DrawingSettings(s_WaterGroundTag, sorting) { perObjectData = PerObjectData.None };
                var filtering = new FilteringSettings(RenderQueueRange.all, -1, DisplacedWaterRegistry.RenderingLayer);
                passData.Renderers = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, drawing, filtering));
                builder.UseRendererList(passData.Renderers);
                builder.SetRenderAttachment(ground, 0);
                builder.SetRenderAttachment(steps, 1);
                builder.SetRenderAttachmentDepth(depth);
                builder.SetRenderFunc(static (WaterGroundPassData data, RasterGraphContext ctx) => ctx.cmd.DrawRendererList(data.Renderers));
            }

            public HullPass(TargetAllocator allocator = null)
            {
                _allocateTarget = allocator ?? AllocateTarget;
                _figureTarget = new IsoFacetFigureTarget.Recorder(_allocateTarget);
                profilingSampler = new ProfilingSampler("HH IsoFacet Hulls");
            }

            private class FacetPassData
            {
                public RendererListHandle Renderers;
                public RendererListHandle DeckRenderers;
            }

            private static readonly int WaterStride = Shader.PropertyToID("_HHWaterStride");
            private static readonly int WaterCells = Shader.PropertyToID("_HHWaterCells");
            private static readonly int WaterOnce = Shader.PropertyToID("_HHWaterOnce");
            private static readonly int WaterGround = Shader.PropertyToID("_HHWaterGround");
            private static readonly int WaterSteps = Shader.PropertyToID("_HHWaterSteps");
            static Mesh s_ScreenTriangle;

            // Positions alone, like the sea's chunks, so the shared pass meets one vertex layout.
            static Mesh ScreenTriangle
            {
                get
                {
                    if (s_ScreenTriangle) return s_ScreenTriangle;
                    s_ScreenTriangle = new Mesh { name = "HHWaterScreenTriangle", hideFlags = HideFlags.HideAndDontSave };
                    s_ScreenTriangle.SetVertices(new[] { new Vector3(-1f, -1f), new Vector3(3f, -1f), new Vector3(-1f, 3f) });
                    s_ScreenTriangle.SetTriangles(new[] { 0, 1, 2 }, 0, false);
                    return s_ScreenTriangle;
                }
            }

            private class WaterPassData
            {
                public int Stride;
                public TextureHandle Cells, Fallback;
                public TextureHandle Ground, Steps;
                public DisplacedWaterSurface Once;
                public int OncePass;
                public float MetresAcross;
                public RendererListHandle Renderers;
                public TextureHandle ClearReflection;
                public bool ClipTerrain;
            }

            // The globals belong to this draw only, including on an early exit.
            // Scope disposal runs after coverage and the terrain clip have been published.
            private readonly struct WaterCellScope : System.IDisposable
            {
                readonly RasterCommandBuffer _cmd;
                readonly WaterPassData _data;

                public WaterCellScope(RasterCommandBuffer cmd, WaterPassData data)
                {
                    _cmd = cmd;
                    _data = data;
                    if (data.Stride != 0) cmd.SetGlobalFloat(WaterStride, data.Stride);
                    if (data.Cells.IsValid()) cmd.SetGlobalTexture(WaterCells, data.Cells);
                    if (data.Ground.IsValid()) cmd.SetGlobalTexture(WaterGround, data.Ground);
                    if (data.Steps.IsValid())
                    {
                        cmd.SetGlobalTexture(WaterSteps, data.Steps);
                        cmd.SetGlobalFloat(WaterOnce, data.MetresAcross);
                    }
                }

                public void Dispose()
                {
                    if (_data.Cells.IsValid()) _cmd.SetGlobalTexture(WaterCells, _data.Fallback);
                    if (_data.Stride != 0) _cmd.SetGlobalFloat(WaterStride, 0f);
                    if (_data.Ground.IsValid()) _cmd.SetGlobalTexture(WaterGround, _data.Fallback);
                    if (_data.Steps.IsValid())
                    {
                        _cmd.SetGlobalTexture(WaterSteps, _data.Fallback);
                        _cmd.SetGlobalFloat(WaterOnce, 0f);
                    }
                }
            }

            private class GuardPassData
            {
                public RendererListHandle Renderers;
            }

            private class ReflectPassData
            {
                public RendererListHandle Renderers;
            }

            private class UnderWaterPassData
            {
                public RendererListHandle Renderers;
            }

            private class FoamPassData
            {
                public Material Material;
                public TextureHandle Prev;
                public Vector4 World, Resolution, Shift;
                public float DecayFactor;
                public float AgeDecayFactor;
                public Vector4[] Segments, Shapes;
                public Vector4[] DispTrackA, DispTrackB, DispTrackC, DispShape;   // PR 11b
                public Vector4 SurfDeposit;   // ADR 0040 rev 3: strength, drawn scale, dt
                public Vector4 SurfDepositSweep;   // the sheet's sweep: m/s, start metres, slope floor, ground scale
            }

            private class TransportPassData
            {
                internal Material Material;
                internal TextureHandle Previous, Flow, Mask;
                internal Vector4 Grid, World, FlowWorld;
                internal int Matching;
            }
            private static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");
            private static readonly int F2Prev = Shader.PropertyToID("_F2Prev");
            private static readonly int F2Velocity = Shader.PropertyToID("_F2Velocity");
            private static readonly int F2Mask = Shader.PropertyToID("_F2Mask");
            private static readonly int F2Grid = Shader.PropertyToID("_F2Grid");
            private static readonly int F2World = Shader.PropertyToID("_F2World");
            private static readonly int F2FlowWorld = Shader.PropertyToID("_F2FlowWorld");
            private static readonly string[] TransportNames = { "HH Foam X even", "HH Foam X odd", "HH Foam Y even", "HH Foam Y odd" };

            // Shared by production and the granted-GPU graph tests. All resources are declared, including
            // uploaded CPU textures. Never sample the attachment being written; order follows graph edges.
            internal static void RecordTransport(RenderGraph graph, Material material, TextureHandle previous,
                TextureHandle next, TextureHandle flow, TextureHandle mask, Vector4 grid, Vector4 world,
                Vector4 flowWorld, int matching)
            {
                using var builder = graph.AddRasterRenderPass<TransportPassData>(TransportNames[matching], out var data);
                data.Material = material; data.Previous = previous; data.Flow = flow; data.Mask = mask;
                data.Grid = grid; data.World = world; data.FlowWorld = flowWorld; data.Matching = matching;
                builder.UseTexture(previous, AccessFlags.Read);
                builder.UseTexture(flow, AccessFlags.Read);
                builder.UseTexture(mask, AccessFlags.Read);
                builder.SetRenderAttachment(next, 0);
                builder.AllowPassCulling(false);
                builder.SetGlobalTextureAfterPass(next, FoamShaderIds.BufferTex);
                builder.SetRenderFunc((TransportPassData pass, RasterGraphContext context) =>
                {
                    // DrawProcedural copies the block into the command buffer. The graph returns
                    // this scratch block to its pool after the pass, even for another camera/step.
                    var properties = context.renderGraphPool.GetTempMaterialPropertyBlock();
                    properties.SetTexture(F2Prev, (Texture)(RTHandle)pass.Previous);
                    properties.SetTexture(F2Velocity, (Texture)(RTHandle)pass.Flow);
                    properties.SetTexture(F2Mask, (Texture)(RTHandle)pass.Mask);
                    properties.SetVector(F2Grid, pass.Grid);
                    properties.SetVector(F2World, pass.World);
                    properties.SetVector(F2FlowWorld, pass.FlowWorld);
                    properties.SetVector(BlitScaleBias, new Vector4(1, 1, 0, 0));
                    context.cmd.DrawProcedural(Matrix4x4.identity, pass.Material, pass.Matching,
                        MeshTopology.Triangles, 3, 1, properties);
                });
            }

            private class ResolvePassData
            {
                public Material Material;
                public TextureHandle Facet, Dark, Key, Depth;
                public bool MarksLive;   // the dark target is this frame's _HHHullCausticTex
                public HullMeshReflection.Snapshot MeshSnapshot;
                public Mesh Lights;
                public Vector4 TexSize;
                /// <summary>ADR 0031: this frame's keyline-gate value, applied to the material in
                /// the render func through <see cref="IsoFacetKeylineGate.Apply"/>.</summary>
                public bool KeylineFlood;
                /// <summary>Character PR 2a: this frame's rig 9 ink, <c>(edge, mix, live, 0)</c> from
                /// <see cref="IsoFacetFigureInk.Value"/>, applied in the render func the same way.</summary>
                public Vector4 FigureInk;
                /// <summary>The figure pixel look: her art pixels as the hull resolve's depth-edge
                /// neighbours (<see cref="IsoFacetFigureTarget.Neighbours"/>), empty unless the figure
                /// target recorded. The reflection resolve never opens it.</summary>
                public IsoFacetFigureTarget.Neighbours Figures;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var cameraData = frameData.Get<UniversalCameraData>();
                var renderingData = frameData.Get<UniversalRenderingData>();
                var desc = cameraData.cameraTargetDescriptor;
                int w = desc.width, h = desc.height;
                if (w <= 0 || h <= 0) return;
                HullMeshReflection.SetMode(MeshReflections);
                bool drawHulls = DrawHulls && ResolveMaterial != null;
                bool drawFoam = DrawFoam && FoamMaterial != null;
                HullMeshReflection.Snapshot mesh = null;
                if (MeshReflections && ResolveMaterial != null && HullMeshReflection.HasSubjects)
                {
                    var id = cameraData.camera.GetEntityId();
                    if (!_meshCameras.TryGetValue(id, out var state))
                        _meshCameras.Add(id, state = new HullMeshReflection.CameraState());
                    mesh = state.Acquire(GameServices.HullReflectionMaxPackets);
                    if (mesh != null)
                    {
                        int divisor = GameServices.HullReflectionResolutionDivisor;
                        HullMeshReflection.Prepare(mesh, cameraData.camera, Mathf.Max(1, (w + divisor - 1) / divisor),
                            Mathf.Max(1, (h + divisor - 1) / divisor), GameServices.HullReflectionMaxHulls,
                            GameServices.HullReflectionMaxTriangles, KeylineFlood);
                        if (mesh.Overflow && !state.OverflowWarned)
                            Debug.LogWarning("[HullMeshReflection] Submission budget exceeded; this camera draws no mesh reflections.");
                        state.OverflowWarned = mesh.Overflow;
                        if (mesh.Count == 0) { mesh.InUse = false; mesh = null; }
                    }
                }
                if (!DrawReflections && mesh == null) ReflectionRegistry.BindIdle();
                if (!drawHulls && !DrawWater && !DrawReflections && !drawFoam && mesh == null && !DrawUnderWater) return;
                TextureHandle reflectTex = default;
                TextureHandle underTex = default;
                TextureHandle foamTex = default;
                TextureHandle clearReflection = default;
                if (DrawReflections || mesh != null)
                {
                    RTHandle reflectTarget = GetReflectTarget(cameraData.camera.GetEntityId(), w, h);
                    if (mesh != null) mesh.Output = reflectTarget;
                    reflectTex = renderGraph.ImportTexture(reflectTarget,
                        new ImportResourceParams { clearOnFirstUse = true, clearColor = Color.clear, discardOnLastUse = false });
                }

                if (!reflectTex.IsValid())
                {
                    _clearReflectHandle ??= RTHandles.Alloc(ReflectionRegistry.ClearFallback);
                    clearReflection = renderGraph.ImportTexture(_clearReflectHandle);
                }

                // Do not advance/read a camera's pair until its previous initialization commands
                // have completed. The first graph itself has explicit clear -> advect dependencies.
                FoamState cameraFoam = null;
                if (drawFoam)
                {
                    float foamExtent = Mathf.Clamp(FoamWindowMeters, FoamBuffer.MinExtentMeters, 512f);
                    cameraFoam = GetFoamState(cameraData.camera.GetEntityId(), FoamBuffer.ResolutionForExtent(foamExtent));
                    cameraFoam.Owner = cameraData.camera;
                    drawFoam = cameraFoam.Initialization.CanRecord();
                    if (!drawFoam) Shader.SetGlobalVector(FoamShaderIds.BufferWorld, Vector4.zero);
                }

                // ---- OBJECT REFLECTIONS (ADR 0027 #8) ------------------------------------------
                // A fourth filtered renderer list: every renderer that BOTH has an HHReflect pass
                // AND carries ReflectionRegistry.RenderingLayer, drawn mirrored about its own
                // published ground-contact pivot (ADR 0026) into one ARGBHalf target. The water
                // shader then samples it with the lookup warped by the SAME WaveFieldSample() the
                // hull rides — one place to do the warp, which is the whole reason this beats
                // per-object mirrored duplicates.
                //
                // ⚠️ MEMBERSHIP IS THE LAYER BIT, NOT THE TAG ALONE. The tree shader carries an
                // HHReflect pass, so filtering on the tag alone would sweep EVERY tree in the scene
                // into this list — the exact trap the displaced water hit when the flat Sea sprite
                // shared the water shader. The layer is what keeps the set bounded and deliberate.
                //
                // NO depth buffer and no interior mask: this is the flat mirrored silhouette the
                // ADR's fidelity probe found sufficient at PPU 32. Premultiplied blending inside the
                // pass means overlapping reflectors composite correctly with no sorting contract.
                if (DrawReflections)
                {
                    using var builder = renderGraph.AddRasterRenderPass<ReflectPassData>(
                        "HH Object Reflections", out ReflectPassData passData, profilingSampler);
                    var sorting = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.None };
                    var drawing = new DrawingSettings(s_ReflectTag, sorting) { perObjectData = PerObjectData.None };
                    var filtering = new FilteringSettings(RenderQueueRange.all, -1,
                                                          ReflectionRegistry.RenderingLayer);
                    passData.Renderers = renderGraph.CreateRendererList(
                        new RendererListParams(renderingData.cullResults, drawing, filtering));

                    builder.UseRendererList(passData.Renderers);
                    builder.SetRenderAttachment(reflectTex, 0);
                    // The consumer is the in-scene water quad, whose read the graph cannot see —
                    // never cull, and publish the result.
                    builder.AllowPassCulling(false);
                    if (mesh == null) builder.SetGlobalTextureAfterPass(reflectTex, ReflectionShaderIds.ReflectTex);
                    builder.SetRenderFunc((ReflectPassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawRendererList(data.Renderers);
                    });
                }
                if (mesh != null) RecordMeshReflection(renderGraph, mesh, reflectTex, w, h);
                // ---- THE PROPS UNDER THE WATER (W4-4c) --------------------------------------------
                // One more filtered renderer list: every renderer that BOTH has an HHUnderWater pass AND
                // carries UnderWaterRegistry.RenderingLayer (a shore plant wholly under the live water),
                // drawn where it stands into one target at camera resolution. The sea's composite reads
                // it at the point its floor reads, bent by the same whole ground pixels, and lays it over
                // the floor BEFORE the column, so a plant darkens, shifts colour, catches the caustics and
                // grades exactly as the floor beside it does. Sorted as the main pass sorts the same
                // renderers (CommonTransparent, the camera's own distance), so overlapping plants keep
                // the order they would draw in; premultiplied inside the pass.
                if (DrawUnderWater)
                {
                    RTHandle underTarget = GetUnderWaterTarget(cameraData.camera.GetEntityId(), w, h);
                    underTex = renderGraph.ImportTexture(underTarget,
                        new ImportResourceParams { clearOnFirstUse = true, clearColor = Color.clear, discardOnLastUse = false });
                    using var builder = renderGraph.AddRasterRenderPass<UnderWaterPassData>(
                        "HH Under Water", out UnderWaterPassData passData, profilingSampler);
                    var sorting = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.CommonTransparent };
                    var drawing = new DrawingSettings(s_UnderWaterTag, sorting) { perObjectData = PerObjectData.None };
                    var filtering = new FilteringSettings(RenderQueueRange.all, -1,
                                                          UnderWaterRegistry.RenderingLayer);
                    passData.Renderers = renderGraph.CreateRendererList(
                        new RendererListParams(renderingData.cullResults, drawing, filtering));

                    builder.UseRendererList(passData.Renderers);
                    builder.SetRenderAttachment(underTex, 0);
                    // The consumer is the sea, whose read the graph cannot always see (the flat Sea
                    // sprite draws in the main pass) — never cull, publish the result, and raise the
                    // sea's read once the props are drawn.
                    builder.AllowPassCulling(false);
                    builder.AllowGlobalStateModification(true);
                    builder.SetGlobalTextureAfterPass(underTex, UnderWaterShaderIds.UnderWaterTex);
                    builder.SetRenderFunc((UnderWaterPassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawRendererList(data.Renderers);
                        ctx.cmd.SetGlobalFloat(UnderWaterShaderIds.UnderWaterLive, 1f);
                    });
                }
                // ---- THE ADVECTED FOAM BUFFER (ADR 0027 #6) -------------------------------------
                // One persistent single-channel target, ping-ponged: scroll the previous frame by a
                // WHOLE number of world cells, decay it exponentially, and inject a capsule of foam
                // along every churning hull's swept segment. The water shader samples the result as a
                // mask that ADDS to the existing foam — so a wake is a mark left on a PLACE IN THE
                // SEA, still drifting downwind after the boat has gone, and a hull merely BOBBING at
                // her mooring churns the water she is working against (the owner's 2026-08-01 ruling).
                //
                // 🔴 THE CELL LAW, and it is the whole item. A render target is screen-space by
                // nature; if these cells were camera-relative the entire trail would crawl under
                // every pan — the one artefact that would make this read as a screen filter rather
                // than as foam on water. So the window origin is snapped to a WORLD cell lattice
                // (FoamBuffer.WorldCellOrigin), and BOTH things that move the content this frame —
                // the camera's window move and the wind/current drift — are reduced to WHOLE world
                // cells before the blit sees them. Whole-cell moves are also exact integer copies, so
                // the wake never blurs into a smudge however long it lives. Twin: FoamBuffer.
                //
                // It records BEFORE the displaced-water pass on purpose: that pass's fragment samples
                // the buffer, so the publish has to have happened.
                if (drawFoam)
                {
                    float extent = Mathf.Clamp(FoamWindowMeters, FoamBuffer.MinExtentMeters, 512f);
                    int res = FoamBuffer.ResolutionForExtent(extent);
                    FoamState state = cameraFoam;
                    if (state.Initialization.RequiresRecording)
                    {
                        // Also used when a recorded graph was abandoned before the init callback.
                        state.ReadIsA = true;
                        state.LastFrame = -1;
                        state.Primed = false;
                        state.DriftResidual = Vector2.zero;
                    }

                    // dt ONCE per camera per frame. Two cameras each decay their own buffer once; the
                    // same camera recorded twice in a frame must not decay twice (that would make the
                    // trail's lifetime depend on how many times Unity happened to render it).
                    int frame = Time.frameCount;
                    bool repeatedRender = state.LastFrame == frame;
                    float dt = repeatedRender ? 0f : Mathf.Max(0f, Time.deltaTime);
                    state.LastFrame = frame;

                    Vector3 camPos = cameraData.camera.transform.position;
                    Vector2 newOrigin = FoamBuffer.WorldCellOrigin(new Vector2(camPos.x, camPos.y), extent);
                    FoamTransport.Step transportStep = PrepareTransport(state, extent, newOrigin, dt, repeatedRender);
                    Vector2Int driftCells;
                    if (state.TransportRoute == FoamTransport.Route.Legacy || state.TransportRoute == FoamTransport.Route.Unavailable)
                    {
                        // The exact old arithmetic and order at all-zero strengths, on every format.
                        driftCells = FoamBuffer.AdvectCells(
                            ref state.DriftResidual, FoamInjectionRegistry.DriftVelocity * dt);
                    }
                    else driftCells = FoamTransport.DriftCells(state.TransportRoute, ref state.DriftResidual,
                        FoamInjectionRegistry.DriftVelocity, state.Transport != null ? state.Transport.UniformVelocity : Vector2.zero, dt);
                    const int Round = 64 * (int)FoamBuffer.CellsPerUnit;
                    state.Drifted = new Vector2Int((state.Drifted.x + driftCells.x) % Round, (state.Drifted.y + driftCells.y) % Round);
                    // Before the first frame there is no previous window to move content between.
                    Vector2Int sourceOffset = state.Primed
                        ? FoamBuffer.SourceOffsetCells(state.Origin, newOrigin, driftCells)
                        : Vector2Int.zero;
                    state.Origin = newOrigin;
                    state.Primed = true;

                    // Pack this frame's deposits into the camera's OWN slot arrays (never a shared
                    // one — the render func runs after recording, and a second camera recording in
                    // between would otherwise overwrite the first camera's slots).
                    // Deposits/freshness, like decay, apply once per camera frame. A same-frame
                    // re-render must not inject the still-pending registry capsules a second time.
                    int injected = repeatedRender ? 0 : FoamInjectionRegistry.CollectInjections(
                        _foamInjections, new Rect(state.Origin, new Vector2(extent, extent)), cameraData.camera);
                    for (int i = 0; i < FoamBuffer.MaxInjectors; i++)
                    {
                        if (i < injected)
                        {
                            FoamInjection inj = _foamInjections[i];
                            state.Segments[i] = new Vector4(inj.From.x, inj.From.y, inj.To.x, inj.To.y);
                            FoamDispersal d = inj.Dispersal;
                            bool disperses = d.IsActive;
                            // z = the dt-INDEPENDENT vigour: the GATE that resets the freshness clock.
                            // w = PR 11b's tail age mark, riding the float PR 11a left spare.
                            state.Shapes[i] = new Vector4(inj.Radius, inj.Amount, inj.Vigour,
                                                          disperses ? d.TailMark : 0f);
                            if (disperses)
                            {
                                state.DispTrackA[i] = new Vector4(d.Node0.x, d.Node0.y, d.Node1.x, d.Node1.y);
                                state.DispTrackB[i] = new Vector4(d.Node2.x, d.Node2.y, d.Node3.x, d.Node3.y);
                                state.DispTrackC[i] = new Vector4(d.Node4.x, d.Node4.y, d.Node5.x, d.Node5.y);
                                state.DispShape[i] = new Vector4(d.EdgeGain, d.EdgeWidth,
                                                                 d.HalfWidth, d.MaxHalfWidth);
                            }
                            else
                            {
                                state.DispTrackA[i] = Vector4.zero;
                                state.DispTrackB[i] = Vector4.zero;
                                state.DispTrackC[i] = Vector4.zero;
                                state.DispShape[i] = Vector4.zero;   // gain 0 = the edge adds nothing
                            }
                        }
                        else
                        {
                            state.Segments[i] = Vector4.zero;
                            state.Shapes[i] = Vector4.zero;   // amount 0 = the slot adds exactly nothing
                            state.DispTrackA[i] = Vector4.zero;
                            state.DispTrackB[i] = Vector4.zero;
                            state.DispTrackC[i] = Vector4.zero;
                            state.DispShape[i] = Vector4.zero;
                        }
                    }

                    // 🔴 THE DRAWN window (owner eyeball 2026-08-27: "the whole foam band shifts by
                    // 1-2 px as ONE unit"). The content scrolls in WHOLE cells and banks the
                    // remainder; drawing at the bare lattice origin hid that bank until it crossed a
                    // cell and the entire band teleported at once. Publishing lattice + residual makes
                    // the drawn position advance by exactly this frame's drift and the whole-cell jump
                    // cancel to nothing. Zero drift => residual 0 => bit-exact the previous window.
                    // BOTH shaders take this one origin (see FoamBuffer.DrawOrigin).
                    Vector2 drawOrigin = FoamBuffer.DrawOrigin(newOrigin, state.DriftResidual);
                    var foamWorld = new Vector4(drawOrigin.x, drawOrigin.y, extent, 1f / extent);
                    // Keep sampled-import flags constant. The pinned graph hash does not include
                    // descriptor clear flags for an ordinary sampled read. Initialization is instead
                    // a declared full write of BOTH textures, ordered before this first deposit.
                    TextureHandle prevTex = renderGraph.ImportTexture(state.Read, new ImportResourceParams
                    {
                        clearOnFirstUse = false,
                        discardOnLastUse = false,
                    });
                    TextureHandle nextTex = renderGraph.ImportTexture(state.Write, new ImportResourceParams
                    {
                        clearOnFirstUse = false,
                        discardOnLastUse = false,
                    });
                    state.Initialization.Record(renderGraph, prevTex, nextTex);

                    using (var builder = renderGraph.AddRasterRenderPass<FoamPassData>(
                               "HH Advected Foam Buffer", out FoamPassData passData, profilingSampler))
                    {
                        passData.Material = FoamMaterial;
                        passData.Prev = prevTex;
                        passData.World = foamWorld;
                        passData.Resolution = new Vector4(res, res, 1f / res, 1f / res);
                        passData.Shift = new Vector4(sourceOffset.x, sourceOffset.y, 0f, 0f);
                        passData.DecayFactor = FoamBuffer.DecayFactor(FoamHalfLifeSeconds, dt);
                        passData.AgeDecayFactor = FoamBuffer.DecayFactor(FoamAgeHalfLifeSeconds, dt);
                        passData.Segments = state.Segments;
                        passData.Shapes = state.Shapes;
                        passData.DispTrackA = state.DispTrackA;
                        passData.DispTrackB = state.DispTrackB;
                        passData.DispTrackC = state.DispTrackC;
                        passData.DispShape = state.DispShape;
                        passData.SurfDeposit = new Vector4(FoamInjectionRegistry.SurfDepositStrength,
                                                           FoamInjectionRegistry.DrawnWaveScale, dt, 0f);
                        passData.SurfDepositSweep = FoamInjectionRegistry.SurfDepositSweep;

                        builder.UseTexture(prevTex, AccessFlags.Read);
                        builder.SetRenderAttachment(nextTex, 0);
                        // The consumers are the water passes / the in-scene water quad, whose reads
                        // the graph cannot see — never cull, and publish the result.
                        builder.AllowPassCulling(false);
                        if (clearReflection.IsValid()) builder.SetGlobalTextureAfterPass(clearReflection, ReflectionShaderIds.ReflectTex);
                        foamTex = nextTex;
                        builder.SetGlobalTextureAfterPass(nextTex, FoamShaderIds.BufferTex);
                        builder.SetRenderFunc((FoamPassData data, RasterGraphContext ctx) =>
                        {
                            var properties = ctx.renderGraphPool.GetTempMaterialPropertyBlock();
                            properties.SetTexture(FoamShaderIds.Prev, (Texture)(RTHandle)data.Prev);
                            properties.SetVector(FoamShaderIds.BufferWorld, data.World);
                            properties.SetVector(FoamShaderIds.Resolution, data.Resolution);
                            properties.SetVector(FoamShaderIds.Shift, data.Shift);
                            properties.SetFloat(FoamShaderIds.Decay, data.DecayFactor);
                            properties.SetFloat(FoamShaderIds.AgeDecay, data.AgeDecayFactor);
                            properties.SetVectorArray(FoamShaderIds.InjectSeg, data.Segments);
                            properties.SetVectorArray(FoamShaderIds.InjectShape, data.Shapes);
                            properties.SetVectorArray(FoamShaderIds.DispersalTrackA, data.DispTrackA);
                            properties.SetVectorArray(FoamShaderIds.DispersalTrackB, data.DispTrackB);
                            properties.SetVectorArray(FoamShaderIds.DispersalTrackC, data.DispTrackC);
                            properties.SetVectorArray(FoamShaderIds.DispersalShape, data.DispShape);
                            properties.SetVector(FoamShaderIds.SurfDeposit, data.SurfDeposit);
                            properties.SetVector(FoamShaderIds.SurfDepositSweep, data.SurfDepositSweep);
                            properties.SetVector(BlitScaleBias, new Vector4(1, 1, 0, 0));
                            ctx.cmd.DrawProcedural(Matrix4x4.identity, data.Material, 0,
                                MeshTopology.Triangles, 3, 1, properties);
                        });
                    }

                    if (transportStep.Count > 0)
                    {
                        TextureHandle flow = renderGraph.ImportTexture(state.Transport.VelocityHandle);
                        TextureHandle mask = renderGraph.ImportTexture(state.Transport.MaskHandle);
                        TextureHandle current = nextTex, spare = prevTex;
                        Vector2 flowOrigin = state.Transport.FlowOrigin;
                        var grid = new Vector4(res, res, FoamBuffer.CellSize, transportStep.Seconds);
                        var world = new Vector4(drawOrigin.x, drawOrigin.y,
                            Mathf.RoundToInt(newOrigin.x * FoamBuffer.CellsPerUnit), Mathf.RoundToInt(newOrigin.y * FoamBuffer.CellsPerUnit));
                        var flowWorld = new Vector4(flowOrigin.x, flowOrigin.y, 1f / FoamTransport.FlowCellMeters, state.Transport.FlowResolution);
                        for (int step = 0; step < transportStep.Count; step++)
                        for (int matching = 0; matching < FoamTransport.Matchings; matching++)
                        {
                            RecordTransport(renderGraph, TransportMaterial, current, spare, flow, mask,
                                grid, world, flowWorld, matching);
                            TextureHandle swap = current; current = spare; spare = swap;
                        }
                        // Four exchanges per substep: final target is the source pass's nextTex.
                        foamTex = current;
                    }

                    // Where the buffer sits in the world, for every shader that reads it. A plain
                    // global (the _SeaFramingHeight idiom) rather than a per-renderer property: the
                    // window belongs to the camera, not to any one water renderer. z = extent > 0 is
                    // also the "published at all" flag the water shader tests before sampling.
                    Shader.SetGlobalVector(FoamShaderIds.BufferWorld, foamWorld);
                    Shader.SetGlobalVector(FoamShaderIds.Drifted, (Vector2)state.Drifted / FoamBuffer.CellsPerUnit + state.DriftResidual);
                    FoamInjectionRegistry.NotePublished();
                    state.ReadIsA = !state.ReadIsA;   // ping-pong for the next frame
                }

                if (!drawHulls && !DrawWater) return;   // reflection/foam-only frames need nothing below

                // ---- the PRIVATE depth buffer (shared by hulls, deck occupants AND the displaced
                // water — ADR 0023 §(6): one z-buffer in the iso frame is what makes the phase-3
                // waterline-on-the-hull free) --------------------------------------------------
                TextureHandle depthBuf = renderGraph.CreateTexture(new TextureDesc(w, h)
                {
                    name = "_HHHullZ",
                    format = GraphicsFormat.None,
                    depthBufferBits = DepthBits.Depth32,
                    clearBuffer = true,
                    msaaSamples = MSAASamples.None,
                });

                // ---- the displaced water surface (ADR 0023 phase 2) ----------------------
                // Its OWN colour target + the SHARED private depth buffer. Deliberately NOT the
                // hull MRT: the facet buffers' alpha channel is the hull-id contract (the overlay
                // and keyline resolve key on it), while the water's alpha is its translucency —
                // and water pixels inside the facet targets would starve the keyline flood of the
                // empty neighbours it floods into (hull outlines would vanish over water). The
                // keyline resolve therefore stays byte-identical; the water simply shares the
                // z-buffer.
                //
                // ⚠️ ORDER IS THE WATERLINE (ADR 0023 phase 3): the water records BEFORE the
                // hulls, so a hull fragment BELOW the lifted surface loses the shared z-test and
                // never enters the facet MRT. The hull overlay then composes only the EMERGENT
                // hull, the keyline resolve floods the emergent silhouette (the outline rides the
                // waterline, over the water — the sprite fleet's ink-over-water convention), and
                // the water overlay (sorted at the flat sprite's slot, under every boat) shows
                // the sea where planking used to be. Water pixels the hull is nearer than stay in
                // the water target and are covered in-scene by the hull overlay's sort. Hulls can
                // only lose this z-test when they are CALIBRATED into the water's iso-depth
                // convention — see WaterIsoDepthFrame; with no displaced
                // surface active there is no water pass, no frame, and the recording below is
                // byte-identical to the water-off path.
                // ---- the INTERIOR GUARD (ADR 0023: the per-face interior mask) ----------------
                // The cure for the whole-hull watertight clamp's two failure modes at once (owner
                // playtest 2026-07-25: "when the bow faces south you see water at the stern" +
                // "boats ride very high with props not submerged"). The clamp guessed, from a
                // footprint scan and a half-BEAM radius, how far to shove a whole hull toward the
                // camera; a bow-on hull reaches her half-LENGTH, so the stern leaked, and closing
                // that gap would have cost another 0.4–2.5 m of shove on every boat.
                //
                // This asks the GPU instead. One extra rasterisation of the hull geometry writes
                // the per-face INTERIOR flag (UV0.w) into a single-channel target, with ZWrite +
                // LEqual against its OWN depth buffer — so the surviving value at each pixel is the
                // flag of the NEAREST hull surface there. The displaced water's fragment then
                // discards where that reads interior. Per-pixel exact, orientation-free, and it
                // duplicates no wave maths anywhere (a duplicated copy of the lift is precisely
                // what caused the frequency-scale defect this same week).
                //
                // ⚠️ ITS OWN DEPTH BUFFER, never `depthBuf`. Sharing would (a) make the facet pass's
                // depth semantics depend on a second vertex program agreeing bit-for-bit, a silent
                // GPU-only failure CI can never see, and (b) let the water z-test against hull
                // geometry, which would turn the fittings' authored cell overhang (an outboard's
                // cell is ~28 px wider than its hull's) into transparent holes to the seabed rather
                // than the harmless cosmetic clip it is today.
                TextureHandle guardTex = default;
                bool drawGuard = drawHulls && DrawWater && DrawGuard;
                if (drawGuard)
                {
                    guardTex = renderGraph.CreateTexture(new TextureDesc(w, h)
                    {
                        name = "_HHHullGuardTex",
                        format = GraphicsFormat.R8_UNorm,
                        clearBuffer = true,
                        clearColor = Color.black,   // 0 = exterior; see the fallback's doc
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp,
                        msaaSamples = MSAASamples.None,
                    });
                    TextureHandle guardDepth = renderGraph.CreateTexture(new TextureDesc(w, h)
                    {
                        name = "_HHHullGuardZ",
                        format = GraphicsFormat.None,
                        depthBufferBits = DepthBits.Depth32,
                        clearBuffer = true,
                        msaaSamples = MSAASamples.None,
                    });

                    using var builder = renderGraph.AddRasterRenderPass<GuardPassData>(
                        "HH Hull Interior Guard", out GuardPassData passData, profilingSampler);
                    var guardSorting = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.None };
                    var guardDrawing = new DrawingSettings(s_GuardTag, guardSorting) { perObjectData = PerObjectData.None };
                    var guardFiltering = new FilteringSettings(RenderQueueRange.all);
                    passData.Renderers = renderGraph.CreateRendererList(
                        new RendererListParams(renderingData.cullResults, guardDrawing, guardFiltering));

                    builder.UseRendererList(passData.Renderers);
                    builder.SetRenderAttachment(guardTex, 0);
                    builder.SetRenderAttachmentDepth(guardDepth);
                    builder.AllowPassCulling(false);
                    builder.SetGlobalTextureAfterPass(guardTex, IsoFacetShaderIds.GuardTex);
                    builder.SetRenderFunc((GuardPassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawRendererList(data.Renderers);
                    });
                }

                // ---- transient MRT for the facet draw ------------------------------------
                // Made before the sea so the full-size dry figures (below) can draw into it first.
                TextureHandle facet = default, dark = default, key = default, depthVal = default;
                if (drawHulls)
                {
                    facet = MakeColorTarget(renderGraph, w, h, "_HHFacetTex");
                    dark = HullCausticLighting.Enabled && DrawWater
                        ? renderGraph.ImportTexture(GetCausticDarkTarget(cameraData.camera.GetEntityId(), w, h),
                            new ImportResourceParams { clearOnFirstUse = true, clearColor = Color.clear, discardOnLastUse = false })
                        : MakeColorTarget(renderGraph, w, h, "_HHDarkTex");
                    key = MakeColorTarget(renderGraph, w, h, "_HHKeyTex");
                    // Kept past the frame's resolve (was a transient of the same format and clear): the
                    // lamp pools read it as _HHHullDepthTex to light her faces by the way they face.
                    depthVal = renderGraph.ImportTexture(GetHullDepthTarget(cameraData.camera.GetEntityId(), w, h),
                        new ImportResourceParams { clearOnFirstUse = true, clearColor = Color.clear, discardOnLastUse = false });
                }

                // ---- the DRY figures, ahead of the sea (GameConfig.FigureDryIgnoresSeaDepth) -----------
                // A figure the sea is not on, standing clear of the water, sits in the dry figures' queue
                // (IsoFacetFigureTarget.Sync). When the art-pixel target will not take the figures this frame
                // (screen pixel already an art pixel, or a camera it cannot plan), the full-size list below
                // draws them after the sea, whose lifted depth at a wharf edge would eat their boots. So they
                // draw here first, into the same MRT and z-buffer: their colour is in before the sea writes
                // its depth. The sea then cannot draw behind them, and anything nearer than them still draws
                // over them. The list below still holds them; their second draw writes the same values where
                // it passes. Nothing is recorded with no dry figure live, or when the target takes them.
                if (drawHulls && DrawWater && IsoFacetFigureTarget.DryFiguresLive &&
                    !_figureTarget.WillRecord(cameraData, w, h, ResolveMaterial))
                {
                    using var builder = renderGraph.AddRasterRenderPass<FacetPassData>(
                        "HH Hull Dry Figures", out FacetPassData passData, profilingSampler);
                    var sorting = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.None };
                    var drawing = new DrawingSettings(s_FacetTag, sorting) { perObjectData = PerObjectData.None };
                    passData.Renderers = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults,
                        drawing, new FilteringSettings(IsoFacetFigureTarget.DryFigureQueue)));
                    builder.UseRendererList(passData.Renderers);
                    builder.SetRenderAttachment(facet, 0);
                    builder.SetRenderAttachment(dark, 1);
                    builder.SetRenderAttachment(key, 2);
                    builder.SetRenderAttachment(depthVal, 3);
                    builder.SetRenderAttachmentDepth(depthBuf);
                    builder.SetRenderFunc((FacetPassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawRendererList(data.Renderers);
                    });
                }

                // ---- the fittings the sea does not cover, ahead of the sea (ISeaCoverExemptFitting) --------
                // A resting oar lies on the water by the gunwale. Drawn here, at its true place and depth,
                // into the same MRT and z-buffer before the sea writes its depth: its colour is in, the sea
                // cannot draw behind it, and the hull drawn below still sorts against it by true depth (an
                // oarlock pin in front of its loom still shows). The full list draws it again after the sea,
                // writing the same values where it passes. Nothing is recorded with no such fitting live.
                if (drawHulls && DrawWater && IsoFacetPropRenderer.SeaExemptLive)
                {
                    using var builder = renderGraph.AddRasterRenderPass<FacetPassData>(
                        "HH Hull Fittings Ahead Of Sea", out FacetPassData passData, profilingSampler);
                    var sorting = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.None };
                    var drawing = new DrawingSettings(s_FacetTag, sorting) { perObjectData = PerObjectData.None };
                    passData.Renderers = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults,
                        drawing, new FilteringSettings(IsoFacetPropRenderer.SeaExemptQueue)));
                    builder.UseRendererList(passData.Renderers);
                    builder.SetRenderAttachment(facet, 0);
                    builder.SetRenderAttachment(dark, 1);
                    builder.SetRenderAttachment(key, 2);
                    builder.SetRenderAttachment(depthVal, 3);
                    builder.SetRenderAttachmentDepth(depthBuf);
                    builder.SetRenderFunc((FacetPassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawRendererList(data.Renderers);
                    });
                }

                if (DrawWater)
                {
                    RTHandle waterTarget = GetWaterTarget(cameraData.camera.GetEntityId(), w, h);
                    var waterImport = new ImportResourceParams
                    {
                        clearOnFirstUse = true,
                        clearColor = Color.clear,
                        discardOnLastUse = false,
                    };
                    TextureHandle waterTex = renderGraph.ImportTexture(waterTarget, waterImport);
                    // ADR 0040 B2: the live curls' handoff mask, before the sea that reads it. Not
                    // recorded (an invalid handle) with the master at 0 or no live curl.
                    TextureHandle curlMask = CurlingBreakerPasses.RecordMask(renderGraph, w, h, profilingSampler);

                    // Only the colour calculation is shared. Re-rasterize the displaced mesh at
                    // full size for the guard and the private depth shared by hulls and curls.
                    var cam = cameraData.camera;
                    bool straightOn = cam.orthographic && cam.transform.rotation == Quaternion.identity;
                    int stride = straightOn
                        ? WaterArtCell.RenderStride(w, h, cam.orthographicSize, DisplacedWaterRegistry.SingleSurfacePpu)
                        : 1;
                    // No cells to share: the mesh gives each pixel its place, and the sea is shaded once over
                    // the screen instead of once for every triangle that touches a 2x2 block of it.
                    DisplacedWaterSurface once = straightOn && stride == 1 && DisplacedWaterRegistry.ShadeOnce
                        ? DisplacedWaterRegistry.SingleSurface : null;
                    int shadePass = -1, resolvePass = -1;
                    if (once && once.ShownMaterial)
                    {
                        shadePass = once.ShownMaterial.FindPass("HHWaterDisplaced");
                        resolvePass = once.ShownMaterial.FindPass("HHWaterResolve");
                    }
                    if (shadePass < 0 || resolvePass < 0
                        || !SystemInfo.IsFormatSupported(GraphicsFormat.R32G32B32A32_SFloat, GraphicsFormatUsage.Render)) once = null;
                    DisplacedWaterRegistry.ShadedOnce = once;
                    TextureHandle ground = default, steps = default;
                    if (once) RecordWaterGround(renderGraph, renderingData, cam, w, h, out ground, out steps);

                    TextureHandle cells = default, cellDepth = default;
                    bool twoStages = stride > 1 || once;
                    if (twoStages)
                    {
                        cells = renderGraph.CreateTexture(new TextureDesc(w / stride, h / stride)
                        {
                            name = "_HHWaterCells", format = GraphicsFormat.R16G16B16A16_SFloat,
                            clearBuffer = true, clearColor = new Color(0, 0, 0, -1),
                            filterMode = FilterMode.Point, msaaSamples = MSAASamples.None,
                        });
                        cellDepth = renderGraph.CreateTexture(new TextureDesc(w / stride, h / stride)
                        {
                            name = "_HHWaterCellZ", format = GraphicsFormat.None,
                            depthBufferBits = DepthBits.Depth32, clearBuffer = true, msaaSamples = MSAASamples.None,
                        });
                    }

                    for (int stage = twoStages ? 0 : 1; stage <= 1; stage++)
                    using (var builder = renderGraph.AddRasterRenderPass<WaterPassData>(
                               stage == 0 ? once ? "HH Water Once" : "HH Water Art Cells" : "HH Displaced Water",
                               out WaterPassData passData, profilingSampler))
                    {
                        bool shadeCells = stage == 0;
                        passData.Stride = stride == 1 ? 0 : shadeCells ? stride : -stride;
                        passData.Cells = shadeCells ? default : cells;
                        passData.Once = once;
                        passData.OncePass = shadeCells ? shadePass : resolvePass;
                        passData.Ground = ground;
                        passData.Steps = shadeCells ? steps : default;
                        passData.MetresAcross = 2f / (cam.projectionMatrix.m00 * w);
                        if (twoStages) builder.AllowGlobalStateModification(true);
                        if (passData.Cells.IsValid() || once)
                        {
                            passData.Fallback = renderGraph.defaultResources.blackTexture;
                            builder.UseTexture(passData.Fallback, AccessFlags.Read);
                        }
                        if (passData.Cells.IsValid()) builder.UseTexture(cells, AccessFlags.Read);
                        if (once)
                        {
                            builder.UseTexture(ground, AccessFlags.Read);
                            if (shadeCells) builder.UseTexture(steps, AccessFlags.Read);
                        }
                        var sorting = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.None };
                        var drawing = new DrawingSettings(s_WaterTag, sorting) { perObjectData = PerObjectData.None };
                        // Membership is the EXPLICIT rendering-layer bit, not the shader tag alone:
                        // the flat Sea sprite (and any preset-derived material) carries the same
                        // shader, and must never ride into the off-screen pass by accident.
                        var filtering = new FilteringSettings(RenderQueueRange.all, -1,
                                                              DisplacedWaterRegistry.RenderingLayer);
                        passData.Renderers = renderGraph.CreateRendererList(
                            new RendererListParams(renderingData.cullResults, drawing, filtering));

                        passData.ClearReflection = clearReflection;
                        if (clearReflection.IsValid())
                        {
                            builder.UseTexture(clearReflection, AccessFlags.Read);
                            builder.AllowGlobalStateModification(true);
                            builder.SetGlobalTextureAfterPass(clearReflection, ReflectionShaderIds.ReflectTex);
                        }
                        // W4-4a: the pass raises the ground's clip flag, a global, once its coverage
                        // is drawn (AddRenderPasses lowered it for this camera).
                        if (shadeCells)
                            passData.ClipTerrain = false;
                        else
                        {
                            passData.ClipTerrain = ClipTerrain;
                            if (ClipTerrain) builder.AllowGlobalStateModification(true);
                        }
                        if (reflectTex.IsValid()) builder.UseTexture(reflectTex, AccessFlags.Read);
                        if (foamTex.IsValid()) builder.UseTexture(foamTex, AccessFlags.Read);
                        // W4-4c: the sea reads the props under it; declaring the read puts their pass first.
                        if (underTex.IsValid()) builder.UseTexture(underTex, AccessFlags.Read);
                        // ADR 0040 B2: and fades its flat lip under the curl's mask.
                        if (curlMask.IsValid()) builder.UseTexture(curlMask, AccessFlags.Read);
                        builder.UseRendererList(passData.Renderers);
                        // The water fragment SAMPLES the guard. Declaring the read makes
                        // guard-before-water a real dependency edge in the graph rather than an
                        // accident of the order these using-blocks happen to be written in.
                        if (drawGuard)
                            builder.UseTexture(guardTex, AccessFlags.Read);
                        builder.SetRenderAttachment(shadeCells ? cells : waterTex, 0);
                        builder.SetRenderAttachmentDepth(shadeCells ? cellDepth : depthBuf);
                        // The consumer is the in-scene WaterOverlay quad, whose read the graph
                        // cannot see — never cull, and publish the result.
                        builder.AllowPassCulling(false);
                        if (!shadeCells) builder.SetGlobalTextureAfterPass(waterTex, IsoFacetShaderIds.WaterScreenTex);
                        builder.SetRenderFunc((WaterPassData data, RasterGraphContext ctx) =>
                        {
                            if (data.ClearReflection.IsValid())
                                ctx.cmd.SetGlobalTexture(ReflectionShaderIds.ReflectTex, data.ClearReflection);
                            using var cellsScope = new WaterCellScope(ctx.cmd, data);
                            if (data.Once)
                            {
                                var block = ctx.renderGraphPool.GetTempMaterialPropertyBlock();
                                data.Once.ReadShownBlock(block);
                                ctx.cmd.DrawMesh(ScreenTriangle, Matrix4x4.identity, data.Once.ShownMaterial, 0, data.OncePass, block);
                            }
                            else
                                ctx.cmd.DrawRendererList(data.Renderers);
                            // The ground draws after this pass (BeforeRenderingSprites on the lowest
                            // layer), so from here to the end of this camera it reads this coverage.
                            if (data.ClipTerrain)
                                ctx.cmd.SetGlobalFloat(IsoFacetShaderIds.TerrainUnderwaterClip, 1f);
                        });
                    }

                    // ADR 0040 B2: the curl sheet, into the sea's colour and depth, before the hulls
                    // and figures test against that depth.
                    CurlingBreakerPasses.RecordSheet(renderGraph, curlMask, waterTex, depthBuf, guardTex,
                                                     profilingSampler);
                }

                // ---- the figure pixel look (route 1; GameConfig.FigurePixelTarget, ship ON) ----------
                // OFF, or a frame it cannot plan, records nothing and leaves everything below as it
                // was. ON, the figures draw into their own art-pixel target here (after the water,
                // whose depth hides them) and the facet list below leaves them out.
                IsoFacetFigureTarget.Neighbours figures = default;
                bool figuresLow = drawHulls && _figureTarget.Record(renderGraph, cameraData, renderingData,
                    depthBuf, DrawWater, w, h, ResolveMaterial, profilingSampler, out figures);

                if (drawHulls)
                using (var builder = renderGraph.AddRasterRenderPass<FacetPassData>(
                           "HH Hull Facets", out FacetPassData passData, profilingSampler))
                {
                    var sorting = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.None };
                    var drawing = new DrawingSettings(s_FacetTag, sorting) { perObjectData = PerObjectData.None };
                    var filtering = figuresLow
                        ? new FilteringSettings(IsoFacetFigureTarget.SceneQueue)
                        : new FilteringSettings(RenderQueueRange.all);
                    passData.Renderers = renderGraph.CreateRendererList(
                        new RendererListParams(renderingData.cullResults, drawing, filtering));
                    // Deck occupants: drawn AFTER the hulls against the SAME private z-buffer, so
                    // they are per-pixel occluded by nearer hull geometry (and occlude farther
                    // geometry). See the feature doc — this is the owner's deck-walking contract.
                    var deckDrawing = new DrawingSettings(s_DeckTag, sorting) { perObjectData = PerObjectData.None };
                    passData.DeckRenderers = renderGraph.CreateRendererList(
                        new RendererListParams(renderingData.cullResults, deckDrawing, filtering));

                    builder.UseRendererList(passData.Renderers);
                    builder.UseRendererList(passData.DeckRenderers);
                    builder.SetRenderAttachment(facet, 0);
                    builder.SetRenderAttachment(dark, 1);
                    builder.SetRenderAttachment(key, 2);
                    builder.SetRenderAttachment(depthVal, 3);
                    if (HullCausticLighting.Enabled && DrawWater)
                        builder.SetGlobalTextureAfterPass(dark, IsoFacetShaderIds.HullCausticTex);
                    builder.SetRenderAttachmentDepth(depthBuf);
                    builder.SetRenderFunc((FacetPassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawRendererList(data.Renderers);
                        ctx.cmd.DrawRendererList(data.DeckRenderers);
                    });
                }

                if (!drawHulls) return;   // water-only frames need no keyline resolve

                // ---- persistent resolve target, imported ---------------------------------
                RTHandle target = GetResolveTarget(cameraData.camera.GetEntityId(), w, h);
                var importParams = new ImportResourceParams
                {
                    clearOnFirstUse = true,
                    clearColor = Color.clear,
                    discardOnLastUse = false,
                };
                TextureHandle resolved = renderGraph.ImportTexture(target, importParams);

                using (var builder = renderGraph.AddRasterRenderPass<ResolvePassData>(
                           "HH Hull Keyline Resolve", out ResolvePassData passData, profilingSampler))
                {
                    passData.Material = ResolveMaterial;
                    passData.Facet = facet;
                    passData.Dark = dark;
                    passData.MarksLive = HullCausticLighting.Enabled && DrawWater;
                    passData.Key = key;
                    passData.Depth = depthVal;
                    passData.TexSize = new Vector4(w, h, 0, 0);
                    passData.KeylineFlood = KeylineFlood;
                    passData.FigureInk = IsoFacetFigureInk.Value;
                    // The figure pixel look: her art pixels as depth-edge neighbours, so the deck keeps
                    // its contour against her. Empty — a no-op throughout — unless the target recorded.
                    passData.Figures = figures;

                    builder.UseTexture(facet, AccessFlags.Read);
                    builder.UseTexture(dark, AccessFlags.Read);
                    builder.UseTexture(key, AccessFlags.Read);
                    builder.UseTexture(depthVal, AccessFlags.Read);
                    figures.Use(builder);
                    builder.SetRenderAttachment(resolved, 0);
                    // The consumers are ordinary scene renderers (the overlay quads) whose reads
                    // the graph cannot see — never cull this pass, and publish the result.
                    builder.AllowPassCulling(false);
                    if (clearReflection.IsValid()) builder.SetGlobalTextureAfterPass(clearReflection, ReflectionShaderIds.ReflectTex);
                    builder.SetGlobalTextureAfterPass(resolved, IsoFacetShaderIds.HullScreenTex);
                    // The lamp pools light her faces from this camera's hull depth and ids, which are
                    // only both this frame's once this pass has run: publish the depth and raise the
                    // flag here (AddRenderPasses lowered it for this camera).
                    builder.SetGlobalTextureAfterPass(depthVal, IsoFacetShaderIds.HullDepthTex);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc((ResolvePassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.SetGlobalFloat(IsoFacetShaderIds.HullDepthLive, 1f);
                        ctx.cmd.SetGlobalFloat(IsoFacetShaderIds.HullMarksLive, data.MarksLive ? 1f : 0f);
                        data.Material.SetTexture(IsoFacetShaderIds.FacetTex, (RTHandle)data.Facet);
                        data.Material.SetTexture(IsoFacetShaderIds.DarkTex, (RTHandle)data.Dark);
                        data.Material.SetTexture(IsoFacetShaderIds.KeyTex, (RTHandle)data.Key);
                        data.Material.SetTexture(IsoFacetShaderIds.DepthTex, (RTHandle)data.Depth);
                        IsoFacetKeylineGate.Apply(data.Material, data.KeylineFlood);
                        IsoFacetFigureInk.Apply(data.Material, data.FigureInk);
                        data.Figures.Open(data.Material, ctx.cmd);
                        Blitter.BlitTexture(ctx.cmd, new Vector4(1f, 1f, 0f, 0f), data.Material, 0);
                        data.Figures.Close(ctx.cmd);
                    });
                }
            }

            sealed class MeshPassData
            {
                public HullMeshReflection.Snapshot Snapshot;
            }

            void RecordMeshReflection(RenderGraph graph, HullMeshReflection.Snapshot snapshot,
                                      TextureHandle output, int outputWidth, int outputHeight)
            {
                int w = snapshot.Width, h = snapshot.Height;
                var facet = MakeColorTarget(graph, w, h, "_HHMeshReflectFacet");
                var dark = MakeColorTarget(graph, w, h, "_HHMeshReflectDark");
                var key = MakeColorTarget(graph, w, h, "_HHMeshReflectKey");
                var trueDepth = graph.CreateTexture(new TextureDesc(w, h) {
                    name = "_HHMeshReflectDepth", format = GraphicsFormat.R32_SFloat,
                    clearBuffer = true, filterMode = FilterMode.Point, msaaSamples = MSAASamples.None });
                var depth = graph.CreateTexture(new TextureDesc(w, h) {
                    name = "_HHMeshReflectZ", format = GraphicsFormat.None, depthBufferBits = DepthBits.Depth32,
                    clearBuffer = true, msaaSamples = MSAASamples.None });
                using (var builder = graph.AddRasterRenderPass<MeshPassData>("HH Hull Mesh Reflections",
                           out var data, profilingSampler))
                {
                    data.Snapshot = snapshot;
                    builder.SetRenderAttachment(facet, 0);
                    builder.SetRenderAttachment(dark, 1);
                    builder.SetRenderAttachment(key, 2);
                    builder.SetRenderAttachment(trueDepth, 3);
                    builder.SetRenderAttachmentDepth(depth, AccessFlags.Write);
                    builder.SetRenderFunc((MeshPassData d, RasterGraphContext ctx) =>
                    {
                        for (int i = 0; i < d.Snapshot.Count; i++)
                        {
                            var p = d.Snapshot.Packets[i];
                            ctx.cmd.DrawMesh(p.Mesh, p.ObjectToWorld, p.Material, p.Submesh, p.Pass, p.Properties);
                        }
                    });
                }
                if (snapshot.ResolveMaterial == null)
                    snapshot.ResolveMaterial = CoreUtils.CreateEngineMaterial(ResolveMaterial.shader);
                using (var builder = graph.AddRasterRenderPass<ResolvePassData>("HH Hull Mesh Reflection Resolve",
                           out var data, profilingSampler))
                {
                    data.Material = snapshot.ResolveMaterial;
                    data.MeshSnapshot = snapshot;
                    data.Lights = snapshot.Lights.Upload();
                    data.Facet = facet; data.Dark = dark; data.Key = key; data.Depth = trueDepth;
                    float grid = GameServices.HullReflectionStreakPixels;
                    data.TexSize = new Vector4(outputWidth, outputHeight, 0, 0);
                    data.Material.SetVector(HullMeshReflection.FadeId, new Vector4(0, 0, grid, 0));
                    if (data.Lights)
                    {
                        data.Material.SetFloat("_HHGlassTolerance", BoatLampLook.Current.PaneHiddenBehindMetres);
                        var glass = GlassLook.Current;
                        var streak = glass.NavStreak;
                        data.Material.SetVector("_HHStreakRows", new Vector4(streak.RowPixels / glass.PixelsPerMetre,
                            streak.WidthMetres, streak.Wobble, streak.Breakup));
                    }
                    data.KeylineFlood = KeylineFlood;
                    data.FigureInk = IsoFacetFigureInk.Value;
                    builder.UseTexture(facet, AccessFlags.Read);
                    builder.UseTexture(dark, AccessFlags.Read);
                    builder.UseTexture(key, AccessFlags.Read);
                    builder.UseTexture(trueDepth, AccessFlags.Read);
                    builder.SetRenderAttachment(output, 0, AccessFlags.ReadWrite);
                    builder.AllowPassCulling(false);
                    builder.SetGlobalTextureAfterPass(output, ReflectionShaderIds.ReflectTex);
                    builder.SetRenderFunc((ResolvePassData d, RasterGraphContext ctx) =>
                    {
                        d.Material.SetTexture(IsoFacetShaderIds.FacetTex, (RTHandle)d.Facet);
                        d.Material.SetTexture(IsoFacetShaderIds.DarkTex, (RTHandle)d.Dark);
                        d.Material.SetTexture(IsoFacetShaderIds.KeyTex, (RTHandle)d.Key);
                        d.Material.SetTexture(IsoFacetShaderIds.DepthTex, (RTHandle)d.Depth);
                        d.Material.SetVector(HullMeshReflection.SizeId, d.TexSize);
                        d.Material.SetFloatArray(HullMeshReflection.LitId, d.MeshSnapshot.Lit);
                        d.Material.SetVector(HullMeshReflection.EndsId, d.MeshSnapshot.Ends);
                        IsoFacetKeylineGate.Apply(d.Material, d.KeylineFlood);
                        IsoFacetFigureInk.Apply(d.Material, d.FigureInk);
                        Blitter.BlitTexture(ctx.cmd, new Vector4(1, 1, 0, 0), d.Material, 1);
                        if (d.Lights)
                            ctx.cmd.DrawMesh(d.Lights, Matrix4x4.identity, d.Material, 0, 2);
                        d.MeshSnapshot.InUse = false;
                    });
                }
            }

            private static TextureHandle MakeColorTarget(RenderGraph graph, int w, int h, string name) =>
                graph.CreateTexture(new TextureDesc(w, h)
                {
                    name = name,
                    format = GraphicsFormat.R8G8B8A8_SRGB,
                    clearBuffer = true,
                    clearColor = Color.clear,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    msaaSamples = MSAASamples.None,
                });

            private RTHandle GetResolveTarget(EntityId cameraId, int w, int h)
            {
                _resolveTargets.TryGetValue(cameraId, out RTHandle handle);
                var desc = new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0)
                {
                    sRGB = true,
                    msaaSamples = 1,
                };
                _allocateTarget(ref handle, desc, "_HHHullScreenTex");
                _resolveTargets[cameraId] = handle;
                return handle;
            }

            private RTHandle GetCausticDarkTarget(EntityId cameraId, int w, int h)
            {
                _causticDarkTargets.TryGetValue(cameraId, out RTHandle handle);
                var desc = new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0)
                { sRGB = true, msaaSamples = 1 };
                _allocateTarget(ref handle, desc, "_HHHullCausticTex");
                _causticDarkTargets[cameraId] = handle;
                return handle;
            }

            private RTHandle GetHullDepthTarget(EntityId cameraId, int w, int h)
            {
                _hullDepthTargets.TryGetValue(cameraId, out RTHandle handle);
                var desc = new RenderTextureDescriptor(w, h, RenderTextureFormat.RFloat, 0)
                { sRGB = false, msaaSamples = 1 };
                _allocateTarget(ref handle, desc, "_HHHullDepthTex");
                _hullDepthTargets[cameraId] = handle;
                return handle;
            }

            private RTHandle GetWaterTarget(EntityId cameraId, int w, int h)
            {
                _waterTargets.TryGetValue(cameraId, out RTHandle handle);
                // ARGBHalf (not ARGB32): the water fragment's pre-compensated night light content
                // exceeds 1 and must survive to the overlay's in-scene composite (see the field doc).
                var desc = new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGBHalf, 0)
                {
                    sRGB = false,
                    msaaSamples = 1,
                };
                _allocateTarget(ref handle, desc, "_HHWaterScreenTex");
                _waterTargets[cameraId] = handle;
                return handle;
            }

            private RTHandle GetReflectTarget(EntityId cameraId, int w, int h)
            {
                _reflectTargets.TryGetValue(cameraId, out RTHandle handle);
                if (_meshCameras.TryGetValue(cameraId, out var state))
                {
                    state.ReleaseRetired();
                    if (handle != null && (handle.rt.width != w || handle.rt.height != h)
                        && state.RetainPending(handle)) handle = null;
                }
                // ARGBHalf: a night-lit reflector writes PRE-COMPENSATED colour (divided by the
                // day/night tint) far above 1, exactly as the moon glitter does, and an 8-bit target
                // would clamp it — the lit wheelhouse would go out on the way to the water shader.
                // Camera render resolution + POINT filtering: the RT inherits the pixel grid, and the
                // WORLD-space snap in the water's lookup is what stops it crawling on a pan.
                var descriptor = new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGBHalf, 0)
                {
                    sRGB = false,
                    msaaSamples = 1,
                };
                _allocateTarget(ref handle, descriptor, "_HHReflectTex");
                _reflectTargets[cameraId] = handle;
                return handle;
            }

            private RTHandle GetUnderWaterTarget(EntityId cameraId, int w, int h)
            {
                _underWaterTargets.TryGetValue(cameraId, out RTHandle handle);
                // ARGB32 sRGB (see the field doc). Camera render resolution + POINT filtering: the sea
                // LOADs it at whole pixels, so nothing is ever filtered between two plants' texels.
                var desc = new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0)
                {
                    sRGB = true,
                    msaaSamples = 1,
                };
                _allocateTarget(ref handle, desc, "_HHUnderWaterTex");
                _underWaterTargets[cameraId] = handle;
                return handle;
            }

            /// <summary>W4-4c: release every camera's under-water target while nothing is under the
            /// water or the switch is off, so the idle case holds no memory either.</summary>
            internal void ReleaseUnderWater()
            {
                if (_underWaterTargets.Count == 0) return;
                foreach (var kv in _underWaterTargets)
                    kv.Value?.Release();
                _underWaterTargets.Clear();
            }

            /// <summary>
            /// The camera's foam ping-pong pair, allocated (or re-allocated when the window
            /// resolution changes) to <paramref name="resolution"/> square.
            ///
            /// <para><b>The format is CHOSEN BY POLICY and the resolution is DERIVED — neither is
            /// typed here.</b> One texel is exactly one world cell by construction
            /// (<see cref="FoamBuffer.ResolutionForExtent"/>), so the pixel grid cannot drift away from
            /// the cell law by someone typing a different number. Point-filtered and clamped: an
            /// integer texel move must stay an exact copy.</para>
            ///
            /// <para>🔴 <b>16 bits per channel, and 256 levels was NOT enough (register row 28).</b>
            /// The old comment here argued that "256 levels per channel are more than a posterized
            /// foam edge can show". That is true of what the buffer DISPLAYS and false of what it
            /// COMPUTES: the advect pass multiplies the stored value by a decay factor and writes it
            /// back, and at 60 fps the coverage channel's largest possible per-frame change — the one
            /// at full white — is 0.491 of a code, so it rounded back to white and <b>the wake never
            /// faded at all</b>. <see cref="FoamBuffer.FormatPreference"/> carries the choice and why
            /// the UNORM beats the half float. Budget at the 96 m default: 768² × 4 B × 2 =
            /// <b>4.5 MB per camera</b> (was 2.25 MB), against the seabed bake's 1.0 MB and the
            /// reflection target's ARGBHalf at camera resolution — rule 7, stated rather than
            /// assumed, and the fallback rung keeps the later mobile port affordable.</para>
            ///
            /// <para><b>Why the second channel, stated as a price.</b> R alone (coverage) cannot carry
            /// age: it saturates in ~0.4 s of deposit and is thresholded and posterized before the
            /// compose reads it, so 72–81% of a visible wake drew at age exactly 0 — the owner's
            /// "stays white, never disperses". G is a freshness CLOCK
            /// (<see cref="FoamBuffer.Freshness"/>), bounded by a max rather than an add, so it never
            /// clamps. One extra byte per world cell is what the colour walk costs.</para>
            /// </summary>
            private FoamState GetFoamState(EntityId cameraId, int resolution)
            {
                if (!_foamStates.TryGetValue(cameraId, out FoamState state))
                {
                    state = new FoamState();
                    _foamStates[cameraId] = state;
                }
                // THE POLICY — never a constant typed at the descriptor. Row 28 hid for two months
                // behind exactly such a constant, so the format the buffer ships in comes from the one
                // place that states why (FoamBuffer.FormatPreference), resolved against what THIS
                // device will actually render to.
                RenderTextureFormat format = FoamFormat();
                if (state.A != null && state.B != null && state.A.rt != null && state.B.rt != null
                    && state.A.rt.IsCreated() && state.B.rt.IsCreated() && state.Resolution == resolution
                    && state.Format == format)
                    return state;

                state.Release();
                // TWO channels: R = coverage, G = freshness (the age clock — FoamBuffer.Freshness) —
                // the stated price of a wake that can change colour, and the reason the age channel is
                // a channel rather than a second target. At 16 bits per channel that is ~2.25 MB at the
                // shipped 96 m window (768²) and ~4.5 MB per camera with the ping-pong. The extra byte
                // per channel is what buys the DECAY: see FoamBuffer.FormatPreference / DecayFloor.
                var descriptor = new RenderTextureDescriptor(resolution, resolution, format, 0)
                {
                    sRGB = false,
                    msaaSamples = 1,
                };
                RTHandle a = null, b = null;
                RenderingUtils.ReAllocateHandleIfNeeded(ref a, descriptor,
                    FilterMode.Point, TextureWrapMode.Clamp, name: "_HHFoamBufferA");
                RenderingUtils.ReAllocateHandleIfNeeded(ref b, descriptor,
                    FilterMode.Point, TextureWrapMode.Clamp, name: "_HHFoamBufferB");
                state.A = a;
                state.B = b;
                state.Resolution = resolution;
                state.Format = format;
                // A fresh target's contents are undefined, and the window it was anchored to is gone:
                // start from clean water rather than from whatever was in memory.
                // Release() reset the initialization generation; the next graph must clear both.
                state.Primed = false;
                state.DriftResidual = Vector2.zero;
                return state;
            }

            public void Dispose()
            {
                _figureTarget.Dispose();
                foreach (var state in _meshCameras.Values) state.Dispose();
                _meshCameras.Clear();
                _clearReflectHandle?.Release();
                _clearReflectHandle = null;
                HullMeshReflection.SetMode(false);
                ReflectionRegistry.BindIdle();
                foreach (var kv in _resolveTargets)
                    kv.Value?.Release();
                _resolveTargets.Clear();
                foreach (var kv in _causticDarkTargets) kv.Value?.Release();
                _causticDarkTargets.Clear();
                foreach (var kv in _hullDepthTargets) kv.Value?.Release();
                _hullDepthTargets.Clear();
                foreach (var kv in _waterTargets)
                    kv.Value?.Release();
                _waterTargets.Clear();
                foreach (var kv in _reflectTargets)
                    kv.Value?.Release();
                _reflectTargets.Clear();
                ReleaseUnderWater();
                UnderWaterRegistry.BindIdle();
                foreach (var kv in _foamStates)
                    kv.Value?.Release();
                _foamStates.Clear();
            }
        }
    }

    /// <summary>
    /// ADR 0031 (the keyline retirement): the ONE code path that turns the owner's style decision
    /// (<see cref="GameServices.HullKeylineFlood"/>, ship default OFF) into the resolve shader's
    /// <c>_HHKeylineFlood</c> uniform. The production render func calls <see cref="Apply"/> every
    /// frame; the EditMode gate suite (IsoFacetKeylineGateTests) pins THIS method against a material
    /// built from the REAL resolve shader, with sabotage arms — so the gate cannot silently fork from
    /// what ships. That is the guard-rot lesson applied up front: zero a layer's output through the
    /// mechanism the production path runs (the same shader, the same pass), never a parallel path
    /// that can drift.
    ///
    /// <para>The gate switches ONLY the resolve's rule 2 (the 1 px flood into empty pixels). Rule 1
    /// — the depth-edge darkening that keeps overlapping parts of one object readable — never reads
    /// it, and because the flood was the sole consumer of EMPTY facet pixels, the water share and
    /// every solid pixel are byte-identical whichever way the gate sits. With the gate ON the pass
    /// is verbatim the rigs' shared post-pass, which is what the GPU oracle fixtures force and pin.</para>
    /// </summary>
    public static class IsoFacetKeylineGate
    {
        /// <summary>This frame's gate value — the owner's <c>GameConfig.HullKeylineFlood</c> resolved
        /// through <see cref="GameServices"/> (falls back to the retired-outline default, OFF, when no
        /// config is wired). Read per camera per AddRenderPasses, never cached.</summary>
        public static bool Enabled => GameServices.HullKeylineFlood;

        /// <summary>Write <paramref name="floodEnabled"/> onto <paramref name="resolveMaterial"/> as
        /// <c>_HHKeylineFlood</c> (1 = flood the legacy outline, 0 = retired). The shader property
        /// defaults to 0, so a material this method never touched fails to the SHIPPED style.</summary>
        public static void Apply(Material resolveMaterial, bool floodEnabled) =>
            resolveMaterial.SetFloat(IsoFacetShaderIds.KeylineFlood, floodEnabled ? 1f : 0f);
    }
}
