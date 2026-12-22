using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Economy
{
    /// <summary>
    /// Executes wharf sales for the sell screen (VS-18) at marginal, self-glutting prices — so the
    /// total the screen displays is exactly the coin the player receives. Reads supply from the live
    /// <see cref="Market"/>, pays the <see cref="IWallet"/>, removes the sold catch from the
    /// <see cref="IHold"/>, registers the glut (so future prices drop), and raises the existing
    /// <c>CatchSold</c> signal so the HUD payout flash / money readout react — no new events. Static
    /// with Core-contract inputs → EditMode-testable without the screen.
    ///
    /// <para><b>Freshness (M1 §7.3).</b> Every sale is freshness-aware: a unit's price is scaled by
    /// its own <see cref="SpoilContext.ValueMultiplier"/> (two units of one species can differ), and
    /// <see cref="SpoilContext.IsSellable"/> is a HARD gate applied <b>before</b> the pricing maths —
    /// <c>SellPricing.UnitPrice</c> floors every priced unit at 1₲, so the multiplier alone could
    /// never make rot worthless; refused units simply never reach the till. Spoiled catch stays in
    /// the hold (rubbish occupies space until dumped — the dispose verb is the escape). The public
    /// entry points capture the live context (<see cref="SpoilContext.Capture"/>); the explicit-
    /// context overloads exist so tests pin exact numbers without wiring services. Legacy items
    /// (SpoilPerDay 0) price bit-identically to the pre-freshness path.</para>
    ///
    /// <para><b>Where you sell matters (plan-to-m1 §7.5).</b> Every price also carries the outlet's
    /// <see cref="Market.PriceLevel"/> — what this buyer pays per unit before any glut. It is read once per
    /// sale (it is per-market, not per-category) and is the lever that makes the island general store pay
    /// less than Nine Mile Creek for the same bucket, from the very first unit. Demand alone could not do
    /// that: at zero supply the <c>S/D</c> term is 1 for every D.</para>
    ///
    /// <para>Distinct from <see cref="FishBuyer.SellAll"/>, which prices a whole batch at one pre-glut
    /// price (instant "sell the lot"). This path glutts within the sale so the player sees the price
    /// fall per unit — the wharf now opens this screen instead of the instant sale.</para>
    /// </summary>
    public static class SellService
    {
        /// <summary>
        /// The price level THIS seller gets at <paramref name="market"/>: the outlet's
        /// <see cref="Market.PriceLevel"/> (1 with no market) times the player's
        /// <see cref="TraitStat.SellPrice"/> factor (traits slice 1, Charismatic), read through the Core seam
        /// <see cref="GameServices.Traits"/>. The quote, the till and <see cref="Market.NextUnitPrice"/> all
        /// read this one value, so the screen still shows exactly the coin paid. With no traits the factor
        /// is exactly 1 and the level comes back untouched (bit-for-bit the old price). Only the acting
        /// player's trait applies; nothing stacks across players.
        ///
        /// <para>Needs slice 1: the factor is the trait x needs product from <see cref="CharacterFactors"/>,
        /// so selling in person while hungry or worn out fetches a little less (never below the config
        /// floor). This is the in-person till only; fed, rested and trait-less it is still exactly 1.</para>
        /// </summary>
        public static float SellerPriceLevel(Market market)
            => CharacterFactors.ApplyPlayer(market != null ? market.PriceLevel : 1f, TraitStat.SellPrice);

        /// <summary>
        /// <see cref="SellerPriceLevel(Market)"/> for one category, with the NPC fleet's landing factor
        /// (<see cref="Market.FleetPriceFactor"/>, plan slice S7) folded in. Exactly the per-outlet level
        /// wherever the fleet has no say (every market but Nine Mile Creek, or no landings), so those prices
        /// are bit-for-bit unchanged. The quote, the till and <see cref="Market.NextUnitPrice"/> all read it.
        /// </summary>
        public static float SellerPriceLevel(Market market, FishCategory category)
            => WithFleet(SellerPriceLevel(market), market, category);

        /// <summary>The per-outlet level times the fleet factor; untouched when the factor is exactly 1.</summary>
        private static float WithFleet(float level, Market market, FishCategory category)
        {
            if (market == null) return level;
            float fleet = market.FleetPriceFactor(category);
            return fleet == 1f ? level : level * fleet;
        }

        /// <summary>How many of <paramref name="speciesId"/> are in the hold (sellable or not).</summary>
        public static int CountOf(IHold hold, string speciesId)
        {
            if (hold == null || speciesId == null) return 0;
            int n = 0;
            var items = hold.Items;
            for (int i = 0; i < items.Count; i++)
                if (items[i].SpeciesId == speciesId) n++;
            return n;
        }

        /// <summary>How many of <paramref name="speciesId"/> a buyer would still take right now.</summary>
        public static int CountSellableOf(IHold hold, string speciesId, in SpoilContext spoil)
        {
            if (hold == null || speciesId == null) return 0;
            int n = 0;
            var items = hold.Items;
            for (int i = 0; i < items.Count; i++)
                if (items[i].SpeciesId == speciesId && MaySell(items[i], in spoil)) n++;
            return n;
        }

        /// <summary>How many units across the whole hold are RUBBISH — refused by every buyer, taking
        /// up space until dumped. The screen's "gone off" read and the dispose verb's count.</summary>
        public static int CountSpoiled(IHold hold, in SpoilContext spoil)
        {
            if (hold == null) return 0;
            int n = 0;
            var items = hold.Items;
            for (int i = 0; i < items.Count; i++)
                if (spoil.IsSpoiled(items[i])) n++;
            return n;
        }

        /// <summary>₲ that selling <paramref name="quantity"/> of <paramref name="speciesId"/> would pay
        /// right now — what the screen shows. Equals <see cref="SellSpecies(IHold,IWallet,Market,string,int)"/>'s
        /// payout for the same pre-sale state, so the displayed total is the coin received.</summary>
        public static int Quote(IHold hold, Market market, string speciesId, int quantity)
            => Quote(hold, market, speciesId, quantity, SpoilContext.Capture());

        /// <summary>The explicit-context <see cref="Quote(IHold,Market,string,int)"/> (tests pin numbers
        /// without service wiring). Walks the SAME sellable units in the SAME hold order the sale does.</summary>
        public static int Quote(IHold hold, Market market, string speciesId, int quantity, in SpoilContext spoil)
        {
            if (hold == null || speciesId == null) return 0;
            var items = hold.Items;
            float supply = 0f, demand = 1f;
            bool marketRead = false;
            // The outlet's price level is per-MARKET, not per-category, so it is read once (§7.5).
            float priceLevel = SellerPriceLevel(market);

            int total = 0;
            int taken = 0;
            for (int i = 0; i < items.Count && taken < quantity; i++)
            {
                CatchItem it = items[i];
                if (it.SpeciesId != speciesId || !MaySell(it, in spoil)) continue;
                if (!marketRead)
                {
                    supply = market != null ? market.SupplyOf(it.Category) : 0f;
                    demand = market != null ? market.DemandFor(it.Category) : 1f;
                    priceLevel = WithFleet(priceLevel, market, it.Category);   // one species = one category
                    marketRead = true;
                }
                total += SellPricing.MarginalPrice(it.BaseValue, it.SupplyElasticity, supply, taken,
                                                   demand, spoil.ValueMultiplier(it), priceLevel);
                taken++;
            }
            return total;
        }

        /// <summary>Sell <paramref name="quantity"/> of one species at marginal prices — sellable units
        /// only, in hold order. Returns ₲ paid (== <see cref="Quote(IHold,Market,string,int)"/> for the
        /// same pre-sale state). Removes exactly the sold units (spoiled ones STAY — rubbish is carried,
        /// not laundered), registers the glut, pays the wallet, raises one <c>CatchSold</c>.</summary>
        public static int SellSpecies(IHold hold, IWallet wallet, Market market, string speciesId, int quantity)
            => SellSpecies(hold, wallet, market, speciesId, quantity, SpoilContext.Capture());

        /// <summary>The explicit-context <see cref="SellSpecies(IHold,IWallet,Market,string,int)"/>.</summary>
        public static int SellSpecies(IHold hold, IWallet wallet, Market market, string speciesId,
                                      int quantity, in SpoilContext spoil)
        {
            if (hold == null || wallet == null || speciesId == null || quantity <= 0) return 0;

            var items = hold.Items;
            var keep = new List<CatchItem>(items.Count);
            float supply = 0f, demand = 1f;
            bool marketRead = false;
            float priceLevel = SellerPriceLevel(market);   // per-outlet, not per-category
            FishCategory soldCategory = default;   // read off the first sold unit (one species = one category)

            int total = 0;
            int sold = 0;
            int shellfishSold = 0;
            for (int i = 0; i < items.Count; i++)
            {
                CatchItem it = items[i];
                if (sold >= quantity || it.SpeciesId != speciesId || !MaySell(it, in spoil))
                {
                    keep.Add(it);
                    continue;
                }
                if (!marketRead)
                {
                    supply = market != null ? market.SupplyOf(it.Category) : 0f;
                    demand = market != null ? market.DemandFor(it.Category) : 1f;
                    soldCategory = it.Category;
                    priceLevel = WithFleet(priceLevel, market, it.Category);
                    marketRead = true;
                }
                total += SellPricing.MarginalPrice(it.BaseValue, it.SupplyElasticity, supply, sold,
                                                   demand, spoil.ValueMultiplier(it), priceLevel);
                sold++;
                if (it.Category == FishCategory.Shellfish) shellfishSold++;
            }
            if (sold == 0) return 0;

            Rebuild(hold, keep);
            if (market != null) market.RegisterSale(soldCategory, sold);
            wallet.Add(total);
            EventBus.Publish(new CatchSold(total, sold, default, shellfishSold));
            return total;
        }

        /// <summary>Sell every SELLABLE unit in the hold at marginal prices, self-glutting per category
        /// as it goes (two species of one category depress each other). Spoiled units stay in the hold —
        /// no buyer takes rubbish at any price. Returns ₲ paid; pays once; raises one <c>CatchSold</c>
        /// (only if anything actually sold).</summary>
        public static int SellAll(IHold hold, IWallet wallet, Market market)
            => SellAll(hold, wallet, market, SpoilContext.Capture());

        /// <summary>The explicit-context <see cref="SellAll(IHold,IWallet,Market)"/>.</summary>
        public static int SellAll(IHold hold, IWallet wallet, Market market, in SpoilContext spoil)
        {
            if (hold == null || wallet == null || hold.UsedUnits == 0) return 0;

            return TradeLot(hold, null, null, wallet, market, spoil, false, out _);
        }

        // One marginal curve, credit and CatchSold for the entire delivery. The preview follows
        // exactly the same order without changing custody, the market, or the player's purse.
        internal static int TradeLot(IHold carried, IHold provider, ICatchHands hands,
            IWallet wallet, Market market, SpoilContext spoil, bool preview, out int units)
        {
            var soldPerCategory = new Dictionary<FishCategory, int>();
            int grandTotal = 0, soldCount = 0;
            float priceLevel = SellerPriceLevel(market);

            void Price(CatchItem it)
            {
                float baseSupply = market != null ? market.SupplyOf(it.Category) : 0f;
                float demand = market != null ? market.DemandFor(it.Category) : 1f;
                soldPerCategory.TryGetValue(it.Category, out int already);
                grandTotal += SellPricing.MarginalPrice(it.BaseValue, it.SupplyElasticity, baseSupply,
                                                        already, demand, spoil.ValueMultiplier(it),
                                                        WithFleet(priceLevel, market, it.Category));
                soldPerCategory[it.Category] = already + 1;
                soldCount++;
            }

            void Include(IHold source)
            {
                if (source == null || source.UsedUnits == 0) return;
                var items = source.Items;
                var remove = source as IHoldRemove;
                // Older hold providers only expose Clear/TryAdd. Physical containers and the
                // belt support indexed removal so refused items never leave their own storage.
                var keep = !preview && remove == null ? new List<CatchItem>(items.Count) : null;
                for (int i = 0; i < items.Count; i++)
                {
                    CatchItem item = items[i];
                    if (!MaySell(item, in spoil)) { keep?.Add(item); continue; }
                    if (!preview && remove != null)
                    {
                        if (!remove.TryRemoveAt(i)) continue;
                        i--; // the next item shifted into this slot
                    }
                    Price(item);
                }
                if (keep != null && keep.Count != items.Count) Rebuild(source, keep);
            }

            if (hands != null && hands.TryPeekHand(out CatchItem loose) && MaySell(loose, in spoil)
                && (preview || hands.TryTakeFromHand(out loose)))
                Price(loose);
            Include(carried);
            if (!ReferenceEquals(carried, provider)) Include(provider);

            units = soldCount;
            if (preview || soldCount == 0) return grandTotal;
            if (market != null)
                foreach (var kv in soldPerCategory)
                    market.RegisterSale(kv.Key, kv.Value);

            wallet.Add(grandTotal);
            soldPerCategory.TryGetValue(FishCategory.Shellfish, out int shellfishSold);
            EventBus.Publish(new CatchSold(grandTotal, soldCount, default, shellfishSold));
            return grandTotal;
        }

        // ---- helpers ------------------------------------------------------------------------

        /// <summary>
        /// May a buyer take this unit? It must not have gone off (<see cref="SpoilContext.IsSellable"/>), and it
        /// must be the player's own: a catch held under someone else's licence (the old fisher's lobster,
        /// <see cref="UnderLicence"/>) is his, so no counter, shop, buyer or market takes it (owner ruling
        /// 2026-12-04). It stays in the container, priced at nothing, until it goes back to him.
        /// </summary>
        public static bool MaySell(in CatchItem item, in SpoilContext spoil)
            => spoil.IsSellable(item) && !UnderLicence.IsHoldersCatch(item.SpeciesId, GameServices.Licenses);

        // IHold exposes only Clear()/TryAdd() (no partial remove), so rebuild the hold with the
        // keepers: snapshot, clear, re-add. Cheap — holds are a handful of units.
        private static void Rebuild(IHold hold, List<CatchItem> keep)
        {
            hold.Clear();
            for (int i = 0; i < keep.Count; i++) hold.TryAdd(keep[i]);
        }
    }
}
