using UnityEngine;
using UnityEngine.Events;
using HiddenHarbours.Core;

namespace HiddenHarbours.Economy
{
    /// <summary>
    /// The wharf sell interaction: the interactable point at Nine Mile Creek that closes the
    /// catch→sell loop (P4 "Earn It, Then Automate It"). It hands the dory's hold to the
    /// <see cref="FishBuyer"/>, which prices the batch at the current pre-glut market, pays the
    /// wallet, registers the sales (so future prices drop), and raises <c>CatchSold</c>.
    ///
    /// <para><c>CatchSold</c> (raised by <see cref="FishBuyer"/>) is the cross-module signal the HUD
    /// payout toast (ui-ux, VS-17/18) subscribes to — economy never references the UI module. The
    /// <c>_onSold</c> UnityEvent is an inspector-level hook so a designer can bind a local reaction
    /// (a sound, a particle) without code. The actual player-facing payout UI/toast is ui-ux's job
    /// (handoff per coordination §7) — no UI is built here.</para>
    /// </summary>
    public class WharfSellPoint : MonoBehaviour
    {
        [Tooltip("The buyer that prices and pays out the hold (on the Wharf).")]
        [SerializeField] private FishBuyer _buyer;
        [Tooltip("A GameObject carrying an IHold (the dory's ShipHold).")]
        [SerializeField] private GameObject _holdProvider;
        [Tooltip("A GameObject carrying an IWallet (the player's PlayerWallet).")]
        [SerializeField] private GameObject _walletProvider;

        [Tooltip("Inspector hook fired with the ₲ payout on a successful sale (UI can bind this later).")]
        [SerializeField] private UnityEvent<int> _onSold;

        [Tooltip("A buy-only counter's own seller id (seller.snake_case), for a counter with no vendor standing on it, so " +
                 "a conversation's sell row can name it. Leave empty where vendors stand: their _sellerId already names this " +
                 "counter.")]
        [SerializeField] private string _buyOnlySellerId = "";
        [Tooltip("The delivered pail (owner ruling 2026-11-11): the counter sale reads the container in the player's hands, " +
                 "never the hold provider. Empty hands sell nothing, and the provider's hold is never touched.")]
        [SerializeField] private bool _sellsWhatIsCarried;

        /// <summary>This counter's own seller id, or empty where vendors on the same GameObject name it.</summary>
        public string BuyOnlySellerId => _buyOnlySellerId;

        /// <summary>True for delivery-only counters that must never read the wired provider.</summary>
        public bool SellsWhatIsCarried => _sellsWhatIsCarried;

        private IHold _hold;
        private IWallet _wallet;

        /// <summary>The ₲ paid by the most recent sale (0 if the last attempt sold nothing).</summary>
        public int LastPayout { get; private set; }

        /// <summary>
        /// How many units left the hold in the most recent sale (0 if it sold nothing).
        ///
        /// <para><b>This, not <see cref="LastPayout"/>, is what says a sale happened.</b> A lot can price
        /// at ₲0 — a glutted market, a species nobody wants — and "she took it and gave you nothing"
        /// is a different thing to say than "your pail is empty". The clerk's sell row needs to tell them
        /// apart.</para>
        /// </summary>
        public int LastUnitsSold { get; private set; }

        private void Awake()
        {
            // A counter that sells what is carried never resolves the provider, so no path through it can
            // reach the boat's hold from the wharf (ADR 0055 §1: no remote inventory pull).
            if (!_sellsWhatIsCarried)
            {
                if (_holdProvider != null) _hold = _holdProvider.GetComponent<IHold>();
                if (_hold == null)
                    Debug.LogWarning("[Wharf] No IHold found on the hold provider.", this);
            }

            if (_walletProvider != null) _wallet = _walletProvider.GetComponent<IWallet>();
            if (_wallet == null)
                Debug.LogWarning("[Wharf] No IWallet found on the wallet provider.", this);
        }

        /// <summary>
        /// The no-arg interaction entrypoint (what dev input / the future Interact intent calls).
        /// VS-18: opens the <see cref="SellScreen"/> (choose a species + quantity, marginal pricing)
        /// instead of instant-selling the whole hold. The instant batch sale stays available via the
        /// <see cref="Sell(IHold, IWallet)"/> seam (tests/automation); returns 0 here because the
        /// payout now happens through the screen, not synchronously.
        /// </summary>
        public int Sell()
        {
            if (_hold == null || _wallet == null) return 0;
            if (_hold.UsedUnits == 0)
            {
                Debug.Log("[Wharf] Hold's empty — nothing to sell.");
                return 0;
            }
            SellScreen.Open(_hold, _wallet);
            return 0;
        }

        /// <summary>
        /// Core sell seam (testable): guards inputs, delegates the economics to the buyer, surfaces
        /// the payout via <see cref="LastPayout"/> and the <c>_onSold</c> hook. Returns total ₲ paid.
        /// </summary>
        public int Sell(IHold hold, IWallet wallet)
        {
            if (_buyer == null)
            {
                Debug.LogWarning("[Wharf] No buyer wired — can't sell.", this);
                return 0;
            }
            if (hold == null || wallet == null) return 0;

            if (hold.UsedUnits == 0)
            {
                Debug.Log("[Wharf] Hold's empty — nothing to sell.");
                return 0;
            }

            int before = hold.UsedUnits;
            int paid = _buyer.SellAll(hold, wallet);
            LastPayout = paid;
            LastUnitsSold = Mathf.Max(0, before - hold.UsedUnits);
            Debug.Log($"[Wharf] Sold the hold for ₲{paid}.");
            if (paid > 0) _onSold?.Invoke(paid);
            return paid;
        }

        /// <summary>The conversation sells everything brought to this buyer, in one transaction.</summary>
        public int SellOverTheCounter() => SellOverTheCounter(false, out _);

        public int QuoteOverTheCounter(out int units) => SellOverTheCounter(true, out units);

        private int SellOverTheCounter(bool preview, out int units)
        {
            units = 0;
            if (!preview) LastPayout = LastUnitsSold = 0;
            if (_buyer == null || _wallet == null) return 0;

            // HandSlots permits one container and one loose catch. Include the belt at the
            // store, but never follow a delivery-only counter's proxy back to the boat.
            ICarrier hands = GameServices.Hands;
            using var deferred = preview ? null : GameServices.Save?.DeferWrites();
            int total = _buyer.TradeDelivery(CarriedHold.From(hands), _sellsWhatIsCarried ? null : _hold,
                                             hands as ICatchHands, _wallet, preview, out units);
            if (preview) return total;

            LastUnitsSold = units;
            LastPayout = total;
            if (total > 0) _onSold?.Invoke(total);
            return total;
        }
    }
}
