using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>The sail, drawn and moving</b> on a mesh hull that carries a <see cref="SailRigDef"/>. Each
    /// LateUpdate it reads what the helm's own physics resolved (<see cref="BoatController.LastSailWind"/>,
    /// the auto-trimmed sheet, <see cref="BoatController.DrawnInIrons"/>), eases the boom, belly, hoist and
    /// lean toward the rig's pose law, and lays the fitting's vertices in place. It also gives the hull her
    /// heel (<see cref="MeshHullDriver.SetSailHeel"/>) and says which side the helm sits
    /// (<see cref="HelmSide"/>).
    ///
    /// <para>The sail is up while something is sailing her: a drive step within the last moment, with no
    /// line ashore and no anchor down. A boat nobody works lies with it rolled on the boom.</para>
    ///
    /// <para>Presentation only: nothing in the simulation reads it, nothing is saved, and nothing is
    /// allocated per frame. Runs after the helm bar (whose angle the tiller extension needs) and before the
    /// rider who holds it.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(5)]
    public sealed class SailMeshLayer : MonoBehaviour, IRowedHull
    {
        private const float DriveIsLiveSeconds = 0.25f;

        private SailRigDef _rig;
        private HullPropMeshDef _own;
        private Mesh _mesh;
        private IHullPropRenderer _sail;
        private BoatController _boat;
        private MeshHullDriver _driver;
        private HelmBarMeshLayer _helmBar;
        private BoatMooring _mooring;
        private BoatAnchor _anchor;
        private SailSheet _sheet;
        private Vector3[] _vertices, _normals;
        private float _boom, _camber, _luff, _heel, _hoist, _side = 1f, _sideTarget = 1f, _flutter;
        private bool _snap = true;

        public SailRigDef Rig => _rig;
        public bool IsWired => _sail != null && _mesh != null;

        /// <summary>Which of the two wakes the water draws her: her rig's data says (<see cref="SailRigDef.WakesLikeARowedBoat"/>).</summary>
        public bool IsRowed => isActiveAndEnabled && _rig != null && _rig.WakesLikeARowedBoat;

        /// <summary>The pose drawn this frame (tests and plates).</summary>
        public SailPose Drawn { get; private set; }

        /// <summary>Where the helm sits: -1 the port side deck, +1 the starboard, between while he crosses.</summary>
        public float HelmSide => _side;

        public float RudderDegrees => _helmBar != null ? _helmBar.BarDegrees : 0f;

        /// <summary>The per-boat copy of the baked fitting whose mesh this layer lays. Owned here.</summary>
        public static HullPropMeshDef MakeOwnFitting(SailRigDef rig)
        {
            var own = Instantiate(rig.SailMesh);
            own.hideFlags = HideFlags.HideAndDontSave;
            // A fitting that is not this rig's keeps its own mesh, and Configure refuses it out loud.
            own.Mesh = rig.SailMesh.Mesh.vertexCount == SailRigMath.QuadCount(rig) * 4
                ? new SailSheet(rig).BuildMesh(rig.SailMesh.Mesh) : Instantiate(rig.SailMesh.Mesh);
            own.Mesh.hideFlags = HideFlags.HideAndDontSave;
            own.Mesh.MarkDynamic();
            // Everywhere the boom and the cloth can reach, so no frame needs its bounds measured.
            float reach = 2f * (rig.BoomLength + rig.ExtensionLength);
            float top = rig.GooseneckZ + rig.TackAboveBoom + rig.LuffLength + 0.5f;
            own.Mesh.bounds = new Bounds(new Vector3(0f, 0f, top * 0.5f), new Vector3(reach + 2f, reach + 4f, top));
            return own;
        }

        public void Configure(SailRigDef rig, HullPropMeshDef own, IHullPropRenderer sail, BoatController boat,
                              MeshHullDriver driver)
        {
            if (_own != own) Release();
            _rig = rig;
            _own = own;
            _mesh = own != null ? own.Mesh : null;
            _sail = sail;
            _boat = boat;
            _driver = driver;
            _helmBar = GetComponent<HelmBarMeshLayer>();
            _mooring = GetComponent<BoatMooring>();
            _anchor = GetComponent<BoatAnchor>();
            _sheet = new SailSheet(rig);
            int corners = (SailRigMath.FittingQuads + _sheet.QuadCount) * 4;
            if (_mesh != null && _mesh.vertexCount != corners)
            {
                Debug.LogError($"[SailMeshLayer] '{rig.Id}': the baked sail holds {rig.SailMesh.Mesh.vertexCount} corners and " +
                               $"the rig lays {SailRigMath.QuadCount(rig) * 4}. Re-bake the fitting. The sail is drawn as baked.");
                _sail = null;
                return;
            }
            if (_vertices == null || _vertices.Length != corners)
            {
                _vertices = new Vector3[corners];
                _normals = new Vector3[corners];
            }
            // The mast throws a shadow with the hull; the sail and boom must throw theirs with it.
            if (_sail is ISunShadowFitting shade) shade.CastsSunShadow = true;
            _snap = true;
            _hoist = 0f;
            Step(0f);
        }

        private void LateUpdate() => Step(Time.deltaTime);

        /// <summary>True while she is being sailed: the drive ticked just now and nothing holds her.</summary>
        public bool Sailing
        {
            get
            {
                if (_boat == null || _boat.Hull == null || !_boat.Hull.HasSailPlan) return false;
                if (Time.fixedTime - _boat.LastSailStepTime > DriveIsLiveSeconds) return false;
                if (_mooring == null) _mooring = GetComponent<BoatMooring>();
                if (_mooring != null && (_mooring.IsMoored || _mooring.IsMadeFast)) return false;
                if (_anchor == null) _anchor = GetComponent<BoatAnchor>();
                return _anchor == null || !_anchor.IsDown;
            }
        }

        /// <summary>One frame of the rig's motion. Public so a test can run it on its own clock.</summary>
        public void Step(float dt)
        {
            if (!IsWired) return;
            dt = Mathf.Max(0f, dt);
            _flutter = Mathf.Repeat(_flutter + dt * SailRigMath.FlutterFrames / _rig.FlutterSeconds, SailRigMath.FlutterFrames);
            bool sailing = Sailing, manned = _boat != null && _boat.isActiveAndEnabled;
            _hoist = Mathf.MoveTowards(_hoist, sailing ? 1f : 0f, dt / _rig.HoistSeconds);

            SailWind wind = _boat != null ? _boat.LastSailWind : default;
            SailPose want = SailRigMath.Pose(_rig, wind.ApparentAngleDeg, wind.ApparentKn,
                                             _boat != null ? _boat.MainSheet : 1f, _hoist,
                                             _boat != null && _boat.DrawnInIrons, manned, _flutter);
            float camber = want.Side * want.Fill;
            if (_snap)
            {
                _boom = want.BoomDegrees; _camber = camber; _luff = want.Luff; _heel = 0f;
                _sideTarget = _side = want.Side < 0f ? 1f : -1f;
                _snap = false;
            }
            else
            {
                _boom = Mathf.MoveTowards(_boom, want.BoomDegrees, _rig.BoomDegreesPerSecond * dt);
                float fill = 1f - Mathf.Exp(-dt / _rig.FillSeconds);
                _camber = Mathf.Lerp(_camber, camber, fill);
                _luff = Mathf.Lerp(_luff, want.Luff, fill);
                _heel = Mathf.Lerp(_heel, want.HeelDegrees, 1f - Mathf.Exp(-dt / _rig.HeelSeconds));
                // He crosses once the wind is truly over the other bow, never at a flap of the sail.
                if (_hoist > SailRigMath.SailUpAt && Mathf.Abs(wind.ApparentAngleDeg) >= _rig.CrossPastWindDegrees)
                    _sideTarget = wind.ApparentAngleDeg >= 0f ? 1f : -1f;
                _side = Mathf.MoveTowards(_side, _sideTarget, 2f * dt / _rig.CrossSeconds);
            }

            var drawn = new SailPose
            {
                Hoist = _hoist, BoomDegrees = _boom, Side = _camber != 0f ? Mathf.Sign(_camber) : want.Side,
                Fill = Mathf.Abs(_camber), Luff = _luff, HeelDegrees = _heel, InIrons = want.InIrons,
            };
            Drawn = drawn;
            if (_driver != null) _driver.SetSailHeel(_heel);

            SailRigMath.LayDrawn(_rig, drawn, _flutter, RudderDegrees, _side, _sheet, _vertices, _normals);
            _mesh.SetVertices(_vertices, 0, _vertices.Length, KeepBounds);
            _mesh.SetNormals(_normals, 0, _normals.Length, KeepBounds);
        }

        private const UnityEngine.Rendering.MeshUpdateFlags KeepBounds =
            UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds |
            UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;

        private void OnDestroy()
        {
            if (_driver != null) _driver.SetSailHeel(0f);
            Release();
        }

        private void Release()
        {
            if (_own == null) return;
            Mesh mesh = _own.Mesh;
            if (Application.isPlaying) { Destroy(mesh); Destroy(_own); }
            else { DestroyImmediate(mesh); DestroyImmediate(_own); }
            _own = null;
            _mesh = null;
        }
    }
}
