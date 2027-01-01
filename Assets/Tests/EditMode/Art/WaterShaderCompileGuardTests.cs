using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor;
using UnityEditor.Rendering;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// MAGENTA GUARD — force-imports + force-compiles every project-authored shader AND the exact keyword
    /// VARIANT(s) its shipped material(s) use, and FAILS RED on ANY shader compile error. The goal: a magenta /
    /// broken-shader build can never again slip past a green CI run.
    ///
    /// WHY THIS EXISTS (PR #96 -> #97 -> #98). PR #96 shipped the water shader with TWO independent defects, and
    /// BOTH reached main because nothing force-compiled the shader's shipped variant:
    ///   (1) an <c>[unroll]</c> over a RUNTIME loop count in <c>Fbm()</c> (broke the painted-keyword HLSL variant),
    ///       fixed in #97; and
    ///   (2) a '+' character inside a <c>[Header(...)]</c> label ("Wind chop + syncopation ..."), which ShaderLab's
    ///       lexer rejects ("unexpected $undefined, expecting TVAL_ID or TVAL_VARREF") — a PARSE error that
    ///       short-circuits import BEFORE the HLSL stage, so the whole shader rendered MAGENTA regardless of #97.
    /// CI stayed GREEN through all of it because a shader compile error does not, by itself, fail a test run, and
    /// nothing in the suites force-compiled the shipped variant. This test closes that gap permanently.
    ///
    /// ZERO TOLERANCE — NO BENIGN BASELINE. Any compiler ERROR on a project shader (its import state OR its
    /// shipped keyword variant) fails this test. There is deliberately no "known-benign" allow-list: a parse error
    /// MASKS the HLSL stage behind it (exactly what hid the #96 [unroll] error), so "tolerating" one is how a
    /// magenta build slips through. If the shader emits an error, the fix is to fix the shader — never to widen a
    /// tolerance here. (Warnings are reported but do NOT fail, so a cosmetic shader note can't redden main.)
    ///
    /// HOW IT RUNS HEADLESS. CI invokes Unity with <c>-batchmode</c> but WITHOUT <c>-nographics</c> (see
    /// .github/workflows/ci.yml). Shader compilation is driven by the Unity SHADER COMPILER subprocess and the
    /// asset-IMPORT pipeline — NOT a live GPU device — so a forced synchronous reimport drives the importer and
    /// <c>ShaderUtil.GetShaderMessages</c> reads back the result. <c>ShaderUtil.CompilePass</c> additionally forces
    /// the shipped material's exact keyword variant through the compiler. Verified in 6000.5.0f1 batch mode
    /// (cold-import AND warm runs): a deliberately broken shader fails RED here; the fixed shader passes GREEN.
    ///
    /// LOG INTERCEPTION. The importer logs a shader error to the console, which Unity's test runner would otherwise
    /// turn into an "Unhandled log message" failure — i.e. the test would fail for the WRONG reason (a log it
    /// didn't expect) instead of via our own explicit assertion. We set <c>LogAssert.ignoreFailingMessages</c> so
    /// OUR <c>ShaderUtil.GetShaderMessages</c> read is the single authority on pass/fail and the failure message
    /// names the actual shader/material/keywords/line.
    ///
    /// HOW WE IDENTIFY "OUR" SHADERS. In batch mode <c>Shader.name</c> can come back EMPTY, so we filter by the
    /// shader's ASSET PATH (project shaders live under <c>Assets/</c>, never <c>Packages/</c>), which resolves
    /// correctly headless. Today that is exactly <c>HiddenHarboursWater.shader</c> / <c>Water.mat</c>; any future
    /// project shader is covered automatically the moment it lands.
    /// </summary>
    public class WaterShaderCompileGuardTests
    {
        // The owner's hero water material — the one that rendered magenta in #96. Asserted present as a load-bearing
        // anchor: if discovery ever stops finding THIS, the guard would silently pass while guarding nothing.
        private const string WaterMaterialPath = "Assets/_Project/Art/Materials/Water.mat";

        // Per-shader bound. The guard used to be ONE case over every material-backed project shader, and on CI that
        // one batch took 3 s to 4 s when the shader cache was warm, 91 s to 174 s when it was cold, and ran past the
        // old shared 180 s default twice on busy runners (stopped at 204 s and 244 s): slow cold compiles, not a hang.
        // It is now one case per shader, so each case's own duration is in the
        // results file and a slow or stuck compile names its shader. Each case keeps the 10 minute bound the whole
        // batch had: one shader can never need more than all of them did, so no case is held to less than before.
        private const int PerShaderTimeoutMs = 600000;

        // The water alone has longer: it is the one shader that needs it. Its heaviest fragment (the lifted sea, one pass,
        // one machine) took 153 s before the sea broke live on things, 254 s after, and 164 s with its wave and march loops kept
        // as loops; the flat pass costs about the same again. On the slower build machine the whole case took 590 s and
        // 750 s before that, and is reckoned at 380 to 485 s since: about twice the slowest of those. A limit only ever
        // raised hides a shader that only ever grows, so its variants are counted below.
        private const int WaterTimeoutMs = 1080000;
        private const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";

        /// <summary>Every project shader with at least one shipped material, by asset path, sorted.</summary>
        private static IEnumerable<string> ProjectShaderPaths()
        {
            var paths = new List<string>(MapProjectShadersToMaterials().Keys);
            paths.Remove(WaterShaderPath);   // it has a case of its own, below
            paths.Sort(System.StringComparer.Ordinal);
            return paths;
        }

        // Discovery on its own: the case source above cannot fail, so an empty set or a missing hero material is
        // asserted here, as a red, never a silent pass over nothing.
        [Test]
        public void ProjectShaders_DiscoveryFindsTheHeroWaterMaterial()
        {
            Dictionary<string, List<Material>> shaderToMaterials = MapProjectShadersToMaterials();

            Assert.IsNotEmpty(
                shaderToMaterials,
                "Found no project-authored shader (a shader asset under Assets/ used by a material). Expected at least " +
                "HiddenHarboursWater.shader via Water.mat — an empty set leaves the magenta class UNGUARDED, so this " +
                "is a failure, not a pass.");

            // Anchor: Water.mat (the #96 magenta material) MUST be among what we check. A missing anchor is a failure.
            bool waterAnchored = false;
            foreach (var kvp in shaderToMaterials)
                foreach (var m in kvp.Value)
                    if (AssetDatabase.GetAssetPath(m) == WaterMaterialPath) { waterAnchored = true; break; }
            Assert.IsTrue(
                waterAnchored,
                $"The hero water material ('{WaterMaterialPath}') was not found among project-shader materials. " +
                "That leaves the magenta class UNGUARDED — treat it as a failure, not a pass.");
        }

        [Test, Timeout(PerShaderTimeoutMs)]
        [TestCaseSource(nameof(ProjectShaderPaths))]
        public void ProjectShaders_CompileTheirShippedVariant_NoShaderErrors(string shaderPath) => CompilesCleanly(shaderPath);

        [Test, Timeout(WaterTimeoutMs)]
        public void TheWaterShader_CompilesItsShippedVariant_NoShaderErrors() => CompilesCleanly(WaterShaderPath);

        /// <summary>Every switch of the water shader doubles what is built of it, for each pass that has it. One more is a
        /// decision, not a slip: change these numbers only with the compile time measured again.</summary>
        [Test]
        public void TheWaterShader_HasNoMoreVariantsThanItHad()
        {
            string source = System.IO.File.ReadAllText(WaterShaderPath);
            var built = new List<int>(); var all = new List<int>();
            foreach (string program in source.Split(new[] { "HLSLPROGRAM" }, System.StringSplitOptions.None))
            {
                int always = 1, most = 1;
                string code = program.Split(new[] { "ENDHLSL" }, System.StringSplitOptions.None)[0];
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                             code, @"(?m)^[ \t]*#pragma[ \t]+(multi_compile|shader_feature)(\w*)([^\r\n/]*)"))
                {
                    int ways = m.Groups[2].Value.StartsWith("_instancing") ? 2
                        : Mathf.Max(1, m.Groups[3].Value.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries).Length);
                    if (m.Groups[1].Value == "shader_feature" && ways == 1) ways = 2;   // one name alone is on or off
                    most *= ways;
                    if (m.Groups[1].Value == "multi_compile") always *= ways;
                }
                built.Add(always); all.Add(most);
            }
            built.RemoveAt(0); all.RemoveAt(0);   // what stands before the first program
            Assert.That(built, Is.EqualTo(new[] { 4, 4, 4, 1 }), "variants built whatever the materials use, pass by pass");
            Assert.That(all, Is.EqualTo(new[] { 512, 512, 4, 1 }), "variants there can be, pass by pass");
        }

        private static void CompilesCleanly(string shaderPath)
        {
            // The importer/compiler logs shader errors to the console. Without this, Unity's test runner fails the
            // test on the unexpected log line ("Unhandled log message") instead of via our assertion below — wrong
            // reason, opaque message. We own the verdict here through ShaderUtil.GetShaderMessages.
            LogAssert.ignoreFailingMessages = true;

            // Re-derived inside the case (not carried over from discovery) so the materials are live objects.
            Assert.IsTrue(
                MapProjectShadersToMaterials().TryGetValue(shaderPath, out List<Material> materials),
                $"'{shaderPath}' was discovered as a project shader but no longer has a shipped material.");

            var errors = new StringBuilder();
            var warnings = new StringBuilder();
            int compiledVariants = 0;

            // A line before each step, so a compile that stalls names itself in the editor log even when the
            // timeout is what ends the case.
            Debug.Log($"[ShaderCompileGuard] import '{shaderPath}'");

            // Force a fresh synchronous reimport so the shader compiler re-runs from the on-disk source (no stale
            // cache can hide a fresh break or fake a fresh one), then read the shader ASSET'S import-time state.
            AssetDatabase.ImportAsset(
                shaderPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            Assert.IsNotNull(shader, $"Could not load shader asset at '{shaderPath}'.");

            CollectMessages(errors, warnings, shaderPath, "<import>", null, ShaderUtil.GetShaderMessages(shader));

            // Force-compile each shipped material's EXACT keyword variant (catches a variant that PARSES but
            // fails to compile only under specific keywords/targets — the precise #96 [unroll] magenta class).
            foreach (Material mat in materials)
            {
                int passes = mat.passCount > 0 ? mat.passCount : 1;
                Debug.Log($"[ShaderCompileGuard] compile '{AssetPathOf(mat)}' ({passes} pass(es)) of '{shaderPath}'");
                for (int pass = 0; pass < passes; pass++)
                {
                    ShaderUtil.CompilePass(mat, pass, true);
                    compiledVariants++;
                }
                CollectMessages(
                    errors, warnings, shaderPath, AssetPathOf(mat), DescribeKeywords(mat),
                    ShaderUtil.GetShaderMessages(mat.shader));
            }

            Assert.That(
                compiledVariants, Is.GreaterThan(0),
                $"No variant of '{shaderPath}' was compile-checked — the guard did not actually run, which is as bad as a magenta build slipping through.");

            // Warnings are surfaced (so a regression toward noise is visible) but do NOT fail the build.
            if (warnings.Length > 0)
                Debug.Log("[WaterShaderCompileGuard] Non-fatal shader warnings:\n" + warnings);

            Assert.IsEmpty(
                errors.ToString(),
                "Project shader(s) reported a COMPILER ERROR (import and/or shipped keyword variant). This is the " +
                "MAGENTA class: a broken shader renders as Unity's magenta error colour, as in #96. A parse error " +
                "also MASKS the HLSL stage behind it. Fix the shader until it imports and every shipped variant " +
                "compiles cleanly — do NOT silence this guard:\n" + errors);
        }

        /// <summary>Splits shader messages into errors (fatal) and warnings (reported only). De-duplicates each.</summary>
        private static void CollectMessages(
            StringBuilder errors, StringBuilder warnings, string shaderPath, string materialPath, string keywords,
            ShaderMessage[] messages)
        {
            foreach (ShaderMessage msg in messages)
            {
                bool isError = msg.severity == ShaderCompilerMessageSeverity.Error;
                StringBuilder sink = isError ? errors : warnings;
                string line =
                    $"[{(isError ? "ERROR" : "WARN")}] shader '{shaderPath}' (material '{materialPath}'" +
                    (keywords != null ? $", keywords: {keywords}" : "") + $")\n    {msg.message}\n" +
                    (string.IsNullOrEmpty(msg.messageDetails) ? "" : $"    {msg.messageDetails}\n") +
                    $"    platform={msg.platform}  line={msg.line}";
                if (sink.ToString().IndexOf(line, System.StringComparison.Ordinal) < 0)
                    sink.AppendLine(line);
            }
        }

        /// <summary>
        /// Builds {shaderAssetPath -> materials using it} for every PROJECT-AUTHORED shader (its shader asset lives
        /// under <c>Assets/</c>). Asset-path based so it resolves in batch mode where <c>Shader.name</c> is empty.
        /// </summary>
        private static Dictionary<string, List<Material>> MapProjectShadersToMaterials()
        {
            var map = new Dictionary<string, List<Material>>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material"))
            {
                string matPath = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null || mat.shader == null) continue;

                string shaderPath = AssetDatabase.GetAssetPath(mat.shader);
                if (!IsProjectShader(shaderPath)) continue;

                if (!map.TryGetValue(shaderPath, out var list))
                {
                    list = new List<Material>();
                    map[shaderPath] = list;
                }
                list.Add(mat);
            }
            return map;
        }

        // Project-authored shader sources live under Assets/ (built-in/package shaders live under Packages/ or have
        // no asset path). We only guard shaders WE author — package shaders are Unity's to keep compiling.
        private static bool IsProjectShader(string shaderPath)
        {
            return !string.IsNullOrEmpty(shaderPath) && shaderPath.StartsWith("Assets/");
        }

        private static string AssetPathOf(Object obj)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            return string.IsNullOrEmpty(path) ? obj.name : path;
        }

        private static string DescribeKeywords(Material mat)
        {
            string[] kw = mat.shaderKeywords;
            return (kw == null || kw.Length == 0) ? "<none>" : string.Join(" ", kw);
        }
    }
}
