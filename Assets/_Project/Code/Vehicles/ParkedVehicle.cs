using System.Collections;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>A vehicle standing in the world, that skins herself when the scene runs (ADR 0035)</b> —
    /// the vehicle lane's <c>MooredBoat</c>, and it exists for exactly the reason that one does.
    ///
    /// <para>⚠️ <b>A scene builder must place THIS, not a skinned truck.</b> The mesh path is
    /// runtime-owned: the Art service registers at <c>RuntimeInitializeOnLoadMethod</c> and
    /// deliberately does not register inside an editor builder, so anything a builder skins is
    /// serialised in the fallback state — permanently, invisibly, and in exactly the right place, so
    /// nothing ever warns. A GameObject carrying a Def and skinning itself in <c>OnEnable</c> chooses
    /// the mesh path live, per run. See memory <c>mesh-hulls-must-skin-at-runtime</c>, where the boat
    /// fleet shipped that bug.</para>
    ///
    /// <para><b>The Def is serialized, so the builder's job is one field and a position.</b> Content
    /// is data (rule 2): where a truck stands is scene authoring, what she IS is an asset.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public class ParkedVehicle : MonoBehaviour
    {
        [Tooltip("Which vehicle stands here. Serialized by the builder; skinned at runtime.")]
        [SerializeField] private VehicleDef _vehicle;

        [Tooltip("Give her a controller so she can be driven. False leaves her scenery — parked, " +
                 "drawn, and not simulated, which is what most trucks in a village should be.")]
        [SerializeField] private bool _drivable;

        [SerializeField] private bool _lent;
        [SerializeField] private string _offerId;
        [SerializeField] private string _cargoKey;

        [Tooltip("Stable world key and home region for a persistent drivable placement. Leave blank for scenery and trips.")]
        [SerializeField] private string _instanceId;
        [SerializeField] private string _region;
        public string InstanceId => _instanceId;
        private Vector3 _home;
        private Quaternion _homeRotation;
        private bool _hasHome;
        private SaveData _posedFrom;   // the game she was last put in place from

        internal static System.Collections.Generic.IReadOnlyList<ParkedVehicle> Placements => s_enrolled;
        internal RoadBed Bed { get; private set; }

        public bool PlayerMayDrive => _drivable && (_lent ||
            (_vehicle != null && _vehicle.Mesh != null && _vehicle.Mesh.IsSaddle) ||
            VehicleDeeds.IsUsable(GameServices.Save, _offerId));

        [Tooltip("The paint she wears. Empty: one of her model's PaintSchemes, picked from the world seed and " +
                 "her stable key, so a row of one model is not all one colour and each keeps her colour.")]
        [SerializeField] private VehiclePaintSchemeDef _paint;

        [Tooltip("A stable id for this placement, for the paint pick. Empty: her model id and the spot she " +
                 "was first dressed at (to the decimetre), which is stable for an authored placement.")]
        [SerializeField] private string _paintKey = "";

        private VehicleSkinner.Rig _rig;

        // Resolved once, on her first dressing, so driving her somewhere and re-enabling her there does not
        // repaint her. Not saved: it is recomputed from (worldSeed, key) every load (rule 5).
        private bool _paintResolved;
        private string _resolvedKey;
        private VehiclePaintSchemeDef _wornPaint;
        private int _paintSeed;
        private Coroutine _seedWait;

        // The row rule (owner 2026-12-05): a pick that equals a nearby same-model vehicle's scheme takes the
        // next one. Every vehicle that has been dressed with a model's schemes is enrolled here; a pick is
        // settled once, and the vehicles dressed in ONE frame are settled together as a batch through the pure
        // VehiclePaintPick.IndicesInRow, so the result does not depend on which of them woke first. Not saved.
        private static readonly System.Collections.Generic.List<ParkedVehicle> s_enrolled =
            new System.Collections.Generic.List<ParkedVehicle>();
        private Vector2 _placedAt;
        private int _pickIndex = -1;
        private int _pickSeed;
        private int _pickFrame = -1;

        /// <summary>The paint scheme she is drawn in; null when she wears her mesh's own colours (or while
        /// <see cref="AwaitingWorldSeed"/>).</summary>
        public VehiclePaintSchemeDef Paint => _wornPaint;

        /// <summary>
        /// True while her paint is a pick from the world seed and no world environment exists yet. She is
        /// dressed (controller, door, renderers) but drawn by nothing until the seed arrives; then she is
        /// picked once and shown. A vehicle never wears a seed-0 guess first and a real pick after.
        /// </summary>
        public bool AwaitingWorldSeed { get; private set; }

        /// <summary>True when <paramref name="vehicle"/>'s paint is a pick from the world seed, i.e. no
        /// scheme is named and her model has schemes to pick from.</summary>
        public static bool NeedsWorldSeed(VehicleDef vehicle, VehiclePaintSchemeDef named)
            => vehicle != null && named == null && vehicle.PaintSchemes != null && vehicle.PaintSchemes.Length > 0;

        /// <summary>Which vehicle stands here.</summary>
        public VehicleDef Vehicle => _vehicle;

        /// <summary>True once she has actually taken the mesh path.</summary>
        public bool IsSkinned => _rig.Skinned;

        /// <summary>Her controller, when she is drivable; null when she is scenery.</summary>
        public VehicleController Controller { get; private set; }

        /// <summary>Her driver's door — the interact candidate that gets a player in — when she is
        /// drivable; null when she is scenery.</summary>
        public VehicleDoor Door { get; private set; }

        /// <summary>
        /// Set her up from code — the builder's and the tests' path.
        ///
        /// <para>⚠️ <b>Skins immediately when the object is already live, and that is not a
        /// convenience.</b> <c>AddComponent</c> on an ACTIVE GameObject runs <c>OnEnable</c> then and
        /// there — before the caller has had a chance to say which vehicle this is — and the
        /// <c>SetActive(true)</c> that usually follows is a no-op on an object that never went
        /// inactive. So the natural-looking sequence
        /// <c>new GameObject() → AddComponent → Configure → SetActive(true)</c> leaves her
        /// permanently unskinned, with every call having apparently succeeded. Measured 2026-08-17:
        /// it took out all five PlayMode fixtures at once.</para>
        ///
        /// <para>Authoring her INACTIVE first is still the tidier order and it works unchanged; this
        /// simply means the other order is not a trap. <see cref="Skin"/> is idempotent, so a caller
        /// who does both skins once.</para>
        /// </summary>
        public void Configure(VehicleDef vehicle, bool drivable) =>
            Configure(vehicle, drivable, lent: vehicle != null && !vehicle.WorkFleetOnly);

        public void Configure(VehicleDef vehicle, bool drivable, bool lent, string offerId = null)
        {
            _vehicle = vehicle;
            _drivable = drivable;
            _lent = drivable && lent;
            _offerId = offerId;
            _paintResolved = false;
            _pickIndex = -1;
            if (isActiveAndEnabled) Skin();
        }

        /// <summary>
        /// Name her paint from code (a builder or a test). <paramref name="paint"/> null with a
        /// <paramref name="paintKey"/> keeps the deterministic pick but from that key. Re-dresses her when live.
        /// </summary>
        public void ConfigurePaint(VehiclePaintSchemeDef paint, string paintKey = "")
        {
            _paint = paint;
            _paintKey = paintKey ?? "";
            _paintResolved = false;
            _pickIndex = -1;
            if (isActiveAndEnabled) Skin();
        }

        /// <summary>
        /// Give her a place in the save: <paramref name="instanceId"/> is her stable world key (append-only, one
        /// per placement) and <paramref name="region"/> the region she stands in. Never for a machine that runs a
        /// <see cref="ScheduledTrip"/>, whose place is worked out from the clock.
        /// </summary>
        public void ConfigureKeeping(string instanceId, string region)
        {
            bool live = Application.isPlaying && isActiveAndEnabled;
            if (live) StopKeeping();
            _instanceId = instanceId;
            _region = region;
            _hasHome = false;
            if (live) StartKeeping();
        }

        /// <summary>
        /// The paint a placement wears: the named one, else a pick from the model's schemes by
        /// (<paramref name="worldSeed"/>, key). Pure, so tests and tools can ask without a scene.
        /// </summary>
        public static VehiclePaintSchemeDef ResolvePaint(VehicleDef vehicle, VehiclePaintSchemeDef named,
                                                         string paintKey, Vector2 placedAt, int worldSeed)
        {
            if (vehicle == null) return named;
            string key = string.IsNullOrEmpty(paintKey) ? VehiclePaintPick.PlacementKey(vehicle.Id, placedAt) : paintKey;
            return VehiclePaintPick.Choose(named, vehicle.PaintSchemes, worldSeed, key);
        }

        private void OnEnable()
        {
            Skin();
            EventBus.Subscribe<GameLoaded>(RepaintForTheGame);
            StartKeeping();
        }

        private void StartKeeping()
        {
            if (!_drivable || string.IsNullOrEmpty(_instanceId) || string.IsNullOrEmpty(_region)) return;
            if (!_hasHome)
            {
                _home = transform.position;
                _homeRotation = transform.rotation;
                _hasHome = true;
            }
            EventBus.Subscribe<GameLoaded>(RestorePose);
            EventBus.Subscribe<SaveSnapshotting>(WritePose);
            SaveData game = GameServices.Save?.Current;
            if (game != null) Place(fromASave: !ReferenceEquals(_posedFrom, game));
        }

        private void StopKeeping()
        {
            if (!_hasHome) return;
            // Leaving a region switches its scene off, and she is put back from her row when it is switched on
            // again: so the row has to hold where she stands now. Only for the game she was placed from: a game
            // begun or loaded since must not be given another game's parking.
            if (_posedFrom != null && ReferenceEquals(_posedFrom, GameServices.Save?.Current)) WritePose(default);
            EventBus.Unsubscribe<GameLoaded>(RestorePose);
            EventBus.Unsubscribe<SaveSnapshotting>(WritePose);
        }

        /// <summary>The world she was painted in at the title may not be the game's: a New Game draws its own
        /// seed, and her pick is made again from that.</summary>
        private void RepaintForTheGame(GameLoaded _)
        {
            IEnvironmentService world = GameServices.Environment;
            if (world != null && world.WorldSeed != _paintSeed && NeedsWorldSeed(_vehicle, _paint)) Skin();
        }

        private void RestorePose(GameLoaded _) => Place(fromASave: true);

        /// <summary>Put her where the game has her. <paramref name="fromASave"/>: this game is being read, and not
        /// only walked back into; then she is also asked whether anybody can get to her.</summary>
        private void Place(bool fromASave)
        {
            _posedFrom = GameServices.Save?.Current;
            var row = RoadVehicleRows.Find(_posedFrom, _instanceId);
            bool here = row != null && row.Region == _region;
            Vector3 at = here ? new Vector3(row.X, row.Y, _home.z) : _home;
            Quaternion angle = here ? Quaternion.Euler(0, 0, row.Bearing) : _homeRotation;
            StandAt(at, angle);
            if (here) Controller.ComeInside(_region);   // an older save can hold her past an edge, out of anyone's reach
            _askReach = here && (fromASave || _askReach);
            if (_askReach && Application.isPlaying) StartCoroutine(HomeIfOutOfReach());
        }

        private void StandAt(Vector3 at, Quaternion angle)
        {
            transform.SetPositionAndRotation(at, angle);
            Controller.SetVehicle(_vehicle);
            var body = GetComponent<Rigidbody2D>();
            body.position = at;
            body.rotation = angle.eulerAngles.z;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0;
        }

        private bool _askReach;

        /// <summary>A machine that swims, left afloat when the game was quit, lies where nobody can walk to her and
        /// nobody is aboard any more: she stands at home again. Asked once the region's ground is there and she has
        /// been brought inside the edge.</summary>
        private IEnumerator HomeIfOutOfReach()
        {
            yield return new WaitForFixedUpdate();
            if (!_askReach) yield break;
            _askReach = false;
            if (!CanBeReachedAtLowWater()) StandAt(_home, _homeRotation);
        }

        /// <summary>Can anybody stand within reach of one of her doors, at the lowest water the region's tide gives?</summary>
        private bool CanBeReachedAtLowWater()
        {
            ITidalTerrain ground = GameServices.TidalTerrain;
            IEnvironmentService sea = GameServices.Environment;
            GameConfig config = GameServices.Config;
            if (ground == null || sea == null || config == null || Door == null) return true;
            TideProfile tide = sea.ActiveTideProfile;
            float lowest = tide.MeanLevel - Mathf.Abs(tide.Amplitude);

            bool OnFootAt(Vector2 at)
            {
                IStillWater pond = GameServices.StillWater;
                float water = pond != null ? StillWaterLevels.Compose(lowest, pond.StillLevelAt(at)) : lowest;
                float depth = TidalExposure.WaterDepth(water, StandableSurfaces.StandingElevationNow(ground.ElevationAt(at), at));
                return TidalExposure.IsOnFootTraversable(TidalExposure.BandForDepth(depth, config.WadeDepth, config.SwimLimit));
            }

            bool OnFootNear(Vector2 door)
            {
                if (OnFootAt(door)) return true;
                const int turns = 16;
                for (int ring = 1; ring <= 2; ring++)
                    for (int k = 0; k < turns; k++)
                    {
                        float a = k * Mathf.PI * 2f / turns, r = Door.ReachMeters * ring / 2f;
                        if (OnFootAt(door + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r)) return true;
                    }
                return false;
            }

            return OnFootNear(Door.DoorWorldPosition) || (Door.HasAltDoor && OnFootNear(Door.AltDoorWorldPosition));
        }

        internal void WritePose(SaveSnapshotting _)
        {
            if (!_hasHome) return;
            Vector2 at = transform.position;
            SaveData save = GameServices.Save?.Current;
            // Never moved: no row, so a placement moved by a later version of the world is still followed.
            if (AtHome() && RoadVehicleRows.Find(save, _instanceId) == null) return;
            RoadVehicleRows.Write(save, _instanceId, _region, at.x, at.y, transform.eulerAngles.z);
        }

        private bool AtHome() =>
            ((Vector2)(transform.position - _home)).sqrMagnitude < HomeToleranceMetres * HomeToleranceMetres
            && Quaternion.Angle(transform.rotation, _homeRotation) < HomeToleranceDegrees;

        private const float HomeToleranceMetres = 0.01f, HomeToleranceDegrees = 0.1f;

        /// <summary>
        /// Install her picture (and her controller, if she is drivable). Idempotent, and safe to
        /// call when no presentation service is registered — she simply stays unskinned, which is
        /// the correct EditMode answer rather than an error.
        /// </summary>
        public void Skin()
        {
            if (_vehicle == null) return;

            if (_drivable && Controller == null)
            {
                Controller = GetComponent<VehicleController>();
                if (Controller == null) Controller = gameObject.AddComponent<VehicleController>();
                Controller.SetVehicle(_vehicle);
            }

            // Her forks, when her def names an implement — before the door, which hands the lift lever on
            // to them and looks for them once.
            if (_drivable && _vehicle.Forks != null && GetComponent<ForkCarrier>() == null)
                gameObject.AddComponent<ForkCarrier>();

            // Her driver's door — the way a player gets in (ADR 0035). Given to drivable machines only:
            // scenery has no wheel to take, and a door on it would register a candidate that refuses every
            // press. GetComponent first for the same reason the controller does it: Skin() is idempotent
            // and runs on every enable, and a second AddComponent would register a second candidate under
            // a second id, which is precisely the non-total resolver ordering IInteractable warns about.
            if (_drivable && Door == null)
            {
                Door = GetComponent<VehicleDoor>();
                if (Door == null) Door = gameObject.AddComponent<VehicleDoor>();
            }

            if (!string.IsNullOrEmpty(_cargoKey) && Bed == null)
            {
                Bed = GetComponent<RoadBed>();
                if (Bed == null) Bed = gameObject.AddComponent<RoadBed>();
                Bed.Configure(this, _cargoKey);
            }

            if (_drivable && _vehicle.BallTrailers?.Length > 0 && GetComponent<BallHitch>() == null)
                gameObject.AddComponent<BallHitch>();

            if (_drivable && _vehicle.EngineSound != RoadMotor.None && GetComponent<RoadEngine>() == null)
                gameObject.AddComponent<RoadEngine>();

            if (!_paintResolved)
            {
                // The KEY is fixed on her first dressing (where she was placed), so a truck driven across the
                // village and re-enabled there keeps her colour.
                _resolvedKey = string.IsNullOrEmpty(_paintKey)
                    ? VehiclePaintPick.PlacementKey(_vehicle.Id, transform.position)
                    : _paintKey;
                _placedAt = transform.position;
                _paintResolved = true;
            }
            // No environment yet (a scene enabled before the bootstrap, a bare fixture): a pick would have to
            // guess the seed and could change when the world arrives. So she is dressed but not drawn, and
            // waits; a named scheme (or a model with none) needs no seed and is shown at once.
            IEnvironmentService environment = GameServices.Environment;
            AwaitingWorldSeed = environment == null && NeedsWorldSeed(_vehicle, _paint);
            if (AwaitingWorldSeed)
            {
                _wornPaint = null;
                _rig = VehicleSkinner.Apply(gameObject, _vehicle, Controller, null);
                SetDrawn(false);
                if (Application.isPlaying && _seedWait == null) _seedWait = StartCoroutine(WaitForWorldSeed());
                return;
            }

            int seed = environment != null ? environment.WorldSeed : 0;   // unread unless a pick is made
            _paintSeed = seed;
            _wornPaint = PaintInRow(seed);
            _rig = VehicleSkinner.Apply(gameObject, _vehicle, Controller, _wornPaint);
            SetDrawn(true);
        }

        /// <summary>The radius of the row rule, from <see cref="GameConfig"/> (its default with no config).</summary>
        public static float NeighbourRadiusMeters =>
            GameServices.Config != null ? GameServices.Config.VehiclePaintNeighbourRadiusMeters
                                        : GameConfig.DefaultVehiclePaintNeighbourRadiusMeters;

        /// <summary>
        /// Her paint with the row rule applied. A named scheme is returned as named (and enrolled, so pickers
        /// beside her avoid it). A settled pick is kept. Otherwise every enrolled vehicle of her model that was
        /// picked in THIS frame is settled again with her as one batch, against the settled schemes of the rest;
        /// a batch-mate whose scheme moves is re-dressed before anything has been drawn.
        /// </summary>
        private VehiclePaintSchemeDef PaintInRow(int seed)
        {
            VehiclePaintSchemeDef[] schemes = _vehicle.PaintSchemes;
            if (_paint != null || schemes == null || schemes.Length == 0)
            {
                Enrol();
                return ResolvePaint(_vehicle, _paint, _resolvedKey, transform.position, seed);
            }
            if (_pickIndex >= 0 && _pickIndex < schemes.Length && _pickSeed == seed) return schemes[_pickIndex];

            Enrol();
            _pickSeed = seed;
            _pickFrame = Time.frameCount;
            _pickIndex = -1;

            s_enrolled.RemoveAll(v => v == null);
            var members = new System.Collections.Generic.List<ParkedVehicle>();
            var row = new System.Collections.Generic.List<VehiclePaintPick.RowPlacement>();
            foreach (ParkedVehicle v in s_enrolled)
            {
                if (v._vehicle == null || v._vehicle.Id != _vehicle.Id || !v._paintResolved) continue;
                int fixedIndex;
                if (v._paint != null) fixedIndex = System.Array.IndexOf(schemes, v._paint);
                else if (v._pickSeed == seed && v._pickFrame == _pickFrame) fixedIndex = -1;   // this batch
                else if (v._pickIndex >= 0 && v._pickSeed == seed) fixedIndex = v._pickIndex;
                else continue;                                                                  // not yet picked
                if (v._paint != null && fixedIndex < 0) continue;   // a scheme outside her list constrains nothing
                members.Add(v);
                row.Add(new VehiclePaintPick.RowPlacement(v._resolvedKey, v._placedAt, fixedIndex));
            }

            int[] picks = VehiclePaintPick.IndicesInRow(seed, row, schemes.Length, NeighbourRadiusMeters);
            for (int i = 0; i < members.Count; i++)
            {
                ParkedVehicle v = members[i];
                if (row[i].FixedIndex >= 0) continue;
                int was = v._pickIndex;
                v._pickIndex = picks[i];
                if (v != this && was != picks[i] && was >= 0) v.Redress();
            }
            return schemes[_pickIndex];
        }

        private void Enrol()
        {
            if (!s_enrolled.Contains(this)) s_enrolled.Add(this);
        }

        /// <summary>Put on her settled pick again (a batch-mate's later arrival moved it, in the same frame).</summary>
        private void Redress()
        {
            if (!isActiveAndEnabled || AwaitingWorldSeed || _vehicle == null) return;
            _wornPaint = _vehicle.PaintSchemes[_pickIndex];
            _rig = VehicleSkinner.Apply(gameObject, _vehicle, Controller, _wornPaint);
            SetDrawn(true);
        }

        private void OnDestroy() => s_enrolled.Remove(this);

        /// <summary>Re-dress her once the world seed exists (the play-time path; a test calls
        /// <see cref="Skin"/> itself, since EditMode runs no coroutine).</summary>
        private System.Collections.IEnumerator WaitForWorldSeed()
        {
            while (GameServices.Environment == null)
            {
                SetDrawn(false);   // a renderer her visual grows while she waits is hidden as well
                yield return null;
            }
            _seedWait = null;
            Skin();
        }

        /// <summary>Show or hide everything under her visual child. <c>forceRenderingOff</c>, not
        /// <c>enabled</c>, so the shadow and lamp code that toggles <c>enabled</c> cannot un-hide her.</summary>
        private void SetDrawn(bool drawn)
        {
            Transform visual = transform.Find(VehicleSkinner.VisualChildName);
            if (visual == null) return;
            foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !drawn;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameLoaded>(RepaintForTheGame);
            StopKeeping();
            _seedWait = null;   // Unity stops a disabled behaviour's coroutines; OnEnable starts a fresh wait
            VehicleSkinner.Remove(gameObject);
            _rig = default;
        }
    }
}
