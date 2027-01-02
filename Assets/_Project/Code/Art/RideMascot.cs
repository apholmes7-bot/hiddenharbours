using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>Draws a <see cref="RideMascotDef"/> on the machine last ridden, inside her own picture so it goes where she
    /// goes, and turns it with her heading and her bars.</summary>
    [DefaultExecutionOrder(210)]
    public sealed class RideMascot : MonoBehaviour
    {
        private static RideMascotDef[] _defs;
        private RideMascotDef _def;
        private RideMascotDef.Mount _mount;
        private IsoFacetHullRenderer _picture;
        private IRiddenMachine _machine;
        private Transform _root;
        private SpriteRenderer _body, _holder;
        private SortingGroup _group;
        private float _ridden;

        public RideMascotDef Def => _def;
        public SpriteRenderer Body => _body;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            _defs = null;
            EventBus.Unsubscribe<ActiveVehicleChanged>(OnRiding);
            EventBus.Subscribe<ActiveVehicleChanged>(OnRiding);
        }

        private static void OnRiding(ActiveVehicleChanged e)
        {
            if (e.Seat == null || e.Seat.Root == null || GameServices.Save == null) return;
            _defs ??= Resources.LoadAll<RideMascotDef>(RideMascotDef.ResourcesFolder);
            foreach (RideMascotDef def in _defs)
            {
                if (!def.TryMount(e.VehicleId, out _) || !GameServices.Save.GetFlag(def.OwnedFlag)) continue;
                bool there = false;
                foreach (RideMascot on in e.Seat.Root.GetComponentsInChildren<RideMascot>(true)) there |= on._def == def;
                if (!there) Fit(def, e.VehicleId, e.Seat.Root);
            }
        }

        private void OnEnable() => EventBus.Subscribe<ActiveVehicleChanged>(OnAnotherRidden);
        private void OnDisable() => EventBus.Unsubscribe<ActiveVehicleChanged>(OnAnotherRidden);

        /// <summary>It moves to the machine last ridden, so this one leaves when another that can carry it is taken.</summary>
        private void OnAnotherRidden(ActiveVehicleChanged e)
        {
            if (_def != null && e.Seat != null && e.Seat.Root != null && e.Seat.Root != _root && _def.TryMount(e.VehicleId, out _)) Destroy(gameObject);
        }

        /// <summary>Put it on a machine; null when she has no picture or no place for it.</summary>
        public static RideMascot Fit(RideMascotDef def, string vehicleId, Transform root)
        {
            var picture = root.GetComponentInChildren<IsoFacetHullRenderer>(true);
            if (picture == null || picture.PosedMesh == null || !def.TryMount(vehicleId, out RideMascotDef.Mount mount)) return null;
            var mascot = new GameObject("RideMascot") { hideFlags = HideFlags.DontSave }.AddComponent<RideMascot>();
            mascot.transform.SetParent(picture.transform, false);
            mascot._def = def;
            mascot._mount = mount;
            mascot._picture = picture;
            mascot._root = root;
            mascot._machine = root.GetComponent<IRiddenMachine>();
            mascot._group = mascot.gameObject.AddComponent<SortingGroup>();
            mascot._holder = mascot.Drawn("Holder");
            mascot._body = mascot.Drawn("Body");
            mascot._body.sortingOrder = 1;
            mascot.LateUpdate();
            return mascot;
        }

        private SpriteRenderer Drawn(string what)
        {
            var drawn = new GameObject(what).AddComponent<SpriteRenderer>();
            drawn.transform.SetParent(transform, false);
            if (_def.Material != null) drawn.sharedMaterial = _def.Material;
            return drawn;
        }

        private void LateUpdate()
        {
            if (_picture == null || _picture.PosedMesh == null || _root == null) { Destroy(gameObject); return; }
            RideNow now = _machine != null ? _machine.Riding : default;
            float bars = _mount.OnBars ? now.Bars * _def.BarDegrees : 0f, turn = bars * Mathf.Deg2Rad;
            Vector3 at = _mount.At;
            float reach = at.y - _mount.BarsAhead;
            if (_mount.OnBars) at = new Vector3(at.x + Mathf.Sin(turn) * reach, _mount.BarsAhead + Mathf.Cos(turn) * reach, at.z);
            Vector3 feet = _picture.PosedMesh.TransformPoint(at);
            transform.SetPositionAndRotation(new Vector3(feet.x, feet.y, _picture.transform.position.z), Quaternion.identity);

            float bearing = BoatKinematics.BearingDegrees(_root.up) + bars;
            _ridden = Mathf.Repeat(_ridden + Mathf.Abs(now.Speed) * Time.deltaTime, _def.NodMetres);
            int step = Mathf.Min((int)(_ridden / _def.NodMetres * 4f), 3);      // still, down, still, up
            Sprite[] beak = step == 1 ? _def.Down : step == 3 ? _def.Up : _def.Still;
            _body.sprite = beak[RideMascotDef.Cell(bearing, beak.Length)];
            _holder.sprite = _mount.Holder.Length > 0 ? _mount.Holder[RideMascotDef.Cell(bearing, _mount.Holder.Length)] : null;
            bool behind = Mathf.Abs(Mathf.DeltaAngle(bearing, 0f)) < _def.BehindWithinDegrees;
            // The rider is drawn one rung over the machine (PlayerDrivePresenter). Headed away the mascot is beyond the rider:
            // it stays in the machine's own group, just over her hull. Otherwise it is the nearer of the two and goes over both.
            int machine = _picture.OverlayRenderer.sortingOrder;
            _group.sortAtRoot = !behind;
            _group.sortingLayerID = _picture.OverlayRenderer.sortingLayerID;
            _group.sortingOrder = machine + (behind ? 1 : SortingBands.HullYieldRungs + 1);
        }
    }
}
