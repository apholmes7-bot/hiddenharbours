using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>The driver's door — how a player gets into a truck</b> (ADR 0035, and the ruled path in its
    /// Consequences section).
    ///
    /// <para><b>It is a registration, not a key.</b> The dev-key ledger is spent A–Z, and #503 shipped the
    /// pressure valve for exactly this: a feature that wants a button registers an
    /// <see cref="IInteractable"/> and receives the interact press contextually. So getting into a truck is
    /// the SAME verb that boards a boat at a cleat and works a wet bucket, resolved by
    /// <see cref="InteractResolver"/> on distance, priority and facing — with no new binding, no private
    /// <c>Update()</c> reading the keyboard, and no hand-asserted "the ranges don't overlap" invariant.</para>
    ///
    /// <para><b>And it is the seat</b> (<see cref="IDriveSeat"/>), because the two are one thing from the
    /// player's side: the door you work is the door you are put back out of. Implementing both here means
    /// the reach point that decides whether you may get in is, by construction, the same point you are set
    /// down on — one field, read live, so entry and exit cannot drift apart the way two copies of a
    /// measured number always eventually do.</para>
    ///
    /// <para><b>Where the point comes from.</b> <c>VehicleMeshDef.DriveDoorLocal</c> — measured art off the
    /// rig's own sidecar, derived by the art side to stand outside the door leaf's swept disc (rule 6: it
    /// is not a literal here and it is not the owner's to tune). It is in RIG metres and is transformed
    /// through her live root each time it is read, so it travels with her and swings as she turns.</para>
    ///
    /// <para><b>Cross-module through Core only</b> (rule 4). This component may not name
    /// <c>ControlSwitcher</c> — Vehicles references Core and nothing else — so working the door publishes
    /// <see cref="DriveSeatRequested"/> and stops caring. With nothing subscribed (an art scene, an
    /// EditMode fixture) that is a no-op rather than a null reference.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VehicleDoor : MonoBehaviour, IInteractable, IDriveSeat, IDriveReadout, IImplementSeat, IRoadLightSwitch
    {
        [Tooltip("How close (m) the player must stand to work the door. Forgiving enough not to hunt for " +
                 "a spot (P5), tight enough that you cannot open the driver's door from the curb side — " +
                 "the two door points are 3.5 m apart, so anything past ~1.7 m would reach through her.")]
        [SerializeField, Min(0f)] private float _reachMeters = 1.5f;

        [Tooltip("Require the player to be FACING the door. Off by default — the established answer for " +
                 "something you operate by standing at it (the wet bucket's precedent), and the forgiving " +
                 "one for a spot you have already had to walk to the correct SIDE of.")]
        [SerializeField] private bool _requiresFacing;

        private VehicleController _controller;
        private ForkCarrier _forks;
        private bool _forksLooked;
        private ParkedVehicle _parked;
        private string _id;

        // ---- what she is -------------------------------------------------------------------------

        /// <summary>The def she carries, from her controller if she has one, else from the parked marker
        /// (which holds it before ever being skinned). Resolved live so the authoring ORDER cannot matter —
        /// see <see cref="ParkedVehicle.Configure"/> for the AddComponent-runs-OnEnable-first trap this is
        /// guarding against, which took out all five PlayMode fixtures once already.</summary>
        private VehicleDef Vehicle
        {
            get
            {
                if (_controller == null) _controller = GetComponent<VehicleController>();
                if (_controller != null && _controller.Vehicle != null) return _controller.Vehicle;
                if (_parked == null) _parked = GetComponent<ParkedVehicle>();
                return _parked != null ? _parked.Vehicle : null;
            }
        }

        private VehicleMeshDef Mesh
        {
            get { VehicleDef v = Vehicle; return v != null ? v.Mesh : null; }
        }

        // ---- the drive seat (Core seam) ----------------------------------------------------------

        /// <inheritdoc/>
        public string VehicleId
        {
            get { VehicleDef v = Vehicle; return v != null ? v.Id : null; }
        }

        /// <inheritdoc/>
        public bool IsDrivable
        {
            get
            {
                // An enabled trip owns this machine even while its driver is at a post and the wheel is free.
                if (TryGetComponent(out ScheduledTrip trip) && trip.enabled) return false;
                VehicleDef v = Vehicle;
                if (v == null || !v.IsUsable()) return false;
                if (_controller == null) _controller = GetComponent<VehicleController>();
                if (_parked == null) _parked = GetComponent<ParkedVehicle>();
                return _controller != null && HasDoor && (_parked == null || _parked.PlayerMayDrive);
            }
        }

        /// <inheritdoc/>
        public Transform Root => transform;

        /// <inheritdoc/>
        public float CameraWorldHeightMeters
        {
            get { VehicleDef v = Vehicle; return v != null ? v.CameraWorldHeightMeters : 0f; }
        }

        /// <summary>Does this machine publish a driver's door at all? <c>(0,0)</c> is the sentinel for "not
        /// published" — a door at her own origin would be inside the cab, so it can never be a real
        /// value — and it is what a def baked before the field existed deserializes to. Refusing here is
        /// what stops such a def putting the player in the middle of the truck.</summary>
        private bool HasDoor
        {
            get { VehicleMeshDef m = Mesh; return m != null && m.DriveDoorLocal != Vector2.zero; }
        }

        /// <inheritdoc/>
        public Vector2 DoorWorldPosition
        {
            get
            {
                VehicleMeshDef m = Mesh;
                if (m == null) return transform.position;
                Vector2 local = m.DriveDoorLocal;
                // Through the ROOT: it carries her true heading (transform.up is the nose, the fleet's one
                // convention). Never the visual child — the mesh driver stomps that back to screen-identity
                // every LateUpdate, so a point read off it would not swing with her at all.
                Vector3 world = transform.TransformPoint(new Vector3(local.x, local.y, 0f));
                return new Vector2(world.x, world.y);
            }
        }

        /// <inheritdoc/>
        public bool HasAltDoor
        {
            get { VehicleMeshDef m = Mesh; return m != null && m.HasAltDriveDoor; }
        }

        /// <inheritdoc/>
        public Vector2 AltDoorWorldPosition
        {
            get
            {
                VehicleMeshDef m = Mesh;
                // Falls back to the preferred side rather than to her origin: a caller that reads this
                // without checking HasAltDoor gets a real place to stand, not a point inside her.
                if (m == null || !m.HasAltDriveDoor) return DoorWorldPosition;
                Vector2 local = m.AltDriveDoorLocal;
                // Through the ROOT, for the same two reasons the preferred side is — see above.
                Vector3 world = transform.TransformPoint(new Vector3(local.x, local.y, 0f));
                return new Vector2(world.x, world.y);
            }
        }

        /// <inheritdoc/>
        public bool ShowsDriver
        {
            get { VehicleMeshDef m = Mesh; return m != null && m.ShowsDriver; }
        }

        /// <inheritdoc/>
        public Vector2 DriverSeatWorldPosition
        {
            get
            {
                VehicleMeshDef m = Mesh;
                if (m == null) return transform.position;
                Vector3 seat = m.DriverSeatLocal;
                // Through the ROOT, and with the HEIGHT dropped, for the same two reasons the door is:
                // the root carries her true heading (transform.up is the nose), and the visual child is
                // stomped back to screen-identity every LateUpdate so a point read off it would not swing
                // with her at all. The z that goes into TransformPoint is deliberately 0 — the seat's
                // HEIGHT is not a place on the ground and must never be turned by her heading.
                Vector3 world = transform.TransformPoint(new Vector3(seat.x, seat.y, 0f));
                return new Vector2(world.x, world.y);
            }
        }

        /// <inheritdoc/>
        public float DriverSeatHeightMeters
        {
            get { VehicleMeshDef m = Mesh; return m != null ? m.DriverSeatLocal.z + LiftMetres : 0f; }
        }

        // Off a mound she takes her rider up with her, and he stands up a little in the air.
        private float LiftMetres
        {
            get
            {
                if (_controller == null) _controller = GetComponent<VehicleController>();
                return _controller != null ? _controller.HeightMetres + _controller.RiderUpMetres : 0f;
            }
        }

        /// <inheritdoc/>
        public bool IsAlive => this != null;   // MonoBehaviour's Unity-aware ==, which the interface's is not

        /// <inheritdoc/>
        public bool RunningLights => _driving || DriveSeats.IsOccupied(this);
        private bool _driving;
        private IHeadlampStatus _lamps;

        public DriveReading Reading
        {
            get
            {
                if (!IsAlive) return default;
                if (_controller == null && !TryGetComponent(out _controller)) return default;
                if (_parked == null) TryGetComponent(out _parked);
                var paint = _parked != null ? _parked.Paint : null;
                // Dressing can happen after boarding, or replace the child while riding.
                if (_lamps as UnityEngine.Object == null) _lamps = GetComponentInChildren<IHeadlampStatus>(true);
                bool occupied = RunningLights;
                return new DriveReading(_controller.SpeedMetersPerSecond, _controller.Throttle,
                    _controller.Steer, occupied && _controller.Brake,
                    occupied && _lamps != null && _lamps.HeadlampsLit, _controller.IsTowing,
                    paint != null ? paint.Id : null, _controller.Vehicle != null ? _controller.Vehicle.Dash : null);
            }
        }

        public void TakeControls()
        {
            if (_controller == null) _controller = GetComponent<VehicleController>();
            if (_controller == null) return;
            _driving = true;
            _controller.enabled = true;
            _controller.Throttle = 0f;
            _controller.SteerDemand = 0f;
            _controller.Brake = false;
            SetImplementInput(0f);
        }

        /// <inheritdoc/>
        /// <remarks>Handed on to her forks when she has them (<see cref="ForkCarrier"/>); a machine with no
        /// implement ignores it.</remarks>
        public void SetImplementInput(float lift)
        {
            if (!_forksLooked)
            {
                _forks = GetComponent<ForkCarrier>();
                _forksLooked = true;
            }
            if (_forks != null) _forks.LiftDemand = Mathf.Clamp(lift, -1f, 1f);
        }

        /// <inheritdoc/>
        public void SetDriveInput(float throttle, float steer, bool brake)
        {
            if (_controller == null) _controller = GetComponent<VehicleController>();
            if (_controller == null) return;
            // A modal releases the controls without unseating the rider. Input resumes without TakeControls.
            _driving = true;
            _controller.Throttle = Mathf.Clamp(throttle, -1f, 1f);
            _controller.SteerDemand = Mathf.Clamp(steer, -1f, 1f);
            _controller.Brake = brake;
        }

        /// <inheritdoc/>
        public void ReleaseControls()
        {
            _driving = false;
            if (_parked != null) _parked.WritePose(default);
            if (_controller == null) _controller = GetComponent<VehicleController>();
            if (_controller == null) return;
            _controller.Throttle = 0f;
            _controller.SteerDemand = 0f;
            // Left ON, as a handbrake. Throttle alone would leave her coasting the length of the park at
            // the def's small coast rate — a truck the player stepped out of should be where they left her.
            _controller.Brake = true;
            SetImplementInput(0f);   // the forks stop where they are
        }

        // ---- the interact seam -------------------------------------------------------------------

        /// <summary>
        /// Stable id, unique among live registrants — which for a vehicle means <b>per instance</b>, not
        /// per model. The truck park is three bays wide and the village has more than one truck, so an id
        /// derived from the def alone would collide the moment two Duallys stood in it, and
        /// <see cref="InteractResolver"/>'s last tie-break would stop being total. It is also what the
        /// diegetic highlight needs: it must light THAT truck, not every truck of her model.
        /// </summary>
        public string Id
        {
            get
            {
                if (_id != null) return _id;
                string vehicle = VehicleId;
                // NOT latched until she knows what she is. AddComponent on a live object runs OnEnable
                // before the caller has said which vehicle this is (the #556 trap), so an id cached on
                // that first access would name her "unassigned" for the rest of her life.
                //
                // GetEntityId, not the deprecated GetInstanceID — 6000.5 marks that obsolete-as-ERROR,
                // which is a compile failure and not a warning. Same '#' separator the carriables and the
                // clam holes use for their per-instance ids.
                if (string.IsNullOrEmpty(vehicle)) return $"vehicle.unassigned.drive_door#{GetEntityId()}";
                return _id = $"{vehicle}.drive_door#{GetEntityId()}";
            }
        }

        /// <inheritdoc/>
        public Vector2 WorldPosition => DoorWorldPosition;

        /// <inheritdoc/>
        public float ReachMeters => _reachMeters;

        /// <summary>A truck is a thing bolted to the world that you walk up to and work — the default rung.
        /// She deliberately does NOT outrank what is in your hands: standing at her door holding a shovel,
        /// the press puts the shovel down, and the second press gets you in. That is the ladder working as
        /// designed (specificity wins), not a bug to route around.</summary>
        public int Priority => InteractPriority.Fixture;

        /// <inheritdoc/>
        public InteractContext Contexts => InteractContext.OnFoot;

        /// <inheritdoc/>
        public bool RequiresFacing => _requiresFacing;

        /// <summary>Available only when there is really something to get into: a usable def, a controller,
        /// and a published door. Scenery — a truck parked as dressing, which is what most trucks in a
        /// village should be — is not available, so it is neither resolved nor highlighted and the press
        /// falls through to whatever else is nearby.
        ///
        /// <para>A ScheduledTrip reserves the machine at every hour, including Resting: its presenter
        /// still poses the root while the driver is at his post. The seat registry also refuses a
        /// machine while somebody else holds its wheel (<see cref="DriveSeats"/>).
        /// It is a REFUSAL BY SILENCE rather than a notice, which is the cozy answer (P5) and the same one
        /// scenery gets: there is nothing to explain about a truck that is already somebody's.</para></summary>
        public bool IsAvailable => IsDrivable && !DriveSeats.IsOccupied(this);

        /// <summary>What you do at a door you can open. Scenery never gets here — it is not
        /// <see cref="IsAvailable"/>, so the popup never offers a truck that is only dressing.
        ///
        /// <para>⭐ <b>And the words are the ART'S answer, not a rule about kinds.</b> You climb INTO a
        /// cab and you get ON a machine you sit astride; the two are different acts and a popup that
        /// said "Climb in" beside a dirtbike would be describing something the player cannot do. The
        /// fact comes from the machine's own sidecar — <c>VehicleMeshDef.IsSaddle</c>, off the
        /// <c>INTERACT</c> entry the door point was read from (<c>ride</c> against <c>drive</c>) — so
        /// nothing here names a vehicle and a machine that has never said <c>ride</c> keeps the label
        /// she shipped with. Deliberately NOT keyed on <see cref="HasAltDoor"/>: two ways ON is a fact
        /// about her sides, and the day a van publishes a passenger door it is still a cab.</para></summary>
        public string VerbLabel
        {
            get { VehicleMeshDef m = Mesh; return m != null && m.IsSaddle ? SaddleVerb : CabVerb; }
        }

        /// <summary>The words, in one place so the door and its alternate side cannot say different
        /// things about the same machine. Not tunables — they are UI copy, and the pair they belong to
        /// is the whole vocabulary of getting aboard something with wheels.</summary>
        public const string CabVerb = "Climb in";

        /// <inheritdoc cref="CabVerb"/>
        public const string SaddleVerb = "Get on";

        /// <summary>Ask for the wheel. The switcher re-reads its own gates before honouring it, so this
        /// never itself puts anyone behind one.</summary>
        public void Interact(in InteractActor actor) => EventBus.Publish(new DriveSeatRequested(this));

        // ---- the OTHER side, for a machine you sit astride ---------------------------------------

        /// <summary>
        /// ⭐⭐ <b>The curb side, registered as its own place to stand.</b>
        ///
        /// <para><b>Why a second candidate and not a wider reach.</b> <see cref="InteractResolver"/>
        /// measures <c>WorldPosition − actor.Position</c> against ONE <see cref="ReachMeters"/>, and it is
        /// a pure static over a candidate list — a property cannot know where the actor is. The ATV pack's
        /// two reach points are 1.96 m (enduro), 2.30 m (trike) and 2.38 m (quad) apart, so the published
        /// second side sat outside the 1.5 m disc and a rider standing exactly where the art says she may
        /// mount was refused. Widening the reach to 2.4 m would have covered it and also let her mount
        /// from over the NOSE, which the art never published; two discs is what the art actually says.</para>
        ///
        /// <para>Everything but the position and the id is the door's own, read live, so the two sides
        /// cannot answer differently about availability, priority or what the verb says. Working either
        /// publishes the same <c>DriveSeatRequested</c> carrying the DOOR — the seat is the machine, not
        /// the side you approached her from.</para>
        ///
        /// <para>⚠️ Registered only while the def publishes an alternate side, so nothing about a cab
        /// changes: no second candidate exists for a truck, and the resolver's list is the length it
        /// always was.</para>
        /// </summary>
        private sealed class AltMountSide : IInteractable
        {
            private readonly VehicleDoor _door;

            public AltMountSide(VehicleDoor door) => _door = door;

            // ⚠️ Its OWN id, and derived from the door's so the pair reads as one machine's two sides in
            // any ledger. A shared id would break InteractResolver's last tie-break, which needs them
            // total across live registrants.
            public string Id => _door.Id + ".alt";

            public Vector2 WorldPosition => _door.AltDoorWorldPosition;
            public float ReachMeters => _door.ReachMeters;
            public int Priority => _door.Priority;
            public InteractContext Contexts => _door.Contexts;
            public bool RequiresFacing => _door.RequiresFacing;

            // ⚠️ AND the def's own answer, re-read: a def that stops publishing a second side (a re-bake,
            // or a machine swapped under her) must stop offering one, not go on offering a point that is
            // now her origin. The registration below cannot catch that on its own — it happens once.
            public bool IsAvailable => _door.IsAvailable && _door.HasAltDoor;

            public string VerbLabel => _door.VerbLabel;

            public void Interact(in InteractActor actor) =>
                EventBus.Publish(new DriveSeatRequested(_door));
        }

        private AltMountSide _altSide;

        /// <summary>
        /// ⭐ <b>The curb-side candidate</b> — created on demand, never replaced, so the pair the
        /// resolver sees is stable for the life of the component.
        ///
        /// <para><b>Why this is exposed at all.</b> <b>An EditMode fixture never gets an
        /// <c>OnEnable</c></b>: a component added to a bare GameObject at edit time is not enabled by
        /// Unity unless it is <c>[ExecuteAlways]</c>, and none of this repo's self-installing components
        /// are. So an EditMode test that adds a door and then reads <see cref="Interactables.Active"/>
        /// sees an <b>empty</b> registry — and the dangerous half of that is not the assertions that
        /// fail loudly, it is the NEGATIVE ones ("she cannot mount from over the nose") which pass on an
        /// empty registry while proving nothing at all. The repo has paid for this once already (#350).
        /// </para>
        ///
        /// <para>The split it settled on is the one used here: <b>EditMode registers explicitly</b>,
        /// with the REAL candidate rather than a stub, so the maths under test is the shipped maths; and
        /// <b>PlayMode</b> is where the self-registration below is genuinely exercised.</para>
        /// </summary>
        public IInteractable AltSide => _altSide ??= new AltMountSide(this);

        private void OnEnable()
        {
            Interactables.Register(this);

            // ⚠️ NOT gated on HasAltDoor here. AddComponent on a live object runs OnEnable before the
            // caller has said which vehicle this is (the #556 trap the Id property is written around), so
            // the def is not knowable yet — the candidate is always registered and answers IsAvailable
            // false until she has one. A cab therefore offers nothing and costs one false test.
            Interactables.Register(AltSide);
        }

        private void OnDisable()
        {
            Interactables.Unregister(this);
            if (_altSide != null) Interactables.Unregister(_altSide);
        }

        private void OnDestroy()
        {
            // The seat can disappear while the controller survives.
            if (_driving && _controller != null) ReleaseControls();
        }
    }
}
