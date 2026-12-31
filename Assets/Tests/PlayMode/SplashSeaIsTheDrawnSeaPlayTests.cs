#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    // The splashes' own copy of the sea against the sea that is drawn: the water shader itself is asked, on the card.
    public partial class WharfBuildingPass2PlatePlayTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";

        /// <summary>The water shader as it stands, but that what it lifts a point by is written out as a number.</summary>
        static Shader TheLiftAsANumber()
        {
            string text = File.ReadAllText(WaterShaderPath).Replace("\r\n", "\n");
            void Swap(string was, string now)
            {
                int at = text.IndexOf(was, System.StringComparison.Ordinal);
                Assert.IsTrue(at >= 0 && text.IndexOf(was, at + 1, System.StringComparison.Ordinal) < 0, $"the water shader reads otherwise now: '{was}'");
                text = text.Replace(was, now);
            }
            Swap("Shader \"", "Shader \"Hidden/Tests/LiftOf/");
            Swap("#pragma fragment fragDisplaced", "#pragma fragment fragLift");
            Swap("                OUT.positionCS = TransformWorldToHClip(ws);\n                OUT.uv = IN.uv;\n                OUT.worldXY = ground;   // frag paints",
                 "                OUT.positionCS = float4(IN.uv, 0.5, 1.0);\n                OUT.uv = float2(lift, fade);\n                OUT.worldXY = ground;   // frag paints");
            Swap("            Texture2D<float> _HHHullGuardTex;", "            float4 fragLift(Varyings IN) : SV_Target { return float4(IN.uv, IN.worldXY); }\n            Texture2D<float> _HHHullGuardTex;");
            Shader shader = UnityEditor.ShaderUtil.CreateShaderAsset(text, false);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader), "the water shader does not compile with its lift written out");
            return shader;
        }

        /// <summary>How high the shader lifts the surface at each point, now.</summary>
        static Vector4[] LiftsOnTheCard(Material material, MaterialPropertyBlock block, Vector2[] at, int count)
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            var corners = new Vector3[count * 4]; var uv = new Vector2[count * 4]; var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                float left = 2f * i / count - 1f, right = 2f * (i + 1) / count - 1f;
                for (int c = 0; c < 4; c++) { corners[i * 4 + c] = at[i]; uv[i * 4 + c] = new Vector2(c == 1 || c == 2 ? right : left, c > 1 ? 1f : -1f); }
                int[] quad = { 0, 1, 2, 0, 2, 3 };
                for (int q = 0; q < 6; q++) tris[i * 6 + q] = i * 4 + quad[q];
            }
            mesh.vertices = corners; mesh.uv = uv; mesh.triangles = tris;
            RenderTexture target = RenderTexture.GetTemporary(count, 4, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear), was = RenderTexture.active;
            var commands = new CommandBuffer();
            commands.SetRenderTarget(target);
            commands.ClearRenderTarget(false, true, new Color(-99f, -99f, -99f, -99f));
            commands.DrawMesh(mesh, Matrix4x4.identity, material, 0, material.FindPass("HHWaterDisplaced"), block);
            Graphics.ExecuteCommandBuffer(commands);
            RenderTexture.active = target;
            var read = new Texture2D(count, 4, TextureFormat.RGBAFloat, false, true);
            read.ReadPixels(new Rect(0, 0, count, 4), 0, 0);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(target);
            var all = new Vector4[count];
            for (int i = 0; i < count; i++) all[i] = read.GetPixel(i, 1);
            commands.Release();
            Object.Destroy(read);
            Object.Destroy(mesh);
            return all;
        }

        /// <summary>At every foot where the splashes read the sea, at the pier of St Peters, at the rocks and under each splash
        /// that is alive, at low, middle and high water: the height they go by is the height the shader draws.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator TheSplashesReadTheSea_ThatTheShaderDraws()
        {
            RequireAGraphicsDevice();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            var spray = Resources.FindObjectsOfTypeAll<GaleSpray>()[0];
            Shader shader = TheLiftAsANumber();
            var material = new Material(shader);
            var block = new MaterialPropertyBlock();
            var at = new Vector2[600]; var ours = new float[600]; var alive = new bool[600];
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            bool async = UnityEditor.ShaderUtil.allowAsyncCompilation;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            try
            {
                foreach (var spot in new[] { ("pier", new Vector2(208f, -1f), 0f), ("rocks", new Vector2(195f, -39f), Awash) })
                    foreach (float level in spot.Item1 == "pier" ? new[] { Low, Middle, High } : new[] { spot.Item3 })
                    {
                        yield return Hold(From(160f, 14f), level, Day);
                        yield return FrameOn(OnTheHalfMetre(spot.Item2), tall);
                        yield return RunFor(7f);
                        int points = 0, lives = 0, turned = 0;
                        string where = "";
                        float worst = 0f, worstAlive = 0f, highest = 0f, plain = 0f;
                        for (int look = 0; look < 40; look++)
                        {
                            // The card is asked in the very frame that is drawn, when all that is told to the shader has been told.
                            bool asked = false;
                            string wrong = null;
                            int n = 0;
                            Vector4[] drawn = null;
                            System.Action<ScriptableRenderContext, System.Collections.Generic.List<Camera>> ask = (_, __) =>
                            {
                                if (asked) return;
                                asked = true;
                            Renderer chunk = Resources.FindObjectsOfTypeAll<MeshRenderer>().FirstOrDefault(m => m.enabled && m.gameObject.activeInHierarchy && m.name.StartsWith("Chunk_") && m.sharedMaterial != null && m.sharedMaterial.HasProperty("_ShoreWaveBend"));
                            if (chunk == null) { wrong = "no lifted sea is drawn here"; return; }
                            material.CopyPropertiesFromMaterial(chunk.sharedMaterial);
                            material.shaderKeywords = chunk.sharedMaterial.shaderKeywords;
                            chunk.GetPropertyBlock(block);
                            n = spray.WhereItReads(at, ours, alive, block.GetFloat("_WaterLevel"));
                            if (n > 0) drawn = LiftsOnTheCard(material, block, at, n);
                            };
                            RenderPipelineManager.endContextRendering += ask;
                            for (int f = 0; f < 5 && !asked; f++) yield return null;
                            RenderPipelineManager.endContextRendering -= ask;
                            Assert.IsTrue(asked, "nothing was drawn");
                            Assert.IsNull(wrong, wrong);
                            if (n == 0) continue;
                            for (int i = 0; i < n; i++)
                            {
                                Assert.Less(Vector2.Distance(at[i], new Vector2(drawn[i].z, drawn[i].w)), 0.01f, "the card did not answer for this spot");
                                float off = Mathf.Abs(drawn[i].x - ours[i]);
                                highest = Mathf.Max(highest, Mathf.Abs(drawn[i].x));
                                if (alive[i]) { lives++; worstAlive = Mathf.Max(worstAlive, off); continue; }
                                points++;
                                if (off > worst)
                                {
                                    worst = off;
                                    float bed = GameServices.TidalTerrain.ElevationAt(at[i]);
                                    where = $"at {at[i]}, shader {drawn[i].x:0.000} with {drawn[i].y:0.000} of it left by the shallows, ours {ours[i]:0.000}, the ground {bed:0.00}, {SplashSea.ShoreAt(at[i]).Metres:0.0} m offshore"
                                        + (DisplacedSea.TryGet(out DisplacedSeaState now) ? $", ours left {ShoreFadeMath.Fade01(level - bed, now.ShoreFadeBandMeters):0.000}, band {now.ShoreFadeBandMeters:0.00}" : "");
                                }
                                if (SplashSea.ShoreAt(at[i]).Turned > 0.05f) turned++;
                                if (DisplacedSea.TryGet(out DisplacedSeaState sea))
                                {
                                    PackedWaveField field = WaveFieldBridge.ReadPublishedField();
                                    plain = Mathf.Max(plain, Mathf.Abs(drawn[i].x - WaveFieldBridge.ShaderTwinSample(at[i], in field, sea.FreqScale, GameServices.FetchAt(at[i])).Height * sea.Exaggeration * drawn[i].y));
                                }
                            }
                            yield return RunFor(0.11f);
                        }
                        Debug.Log($"[SplashSea] {spot.Item1} at {level:0.0}: {points} readings ({turned} where the waves turn), highest {highest:0.00} m; the splashes are off by {worst:0.000} m at most, {worstAlive:0.000} under {lives} living ones; the straight waves would be off by {plain:0.00}; worst {where}");
                        Assert.Greater(points, 100, "nothing was compared");
                        Assert.Greater(highest, 0.1f, "the sea drawn is flat");
                        Assert.Less(worst, 0.04f, "the splashes go by another sea than the one drawn");
                        if (lives > 0) Assert.Less(worstAlive, 0.1f, "a living splash does not ride the drawn sea");
                    }
            }
            finally { LetGo(); UnityEditor.ShaderUtil.allowAsyncCompilation = async; Object.Destroy(material); Time.timeScale = 1f; }
        }
    }
}
#endif