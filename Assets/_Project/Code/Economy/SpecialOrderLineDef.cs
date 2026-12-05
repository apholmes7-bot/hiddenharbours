using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace HiddenHarbours.Economy
{
    [CreateAssetMenu(menuName = "Economy/Special Order Line", fileName = "SpecialOrderLine")]
    public sealed class SpecialOrderLineDef : ScriptableObject
    {
        public string Id;
        public BaitDef Bait;
        public string SellerId;
        [Min(1)] public int DeliveryDays;
        [Min(1)] public int MaxOnOrder;

        /// <summary>No longer offered at the counter (its bait is now kept on the shelf). The asset and its id stay,
        /// because ids are append-only; a paid order for a retired line stays in the save, owed and marked for refund.</summary>
        [Tooltip("No longer offered. Keep the asset and its id; paid orders for it stay owed and are marked for refund.")]
        public bool Retired;

        public string ItemId => Bait == null ? null : Bait.Id;
        public int Price => Bait == null ? 0 : Bait.Price;

        public SpecialOrderLine BuildLine() => new SpecialOrderLine(
            Id, ItemId, SellerId, Price, DeliveryDays, MaxOnOrder);

        /// <summary>The lines a counter offers: every authored line that is not retired, in the given order.</summary>
        public static List<SpecialOrderLine> OfferedLines(IEnumerable<SpecialOrderLineDef> defs)
        {
            var offered = new List<SpecialOrderLine>();
            if (defs == null) return offered;
            foreach (var def in defs)
                if (def != null && !def.Retired) offered.Add(def.BuildLine());
            return offered;
        }
    }

    /// <summary>One immutable offer. Price and limit count individual delivered units.</summary>
    public sealed class SpecialOrderLine
    {
        public string Id { get; }
        public string ItemId { get; }
        public string SellerId { get; }
        public int Price { get; }
        public int DeliveryDays { get; }
        public int MaxOnOrder { get; }

        public SpecialOrderLine(string id, string itemId, string sellerId, int price,
            int deliveryDays, int maxOnOrder)
        {
            if (!StableId(id, "specialorder") || !StableId(itemId, "bait") || !StableId(sellerId, "seller")
                || price <= 0 || deliveryDays <= 0 || maxOnOrder <= 0)
                throw new ArgumentException("Order lines require stable ids and positive price, wait and limit.");
            Id = id; ItemId = itemId; SellerId = sellerId;
            Price = price; DeliveryDays = deliveryDays; MaxOnOrder = maxOnOrder;
        }

        private static bool StableId(string id, string prefix = null) => id != null
            && Regex.IsMatch(id, @"\A[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*\z")
            && (prefix == null || id.StartsWith(prefix + ".", StringComparison.Ordinal));
    }
}
