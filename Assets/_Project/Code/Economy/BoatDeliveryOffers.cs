using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Economy
{
    /// <summary>
    /// Answers <see cref="BoatDeliveries"/> from the boat offers on file. Listed or not makes no difference:
    /// a boat taken out of the book after she was sold still has her berth.
    /// </summary>
    public static class BoatDeliveryOffers
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Register() => BoatDeliveries.Lookup = BerthIdFor;

        /// <summary>The berth named by an offer for this hull, or empty. Loads the offers, so ask on a
        /// purchase or a load and never per frame.</summary>
        public static string BerthIdFor(string boatId)
        {
            foreach (ShipwrightOffer offer in CatalogSource.Boats())
                if (offer.BoatId == boatId && !string.IsNullOrEmpty(offer.DeliveryBerthId))
                    return offer.DeliveryBerthId;
            return "";
        }
    }
}