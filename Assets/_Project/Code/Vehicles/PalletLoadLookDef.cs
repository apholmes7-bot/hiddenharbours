using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>What a loaded pallet looks like</b>: the pictures a pallet wears when its goods are of the kinds
    /// listed here (a pallet of groceries, a cage of propane cylinders). One asset per look under
    /// <c>Data/Vehicles/Pallets/Looks/</c>, id <c>palletload.snake_case</c> (rule 2). A pallet kind names the
    /// looks it can wear and its wrapped fallback (<see cref="PalletDef.LoadLooks"/>,
    /// <see cref="PalletDef.WrappedLoadLook"/>); <see cref="PalletLook"/> picks one from the goods.
    ///
    /// <para><b>Frames are indexed by facing</b>, eight to a set, rig dir order: index d is the pallet turned
    /// d x 45 degrees counterclockwise from north (N, NW, W, SW, S, SE, E, NE), the same turn a
    /// <see cref="Pallet"/>'s <c>HeadingDegrees</c> carries. Every picture pivots on the ground at the
    /// pallet's centre.</para>
    /// </summary>
    [CreateAssetMenu(fileName = "PalletLoadLook", menuName = "Hidden Harbours/Pallet Load Look", order = 63)]
    public sealed class PalletLoadLookDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only: palletload.snake_case.")]
        public string Id = "palletload.unnamed";

        public string DisplayName = "Pallet load";

        [Tooltip("The island goods this look shows. A pallet wears it when every good on it is listed here. " +
                 "Empty for the wrapped fallback, which a pallet wears when no single look covers its goods.")]
        public IslandGoodDef[] Goods = Array.Empty<IslandGoodDef>();

        [Tooltip("The full pictures show once the goods fill at least this fraction of the pallet's carrier " +
                 "capacity (by weight or by volume, whichever is fuller); below it, the half pictures.")]
        [Range(0f, 1f)] public float FullFromFill = 0.5f;

        [Tooltip("Full load, one picture per facing in rig dir order: N, NW, W, SW, S, SE, E, NE.")]
        public Sprite[] FullFrames = Array.Empty<Sprite>();

        [Tooltip("Half load, one picture per facing in rig dir order: N, NW, W, SW, S, SE, E, NE.")]
        public Sprite[] HalfFrames = Array.Empty<Sprite>();

        /// <summary>True when <paramref name="goodId"/> is one of this look's goods (by stable id).</summary>
        public bool Shows(string goodId)
        {
            if (string.IsNullOrEmpty(goodId) || Goods == null) return false;
            for (int i = 0; i < Goods.Length; i++)
                if (Goods[i] != null && string.Equals(Goods[i].Id, goodId, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>The full or half frame set.</summary>
        public Sprite[] FramesFor(bool full) => full ? FullFrames : HalfFrames;
    }
}
