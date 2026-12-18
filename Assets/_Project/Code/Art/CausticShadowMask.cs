using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    // Replay the projected sun silhouettes on white. Both shadow blends darken red wherever
    // the shader survives its alpha, self and water tests. Overlap order is immaterial here.
    // Ground-contact pools and lamps do not block the sun. Never modify a visible renderer.
    internal static class CausticShadowMask
    {
        const int Ppu = FigurePixelGrid.ArtPixelsPerMetre;
        // One fixed R8 allocation covering the design frame even at 1x, plus snap guards.
        const int Width = 1920 + 2 * FigurePixelGrid.GuardTexels;
        const int Height = 1080 + 2 * FigurePixelGrid.GuardTexels;
        static readonly int TextureId = Shader.PropertyToID("_HHCausticShadow");
        static readonly int RectId = Shader.PropertyToID("_HHCausticShadowRect");
        static readonly List<SpriteRenderer> Shadows = new List<SpriteRenderer>();
        static RenderTexture _mask;
        static CommandBuffer _draw;

        internal static void Register(SpriteRenderer shadow)
        {
            if (shadow == null || !Application.isPlaying) return;
            Shadows.Add(shadow);
            if (Shadows.Count == 1) RenderPipelineManager.beginCameraRendering += Render;
        }

        internal static void Unregister(SpriteRenderer shadow)
        {
            if (!Shadows.Remove(shadow) || Shadows.Count != 0) return;
            RenderPipelineManager.beginCameraRendering -= Render;
            Shader.SetGlobalVector(RectId, Vector4.zero);
            Shader.SetGlobalTexture(TextureId, Texture2D.whiteTexture);
            _draw?.Release();
            _draw = null;
            if (_mask == null) return;
            _mask.Release();
            Object.Destroy(_mask);
            _mask = null;
        }

        static void Render(ScriptableRenderContext context, Camera camera)
        {
            Shader.SetGlobalVector(RectId, Vector4.zero);
            // WaterSurface owns the still-map holds, including regions without a pond.
            if (StillWaterGlobals.HolderCount == 0 || !CloudShadowSystem.IsWorldCamera(camera)) return;
            Vector3 centre = camera.transform.position;
            float halfY = camera.orthographicSize, halfX = halfY * camera.aspect;
            int left = Mathf.RoundToInt(centre.x * Ppu) - Width / 2;
            int bottom = Mathf.RoundToInt(centre.y * Ppu) - Height / 2;
            int layers = camera.cullingMask;
            bool any = false;
            for (int i = 0; i < Shadows.Count; i++)
            {
                SpriteRenderer r = Shadows[i];
                if (r == null || !r.enabled || r.forceRenderingOff) continue;
                // Use the same unshifted renderer bounds Unity culls before vertex shear.
                Bounds b = r.bounds;
                if (Mathf.Abs(b.center.x - centre.x) > halfX + b.extents.x ||
                    Mathf.Abs(b.center.y - centre.y) > halfY + b.extents.y ||
                    (layers & (1 << r.gameObject.layer)) == 0 || r.sprite == null) continue;
                Material material = r.sharedMaterial;
                if (material == null) continue;
                if (!any)
                {
                    if (!Begin(camera, left, bottom)) return;
                    any = true;
                }
                _draw.DrawRenderer(r, material, 0, 0);
            }
            if (!any) return;
            _draw.SetViewProjectionMatrices(camera.worldToCameraMatrix, camera.projectionMatrix);
            _draw.SetGlobalTexture(TextureId, _mask);
            _draw.SetGlobalVector(RectId, new Vector4(left, bottom, Width, Height));
            context.ExecuteCommandBuffer(_draw);
        }

        static bool Begin(Camera camera, int left, int bottom)
        {
            if (_mask == null)
            {
                if (!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8)) return false;
                _mask = new RenderTexture(Width, Height, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear)
                {
                    name = "Caustic sun visibility", filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
                };
                _draw = new CommandBuffer { name = "Caustic sun silhouettes" };
            }
            if (!_mask.IsCreated() && !_mask.Create()) return false;
            _draw.Clear();
            _draw.SetRenderTarget(_mask);
            _draw.ClearRenderTarget(false, true, Color.white);
            Vector3 origin = new Vector3((float)left / Ppu, (float)bottom / Ppu, camera.transform.position.z);
            Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.Translate(-origin);
            Matrix4x4 projection = Matrix4x4.Ortho(0f, (float)Width / Ppu, 0f, (float)Height / Ppu,
                camera.nearClipPlane, camera.farClipPlane);
            // Supply the raw projection here. An extra render-target flip mirrors the
            // silhouettes vertically relative to the water shader's world-grid rows.
            _draw.SetViewProjectionMatrices(view, projection);
            return true;
        }
    }
}
