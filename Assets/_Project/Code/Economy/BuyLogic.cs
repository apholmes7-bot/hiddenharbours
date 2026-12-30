namespace HiddenHarbours.Economy
{
    /// <summary>What a buy-screen row sells (which vendor seam Confirm invokes).</summary>
    public enum BuyRowKind
    {
        /// <summary>A boat purchase (<see cref="Shipwright"/>.TryBuy).</summary>
        Boat,
        /// <summary>A repair on an owned-but-damaged boat (<see cref="Shipwright"/>.TryRepair).</summary>
        BoatRepair,
        /// <summary>A gear purchase (<see cref="GearShop"/>.TryBuy).</summary>
        Gear,
        /// <summary>A licence purchase (<see cref="LicenseVendor"/>.TryBuy).</summary>
        License,
        /// <summary>A pot purchase (<see cref="PotShop"/>.TryBuy) — counted stock, always re-buyable.
        /// Appended (the enum is a shipped contract; earlier values never shift).</summary>
        Pot,
        /// <summary>A bait purchase by the lot (<see cref="BaitShop"/>.TryBuy) — counted, always re-buyable.
        /// Appended (the enum is a shipped contract; earlier values never shift).</summary>
        Bait,
        /// <summary>A consumable supply purchase (<see cref="SupplyShop"/>.TryBuy) — ice today, §7.3's lids
        /// next; counted, always re-buyable. Appended.</summary>
        Supply,
        /// <summary>A helm-instrument purchase (<see cref="InstrumentShop"/>.TryBuy) — fitted to the boat
        /// you are aboard, so "owned" is PER HULL. Appended.</summary>
        Instrument
    }

    /// <summary>
    /// The resolved state of one buy-screen row: what action it offers, at what effective price, and
    /// whether the player may take it. Pure value type — no Unity, fully EditMode-testable.
    /// </summary>
    public readonly struct BuyQuote
    {
        /// <summary>Which vendor action this row performs on Confirm.</summary>
        public readonly BuyRowKind Kind;
        /// <summary>Effective ₲ for the action (the REPAIR cost on a <see cref="BuyRowKind.BoatRepair"/> row).</summary>
        public readonly int Price;
        /// <summary>Already own/hold it — nothing left to buy at this row.</summary>
        public readonly bool Owned;
        /// <summary>The player's money covers <see cref="Price"/> (only meaningful when not owned).</summary>
        public readonly bool Affordable;

        /// <summary>Items on the shelf this row comes off, or <see cref="NotCounted"/> when the row is not
        /// counted (gear, licences, a store with no shelves). Store sold-out slice.</summary>
        public readonly int OnShelf;

        /// <summary><see cref="OnShelf"/> for a row no shelf counts.</summary>
        public const int NotCounted = -1;

        /// <summary>The row is counted and its shelf is empty: nothing to sell, whatever the purse.</summary>
        public bool SoldOut => OnShelf == 0;

        /// <summary>The seller holds the sale back for now, whatever the purse: no hull but the dory on the slip
        /// is sold while the game keeps the player's boat out of the world (<see cref="Shipwright.HoldsBack"/>).</summary>
        public readonly bool HeldBack;

        /// <summary>True iff Confirm should be enabled: not already owned, affordable, on the shelf, and not
        /// held back.</summary>
        public bool CanBuy => !Owned && Affordable && !SoldOut && !HeldBack;

        public BuyQuote(BuyRowKind kind, int price, bool owned, bool affordable, int onShelf = NotCounted,
                        bool heldBack = false)
        {
            Kind = kind; Price = price; Owned = owned; Affordable = affordable; HeldBack = heldBack;
            OnShelf = onShelf < 0 ? NotCounted : onShelf;
        }

        /// <summary>The same quote, counted against a shelf holding <paramref name="onShelf"/> items.</summary>
        public BuyQuote OnShelfOf(int onShelf) => new BuyQuote(Kind, Price, Owned, Affordable, onShelf, HeldBack);
    }

    /// <summary>
    /// The pure affordability/state rules behind the buy screen (VS-16 ui-ux side). The screen renders
    /// these quotes and routes Confirm to the vendors' existing seams — it never re-implements purchase
    /// economics (those stay in <see cref="Shipwright"/>/<see cref="GearShop"/>/<see cref="LicenseVendor"/>,
    /// which remain the single owners of TrySpend + events). Static, no Unity state → EditMode-testable.
    /// </summary>
    public static class BuyLogic
    {
        /// <summary>Quote a gear offer: owned gear shows as owned; otherwise gate on money.</summary>
        public static BuyQuote Gear(int price, int money, bool owned)
            => new BuyQuote(BuyRowKind.Gear, price, owned, money >= price);

        /// <summary>Quote the player's contribution. An eligible first-licence recovery covers only
        /// the shortfall at the counter, never credits the purse, and never discounts an affordable buy.</summary>
        public static BuyQuote License(int fee, int money, bool held, bool recoverFee = false)
        {
            int price = !held && recoverFee && money >= 0 && money < fee ? money : fee;
            return new BuyQuote(BuyRowKind.License, price, held, price >= 0 && money >= price);
        }

        /// <summary>Quote a pot offer: pots are counted, repeatable stock — the row is NEVER "owned out"
        /// (you can always buy another), so the only gate is money.</summary>
        public static BuyQuote Pot(int price, int money)
            => new BuyQuote(BuyRowKind.Pot, price, owned: false, affordable: money >= price);

        /// <summary>Quote a bait lot: bait is consumable, counted stock — never "owned out", so the only
        /// gate is money. <paramref name="lotPrice"/> is the whole lot (unit price × lot size).</summary>
        public static BuyQuote Bait(int lotPrice, int money)
            => new BuyQuote(BuyRowKind.Bait, lotPrice, owned: false, affordable: money >= lotPrice);

        /// <summary>Quote a consumable supply (ice): counted stock, never "owned out" — the only gate is
        /// money. Buying more ice when you already have some is the normal case, not a refusal.</summary>
        public static BuyQuote Supply(int price, int money)
            => new BuyQuote(BuyRowKind.Supply, price, owned: false, affordable: money >= price);

        /// <summary>Quote a helm instrument. Unlike gear, "owned" is asked of ONE HULL — the boat the
        /// player is aboard — so the same unit can be bought again for the next boat. With no boat to fit
        /// it to the row shows unaffordable rather than owned: there is nothing to buy it FOR, and the
        /// vendor would refuse anyway.</summary>
        public static BuyQuote Instrument(int price, int money, bool ownedByThisHull, bool hasHull)
            => new BuyQuote(BuyRowKind.Instrument, price, ownedByThisHull, hasHull && money >= price);

        /// <summary>
        /// Quote a boat offer through its whole life:
        /// not owned → BUY at <paramref name="price"/>; owned + damaged + unrepaired → REPAIR at
        /// <paramref name="repairCost"/> (the St Peters dory flow); owned and usable → owned, nothing to buy.
        /// <paramref name="heldBack"/> stops the BUY only.
        /// </summary>
        public static BuyQuote Boat(int price, int repairCost, int money,
            bool owned, bool startsDamaged, bool repaired, bool heldBack = false)
        {
            if (!owned)
                return new BuyQuote(BuyRowKind.Boat, price, owned: false, affordable: money >= price,
                                    heldBack: heldBack);
            if (startsDamaged && !repaired)
                return new BuyQuote(BuyRowKind.BoatRepair, repairCost, owned: false, affordable: money >= repairCost);
            return new BuyQuote(BuyRowKind.Boat, price, owned: true, affordable: money >= price);
        }
    }
}
