using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Economy
{
    /// <summary>
    /// <b>The old fisher takes his catch and pays for it</b> (owner ruling 2026-12-04: "You will return the
    /// catch to him and he pays you for the catch"). A conversation's hand-over row publishes
    /// <see cref="UnderLicenceHandOverRequested"/> with the container in the acting player's hands; this takes
    /// every animal in it that is the holder's catch (<see cref="UnderLicence.HolderOf(string,ILicenseService)"/>)
    /// and still sellable, pays the player his share, and reports the facts with
    /// <see cref="UnderLicenceHandOverReported"/> on the same publish. The holder speaks the words.
    ///
    /// <para><b>The price</b> is the going price of each animal: its base value, unglutted, times its
    /// freshness (<see cref="SpoilContext.ValueMultiplier"/>), times the arrangement's
    /// <see cref="UnderLicenceArrangementDef.PlayerShareOfPrice"/>, at least 1 a head (the
    /// <see cref="SellPricing.UnitPrice(int,float,float,float,float,float)"/> rule). He is not a market: nothing is
    /// glutted, and no <c>CatchSold</c> is raised, so a hand-over never counts as the player selling shellfish.</para>
    ///
    /// <para>Static with no scene presence, installed like <see cref="CounterSellDesk"/>: nothing to place in
    /// <c>StPeters.unity</c>. The wallet is the shared purse (<see cref="GameServices.Wallet"/>); the catch comes
    /// only from the container the acting player carried to him.</para>
    /// </summary>
    public static class UnderLicenceHandOver
    {
        private static bool _installed;

        /// <summary>True while the hand-over is listening (tests assert the install).</summary>
        public static bool IsInstalled => _installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            EventBus.Subscribe<UnderLicenceHandOverRequested>(OnRequested);
        }

        /// <summary>Stand it down (tests leave the bus as they found it).</summary>
        public static void Uninstall()
        {
            if (!_installed) return;
            _installed = false;
            EventBus.Unsubscribe<UnderLicenceHandOverRequested>(OnRequested);
        }

        private static void OnRequested(UnderLicenceHandOverRequested request)
        {
            UnderLicenceArrangementDef def = Find(request.ArrangementId, UnderLicence.All());
            int units = 0;
            int paid = def != null
                ? Settle(def, request.Carried, GameServices.Wallet, GameServices.Licenses, SpoilContext.Capture(), out units)
                : 0;
            EventBus.Publish(new UnderLicenceHandOverReported(request.ArrangementId, paid, units));
        }

        /// <summary>The arrangement with <paramref name="id"/>, or null.</summary>
        public static UnderLicenceArrangementDef Find(string id, IReadOnlyList<UnderLicenceArrangementDef> all)
        {
            if (string.IsNullOrEmpty(id) || all == null) return null;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i].Id == id) return all[i];
            return null;
        }

        /// <summary>What the holder pays for one animal of his catch.</summary>
        public static int PriceOf(in CatchItem item, UnderLicenceArrangementDef def, in SpoilContext spoil)
            => SellPricing.UnitPrice(item.BaseValue, item.SupplyElasticity, 0f, 1f, spoil.ValueMultiplier(item),
                                     def != null ? def.PlayerShareOfPrice : 0f);

        /// <summary>
        /// Take the holder's catch out of <paramref name="carried"/> and pay for it. Only animals of this
        /// arrangement's species that are the holder's (the wallet does not hold his licence) and have not gone
        /// off are taken; everything else stays, in order. Returns the coin paid; <paramref name="units"/> is
        /// how many he took. Nothing to take (or no wallet) changes nothing and pays 0.
        /// </summary>
        public static int Settle(UnderLicenceArrangementDef def, IHold carried, IWallet wallet,
                                 ILicenseService licences, in SpoilContext spoil, out int units)
        {
            units = 0;
            if (def == null || carried == null || wallet == null || carried.UsedUnits == 0) return 0;

            IReadOnlyList<CatchItem> items = carried.Items;
            var keep = new List<CatchItem>(items.Count);
            int total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                CatchItem it = items[i];
                bool his = def.CoversSpecies(it.SpeciesId)
                           && UnderLicence.HolderOf(it.SpeciesId, licences, new[] { def }) == def
                           && spoil.IsSellable(it);
                if (!his) { keep.Add(it); continue; }
                total += PriceOf(in it, def, in spoil);
                units++;
            }
            if (units == 0) return 0;

            carried.Clear();
            for (int i = 0; i < keep.Count; i++) carried.TryAdd(keep[i]);
            wallet.Add(total);
            return total;
        }
    }
}
