using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One paint job for one vehicle model: her material table in another colour, and nothing else.</b>
    /// The road-vehicle sibling of <see cref="HullPaintSchemeDef"/>, for the same reason that one exists.
    ///
    /// <para><b>Why a ramp table and not a mesh.</b> A rig mesh carries a material INDEX per vertex and
    /// resolves the colour at draw time from the def's ramp table, which each installed renderer uploads
    /// into its own ramp texture. So every scheme shares one mesh, one set of fittings and one draw call
    /// per part; a repaint is a ~1 KB table, never a second mesh.</para>
    ///
    /// <para><b>What is authored and what is baked.</b> The three <c>Rig*</c> fields are the authored
    /// choice (which of the rig's own harbour paints, which trim, how weathered). <see cref="Ramps"/> is
    /// BAKED from the rig by <c>VehiclePaintSchemeBaker</c> through the rig's own <c>makeMats</c>, filtered
    /// to the same materials and in the same order as <see cref="VehicleMeshDef.Ramps"/>. No ramp is typed
    /// by hand.</para>
    ///
    /// <para>⚠️ <see cref="Ramps"/> is POSITIONAL, and it repaints the body AND every fitting: a vehicle's
    /// wheels, doors and hood are baked off the same extraction as her body and carry the same table.
    /// <see cref="IsUsableFor(VehicleMeshDef)"/> gates on the mesh id and the arity, and the renderer
    /// falls back to the def's own ramps rather than draw a shifted table.</para>
    /// </summary>
    public class VehiclePaintSchemeDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (CLAUDE.md §5): vehiclepaint.<model>_<scheme>.")]
        public string Id = "vehiclepaint.";

        [Tooltip("What the paint is called on the coast: 'Faded Red'.")]
        public string Label = "";

        [Header("What it repaints")]
        [Tooltip("The VehicleMeshDef.Id this table repaints ('vehiclemesh.dually_3500'). A table is only " +
                 "meaningful against the material list it was baked beside.")]
        public string VehicleMeshId = "";

        [Tooltip("The rig source (repo-relative), for provenance and re-bakes. Written by the baker.")]
        public string SourceRigPath = "";

        [Header("The choice (authored; read by the baker)")]
        [Tooltip("The rig's own BODY paint key ('white', 'red', 'sage', 'greyShingle' …).")]
        public string RigPaint = "";

        [Tooltip("The rig's own trim key where the rig has a trim option ('chrome', 'black'); empty keeps the " +
                 "rig's default. Rigs with a fixed trim ignore it, and the baker refuses a trim they do not read.")]
        public string RigTrim = "";

        [Tooltip("The rig's own weathering input, 0 (showroom) to 1 (worked hard). It greys and grimes the " +
                 "rig's ramps; it moves no face.")]
        [Range(0f, 1f)] public float RigWeather = 0.3f;

        [Tooltip("Optional: the scheme's own body paint ramp (#rrggbb, dark to light, as long as the rig's BODY " +
                 "ramps) for a colour the rig's BODY table does not hold. The baker lends it to the rig in place of " +
                 "RigPaint for this one bake, so the rig's own shading, weathering and trim still decide the table. " +
                 "Empty: RigPaint as the rig has it.")]
        public string[] RigPaintRamp = Array.Empty<string>();

        [Header("The paint (baked from the rig — never typed by hand)")]
        [Tooltip("The full material table, same shape and order as VehicleMeshDef.Ramps.")]
        public HullMeshDef.Ramp[] Ramps = Array.Empty<HullMeshDef.Ramp>();

        /// <summary>True when this table can stand in for <paramref name="def"/>'s: same mesh id, same number
        /// of materials, every ramp non-empty and within the facet shader's 16.</summary>
        public bool IsUsableFor(VehicleMeshDef def) => ExplainUnusableFor(def).Length == 0;

        /// <summary>True when this table can also stand in for a fitting's: the fittings are baked off the
        /// body's extraction, so a usable table has the fitting's arity too. Checked rather than assumed.</summary>
        public bool IsUsableFor(HullPropMeshDef fitting) =>
            fitting != null && fitting.Ramps != null && Ramps != null && Ramps.Length == fitting.Ramps.Length
            && RampsAreFilled();

        /// <summary>Why <see cref="IsUsableFor(VehicleMeshDef)"/> said no, for the log line the renderer prints
        /// before falling back. Empty when it said yes.</summary>
        public string ExplainUnusableFor(VehicleMeshDef def)
        {
            if (def == null) return "no vehicle mesh def";
            if (Ramps == null || Ramps.Length == 0) return $"'{Id}' has no ramps (not baked?)";
            if (Ramps.Length > 16) return $"'{Id}' has {Ramps.Length} ramps; the facet shader holds 16";
            if (def.Ramps == null || Ramps.Length != def.Ramps.Length)
                return $"'{Id}' has {Ramps.Length} ramps but '{def.Id}' has {def.Ramps?.Length ?? 0}; ramps match " +
                       "by index, so a mismatched table repaints the wrong materials. Re-bake it.";
            if (VehicleMeshId != def.Id) return $"'{Id}' was baked for '{VehicleMeshId}', not '{def.Id}'";
            if (!RampsAreFilled()) return $"'{Id}' has an empty ramp";
            return "";
        }

        bool RampsAreFilled()
        {
            for (int i = 0; i < Ramps.Length; i++)
                if (Ramps[i].Colors == null || Ramps[i].Colors.Length == 0) return false;
            return true;
        }
    }
}
