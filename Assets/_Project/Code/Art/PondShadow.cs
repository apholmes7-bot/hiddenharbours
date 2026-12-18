using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    // The visible shade multiplies the assembled frame. Read the water renderer once per
    // world camera, after the full-strength caustic silhouettes have been queued.
    internal static class PondShadow
    {
        static readonly int Relief = Shader.PropertyToID("_PondShadowRelief");
        static readonly int Weather = Shader.PropertyToID("_PondShadowWeather");
        static readonly int Rain = Shader.PropertyToID("_RainIntensity");
        static readonly int Elevation = Shader.PropertyToID("_SunElevation");
        static readonly int Strength = Shader.PropertyToID("_ShadowStrength");
        static readonly int Reduction = Shader.PropertyToID("_HHPondShadow");
        static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        static CommandBuffer _push;
        static readonly int Screen = Shader.PropertyToID("_HHPondScreen");
        static readonly List<SpriteRenderer> Casters = new List<SpriteRenderer>();
        static RenderTexture _screen;

        internal static void Register(SpriteRenderer caster)
        {
            if (!Application.isPlaying || caster == null) return;
            Casters.Add(caster);
            if (Casters.Count != 1) return;
            _push = new CommandBuffer { name = "Pond cast shade" };
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        internal static void Unregister(SpriteRenderer caster)
        {
            if (!Casters.Remove(caster) || Casters.Count != 0) return;
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            Shader.SetGlobalVector(Reduction, Vector4.zero);
            _push.Release();
            _push = null;
            ReleaseScreen();
        }

        static void ReleaseScreen()
        {
            if (_screen == null) return;
            Shader.SetGlobalTexture(Screen, Texture2D.whiteTexture);
            _screen.Release();
            Object.Destroy(_screen);
            _screen = null;
        }

        // Only for undoing the later screen multiply on water. Its subpixel raster coverage
        // differs from the 32 px/m caustic map, which still defines the final hard edge.
        static bool BeginScreen(Camera camera)
        {
            int width = camera.scaledPixelWidth, height = camera.scaledPixelHeight;
            if (width <= 0 || height <= 0) return false;
            if (_screen == null || _screen.width != width || _screen.height != height)
            {
                if (!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8)) return false;
                ReleaseScreen();
                _screen = new RenderTexture(width, height, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear)
                {
                    name = "Pond cast coverage", filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
                };
            }
            if (!_screen.IsCreated() && !_screen.Create()) return false;
            _push.Clear();
            _push.SetRenderTarget(_screen);
            _push.ClearRenderTarget(false, true, Color.white);
            _push.SetViewProjectionMatrices(camera.worldToCameraMatrix, camera.projectionMatrix);
            return true;
        }

        // Avoid a second draw of the visible casters where the still map is empty.
        // Read the maximum code over the whole filter footprint, including one guard
        // cell for grid snapping. Unknown texture formats fall back to the GPU test.
        static bool MaySeeStillWater(Vector3 centre, float halfX, float halfY)
        {
            var map = StillWaterGlobals.CpuMap;
            var codes = new FoamTransportMap(map.Texture, map.Min, map.Size, 0f, 1f);
            if (!codes.TryReader(out var reader)) return true;
            float guard = 1f / HiddenHarbours.Core.FigurePixelGrid.ArtPixelsPerMetre;
            var xs = reader.Axis(centre.x - halfX - guard, 2f * (halfX + guard), true, false);
            var ys = reader.Axis(centre.y - halfY - guard, 2f * (halfY + guard), false, false);
            return reader.BoundOverSupport(xs, ys, false) > 0f;
        }

        static float Read(Material mat, int id) => Block.HasFloat(id) ? Block.GetFloat(id)
            : mat.HasProperty(id) ? mat.GetFloat(id) : 0f;

        static void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (!StillWaterGlobals.IsBound || !CloudShadowSystem.IsWorldCamera(camera)) return;
            var surface = StillWaterGlobals.LatestSurface;
            if (surface == null || !surface.TryGetComponent<Renderer>(out var water)) return;
            Material mat = water.sharedMaterial;
            if (mat == null) return;
            water.GetPropertyBlock(Block);
            var look = SpriteShadow.SharedProfile;
            if (!look.ScreenSpaceShade) return;
            float strength = Shader.GetGlobalFloat(Strength);
            float reduction = ShadowOnWater.PondReduction(Read(mat, Relief), Read(mat, Weather),
                Shader.GetGlobalFloat(Elevation), strength, Read(mat, Rain));
            if (reduction <= 0f) return;
            Vector3 centre = camera.transform.position;
            float halfY = camera.orthographicSize, halfX = halfY * camera.aspect;
            if (!MaySeeStillWater(centre, halfX, halfY)) return;
            int layers = camera.cullingMask;
            bool any = false;
            for (int i = 0; i < Casters.Count; ++i)
            {
                SpriteRenderer r = Casters[i];
                if (r == null || !r.enabled || r.forceRenderingOff) continue;
                Bounds b = r.bounds;
                if (Mathf.Abs(b.center.x - centre.x) > halfX + b.extents.x ||
                    Mathf.Abs(b.center.y - centre.y) > halfY + b.extents.y ||
                    (layers & (1 << r.gameObject.layer)) == 0 || r.sprite == null) continue;
                Material material = r.sharedMaterial;
                if (material == null) continue;
                if (!any && !BeginScreen(camera)) return;
                any = true;
                _push.DrawRenderer(r, material, 0, 0);
            }
            if (!any) return;
            _push.SetGlobalTexture(Screen, _screen);
            // The visible stencil accepts just one caster, even under several crowns.
            Color tint = look.ShadowColor.linear;
            float alpha = DayNightMath.ShadowAlpha(look.MaxAlpha, strength);
            _push.SetGlobalVector(Reduction, new Vector4((1f - tint.r) * alpha, (1f - tint.g) * alpha,
                (1f - tint.b) * alpha, reduction));
            context.ExecuteCommandBuffer(_push);
        }

        static void End(ScriptableRenderContext context, Camera camera) => Shader.SetGlobalVector(Reduction, Vector4.zero);
    }
}
