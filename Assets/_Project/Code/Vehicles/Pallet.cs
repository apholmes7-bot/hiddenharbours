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
    /// <para><b>Session only.</b> Where a pallet stands and what is on it is not saved in this slice: a
    /// placed pallet comes back as authored on a reload. Readers in other modules use it through
    /// <see cref="ILiftable"/> and <see cref="IGoodsLoad"/> and never name this class (rule 4).</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Pallet : MonoBehaviour, ILiftable, IGoodsLoad
    {
        [SerializeField] private PalletDef _def;

        [Tooltip("This pallet's key in its scene, unique among the pallets present (not a Def id).")]
        [SerializeField] private string _key = "";

        [SerializeField] private List<GoodsLine> _goods = new List<GoodsLine>();

        private LoadSupportKind _support = LoadSupportKind.Ground;
        private float _liftMeters;

        public PalletDef Def => _def;

        /// <summary>Height of the pallet's base above the ground, metres (0 standing on the ground).</summary>
        public float LiftMeters => _liftMeters;

        /// <summary>Set the kind and key before the pallet is enabled (builders and fixtures).</summary>
        public void Configure(PalletDef def, string key)
        {
            _def = def;
            _key = key ?? "";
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
                return true;
            }
            _goods.Add(new GoodsLine(good, units));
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

        public void SetSupport(LoadSupportKind support) => _support = support;

        public void SetPose(Vector2 position, float headingDegrees, float liftMeters)
        {
            Transform t = transform;
            t.SetPositionAndRotation(new Vector3(position.x, position.y, t.position.z),
                                     Quaternion.Euler(0f, 0f, headingDegrees));
            _liftMeters = liftMeters;
        }

        // ---- IGoodsLoad -----------------------------------------------------------------------------

        public int LineCount => _goods.Count;
        public GoodsLine LineAt(int index) => _goods[index];

        private void OnEnable() => Liftables.Register(this);
        private void OnDisable() => Liftables.Unregister(this);
    }
}
