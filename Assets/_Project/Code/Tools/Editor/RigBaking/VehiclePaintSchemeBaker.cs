using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>Bakes the ramp table of every <see cref="VehiclePaintSchemeDef"/> from its vehicle's own rig</b> —
    /// the road-vehicle side of <see cref="HullPaintSchemeBaker"/>. Tables only: no mesh, no sheet.
    ///
    /// <para><b>What is authored and what is read.</b> A scheme asset names the rig's own BODY paint key, an
    /// optional trim key and a weathering value. Everything else comes out of the rig: its <c>makeMats</c> is
    /// called at <c>resolve(rest pose + paint + trim + weather)</c>, and the result is filtered to the SAME
    /// material names, in the SAME order, as the mesh bake's table (a fresh <see cref="RigMeshExtractor"/>
    /// extraction at the vehicle's own rest pose). So the table is index-compatible with the body and every
    /// fitting by construction, and a material a scheme lacks is a refusal, not a shifted ramp.</para>
    ///
    /// <para><b>Refusals that keep the rig from guessing.</b> The rigs fall back silently: an unknown paint key
    /// becomes the default paint (or throws, on the modern pickups), a trim key a rig does not read is
    /// ignored. Both are checked here against the rig's own <c>BODY</c> table and <c>resolve()</c> output.</para>
    ///
    /// <para><b>The A/B control.</b> The rig's table at its OWN rest pose (no overrides) is compared with the
    /// committed mesh def's ramps and the result logged: equal means a scheme equal to the default paint
    /// draws exactly today's vehicle.</para>
    /// </summary>
    public static class VehiclePaintSchemeBaker
    {
        /// <summary>One asset per scheme, one entity per file (rule 2).</summary>
        public const string SchemeFolder = "Assets/_Project/Data/Vehicles/PaintSchemes";

        [MenuItem("Hidden Harbours/Dev/3D Vehicles/Bake vehicle PAINT SCHEMES", priority = 231)]
        public static void BakeAll()
        {
            var log = new StringBuilder();
            int n = BakeAll(log);
            Debug.Log($"[VehiclePaintSchemeBaker] {n} scheme(s) baked.\n{log}");
        }

        /// <summary>Headless entry (-executeMethod). Exits 1 on any refusal.</summary>
        public static void BakeAllCli()
        {
            var log = new StringBuilder();
            try
            {
                int n = BakeAll(log);
                Debug.Log($"[VehiclePaintSchemeBaker] CLI OK: {n} scheme(s) baked.\n{log}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[VehiclePaintSchemeBaker] CLI FAILED\n{log}\n{e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Every scheme asset under <see cref="SchemeFolder"/>, sorted by path.</summary>
        public static List<VehiclePaintSchemeDef> LoadAll()
        {
            var list = new List<VehiclePaintSchemeDef>();
            if (!AssetDatabase.IsValidFolder(SchemeFolder)) return list;
            foreach (string guid in AssetDatabase.FindAssets("t:VehiclePaintSchemeDef", new[] { SchemeFolder }))
                list.Add(AssetDatabase.LoadAssetAtPath<VehiclePaintSchemeDef>(AssetDatabase.GUIDToAssetPath(guid)));
            list.Sort((a, b) => string.CompareOrdinal(AssetDatabase.GetAssetPath(a), AssetDatabase.GetAssetPath(b)));
            return list;
        }

        /// <summary>The fleet entry whose mesh id is <paramref name="meshId"/>.</summary>
        public static VehicleRigFleet.Vehicle FleetFor(string meshId)
        {
            foreach (VehicleRigFleet.Vehicle v in VehicleRigFleet.Vehicles)
                if (v.MeshId == meshId) return v;
            foreach (var working in WorkingRoadBake.Catalogue())
                if (working.MeshId == meshId) return working;
            throw new ArgumentException($"No vehicle in VehicleRigFleet bakes '{meshId}'.");
        }

        public static int BakeAll(StringBuilder log)
        {
            var schemes = LoadAll();
            int written = 0;
            foreach (var group in schemes.GroupBy(s => s.VehicleMeshId).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                VehicleRigFleet.Vehicle v = FleetFor(group.Key);
                var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(v.MeshAssetPath);
                if (mesh == null) throw new InvalidOperationException($"{group.Key}: no mesh def at {v.MeshAssetPath}.");

                using var rig = new RigPaintReader(v);
                bool ab = SameTable(rig.ReadTable(null, null, null), mesh.Ramps);
                log.AppendLine($"{v.Key}: {rig.Names.Length} materials [{string.Join(",", rig.Names)}]; the rig's own " +
                               $"rest table {(ab ? "EQUALS" : "DIFFERS FROM")} the committed mesh ramps");
                if (rig.Names.Length != mesh.Ramps.Length)
                    throw new InvalidOperationException(
                        $"{v.Key}: the rig resolves {rig.Names.Length} materials but the mesh def holds " +
                        $"{mesh.Ramps.Length}. Re-bake the mesh before its paint.");

                foreach (var s in group)
                {
                    s.Ramps = rig.ReadTable(s.RigPaint, s.RigTrim, s.RigWeather, s.RigPaintRamp);
                    s.SourceRigPath = v.ScriptPath;
                    EditorUtility.SetDirty(s);
                    written++;
                    bool lent = s.RigPaintRamp != null && s.RigPaintRamp.Length > 0;
                    log.AppendLine($"  {s.Id,-40} {s.RigPaint}{(lent ? "(own ramp)" : "")}" +
                                   $"{(string.IsNullOrEmpty(s.RigTrim) ? "" : "/" + s.RigTrim)} " +
                                   $"weather {s.RigWeather.ToString("0.00", CultureInfo.InvariantCulture)}" +
                                   (SameTable(s.Ramps, mesh.Ramps) ? "   [= the committed mesh ramps]" : ""));
                }
            }
            AssetDatabase.SaveAssets();
            return written;
        }

        /// <summary>True when two tables agree colour for colour, offset for offset and weight for weight.</summary>
        public static bool SameTable(HullMeshDef.Ramp[] a, HullMeshDef.Ramp[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].Offset != b[i].Offset || !Mathf.Approximately(a[i].DitherWeight, b[i].DitherWeight)) return false;
                Color32[] x = a[i].Colors, y = b[i].Colors;
                if (x == null || y == null || x.Length != y.Length) return false;
                for (int k = 0; k < x.Length; k++)
                    if (x[k].r != y[k].r || x[k].g != y[k].g || x[k].b != y[k].b || x[k].a != y[k].a) return false;
            }
            return true;
        }

        /// <summary>
        /// One vehicle's rig, loaded twice: once through the extractor (for the mesh bake's material names in
        /// order) and once with <c>makeMats</c> widened onto the global (for a table at any paint).
        /// </summary>
        public sealed class RigPaintReader : IDisposable
        {
            readonly IRigScriptHost _host;
            readonly string _g, _view;
            public readonly string[] Names;

            public RigPaintReader(in VehicleRigFleet.Vehicle v)
            {
                using (IRigScriptHost extract = RigScriptHostFactory.Create())
                {
                    RigMeshData data = RigMeshExtractor.ExtractFrom(extract, v.ScriptPath, v.GlobalName, hull: v.Extraction);
                    Names = data.Materials.Select(m => m.Name).ToArray();
                }

                _g = v.GlobalName;
                _view = string.IsNullOrEmpty(v.Extraction?.ViewOptions) ? v.RestPose : v.Extraction.ViewOptions;
                string source = File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, v.ScriptPath));
                _host = RigScriptHostFactory.Create();
                _host.Execute(RigMeshExtractor.WidenExportedLiteral(source, _g, new[] { "makeMats" }, v.ScriptPath));
                if (!_host.EvaluateBool($"typeof {_g} === 'object' && typeof {_g}.makeMats === 'function'"))
                    throw new InvalidOperationException($"{v.ScriptPath}: makeMats could not be reached on {_g}.");
            }

            /// <summary>
            /// The material table at the rest pose with <paramref name="paint"/>, <paramref name="trim"/> and
            /// <paramref name="weather"/> laid over it (each null = the rig's own default), in <see cref="Names"/>
            /// order.
            /// </summary>
            public HullMeshDef.Ramp[] ReadTable(string paint, string trim, float? weather)
                => ReadTable(paint, trim, weather, null);

            /// <summary>
            /// <see cref="ReadTable(string,string,float?)"/> with <paramref name="paintRamp"/> (when non-empty) lent
            /// to the rig's BODY table under a scratch key for this one read, in place of <paramref name="paint"/>.
            /// The ramp must be #rrggbb colours and exactly as long as <paramref name="paint"/>'s own ramp.
            /// </summary>
            public HullMeshDef.Ramp[] ReadTable(string paint, string trim, float? weather, string[] paintRamp)
            {
                if (paintRamp == null || paintRamp.Length == 0) return ReadTableCore(paint, trim, weather);
                if (string.IsNullOrEmpty(paint))
                    throw new InvalidOperationException($"{_g}: a paint ramp needs the RigPaint it stands in for.");
                if (!_host.EvaluateBool($"Object.prototype.hasOwnProperty.call({_g}.BODY,{Quote(paint)})"))
                    throw new InvalidOperationException($"{_g}: '{paint}' is not one of the rig's BODY paints.");
                int want = int.Parse(_host.EvaluateString($"String({_g}.BODY[{Quote(paint)}].length)"), CultureInfo.InvariantCulture);
                if (paintRamp.Length != want)
                    throw new InvalidOperationException($"{_g}: the paint ramp has {paintRamp.Length} colours; the rig's " +
                                                        $"'{paint}' has {want}.");
                foreach (string hex in paintRamp)
                {
                    try { ParseHex(hex); }
                    catch (FormatException e) { throw new InvalidOperationException($"{_g}: the paint ramp: {e.Message}", e); }
                }

                const string Lent = "__schemeRamp";
                _host.Execute($"{_g}.BODY[{Quote(Lent)}]=[{string.Join(",", paintRamp.Select(Quote))}];");
                try { return ReadTableCore(Lent, trim, weather); }
                finally { _host.Execute($"delete {_g}.BODY[{Quote(Lent)}];"); }
            }

            HullMeshDef.Ramp[] ReadTableCore(string paint, string trim, float? weather)
            {
                var over = new List<string>();
                if (!string.IsNullOrEmpty(paint))
                {
                    if (!_host.EvaluateBool($"Object.prototype.hasOwnProperty.call({_g}.BODY,{Quote(paint)})"))
                        throw new InvalidOperationException($"{_g}: '{paint}' is not one of the rig's BODY paints " +
                            $"({_host.EvaluateString($"Object.keys({_g}.BODY).join(',')")}); the rig would fall back silently.");
                    over.Add("paint:" + Quote(paint));
                }
                if (!string.IsNullOrEmpty(trim))
                {
                    if (!_host.EvaluateBool($"'trim' in {_g}.resolve({_view})"))
                        throw new InvalidOperationException($"{_g}: this rig has no trim option; '{trim}' would be ignored.");
                    over.Add("trim:" + Quote(trim));
                }
                if (weather.HasValue) over.Add("weather:" + weather.Value.ToString("R", CultureInfo.InvariantCulture));

                string names = "[" + string.Join(",", Names.Select(Quote)) + "]";
                string blob = _host.EvaluateString(
                    $"(function(){{var B=Object.assign({{}},{_view},{{{string.Join(",", over)}}});" +
                    $"var M={_g}.makeMats({_g}.resolve(B)),N={names},o=[];" +
                    "for(var i=0;i<N.length;i++){var m=M[N[i]];if(!m)throw new Error('no material '+N[i]);" +
                    "o.push((m.off||0)+'|'+m.ramp.join(',')+'|'+(m.dith==null?1:m.dith));}return o.join(';');})()");

                var ramps = new List<HullMeshDef.Ramp>();
                foreach (string part in blob.Split(';'))
                {
                    string[] f = part.Split('|');
                    if (f.Length != 3) throw new InvalidOperationException($"{_g}: '{part}' is not off|ramp|dith.");
                    ramps.Add(new HullMeshDef.Ramp
                    {
                        Colors = Array.ConvertAll(f[1].Split(','), ParseHex),
                        Offset = int.Parse(f[0], CultureInfo.InvariantCulture),
                        DitherWeight = float.Parse(f[2], CultureInfo.InvariantCulture),
                    });
                }
                if (ramps.Count != Names.Length || ramps.Count > 16)
                    throw new InvalidOperationException($"{_g}: {ramps.Count} ramps for {Names.Length} materials.");
                return ramps.ToArray();
            }

            public void Dispose() => _host?.Dispose();
        }

        static Color32 ParseHex(string hex)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#')
                throw new FormatException($"'{hex}' is not a #rrggbb colour.");
            return new Color32(Convert.ToByte(hex.Substring(1, 2), 16), Convert.ToByte(hex.Substring(3, 2), 16),
                               Convert.ToByte(hex.Substring(5, 2), 16), 255);
        }

        static string Quote(string s) => "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
    }
}
