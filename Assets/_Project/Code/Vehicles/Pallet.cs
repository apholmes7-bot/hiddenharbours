using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>A pallet in the world, with goods on it</b> — the thing a machine's forks take, carry and set
    /// down. Its kind (footprint, pockets, capacity, tare) is a <see cref="PalletDef"/>; its contents are
    /// lines of island goods (<see cref="GoodsLine"/>: the economy's own goods table and units), and they
    /// stay on it however it is moved.
    ///
    /// <para><b>Saved once moved</b> (save v31, <c>Pallet.Saved.cs</c>): a pallet forks have lifted, or goods were
    /// loaded onto, writes where it stands and what is on it, and comes back there after a reload. An untouched
    /// pallet comes back as authored. Readers in other modules use it through
    /// <see cref="ILiftable"/> and <see cref="IGoodsLoad"/> and never name this class (rule 4).</para>
    ///
    /// <para><b>Drawn by <see cref="PalletPicture"/></b> (added with it): told whenever the goods, the
    /// support or the pose change, it picks the picture from the kind's look data (<see cref="PalletLook"/>).</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PalletPicture))]
    public sealed partial class Pallet : MonoBehaviour, ILiftable, IGoodsLoad
    {
        [SerializeField] private PalletDef _def;

        [Tooltip("This pallet's key in its scene, unique among the pallets present (not a Def id).")]
        [SerializeField] private string _key = "";

        [SerializeField] private List<GoodsLine> _goods = new List<GoodsLine>();

        private LoadSupportKind _support = LoadSupportKind.Ground;
        private float _liftMeters;
        private PalletPicture _picture;

        public PalletDef Def => _def;

        /// <summary>Height of the pallet's base above the ground, metres (0 standing on the ground).</summary>
        public float LiftMeters => _liftMeters;

        /// <summary>Set the kind and key before the pallet is enabled (builders and fixtures).</summary>
        public void Configure(PalletDef def, string key)
        {
            _def = def;
            _key = key ?? "";
            Changed();
            if (isActiveAndEnabled) RestoreFrom(GameServices.Save?.Current);
        }

        /// <summary>
        /// Load <paramref name="units"/> of <paramref name="good"/> onto the pallet. Refused, with nothing
        /// changed, when the result would be over the pallet's carrier capacity by weight or by volume, or
        /// when the pallet is not on the ground (goods are loaded and taken off standing).
        /// </summary>
        public bool TryLoad(IslandGoodDef good, float units)
        {
            if (good == null || units <= 0f || _def == null || _def.Carrier == null) return false;
            if (_support != LoadSupportKind.Ground) return false;
            MassVolume now = GoodsLoadMath.Total(this);
            double kg = now.MassKg + (double)units * GoodsLoadMath.KgPerUnit(good);
            double litres = now.VolumeLitres + (double)units * GoodsLoadMath.LitresPerUnit(good);
            if (!SupplyPlanMath.Fit(_def.Carrier, kg, litres).Fits) return false;

            for (int i = 0; i < _goods.Count; i++)
            {
                if (_goods[i].Good != good) continue;
                _goods[i] = new GoodsLine(good, _goods[i].Units + units);
                Changed();
                MarkMoved();
                return true;
            }
            _goods.Add(new GoodsLine(good, units));
            Changed();
            MarkMoved();
            return true;
        }

        // ---- ILiftable ------------------------------------------------------------------------------

        public string LiftableId => _key;
        public bool IsAlive => this != null;
        public Vector2 Position => transform.position;
        public float HeadingDegrees => transform.eulerAngles.z;
        public LiftableShape Shape => _def != null ? _def.Shape : default;
        public float GrossMassKg => (_def != null ? _def.TareKg : 0f) + (float)GoodsLoadMath.Total(this).MassKg;
        public LoadSupportKind Support => _support;

        public void SetSupport(LoadSupportKind support)
        {
            bool lifted = support != LoadSupportKind.Ground && _support == LoadSupportKind.Ground;
            _support = support;
            Changed();
            if (lifted || _moved) MarkMoved();   // a lift is the player's doing; a set-down writes the new spot
        }

        public void SetPose(Vector2 position, float headingDegrees, float liftMeters)
        {
            Transform t = transform;
            t.SetPositionAndRotation(new Vector3(position.x, position.y, t.position.z),
                                     Quaternion.Euler(0f, 0f, headingDegrees));
            _liftMeters = liftMeters;
            Changed();
        }

        /// <summary>Tell the picture (<see cref="PalletPicture"/>) the goods, support or pose moved.</summary>
        private void Changed()
        {
            if (_picture == null) _picture = GetComponent<PalletPicture>();
            if (_picture != null && _picture.enabled && gameObject.activeInHierarchy) _picture.Refresh();
        }

        // ---- IGoodsLoad -----------------------------------------------------------------------------

        public int LineCount => _goods.Count;
        public GoodsLine LineAt(int index) => _goods[index];

        private void OnEnable()
        {
            Liftables.Register(this);
            Changed();
            JoinSave();
        }

        private void OnDisable()
        {
            Liftables.Unregister(this);
            LeaveSave();
        }
    }
}
