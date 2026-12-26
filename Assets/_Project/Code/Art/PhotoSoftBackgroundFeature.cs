using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The camera's soft background</b>: while <see cref="PhotoFocus"/> holds an animal in focus, everything
    /// but the animals' own outlines goes soft in the main view (<see cref="PhotoSoftBackgroundDef"/> says how).
    /// The blocks lie on the world's grid of art pixels, so they do not swim when the view moves. The interface
    /// is drawn after this and stays sharp.
    ///
    /// <para>With the camera down, nothing in focus or the look off, no pass is recorded. For the hidden camera
    /// that draws the kept picture only the mask is made, into the picture's alpha; the album's picture is made
    /// soft on its own pixels (<see cref="PhotoSoftBackground"/>).</para>
    /// </summary>
    public sealed class PhotoSoftBackgroundFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader _shader;
        private Material _material;
        private SoftPass _pass;

        /// <summary>The timers of the passes, for a test that reads what they cost.</summary>
        public static readonly ProfilingSampler[] Timers =
        {
            new ProfilingSampler("HH Photo Mask"), new ProfilingSampler("HH Photo Ground"),
            new ProfilingSampler("HH Photo Blur Across"), new ProfilingSampler("HH Photo Blur Up"),
            new ProfilingSampler("HH Photo Copy"), new ProfilingSampler("HH Photo Compose"),
        };

        public override void Create()
        {
            _pass ??= new SoftPass();
            _pass.renderPassEvent2D = RenderPassEvent2D.BeforeRenderingPostProcessing;
            _pass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!PhotoFocus.IsLive || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Camera camera = renderingData.cameraData.camera;
            bool print = PhotoFocus.Print != null && camera == PhotoFocus.Print;
            if (!print && (camera != Camera.main || QualitySettings.GetQualityLevel() < PhotoFocus.Def.ViewFromQualityLevel)) return;
            if (_material == null)
            {
                if (_shader == null) return;
                _material = CoreUtils.CreateEngineMaterial(_shader);
            }
            _pass.Material = _material;
            _pass.Print = print;
            _pass.requiresIntermediateTexture = !print;
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            _material = null;
        }

        private sealed class SoftPass : ScriptableRenderPass2D
        {
            private const int SpriteMask = 0, MeshMask = 1, Ground = 2, Blur = 3, Compose = 4, MaskToAlpha = 5, Copy = 6;
            private static readonly int Sharp = Shader.PropertyToID("_HHPhotoSharp");
            private static readonly int MaskId = Shader.PropertyToID("_PhotoMask");
            private static readonly int CellsId = Shader.PropertyToID("_PhotoCells");
            private static readonly int SizeId = Shader.PropertyToID("_PhotoSize");
            private static readonly int BlurId = Shader.PropertyToID("_PhotoBlur");
            private static readonly int FrameId = Shader.PropertyToID("_PhotoFrame");
            private static readonly int CalmId = Shader.PropertyToID("_PhotoCalm");
            private static readonly int NearId = Shader.PropertyToID("_PhotoNear");
            private static readonly int ViewId = Shader.PropertyToID("_PhotoView");

            public Material Material;
            public bool Print;

            private struct Values { public Vector4 Cells, Size, Blur, Frame, Calm, Near; }

            private sealed class MaskData { public Material Material; }

            private sealed class BlitData
            {
                public Material Material;
                public TextureHandle From, Mask, View;
                public Values Values;
                public int Pass;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var cameraData = frameData.Get<UniversalCameraData>();
                var resources = frameData.Get<UniversalResourceData>();
                PhotoSoftBackgroundDef def = PhotoFocus.Def;
                int w = cameraData.cameraTargetDescriptor.width, h = cameraData.cameraTargetDescriptor.height;
                if (def == null || w <= 0 || h <= 0) return;

                TextureHandle mask = Target(graph, "_PhotoMask", w, h, GraphicsFormat.R8_UNorm);
                using (var builder = graph.AddRasterRenderPass<MaskData>("HH Photo Mask", out MaskData data, Timers[0]))
                {
                    data.Material = Material;
                    builder.SetRenderAttachment(mask, 0);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc(static (MaskData d, RasterGraphContext ctx) => DrawMask(d, ctx));
                }

                TextureHandle colour = resources.activeColorTexture;
                if (Print)
                {
                    Blit(graph, "HH Photo Mask To Alpha", Timers[5], mask, default, default, colour, MaskToAlpha, default);
                    return;
                }

                // The view in world metres, as this camera draws it (the snapped view, not the transform).
                Matrix4x4 project = cameraData.GetProjectionMatrix(), view = cameraData.GetViewMatrix();
                float viewW = 2f / Mathf.Abs(project.m00), viewH = 2f / Mathf.Abs(project.m11);
                float left = -view.m03 - viewW * 0.5f, low = -view.m13 - viewH * 0.5f;

                // The world's grid of art pixels, so the soft ground does not swim when the view moves.
                const float Art = FigurePixelGrid.ArtPixelsPerMetre;
                float x = left * Art, y = low * Art;
                var values = new Values { Cells = new Vector4(viewW * Art, viewH * Art, x - Mathf.Floor(x), y - Mathf.Floor(y)) };
                int across = Mathf.CeilToInt(values.Cells.x) + 1, up = Mathf.CeilToInt(values.Cells.y) + 1;
                values.Size = new Vector4(across, up, 0f, 0f);
                Rect f = PhotoFocus.Frame;
                values.Frame = def.WholeView
                    ? new Vector4(0f, 0f, 1f, 1f)
                    : new Vector4((f.xMin - left) / viewW, (f.yMin - low) / viewH, (f.xMax - left) / viewW, (f.yMax - low) / viewH);
                Vector3 calm = PhotoFocus.Calm;
                values.Calm = new Vector4(calm.x, calm.y, calm.z, PhotoFocus.Amount);
                values.Near = new Vector4(PhotoSoftBackgroundDef.AtTheAnimal, PhotoSoftBackgroundDef.NearTheAnimal, def.SoftAtTheAnimal, def.LightSteps);
                float spread = def.Spread(Art), narrow = 1f / (2f * spread * spread);
                int reach = PhotoSoftBackgroundDef.Reach(spread);

                TextureHandle ground = Target(graph, "_PhotoGround", across, up, GraphicsFormat.R16G16B16A16_SFloat);
                Blit(graph, "HH Photo Ground", Timers[1], colour, mask, default, ground, Ground, values);
                TextureHandle sideways = Target(graph, "_PhotoAcross", across, up, GraphicsFormat.R16G16B16A16_SFloat);
                values.Blur = new Vector4(1f, 0f, reach, narrow);
                Blit(graph, "HH Photo Blur Across", Timers[2], ground, default, default, sideways, Blur, values);
                TextureHandle soft = Target(graph, "_PhotoUp", across, up, GraphicsFormat.R16G16B16A16_SFloat);
                values.Blur = new Vector4(0f, 1f, reach, narrow);
                Blit(graph, "HH Photo Blur Up", Timers[3], sideways, default, default, soft, Blur, values);
                TextureHandle sharp = Target(graph, "_PhotoView", w, h, graph.GetTextureDesc(colour).format);
                Blit(graph, "HH Photo Copy", Timers[4], colour, default, default, sharp, Copy, values);
                Blit(graph, "HH Photo Compose", Timers[5], soft, mask, sharp, colour, Compose, values);
            }
            private static TextureHandle Target(RenderGraph graph, string name, int w, int h, GraphicsFormat format)
                => graph.CreateTexture(new TextureDesc(w, h)
                {
                    name = name, format = format, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                    clearBuffer = true, clearColor = Color.clear, msaaSamples = MSAASamples.None,
                });

            private static void DrawMask(MaskData d, RasterGraphContext ctx)
            {
                for (int i = 0; i < PhotoFocus.PictureCount; i++)
                {
                    Renderer picture = PhotoFocus.Pictures[i];
                    if (picture == null || !picture.enabled || !picture.gameObject.activeInHierarchy) continue;
                    ctx.cmd.SetGlobalFloat(Sharp, PhotoFocus.Sharpness[i]);
                    ctx.cmd.DrawRenderer(picture, d.Material, 0, picture is SpriteRenderer ? SpriteMask : MeshMask);
                }
            }

            private void Blit(RenderGraph graph, string name, ProfilingSampler timer, TextureHandle from, TextureHandle mask,
                              TextureHandle view, TextureHandle to, int pass, Values values)
            {
                using var builder = graph.AddRasterRenderPass<BlitData>(name, out BlitData data, timer);
                data.Material = Material;
                data.From = from; data.Mask = mask; data.View = view; data.Pass = pass;
                data.Values = values;
                builder.UseTexture(from, AccessFlags.Read);
                if (mask.IsValid()) builder.UseTexture(mask, AccessFlags.Read);
                if (view.IsValid()) builder.UseTexture(view, AccessFlags.Read);
                builder.SetRenderAttachment(to, 0, AccessFlags.ReadWrite);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (BlitData d, RasterGraphContext ctx) =>
                {
                    Properties.Clear();
                    if (d.Mask.IsValid()) Properties.SetTexture(MaskId, d.Mask);
                    if (d.View.IsValid()) Properties.SetTexture(ViewId, d.View);
                    Properties.SetVector(CellsId, d.Values.Cells);
                    Properties.SetVector(SizeId, d.Values.Size);
                    Properties.SetVector(BlurId, d.Values.Blur);
                    Properties.SetVector(FrameId, d.Values.Frame);
                    Properties.SetVector(CalmId, d.Values.Calm);
                    Properties.SetVector(NearId, d.Values.Near);
                    Properties.SetTexture(BlitTextureId, d.From);
                    Properties.SetVector(BlitScaleId, new Vector4(1f, 1f, 0f, 0f));
                    CoreUtils.DrawFullScreen(ctx.cmd, d.Material, Properties, d.Pass);
                });
            }

            private static readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();
            private static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
            private static readonly int BlitScaleId = Shader.PropertyToID("_BlitScaleBias");
        }
    }
}