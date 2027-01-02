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
        static readonly int CreekKeep = Shader.PropertyToID("_CreekShadowKeep");
        static readonly int BankLevel = Shader.PropertyToID("_CreekBankLevel");
        static readonly int RainKeep = Shader.PropertyToID("_PondRainShadowKeep");
        static readonly int RainReach = Shader.PropertyToID("_PondRainShadowReach");
        static readonly int Canopy = Shader.PropertyToID("_HHPondCanopy");
        static readonly List<SpriteRenderer> WetCasters = new List<SpriteRenderer>();
        static RenderTexture _canopy;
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
            WetCasters.Clear();
            if (_canopy == null) return;
            Shader.SetGlobalTexture(Canopy, Texture2D.whiteTexture);
            _canopy.Release();
            Object.Destroy(_canopy);
            _canopy = null;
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

        // Replay only in rain, on CausticShadowMask's grid. Shorten each projection
        // about its snapped pivot without moving a renderer or changing its block.
        static bool DrawCanopy(Camera camera, Vector3 centre, float reach)
        {
            const int ppu = HiddenHarbours.Core.FigurePixelGrid.ArtPixelsPerMetre;
            const int guard = HiddenHarbours.Core.FigurePixelGrid.GuardTexels;
            const int width = 1920 + 2 * guard, height = 1080 + 2 * guard;
            if (_canopy == null)
                _canopy = new RenderTexture(width, height, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear)
                {
                    name = "Pond rain canopy", filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
                };
            if (!_canopy.IsCreated() && !_canopy.Create()) return false;
            _push.SetRenderTarget(_canopy);
            _push.ClearRenderTarget(false, true, Color.white);
            var origin = new Vector3((Mathf.RoundToInt(centre.x * ppu) - width / 2) / (float)ppu,
                (Mathf.RoundToInt(centre.y * ppu) - height / 2) / (float)ppu, centre.z);
            var view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.Translate(-origin);
            var projection = Matrix4x4.Ortho(0f, width / (float)ppu, 0f, height / (float)ppu,
                camera.nearClipPlane, camera.farClipPlane);
            foreach (SpriteRenderer r in WetCasters)
            {
                _push.SetViewProjectionMatrices(view * ShadowOnWater.CanopyProjection(r.transform.position, reach), projection);
                _push.DrawRenderer(r, r.sharedMaterial, 0, 0);
            }
            _push.SetViewProjectionMatrices(camera.worldToCameraMatrix, camera.projectionMatrix);
            _push.SetGlobalTexture(Canopy, _canopy);
            return true;
        }

        // Avoid a second draw of the visible casters where the still map is empty.
        // Read the maximum code over the whole filter footprint, including one guard
        // cell for grid snapping. Unknown texture formats fall back to the GPU test.
        static bool MaySeeStillWater(Vector3 centre, float halfX, float halfY, out float highest)
        {
            highest = float.PositiveInfinity;
            var map = StillWaterGlobals.CpuMap;
            var codes = new FoamTransportMap(map.Texture, map.Min, map.Size, 0f, 1f);
            if (!codes.TryReader(out var reader)) return true;
            float guard = 1f / HiddenHarbours.Core.FigurePixelGrid.ArtPixelsPerMetre;
            var xs = reader.Axis(centre.x - halfX - guard, 2f * (halfX + guard), true, false);
            var ys = reader.Axis(centre.y - halfY - guard, 2f * (halfY + guard), false, false);
            float code = reader.BoundOverSupport(xs, ys, false);
            highest = Mathf.Lerp(map.Low, map.High, code);
            return code > 0f;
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
            float strength = Shader.GetGlobalFloat(Strength), elevation = Shader.GetGlobalFloat(Elevation);
            if (strength <= 0f || elevation <= 0f) return;
            float rain = Read(mat, Rain);
            float reduction = ShadowOnWater.PondReduction(Read(mat, Relief), Read(mat, Weather), elevation, strength, rain);
            // The creek uses the same two masks even with both pond controls off.
            float springHigh = Read(mat, CreekKeep) > 0f ? Read(mat, BankLevel) : 0f;
            if (reduction <= 0f && springHigh <= 0f) return;
            float reach = rain > 0f && reduction > 0f && Read(mat, RainKeep) > 0f ? Read(mat, RainReach) : 0f;
            Vector3 centre = camera.transform.position;
            float halfY = camera.orthographicSize, halfX = halfY * camera.aspect;
            if (!MaySeeStillWater(centre, halfX, halfY, out float highest)) return;
            // Skip the extra tree pass when the whole footprint lies below spring high.
            bool needTrees = reach > 0f && (springHigh <= 0f || highest >= springHigh);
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
                // The installer assigns the trunk rule after OnEnable. Read it live so
                // a figure, post or house never gets a second, shortened silhouette.
                if (needTrees && r.transform.parent != null &&
                    r.transform.parent.TryGetComponent<SpriteShadow>(out var owner) && owner.CastsTrunkFoot)
                    WetCasters.Add(r);
            }
            if (!any) return;
            if (reach > 0f)
            {
                // An empty or unavailable canopy must leave the original pond pass intact.
                if (WetCasters.Count == 0 || !DrawCanopy(camera, centre, reach))
                    _push.SetGlobalTexture(Canopy, Texture2D.whiteTexture);
                WetCasters.Clear();
            }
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
