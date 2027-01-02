using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A whole boat for sale where she lies</b>, with a sign ashore beside her: what she costs, who sells her and
    /// what the sign says. She lies at her home (a BoatHomeDef) before and after the sale. One asset
    /// per boat, in Resources/BoatsForSale. The words here are provisional until the owner has approved them.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Boat For Sale", fileName = "BoatForSale")]
    public sealed class BoatForSaleDef : ScriptableObject
    {
        public const string ResourcesFolder = "BoatsForSale";
        public const string PriceToken = "{price}";

        [Tooltip("Stable id, append-only (boat_sale.snake_case).")]
        public string Id = "boat_sale.example";

        [Tooltip("The hull that is sold (a BoatHullDef id). Her place is her BoatHome, which must say she lies there for sale.")]
        public string BoatId = "";

        [Tooltip("What she is called in the question and the answer.")]
        public string DisplayName = "";

        [Tooltip("The word for her in the question and the yes: buy WORD for the price.")]
        public string BoughtAs = "";

        [Tooltip("Who gets the money (an NpcDef id).")]
        public string SellerNpcId = "";

        [Tooltip("The price in coin.")]
        [Min(1)] public int Price = 1;

        [Tooltip("The region the sign stands in (a RegionDef id).")]
        public string RegionId = "";

        [Tooltip("The foot of the sign's post, in the region's own metres. Dry at every tide.")]
        public Vector2 SignAt;

        [Tooltip("The sign's picture, with its pivot at the foot of the post.")]
        public Sprite Sign;

        [Tooltip("What the sign says, shown to somebody who stands before it. Writes {price} where the price goes.")]
        [TextArea] public string SignText = "";

        [Tooltip("How far from the post he can read it, metres.")]
        [Min(0.5f)] public float ReachMeters = 2.5f;

        public string SignWords => (SignText ?? "").Replace(PriceToken, MoneyFormat.Balance(Price));

        /// <summary>"buy her for $480": the words the question and its yes share.</summary>
        public string BuyWords => $"buy {BoughtAs} for {MoneyFormat.Balance(Price)}";

        /// <summary>Null when it is whole; otherwise the first thing wrong.</summary>
        public string ValidationError()
        {
            if (Id == null || !Id.StartsWith("boat_sale.", StringComparison.Ordinal) || Id.Length <= 10) return "Expected a boat_sale.* id.";
            if (BoatId == null || !BoatId.StartsWith("boat.", StringComparison.Ordinal)) return "Expected a boat.* id.";
            if (SellerNpcId == null || !SellerNpcId.StartsWith("npc.", StringComparison.Ordinal)) return "Expected an npc.* seller.";
            if (RegionId == null || !RegionId.StartsWith("region.", StringComparison.Ordinal)) return "Expected a region.* id.";
            if (string.IsNullOrEmpty(DisplayName) || string.IsNullOrEmpty(SignText)) return "A name and the sign's words are needed.";
            if (string.IsNullOrWhiteSpace(BoughtAs)) return "The word for her in the question is needed.";
            if (Sign == null) return "No picture of the sign.";
            return Price > 0 ? null : "She costs nothing.";
        }
    }
}
