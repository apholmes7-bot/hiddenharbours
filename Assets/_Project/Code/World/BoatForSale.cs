using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The signs beside the boats that are for sale (<see cref="BoatForSaleDef"/>), and the sale itself. A sign stands
    /// while his save does not own her. Pressing it asks first, in the small list with its heading, and "No" comes
    /// first; the words of the question are those of a home that is bought. She stays where she lies: he walks up to her
    /// and steps aboard.
    ///
    /// <para>A race that lends boats asks <see cref="IsHis"/>: an owner sails his own, others borrow one.</para>
    /// </summary>
    public sealed class BoatForSale : MonoBehaviour, IInteractable
    {
        private const float FullCircle = 360f;
        private const int No = 0, Yes = 1;

        private readonly InteractChoiceList _rows = new InteractChoiceList();
        private BoatQuestion _question;
        private GameObject _sign;
        private string _region;
        private string _words = "";

        public BoatForSaleDef Sale { get; private set; }

        /// <summary>Is the sign up, here and now?</summary>
        public bool IsShown => _sign != null && _sign.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            foreach (BoatForSaleDef sale in Resources.LoadAll<BoatForSaleDef>(BoatForSaleDef.ResourcesFolder))
            {
                if (sale.ValidationError() is string wrong)
                {
                    Debug.LogError($"[BoatForSale] {sale.name}: {wrong}", sale);
                    continue;
                }
                var host = new GameObject("BoatForSale_" + sale.BoatId) { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(host);
                host.AddComponent<BoatForSale>().Configure(sale);
            }
        }

        public void Configure(BoatForSaleDef sale)
        {
            Sale = sale;
            _words = sale != null ? sale.SignWords : "";
            Refresh();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RegionReported>(OnRegion);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            Interactables.Register(this);
            Refresh();
        }

        private void OnDisable()
        {
            Interactables.Unregister(this);
            EventBus.Unsubscribe<RegionReported>(OnRegion);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
        }

        public void OnRegion(RegionReported now)
        {
            _region = now.RegionId;
            Refresh();
        }

        private void OnGameLoaded(GameLoaded _) => Refresh();

        private void Refresh()
        {
            bool up = Sale != null && _region == Sale.RegionId && !IsHis(Sale, GameServices.Save);
            if (up && _sign == null)
            {
                _sign = new GameObject("ForSaleSign");
                _sign.transform.SetParent(transform, false);
                _sign.transform.position = Sale.SignAt;
                GroundPropPresentation.Service?.Dress(_sign, Sale.Sign, default);
            }
            if (_sign != null && _sign.activeSelf != up) _sign.SetActive(up);
        }

        // ---- the sale ----------------------------------------------------------------------------------

        public static bool IsHis(BoatForSaleDef sale, ISaveService save) =>
            sale != null && save?.Current?.OwnedBoats != null && save.Current.OwnedBoats.Contains(sale.BoatId);

        /// <summary>Money for the boat, in one write. False when she is his already, or he has too little.</summary>
        public static bool TryBuy(BoatForSaleDef sale, ISaveService save, IWallet wallet)
        {
            if (sale == null || save?.Current == null || wallet == null || IsHis(sale, save)) return false;
            return save.InOneWrite(() =>
            {
                if (!wallet.TrySpend(sale.Price)) return false;
                SaveData data = save.Current;
                (data.OwnedBoats ??= new List<string>()).Add(sale.BoatId);
                data.RepairedBoats ??= new List<string>();
                if (!data.RepairedBoats.Contains(sale.BoatId)) data.RepairedBoats.Add(sale.BoatId);
                EventBus.Publish(new BoatPurchased(sale.BoatId, sale.Price,
                    new TradeCounterparty(sale.SellerNpcId, sale.Id, null), keepsHerPlace: true));
                save.Save();
                return true;
            });
        }

        // ---- the sign ----------------------------------------------------------------------------------

        public string Id => Sale != null ? Sale.Id : string.Empty;
        public string VerbLabel => _words;
        public Vector2 WorldPosition => Sale != null ? Sale.SignAt : Vector2.zero;
        public float ReachMeters => Sale != null ? Sale.ReachMeters : 0f;
        public int Priority => InteractPriority.Fixture;
        public InteractContext Contexts => InteractContext.OnFoot;
        public bool RequiresFacing => false;
        public bool IsAvailable => isActiveAndEnabled && IsShown && !IsHis(Sale, GameServices.Save);

        public void Interact(in InteractActor actor)
        {
            if (!IsAvailable) return;
            IWallet wallet = GameServices.Wallet;
            if (wallet == null) return;
            if (wallet.Money < Sale.Price)
            {
                EventBus.Publish(new DevNotice(
                    $"{Sale.DisplayName}: {MoneyFormat.Balance(Sale.Price)}. You have {MoneyFormat.Balance(wallet.Money)}."));
                return;
            }
            _question ??= new BoatQuestion(this);
            _rows.BuildActionsOf(_question, _question.ActionCount);
            InteractChooser.OpenUnregistered(_rows, actor, FullCircle, QuestionFor(Sale));
        }

        public static string QuestionFor(BoatForSaleDef sale) => $"{sale.DisplayName}: {sale.BuyWords}?";

        private void Buy()
        {
            if (!TryBuy(Sale, GameServices.Save, GameServices.Wallet)) return;
            Refresh();
            EventBus.Publish(new DevNotice($"{Sale.DisplayName} is yours."));
        }

        private sealed class BoatQuestion : IInteractable, IMultiActionInteractable
        {
            private readonly BoatForSale _sign;

            public BoatQuestion(BoatForSale sign) => _sign = sign;

            public string Id => _sign.Id;
            public string VerbLabel => ActionLabel(No);
            public Vector2 WorldPosition => _sign.WorldPosition;
            public float ReachMeters => _sign.ReachMeters;
            public int Priority => _sign.Priority;
            public InteractContext Contexts => _sign.Contexts;
            public bool RequiresFacing => false;
            public bool IsAvailable => _sign != null && _sign.IsAvailable;
            public int ActionCount => 2;
            public string ActionLabel(int index) => index == Yes ? $"Yes, {_sign.Sale.BuyWords}" : "No";
            public bool ActionAvailable(int index) => index == No || index == Yes;
            public void Interact(in InteractActor actor) => Interact(actor, No);
            public void Interact(in InteractActor actor, int index) { if (index == Yes) _sign.Buy(); }
        }
    }
}
