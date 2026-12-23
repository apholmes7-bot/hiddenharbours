using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The arithmetic of the village receding</b> (<see cref="VillageRecede"/>), pure so the tests pin it with no
    /// camera: the ease of the recede's weight, the two amounts the pass is handed, and the colour it makes of a
    /// pixel outside the room (the twin of <c>HiddenHarboursVillageRecede.shader</c>).
    /// </summary>
    public static class VillageRecedeMath
    {
        /// <summary>One step of the recede's weight toward 1 (a room is shown) or 0 (none is): a whole ease takes
        /// <paramref name="easeSeconds"/>, 0 or less is a cut. Linear, so it arrives and leaves at one pace.</summary>
        public static float Ease(float weight, bool roomShown, float dt, float easeSeconds)
        {
            float target = roomShown ? 1f : 0f;
            if (!(easeSeconds > 0f)) return target;
            return Mathf.MoveTowards(Mathf.Clamp01(weight), target, Mathf.Max(0f, dt) / easeSeconds);
        }

        /// <summary>The pass's two amounts at a weight and a strength: x the brightness the village keeps (1 = all of
        /// it), y the share of the way to its own grey (0 = none). Strength 0 or weight 0 is (1, 0): today's frame.</summary>
        public static Vector2 Amounts(float weight, float strength, float dimAtFull, float greyAtFull)
        {
            float k = Mathf.Clamp01(weight) * Mathf.Clamp01(strength);
            return new Vector2(1f - k * Mathf.Clamp01(dimAtFull), k * Mathf.Clamp01(greyAtFull));
        }

        /// <summary>Does the pass change any pixel at these amounts? (1, 0) changes none, so it is not recorded.</summary>
        public static bool Changes(Vector2 amounts) => amounts.x < 1f || amounts.y > 0f;

        /// <summary>The colour of a pixel outside the room: pulled toward its own Rec. 709 luminance by y, then
        /// multiplied by x. Alpha kept. The twin of the shader's fragment.</summary>
        public static Color Recede(Color c, Vector2 amounts)
        {
            float l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            float y = Mathf.Clamp01(amounts.y), x = Mathf.Max(0f, amounts.x);
            return new Color(Mathf.Lerp(c.r, l, y) * x, Mathf.Lerp(c.g, l, y) * x, Mathf.Lerp(c.b, l, y) * x, c.a);
        }
    }

    /// <summary>
    /// <b>The village recedes while a room is shown.</b> When the cutaway opens a roofed room (any building that
    /// announces itself in Core's <see cref="ShownRoofedRooms"/>, the tavern or any other), everything on screen
    /// outside that room's sheet is dimmed and pulled a little toward grey, so the room reads as the place the
    /// player is and the village as what is outside it. It eases in over a short time when the room opens and out
    /// when it closes.
    ///
    /// <para><b>How.</b> One full-screen pass after the 2D world (and after the calm mirror), recorded per camera by
    /// <see cref="IsoFacetHullFeature"/>: the frame is copied and drawn back with a flat per-pixel multiply and grey
    /// pull, except where a pixel lies on a shown room's sheet (its own drawn alpha, the same cut the room light
    /// takes, <see cref="LampShadowProfile.RoomLightMaskCutoff"/>), which is drawn back exactly as it was. So the
    /// floor, the far walls and whatever stands on them are untouched; the HUD is drawn after the camera and never
    /// reaches the pass. No dither, no blur, no new art.</para>
    ///
    /// <para><b>Dials</b> (<see cref="LampShadowProfile"/>): <see cref="LampShadowProfile.RoomRecedeStrength"/> (0 =
    /// today's frame: the pass is never recorded and costs nothing), the brightness and the grey it reaches at
    /// strength 1, and the ease. Visual only: it reads the view's shown rooms (a fact about the view, never about a
    /// player), drives no sim and saves nothing (rule 5).</para>
    ///
    /// <para><b>Limits, stated.</b> Two rooms at once at most (one per building the screen opens; a third is left
    /// unmasked and receded with the village). A shown room with no sheet (a mesh dwelling, none today) cannot be
    /// masked, so while one is shown the village does not recede at all rather than dim the room too.</para>
    /// </summary>
    public static class VillageRecede
    {
        internal const string ShaderName = "Hidden/HiddenHarbours/VillageRecede";

        /// <summary>The most rooms one frame masks (the shader's two sheet slots).</summary>
        public const int MaxRooms = 2;

        static readonly int RectId = Shader.PropertyToID("_HHRecedeRect");
        static readonly int ParamsId = Shader.PropertyToID("_HHRecedeParams");
        static readonly int[] RoomRectId = { Shader.PropertyToID("_HHRecedeRoomRect0"), Shader.PropertyToID("_HHRecedeRoomRect1") };
        static readonly int[] RoomUvId = { Shader.PropertyToID("_HHRecedeRoomUv0"), Shader.PropertyToID("_HHRecedeRoomUv1") };
        static readonly int[] SheetId = { Shader.PropertyToID("_HHRecedeSheet0"), Shader.PropertyToID("_HHRecedeSheet1") };

        static readonly Vector4[] s_RoomRect = new Vector4[MaxRooms];
        static readonly Vector4[] s_RoomUv = new Vector4[MaxRooms];
        static readonly Texture[] s_Sheet = new Texture[MaxRooms];
        static int s_Rooms;
        static float s_Weight;
        static int s_Frame = -1;
        static Material s_Material;
        static Pass s_Pass;

        /// <summary>The recede's weight now, 0..1 (eased).</summary>
        public static float Weight => s_Weight;

        /// <summary>How many shown rooms the last frame masked.</summary>
        public static int MaskedRooms => s_Rooms;

        /// <summary>
        /// The shown rooms' sheets into the mask slots; true when the village should recede: at least one room is
        /// shown and every shown room has a sheet to mask it by. Public so a fixture can read what the pass would.
        /// </summary>
        public static bool GatherRooms()
        {
            s_Rooms = 0;
            int shown = ShownRoofedRooms.Count;
            bool unmaskable = false;
            for (int i = 0; i < shown; i++)
            {
                SpriteRenderer sheet = ShownRoofedRooms.Get(i)?.ShownRoomSheet;
                if (sheet == null || !sheet.enabled || !sheet.gameObject.activeInHierarchy || sheet.sprite == null)
                {
                    unmaskable = true;
                    continue;
                }
                if (s_Rooms >= MaxRooms) continue;
                RoomSheetMap.Local(sheet.sprite, out Vector2 lo, out Vector2 hi, out Texture2D tex, out Vector4 uv);
                Bounds b = RoomSheetMap.World(sheet, lo, hi, uv, out Vector4 uvNow);
                s_RoomRect[s_Rooms] = new Vector4(b.min.x, b.min.y, b.max.x, b.max.y);
                s_RoomUv[s_Rooms] = tex != null ? uvNow : Vector4.zero;
                s_Sheet[s_Rooms] = tex != null ? (Texture)tex : Texture2D.whiteTexture;
                s_Rooms++;
            }
            for (int i = s_Rooms; i < MaxRooms; i++)
            {
                s_RoomRect[i] = Vector4.zero;
                s_RoomUv[i] = Vector4.zero;
                s_Sheet[i] = Texture2D.whiteTexture;
            }
            return s_Rooms > 0 && !unmaskable;
        }

        /// <summary>Per camera, from the feature: ease the weight once a frame, and record the pass when it changes
        /// any pixel.</summary>
        internal static void AddTo(ScriptableRenderer renderer, Camera camera)
        {
            if (camera == null || camera.cameraType != CameraType.Game || !camera.orthographic
                || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            LampShadowProfile p = RoomAmbient.Profile();
            if (Time.frameCount != s_Frame)
            {
                s_Frame = Time.frameCount;
                bool recede = GatherRooms() && p.RoomRecedeStrength > 0f;
                s_Weight = VillageRecedeMath.Ease(s_Weight, recede, Time.unscaledDeltaTime, p.RoomRecedeEaseSeconds);
            }
            Vector2 amounts = VillageRecedeMath.Amounts(s_Weight, p.RoomRecedeStrength, p.RoomRecedeDimAtFull, p.RoomRecedeGreyAtFull);
            if (!VillageRecedeMath.Changes(amounts)) return;
            if (s_Material == null)
            {
                Shader shader = Shader.Find(ShaderName);
                if (shader == null || !shader.isSupported) return;
                s_Material = CoreUtils.CreateEngineMaterial(shader);
            }
            float h = camera.orthographicSize * 2f, w = h * camera.aspect;
            Vector3 c = camera.transform.position;
            s_Material.SetVector(RectId, new Vector4(c.x - w * 0.5f, c.y - h * 0.5f, w, h));
            s_Material.SetVector(ParamsId, new Vector4(amounts.x, amounts.y, p.RoomLightMaskCutoff, 0f));
            for (int i = 0; i < MaxRooms; i++)
            {
                s_Material.SetVector(RoomRectId[i], s_RoomRect[i]);
                s_Material.SetVector(RoomUvId[i], s_RoomUv[i]);
                s_Material.SetTexture(SheetId[i], s_Sheet[i] != null ? s_Sheet[i] : Texture2D.whiteTexture);
            }
            // The pass copies the camera colour, so it needs a texture it can describe (as the calm mirror's does).
            s_Pass ??= new Pass { renderPassEvent = RenderPassEvent.AfterRenderingTransparents, requiresIntermediateTexture = true };
            s_Pass.Material = s_Material;
            renderer.EnqueuePass(s_Pass);
        }

        /// <summary>The feature is going away.</summary>
        internal static void Release()
        {
            CoreUtils.Destroy(s_Material);
            s_Material = null;
            s_Weight = 0f;
            s_Frame = -1;
            s_Rooms = 0;
        }

        sealed class PassData
        {
            public TextureHandle Source;
            public Material Material;
        }

        sealed class Pass : ScriptableRenderPass
        {
            public Material Material;
            static readonly Vector4 NoScaleBias = new Vector4(1f, 1f, 0f, 0f);

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                TextureHandle target = resources.activeColorTexture;
                if (!target.IsValid() || Material == null || resources.isActiveTargetBackBuffer) return;
                TextureDesc desc = graph.GetTextureDesc(target);
                if (desc.width <= 0 || desc.height <= 0) return;
                desc.name = "_HHVillageRecedeCopy";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                TextureHandle copy = graph.CreateTexture(desc);
                graph.AddBlitPass(target, copy, Vector2.one, Vector2.zero, passName: "HH Village Recede Copy");

                using var builder = graph.AddRasterRenderPass<PassData>("HH Village Recede", out var data);
                data.Source = copy;
                data.Material = Material;
                builder.UseTexture(copy, AccessFlags.Read);
                builder.SetRenderAttachment(target, 0, AccessFlags.Write);
                builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd, d.Source, NoScaleBias, d.Material, 0));
            }
        }
    }
}
