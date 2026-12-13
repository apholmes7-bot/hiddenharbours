using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Opt-in characterization, not performance budgets or a requirement to retain debt.
    /// Uses disposable objects only. No authored scene, asset, preview or save is written.</summary>
    public class PresentationDebtMeasurements
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static string Output => Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "Evidence~", "gpt-debt", "presentation-measurements");

        // Batch entry point avoids producing a large NUnit XML. Each named case has an explicit
        // receipt, cleanup and failure status; an absent/short receipt is never a green run.
        public static void RunCensus()
        {
            Directory.SetCurrentDirectory(Directory.GetParent(Application.dataPath).FullName);
            Directory.CreateDirectory(Output);
            var run = RunCases();
            UnityEditor.EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (run.MoveNext()) return;
                UnityEditor.EditorApplication.update -= tick;
            };
            UnityEditor.EditorApplication.update += tick;
        }

        static IEnumerator RunCases()
        {
            string[] names = { nameof(FidgetAvailability_ByPopulationAndCadence), nameof(HeadlampStableDiscovery_ByPopulationAndCadence),
                nameof(CreatorMissingRoot_AllocatesAgainAndRecoversDiscovery), nameof(FishCutCache_SceneSpeciesRowsAndRecreatedHalf) };
            var receipts = new List<string> { "case\tresult\tdetail" };
            int failed = 0;
            foreach (string name in names)
            {
                var fixture = new PresentationDebtMeasurements();
                Exception failure = null;
                IEnumerator body = null;
                var errors = new List<string>();
                Application.LogCallback onLog = (message, stack, kind) =>
                {
                    if (kind == LogType.Error || kind == LogType.Assert || kind == LogType.Exception) errors.Add(message);
                };
                Application.logMessageReceived += onLog;
                try { body = typeof(PresentationDebtMeasurements).GetMethod(name).Invoke(fixture, null) as IEnumerator; }
                catch (Exception ex) { failure = ex; }
                if (body != null)
                {
                    while (true)
                    {
                        bool more = false;
                        try { more = body.MoveNext(); }
                        catch (Exception ex) { failure = ex; }
                        if (failure != null || !more) break;
                        yield return body.Current;
                    }
                }
                try { fixture.Cleanup(); }
                catch (Exception ex) { failure = failure ?? ex; }
                Application.logMessageReceived -= onLog;
                if (failure == null && errors.Count != 0) failure = new InvalidOperationException(string.Join("; ", errors));
                if (failure != null) failed++;
                receipts.Add(name + "\t" + (failure == null ? "Passed" : "Failed") + "\t" +
                    (failure == null ? "" : failure.ToString().Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')));
                File.WriteAllLines(Path.Combine(Output, "native-cases.tsv"), receipts);
            }
            Debug.Log($"Presentation debt census: executed={names.Length}, passed={names.Length - failed}, failed={failed}");
            UnityEditor.EditorApplication.Exit(failed == 0 ? 0 : 1);
        }
        readonly List<Object> _made = new List<Object>();
        T Keep<T>(T value) where T : Object { _made.Add(value); return value; }
        GameObject Host(string name, Transform parent = null)
        {
            var go = Keep(new GameObject(name));
            if (parent != null) go.transform.SetParent(parent);
            return go;
        }
        static void Put(object target, string name, object value)
            => target.GetType().GetField(name, Private).SetValue(target, value);
        static T Get<T>(object target, string name)
            => (T)target.GetType().GetField(name, Private).GetValue(target);
        static Action Call(object target, string name)
            => (Action)Delegate.CreateDelegate(typeof(Action), target, target.GetType().GetMethod(name, Private));

        [TearDown]
        public void Cleanup()
        {
            // Destroy children/components before parents and ScriptableObjects last where possible.
            for (int i = _made.Count - 1; i >= 0; --i)
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            _made.Clear();
        }

        [UnityTest, Explicit("D03 call census; compiles an instrumented copy outside Assets.")]
        public IEnumerator FidgetAvailability_ByPopulationAndCadence()
        {
            Directory.CreateDirectory(Output);
            string source = File.ReadAllText("Assets/_Project/Code/Core/Iso/IdleFidgetSchedule.cs").Replace("\r\n", "\n");
            int end = source.IndexOf("    /// <summary>\n    /// <b>One figure's idle", StringComparison.Ordinal);
            Assert.That(end, Is.GreaterThan(0));
            source = source.Substring(0, end) + "}\n"; // moment and schedule only; no runtime initialization hooks
            Assert.That(source.Split(new[] { "d.AvailableFor(skin)" }, StringSplitOptions.None).Length - 1, Is.EqualTo(2));
            source = "using HiddenHarbours.Core;\n" + source.Replace("namespace HiddenHarbours.Core", "namespace DebtInstrumented")
                .Replace("d.AvailableFor(skin)", "CountAvailable(d, skin)")
                .Replace("public static class IdleFidgetSchedule\n    {", @"public static class IdleFidgetSchedule
    {
        public static long Calls;
        static bool CountAvailable(IdleFidgetDef d, CharacterSkinDef skin) { Calls++; return d.AvailableFor(skin); }
        public static object[] Sample(IdleFidgetLibraryDef lib, CharacterSkinDef skin, uint key, double now, double idle)
        {
            Calls = 0;
            bool active = TryActive(lib, skin, key, now, idle, out IdleFidgetMoment m);
            return new object[] { active, m.Def, m.Slot, m.StartSeconds, m.LocalSeconds, Calls };
        }");
            string cs = Path.GetFullPath(Path.Combine(Output, "CountedSchedule.cs"));
            string dll = Path.GetFullPath(Path.Combine(Output, "CountedSchedule.dll"));
            File.WriteAllText(cs, source);
            var builder = new AssemblyBuilder(dll, new[] { cs })
            {
                flags = AssemblyBuilderFlags.EditorAssembly,
                additionalReferences = new[] { typeof(IdleFidgetDef).Assembly.Location, typeof(ScriptableObject).Assembly.Location }
            };
            CompilerMessage[] messages = null;
            builder.buildFinished += (_, result) => messages = result;
            Assert.That(builder.Build(), Is.True);
            double deadline = UnityEditor.EditorApplication.timeSinceStartup + 120;
            while (messages == null)
            {
                Assert.That(UnityEditor.EditorApplication.timeSinceStartup, Is.LessThan(deadline), "Instrumented build timed out.");
                yield return null;
            }
            Assert.That(messages.Where(m => m.type == CompilerMessageType.Error).Select(m => m.message), Is.Empty);
            var sample = System.Reflection.Assembly.Load(File.ReadAllBytes(dll)).GetType("DebtInstrumented.IdleFidgetSchedule").GetMethod("Sample");
            var rows = new List<string> { "library,figures,frames_per_second,simulated_seconds,availability_calls" };
            foreach (int length in new[] { 3, 6, 12 })
            {
                var lib = Keep(ScriptableObject.CreateInstance<IdleFidgetLibraryDef>());
                lib.Enabled = true; lib.MinGapSeconds = 4; lib.MaxGapSeconds = 11; lib.SettleSeconds = 2;
                lib.Fidgets = new IdleFidgetDef[length];
                for (int i = 0; i < length; i++)
                {
                    var def = Keep(ScriptableObject.CreateInstance<IdleFidgetDef>());
                    def.Weight = 1; def.DurationSeconds = 3;
                    def.Gaze = new[] { new IdleFidgetDef.GazeKey() };
                    lib.Fidgets[i] = def;
                }
                foreach (int population in new[] { 1, 8, 32 })
                foreach (int hz in new[] { 30, 60 })
                {
                    long total = 0;
                    for (int figure = 0; figure < population; figure++)
                    {
                        uint key = IdleFidgetSchedule.KeyFor(1234, "debt.fixture", (uint)figure);
                        Assert.That(IdleFidgetSchedule.TrySlot(lib, null, key, 50, out var def, out double start), Is.True);
                        for (int frame = 0; frame < hz; frame++)
                        {
                            double now = start + .1 + (double)frame / hz;
                            long calls = CompareSample(sample, lib, null, key, now, double.MinValue / 4);
                            Assert.That(IdleFidgetSchedule.TryActive(lib, null, key, now, double.MinValue / 4, out var m), Is.True);
                            Assert.That(m.Slot, Is.EqualTo(50));
                            Assert.That(m.Def, Is.SameAs(def));
                            total += calls;
                        }
                    }
                    rows.Add($"{length},{population},{hz},1,{total}");
                }
                // Output parity under seek, unsettled idle, disabled library, eligibility and weight edits.
                CompareSample(sample, lib, null, 44, -100, -200);
                CompareSample(sample, lib, null, 44, 100, 100);
                lib.Enabled = false;
                Assert.That(CompareSample(sample, lib, null, 44, 100, 0), Is.EqualTo(0));
                lib.Enabled = true; lib.Fidgets[0].Weight = 0;
                CompareSample(sample, lib, null, 44, 100, 0);
                var skin = Keep(ScriptableObject.CreateInstance<CharacterSkinDef>());
                CompareSample(sample, lib, skin, 44, 100, 0);
            }
            File.WriteAllLines(Path.Combine(Output, "fidget.csv"), rows);
            Debug.Log(string.Join("\n", rows));
        }

        static long CompareSample(MethodInfo sample, IdleFidgetLibraryDef lib, CharacterSkinDef skin, uint key, double now, double idle)
        {
            var result = (object[])sample.Invoke(null, new object[] { lib, skin, key, now, idle });
            bool active = IdleFidgetSchedule.TryActive(lib, skin, key, now, idle, out var m);
            Assert.That(result[0], Is.EqualTo(active));
            Assert.That(result[1], Is.SameAs(m.Def));
            Assert.That(result[2], Is.EqualTo(m.Slot));
            Assert.That(result[3], Is.EqualTo(m.StartSeconds));
            Assert.That(result[4], Is.EqualTo(m.LocalSeconds));
            return (long)result[5];
        }

        [Test, Explicit("D04 native hierarchy characterization; no rendering or asset edits.")]
        public void HeadlampStableDiscovery_ByPopulationAndCadence()
        {
            Directory.CreateDirectory(Output);
            var rows = new List<string> { "arm,child_figures,worn_figures,prior_worn,frames,carrier_search_calls_derived,child_candidates_derived,worn_candidates_derived" };
            // With no eligible child or worn figure, every candidate is visited. This is the fallback
            // arm, not a claim about the successful figure's early-exit index or CPU milliseconds.
            foreach (int children in new[] { 1, 8, 32 })
            foreach (int wornCount in new[] { 0, 8 })
            {
                int previousWorn = IsoCharacterFigureRenderer.WornFigures.Count;
                var carrier = Host("DebtCarrier");
                var lamp = Host("DebtLamp", carrier.transform).AddComponent<Headlamp>();
                lamp.enabled = false;
                lamp.SetWorn(true);
                for (int i = 0; i < children; i++) Host("DebtChild", carrier.transform).AddComponent<IsoCharacterFigureRenderer>();
                var worn = new List<IsoCharacterFigureRenderer>();
                for (int i = 0; i < wornCount; i++)
                {
                    var f = Host("DebtWorn").AddComponent<IsoCharacterFigureRenderer>();
                    f.Wearer = carrier.transform; worn.Add(f);
                }
                try
                {
                    Action step = Call(lamp, "SynchronizeMount");
                    step(); // warm list capacity and mount work
                    var figures = Get<List<IsoCharacterFigureRenderer>>(lamp, "_figures");
                    var filters = Get<List<MeshFilter>>(lamp, "_filters");
                    Vector3 position = lamp.transform.position;
                    foreach (int frames in new[] { 30, 60 })
                    {
                        for (int frame = 0; frame < frames; frame++)
                        {
                            figures.Clear(); // observer: prove each invocation repopulates, not a cached result
                            step();
                            Assert.That(figures.Count, Is.EqualTo(children));
                            Assert.That(filters.Count, Is.EqualTo(0));
                            Assert.That(lamp.transform.position, Is.EqualTo(position));
                            Assert.That(lamp.AimsByDrawnHead, Is.False);
                        }
                        rows.Add($"fallback,{children},{wornCount},{previousWorn},{frames},{frames},{children * frames},{(previousWorn + wornCount) * frames}");
                    }

                    // A synthetic eligible last child exercises the stable successful mount. No rig
                    // is baked or rendered: these are minimal native objects for the discovery gates.
                    var live = figures[children - 1];
                    var skin = Keep(ScriptableObject.CreateInstance<CharacterSkinDef>());
                    skin.LookHeadBone = 0;
                    var mesh = Keep(new Mesh { name = "HHCharacterSkinPosed" });
                    var facet = Host("DebtFacet", live.transform);
                    facet.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = facet.AddComponent<MeshRenderer>();
                    Put(live, "_def", skin); Put(live, "_posedMesh", mesh);
                    Put(live, "_meshRenderer", renderer);
                    Put(live, "_hull", Host("DebtHull").AddComponent<IsoFacetHullRenderer>());
                    Put(live, "_world", new[] { Matrix4x4.identity });
                    Put(live, "<HeadSnapPoint>k__BackingField", new Vector4(0, 0, 1, 1));
                    Put(lamp, "_fitting", Host("DebtFitting", lamp.transform).AddComponent<SpriteRenderer>());
                    step();
                    Assert.That(Get<IsoCharacterFigureRenderer>(lamp, "_mountedFigure"), Is.SameAs(live));
                    Assert.That(Get<Transform>(lamp, "_facet"), Is.SameAs(facet.transform));
                    Assert.That(filters.Count, Is.EqualTo(1));
                    position = lamp.transform.position;
                    foreach (int frames in new[] { 30, 60 })
                    {
                        for (int frame = 0; frame < frames; frame++)
                        {
                            figures.Clear(); filters.Clear();
                            step();
                            Assert.That(figures.Count, Is.EqualTo(children));
                            Assert.That(filters.Count, Is.EqualTo(0), "Stable figure does not repeat the filter search.");
                            Assert.That(Get<IsoCharacterFigureRenderer>(lamp, "_mountedFigure"), Is.SameAs(live));
                            Assert.That(lamp.transform.position, Is.EqualTo(position));
                        }
                        rows.Add($"mounted,{children},{wornCount},{previousWorn},{frames},{frames},{children * frames},0");
                    }
                    renderer.enabled = false;
                    step(); Assert.That(lamp.AimsByDrawnHead, Is.False);
                    renderer.enabled = true;
                    step(); Assert.That(Get<Transform>(lamp, "_facet"), Is.SameAs(facet.transform));
                }
                finally { foreach (var f in worn) f.Wearer = null; }
                Assert.That(IsoCharacterFigureRenderer.WornFigures.Count, Is.EqualTo(previousWorn));
                Object.DestroyImmediate(carrier);
            }
            File.WriteAllLines(Path.Combine(Output, "headlamp.csv"), rows);
            Debug.Log(string.Join("\n", rows));
        }

        sealed class ReadOnlyAppearance : IPlayerAppearance
        {
            public CharacterRecipe Committed => new CharacterRecipe();
            public CharacterRecipe Showing => new CharacterRecipe();
            public bool IsPreviewing => false;
            public bool Preview(CharacterRecipe recipe, out string refusal) { refusal = "Fixture never previews"; return false; }
            public void CancelPreview() { }
            public bool Commit(CharacterRecipe recipe, out string refusal) => throw new InvalidOperationException("No save writes in measurements.");
        }

        public sealed class PreviewFigure : MonoBehaviour, ICharacterFigure
        {
            public Transform Root;
            public Transform PresentationRoot => Root;
            public bool DrawsInsteadOfSprite => false;
            public void PoseFigure(ICharacterFigureStand stand, bool aboard) { }
        }

        [Test, Explicit("D05 calibrated GC event census; no full UI build or save writes.")]
        public void CreatorMissingRoot_AllocatesAgainAndRecoversDiscovery()
        {
            Directory.CreateDirectory(Output);
            Transform previousPlayer = GameServices.PlayerTransform;
            var rows = new List<string> { "components,frames,missing_root_gc_events,recovered_gc_events,root_lost_gc_events" };
            try
            {
                foreach (int count in new[] { 1, 8, 32 })
                {
                    var player = Host("DebtPreviewPlayer");
                    GameServices.PlayerTransform = player.transform;
                    var figures = new List<PreviewFigure>();
                    for (int i = 0; i < count; i++) figures.Add(Host("DebtPreviewComponent", player.transform).AddComponent<PreviewFigure>());
                    var panelHost = Host("DebtPreviewPanel"); panelHost.SetActive(false);
                    var panel = panelHost.AddComponent<CharacterCreatorPanel>();
                    var camera = Host("DebtPreviewCamera").AddComponent<Camera>(); camera.enabled = false;
                    Put(panel, "_worldCamera", camera);
                    var model = new CharacterCreatorModel(null, null, new ReadOnlyAppearance());
                    Put(panel, "_model", model);
                    try
                    {
                        Action step = Call(panel, "LateUpdate");
                        step(); // warm the delegate and native API before the calibrated scopes
                        using (var probe = new ManagedAllocationProbe())
                        {
                            long missing = 0, recovered = 0;
                            const int frames = 60;
                            for (int i = 0; i < frames; i++)
                            {
                                probe.Begin(); step(); long events = probe.End();
                                Assert.That(events, Is.EqualTo(1), "One returned MonoBehaviour array on each missing-root step.");
                                missing += events;
                            }
                            Assert.That(Get<ICharacterFigure>(panel, "_figure"), Is.Null);
                            figures[count - 1].Root = Host("DebtPreviewRoot").transform;
                            step();
                            Assert.That(Get<ICharacterFigure>(panel, "_figure"), Is.SameAs(figures[count - 1]));
                            for (int i = 0; i < frames; i++)
                            { probe.Begin(); step(); recovered += probe.End(); }
                            Assert.That(recovered, Is.EqualTo(0), "A cached valid root bypasses array discovery.");
                            figures[count - 1].Root = null;
                            probe.Begin(); step(); long lost = probe.End();
                            Assert.That(lost, Is.EqualTo(1));
                            figures[0].Root = Host("DebtReplacementRoot").transform;
                            step();
                            Assert.That(Get<ICharacterFigure>(panel, "_figure"), Is.SameAs(figures[0]));
                            rows.Add($"{count},{frames},{missing},{recovered},{lost}");
                        }
                    }
                    finally { Put(panel, "_model", null); } // do not cancel through global UI services on destruction
                }
            }
            finally { GameServices.PlayerTransform = previousPlayer; }
            File.WriteAllLines(Path.Combine(Output, "creator.csv"), rows);
            Debug.Log(string.Join("\n", rows));
        }

        [Test, Explicit("D19 native Sprite/cache lifetime census in disposable preview scenes.")]
        public void FishCutCache_SceneSpeciesRowsAndRecreatedHalf()
        {
            Directory.CreateDirectory(Output);
            var halves = (IDictionary)typeof(FishWaterlineCut).GetField("s_halves", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var reverse = (IDictionary)typeof(FishWaterlineCut).GetField("s_source", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var originalKeys = new HashSet<object>(halves.Keys.Cast<object>());
            var originalReverse = new HashSet<object>(reverse.Keys.Cast<object>());
            Scene previous = SceneManager.GetActiveScene();
            Scene a = default, b = default;
            var sources = new List<Sprite>();
            var created = new HashSet<Sprite>();
            var rows = new List<string> { "stage,new_pairs,new_reverse_entries,live_halves" };
            Action<string, int, int, int> check = (stage, pairs, mappings, live) =>
            {
                int pairCount = halves.Count - originalKeys.Count;
                int reverseCount = reverse.Count - originalReverse.Count;
                int nativeCount = created.Count(s => s != null);
                Assert.That(pairCount, Is.EqualTo(pairs));
                Assert.That(reverseCount, Is.EqualTo(mappings));
                Assert.That(nativeCount, Is.EqualTo(live));
                rows.Add($"{stage},{pairCount},{reverseCount},{nativeCount}");
            };
            try
            {
                a = EditorSceneManager.NewPreviewScene();
                b = EditorSceneManager.NewPreviewScene();
                var texture = Keep(new Texture2D(8, 8));
                for (int i = 0; i < 2; i++)
                {
                    var source = Keep(Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(.5f, .5f), 32, 0, SpriteMeshType.FullRect));
                    source.name = "DebtSpecies" + i; sources.Add(source);
                    foreach (int cut in new[] { 0, 1 })
                    {
                        Assert.That(FishWaterlineCut.TrySplit(source, cut, out Sprite above, out Sprite below), Is.True);
                        created.Add(above); created.Add(below);
                        Assert.That(FishWaterlineCut.SourceOf(above), Is.SameAs(source));
                    }
                }
                check("two_sources_two_rows", 4, 8, 8);
                Assert.That(FishWaterlineCut.TrySplit(sources[0], 0, out Sprite oldAbove, out Sprite oldBelow), Is.True);
                check("warm_revisit", 4, 8, 8);
                var draw = Host("DebtDrawnHalf").AddComponent<SpriteRenderer>();
                SceneManager.MoveGameObjectToScene(draw.gameObject, b);
                draw.sprite = oldBelow;
                EditorSceneManager.ClosePreviewScene(a); a = default;
                check("scene_closed_other_scene_holds_half", 4, 8, 8);
                Object.DestroyImmediate(oldAbove);
                Assert.That(FishWaterlineCut.TrySplit(sources[0], 0, out Sprite replacement, out Sprite replacementBelow), Is.True);
                created.Add(replacement); created.Add(replacementBelow);
                check("one_half_destroyed_pair_recreated", 4, 10, 9);
                Assert.That(draw.sprite, Is.SameAs(oldBelow));
                Assert.That(oldBelow != null, Is.True);
                Assert.That(FishWaterlineCut.SourceOf(oldBelow), Is.SameAs(sources[0]));
                var reloaded = Keep(Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(.5f, .5f), 32, 0, SpriteMeshType.FullRect));
                reloaded.name = sources[0].name;
                Assert.That(FishWaterlineCut.TrySplit(reloaded, 0, out Sprite reloadAbove, out Sprite reloadBelow), Is.True);
                created.Add(reloadAbove); created.Add(reloadBelow);
                Assert.That(reloadAbove, Is.Not.SameAs(replacement));
                check("same_name_new_source_identity", 5, 12, 11);
                Object.DestroyImmediate(sources[1]);
                check("source_destroyed_keys_retained", 5, 12, 11);
                Assert.That(FishWaterlineCut.TrySplit(sources[0], -4, out _, out _), Is.False);
                Assert.That(FishWaterlineCut.TrySplit(sources[0], 4, out _, out _), Is.False);
                check("boundary_rows_do_not_add", 5, 12, 11);
            }
            finally
            {
                // Test-owned entries only; never clear a process cache that another fixture populated.
                foreach (object key in halves.Keys.Cast<object>().Where(k => !originalKeys.Contains(k)).ToArray()) halves.Remove(key);
                foreach (object key in reverse.Keys.Cast<object>().Where(k => !originalReverse.Contains(k)).ToArray()) reverse.Remove(key);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (a.IsValid() && a.isLoaded) EditorSceneManager.ClosePreviewScene(a);
                if (b.IsValid() && b.isLoaded) EditorSceneManager.ClosePreviewScene(b);
                foreach (Sprite sprite in created) if (sprite != null) Object.DestroyImmediate(sprite);
            }
            Assert.That(halves.Keys.Cast<object>(), Is.EquivalentTo(originalKeys));
            Assert.That(reverse.Keys.Cast<object>(), Is.EquivalentTo(originalReverse));
            File.WriteAllLines(Path.Combine(Output, "fish-cache.csv"), rows);
            Debug.Log(string.Join("\n", rows));
        }
    }
}
