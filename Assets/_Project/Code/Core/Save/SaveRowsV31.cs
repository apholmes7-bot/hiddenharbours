using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One line of goods on a saved pallet</b> (save v31): the island good's stable id
    /// (<see cref="IslandGoodDef.Id"/>, <c>islandgood.snake_case</c>) and how many of its units.
    /// </summary>
    [Serializable]
    public sealed class PalletGoodsDto
    {
        /// <summary>The good's stable id.</summary>
        public string GoodId = "";

        /// <summary>How many of the good's own units.</summary>
        public float Units;

        public PalletGoodsDto() { }

        public PalletGoodsDto(string goodId, float units)
        {
            GoodId = goodId ?? "";
            Units = units;
        }
    }

    /// <summary>
    /// <b>One pallet the player has moved, as saved</b> (save v31). One row per pallet, once per world (a
    /// pallet is shared, not per player), keyed by the pallet's authored key in its scene
    /// (<see cref="ILiftable.LiftableId"/>), which is also how a load finds THAT pallet again.
    ///
    /// <para><b>Why it is saved.</b> Where a pallet was set down and what is on it are things the player did,
    /// so they cannot be recomputed from (world seed, game time) (rule 5). A pallet with no row stands where its
    /// scene put it, with its authored goods.</para>
    ///
    /// <para>v33 adds vehicle support. Fork lift is transient: a pallet still on a machine's forks
    /// when the game is saved is written at the spot the forks held it, and it comes back standing on the
    /// ground there. <see cref="KindId"/> is the pallet's kind (<c>pallet.*</c>); a row whose kind no longer
    /// matches the pallet under that key is ignored by the pallet. Nothing about the tide, the wind or the
    /// weather is kept.</para>
    /// </summary>
    [Serializable]
    public sealed class PalletRowDto
    {
        /// <summary>The pallet's authored key in its scene.</summary>
        public string PalletId = "";

        /// <summary>The pallet's kind (<c>pallet.*</c>).</summary>
        public string KindId = "";

        /// <summary>Where it stands, world metres (the centre of its footprint).</summary>
        public float X, Y;

        /// <summary>Its heading, degrees (z rotation, counter-clockwise, 0 = +y).</summary>
        public float Bearing;

        /// <summary>The goods on it, in its own line order.</summary>
        public List<PalletGoodsDto> Goods = new List<PalletGoodsDto>();

        // v33. Ground (0) or VehicleBed (2). X/Y/Bearing remain a world fallback.
        public int SupportKind;
        public string VehicleInstanceId = "";
        public string BayId = "";
        public string SlotId = "";
        public int Tier;
        public float LocalBearingDegrees;
    }

    /// <summary>
    /// <b>The pallet rows in the save</b> (v31, <see cref="SaveData.Pallets"/>). Static, stateless and
    /// null-safe (a null save reads as no rows and a write to it does nothing); the load repair lives here so
    /// the writer and the load agree.
    /// </summary>
    public static class PalletRows
    {
        /// <summary>The row for <paramref name="palletId"/>, or null.</summary>
        public static PalletRowDto Find(SaveData save, string palletId)
        {
            if (save?.Pallets == null || string.IsNullOrEmpty(palletId)) return null;
            for (int i = 0; i < save.Pallets.Count; i++)
                if (save.Pallets[i] != null && string.Equals(save.Pallets[i].PalletId, palletId, StringComparison.Ordinal))
                    return save.Pallets[i];
            return null;
        }

        /// <summary>Put <paramref name="row"/> in the save, replacing any row with its pallet id (in place, so
        /// the rows keep their order). A row with no pallet id is not written.</summary>
        public static void Write(SaveData save, PalletRowDto row)
        {
            if (save == null || row == null || string.IsNullOrEmpty(row.PalletId)) return;
            save.Pallets ??= new List<PalletRowDto>();
            for (int i = 0; i < save.Pallets.Count; i++)
            {
                if (save.Pallets[i] == null ||
                    !string.Equals(save.Pallets[i].PalletId, row.PalletId, StringComparison.Ordinal)) continue;
                save.Pallets[i] = row;
                return;
            }
            save.Pallets.Add(row);
        }

        /// <summary>
        /// <b>The load repair</b>, asset-free and idempotent (called by <see cref="SaveMigration"/> at every
        /// load). A null row, a row with no pallet id or no kind, a non-finite spot or bearing, or a repeat of a
        /// pallet id already seen (the first wins) is dropped. A goods line with no good id, or a count that is
        /// not a finite number above zero, is dropped. Ids are never rewritten, finite values are never changed,
        /// and the remaining rows keep their order. A good id the goods table no longer has is the pallet's own
        /// business when it takes the row back.
        /// </summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.Pallets ??= new List<PalletRowDto>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < save.Pallets.Count; i++)
            {
                PalletRowDto r = save.Pallets[i];
                if (r == null || string.IsNullOrEmpty(r.PalletId) || string.IsNullOrEmpty(r.KindId) ||
                    !Finite(r.X) || !Finite(r.Y) || !Finite(r.Bearing) || !seen.Add(r.PalletId))
                {
                    save.Pallets.RemoveAt(i--);
                    continue;
                }
                if (r.SupportKind != (int)LoadSupportKind.VehicleBed ||
                    string.IsNullOrEmpty(r.VehicleInstanceId) || string.IsNullOrEmpty(r.BayId) ||
                    string.IsNullOrEmpty(r.SlotId) || r.Tier < 0 || !Finite(r.LocalBearingDegrees))
                {
                    r.SupportKind = 0;
                    r.VehicleInstanceId = r.BayId = r.SlotId = "";
                    r.Tier = 0;
                    r.LocalBearingDegrees = 0;
                }
                r.Goods ??= new List<PalletGoodsDto>();
                for (int g = r.Goods.Count - 1; g >= 0; g--)
                {
                    PalletGoodsDto line = r.Goods[g];
                    if (line == null || string.IsNullOrEmpty(line.GoodId) || !Finite(line.Units) || line.Units <= 0f)
                        r.Goods.RemoveAt(g);
                }
            }
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
