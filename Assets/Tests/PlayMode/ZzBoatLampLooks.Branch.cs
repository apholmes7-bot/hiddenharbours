using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The hooks of <see cref="ZzBoatLampLooks"/> that need the glow and the flush mounts: the glow's
    /// on/off for the cost A/B, and the island lobster boat with her sidelights on the hull and on the rack
    /// (measured here by the bake's own probe, on clones: no asset is written).</summary>
    public partial class ZzBoatLampLooks
    {
        BoatLampFittingSet _shippedSet;
        readonly StringBuilder _notes = new StringBuilder();

        partial void Restore()
        {
            if (_shippedSet != null) BoatLampFittingSet.Current = _shippedSet;
            BoatLampGlowLook.Current = null;
        }

        partial void SetGlow(bool on)
        {
            BoatLampGlowLook.Current = null;
            BoatLampGlowLook shipped = BoatLampGlowLook.Current;
            BoatLampGlowLook clone = Object.Instantiate(shipped);
            clone.hideFlags = HideFlags.HideAndDontSave;
            clone.Enabled = on;
            _spawned.Add(clone);
            BoatLampGlowLook.Current = clone;
        }

        partial void Notes(StringBuilder report) => report.Append(_notes);

        partial void UseIslandMount(string mount)
        {
#if UNITY_EDITOR
            if (_shippedSet == null) _shippedSet = BoatLampFittingSet.Current;
            var island = AssetDatabase.LoadAssetAtPath<HullMeshDef>(IslandLobsterMesh);
            var want = (BoatLampFittingSet.SidelightMount)Enum.Parse(typeof(BoatLampFittingSet.SidelightMount), mount);
            BoatLampFittingSet clone = Object.Instantiate(_shippedSet);
            clone.hideFlags = HideFlags.HideAndDontSave;
            _spawned.Add(clone);

            Type probe = Type.GetType("HiddenHarbours.Tools.RigBaking.SidelightMountProbe, HiddenHarbours.Tools.RigBaking.Editor");
            Type shapeType = probe?.GetNestedType("HullShape");
            if (probe == null || shapeType == null) { _notes.AppendLine("mount probe not found: no " + mount + " variant"); return; }
            object shape = shapeType.GetMethod("Of", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { island.Mesh });
            MethodInfo measure = probe.GetMethod("Measure", BindingFlags.Public | BindingFlags.Static);

            var mounts = new List<BoatLampFittingSet.FlushMount>();
            foreach (var m in _shippedSet.Mounts) if (m.HullId != island.Id) mounts.Add(m);
            for (int i = 0; i < island.Lamps.Length; i++)
            {
                HullLamp lamp = island.Lamps[i];
                if (!BoatLampFittingSet.IsSidelight(lamp.Kind) || !clone.TryFlushFor(lamp.Kind, out var flush)) continue;
                object r = measure.Invoke(null, new object[] { shape, lamp.Kind, lamp.RigLocalMetres, flush.BackHalfSizeMetres, want });
                Type rt = r.GetType();
                bool found = (bool)rt.GetField("Found").GetValue(r);
                var surface = (Vector3)rt.GetField("Surface").GetValue(r);
                var normal = ((Vector3)rt.GetField("Normal").GetValue(r)).normalized;
                string note = (string)rt.GetField("Note").GetValue(r);
                _notes.AppendLine($"island lobster {mount} {lamp.Kind}: found={found} surface={surface:F3} normal={normal:F2} ({note})");
                if (!found) continue;
                mounts.Add(new BoatLampFittingSet.FlushMount { HullId = island.Id, Row = i, Mount = want,
                    SurfaceMetres = surface, NormalMetres = normal, LensMetres = surface + normal * flush.BackMetres });
            }
            clone.Mounts = mounts.ToArray();
            BoatLampFittingSet.Current = clone;
#endif
        }
    }
}
