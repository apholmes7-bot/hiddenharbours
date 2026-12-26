using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The lamps a hull actually burns</b> (ADR 0016) — her port and starboard sidelights, her
    /// stern light, her masthead, and the warm spill out of her wheelhouse — drawn as the project's
    /// ordinary night-gated additive glows, each parked at the point on her that her own rig says it
    /// is bolted to.
    ///
    /// <para><b>Self-installing off the def, like every other ambient effect here.</b> The mesh-hull
    /// presentation service adds this component when — and only when — the hull's
    /// <see cref="HullMeshDef.Lamps"/> is non-empty, so a boat with lamps carries them everywhere she
    /// is built with no scene wiring, and a boat without simply has none. That is the owner's ratified
    /// lighting principle of 2026-07-05 applied to the fleet: the darkening is automatic for
    /// everything, and the exception is a light SOURCE, which the object comes preconfigured with.</para>
    ///
    /// <para><b>Why the lamps hang off the DRAWN child and not the root.</b> The boat root carries her
    /// physics yaw and nothing else; her "FacetMesh" child carries heading, roll, pitch and heave as a
    /// real transform (<see cref="IsoFacetHullRenderer.PosedMesh"/>), which is why every fitting is
    /// posed against it. One boat-local triple pushed through that transform therefore lands where the
    /// art draws that point at ANY heading — including the intermediate ones a mesh hull genuinely
    /// sails at, which a per-facing pixel table could not answer — and rides every wave for free. This
    /// is deliberately UNLIKE <c>HullLocalAnchor</c>, which poses gameplay points at the LEVEL pose
    /// precisely so a doorway is not harder to hit at the crest than in the trough. A lamp is the
    /// opposite case: it is a picture, and the sea may move a picture.</para>
    ///
    /// <para><b>Positioned, not parented.</b> The posed child carries the rig-to-world MIRROR
    /// (<c>IsoFacetMath.HullScale</c> is <c>(1,1,-1)</c>) and a full 3-D rotation; a light quad
    /// parented into that frame would inherit both and be drawn edge-on or inside out. The world POINT
    /// is all a lamp wants, so each light node reads it every LateUpdate and keeps its own identity
    /// pose. One <c>TransformPoint</c> per lamp per frame, no allocation (rule 7).</para>
    ///
    /// <para><b>Determinism / seams.</b> Visual-only: it drives no simulation, saves nothing, and every
    /// value is a pure function of the def, the preset and the published day/night tint (rule 5). It
    /// reads no Boats type — the hull is reached through its Art renderer and the cabin through Core's
    /// own <see cref="CabinEntered"/>/<see cref="CabinLeft"/> bus (rule 4).</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-105)]   // after the hull poses herself (-110), before SceneLight's own LateUpdate
    public sealed class BoatLamps : MonoBehaviour, IVesselWayListener, ICabinLights, HullMeshReflection.ILightSource
    {
        [Tooltip("How much brighter the CABIN glow burns while somebody is actually below on this " +
                 "hull, over the preset it shows when the room is merely lit (1 = no change). The " +
                 "door opening and the lamp being turned up for whoever came in are the same event " +
                 "to everyone outside.")]
        [Min(0f)] [SerializeField] private float _cabinOccupiedBoost = 1.5f;

        [Tooltip("Turn this hull's GLOWS off without unwiring anything — the master switch a boat " +
                 "that is laid up, or a scene that wants her dark, can throw. It governs the lamps " +
                 "this component owns (sidelights, stern, masthead, cabin); her SEARCHLIGHT is a " +
                 "separate component with its own switch and is not affected.")]
        [SerializeField] private bool _lampsOn = true;

        private IsoFacetHullRenderer _hull;
        private Transform _posed;
        private HullLamp[] _lamps;
        private SceneLight[] _lights;
        private float[] _baseIntensity;
        private BoatWindowGlow _windows;
        private bool _subscribed;
        private bool _cabinOccupied;
        private CabinLightsSwitch _cabinSwitch = CabinLightsSwitch.Auto;
        private VesselWay _way = VesselWay.UnderWay;

        /// <summary>The lamps this hull is currently showing — empty until she has been skinned.</summary>
        public HullLamp[] Lamps => _lamps ?? System.Array.Empty<HullLamp>();

        /// <summary>
        /// How she is lying, as the lamps understand it — read off the boat ROOT's
        /// <see cref="IVesselWay"/>, and <see cref="VesselWay.UnderWay"/> when nothing answers.
        /// Public so a test can read the regime the lamps are actually in rather than inferring it
        /// back out of which quads happen to be enabled.
        /// </summary>
        public VesselWay Way => _way;

        /// <summary>
        /// <b>Which lamps this regime lets a hull show</b> — the rule of the road, in one place, as a
        /// pure function so it can be pinned headless with no scene at all.
        ///
        /// <para><b>Under way</b>: everything but the anchor light. Sidelights, stern and masthead are
        /// exactly the set that says "I am making way, and this is my aspect" — and the anchor light
        /// is the one that contradicts them, so it is the one that goes out.</para>
        ///
        /// <para><b>Moored</b>: the anchor light. Showing sidelights while lying still is the one lie in
        /// this feature that could actually mislead somebody about what a boat is doing, so it is
        /// refused here rather than dimmed somewhere downstream.</para>
        ///
        /// <para><b>The cabin glow is not a navigation light</b> — nobody takes a bearing off a lit
        /// window — so the regime does not govern it; OCCUPANCY does. A boat under way has somebody at
        /// her wheel by definition, so her wheelhouse is lit. A boat at her berth is lit only if
        /// somebody is actually aboard her, which is what makes a wharf at midnight read as a place
        /// where a couple of people are still working rather than a row of identical lanterns. The
        /// skipper standing on deck at Nine Mile Creek is not below, and his boat is dark inside — as
        /// she should be.</para>
        /// </summary>
        public static bool ShowsWhen(HullLampKind kind, VesselWay way, bool cabinOccupied)
        {
            if (way == VesselWay.Derelict) return false;   // a wreck has no power: nothing shows
            if (kind == HullLampKind.CabinGlow) return way == VesselWay.UnderWay || cabinOccupied;
            if (kind == HullLampKind.AnchorLight) return way == VesselWay.Moored;
            return way == VesselWay.UnderWay;
        }

        /// <summary>The built lights, in the same order as <see cref="Lamps"/>. Null before the first
        /// build; a slot is null for a lamp whose light could not be made.</summary>
        public SceneLight[] Lights => _lights;

        void HullMeshReflection.ILightSource.CollectLights(HullMeshReflection.Emission batch,
            IsoFacetHullRenderer hull, Matrix4x4 pose, Matrix4x4 project, float luma)
        {
            if (!isActiveAndEnabled) return;
            bool cycle = luma >= BoatLampGlowSystem.CycleActiveLuminance;
            var windows = Windows;
            if (windows && windows.Lit && windows.PaneRenderer && windows.PaneRenderer.enabled &&
                windows.Spills != null && windows.Spills.Length > 0 && windows.Spills[0])
            {
                float gain = windows.DrawnIntensity * windows.Spills[0].NightGateNow(luma, cycle);
                if (gain > 0)
                {
                    Color colour = BoatLampPresets.For(HullLampKind.CabinGlow).Color.linear * gain;
                    foreach (HullPane pane in windows.Panes)
                    {
                        if (!pane.IsUsable || !BoatWindowGlow.FacesCamera(pose.MultiplyVector(pane.Outward))) continue;
                        var centre = pose.MultiplyPoint3x4(pane.CentreMetres);
                        float foot = (centre.y + project.MultiplyPoint3x4(pane.CentreMetres).y) * .5f;
                        float span = Mathf.Abs(pose.MultiplyVector(pane.Corner(1,0) - pane.Corner(-1,0)).x);
                        batch.Streak(centre, Mathf.Min(foot, hull.PosedMesh.position.y), span, colour);
                    }
                }
            }
            if (Lights == null) return;
            for (int i = 0; i < Lights.Length; i++)
            {
                var light = Lights[i];
                if (!light || !light.isActiveAndEnabled) continue;
                float gain = light.Intensity * light.NightGateNow(luma, cycle);
                if (gain <= 0) continue;
                var p = project.MultiplyPoint3x4(hull.LampLens(i));
                float r = Mathf.Max(light.CoreRadiusMetres, BoatLampGlowLook.Current.LensRadiusMetres);
                Vector3 x = Vector3.right * r, y = Vector3.up * r;
                batch.Quad(p-x-y, p+x-y, p+x+y, p-x+y, light.Color.linear * gain, true);
            }
        }

        /// <summary>Is somebody below on this hull right now (what drives the cabin-glow boost)? Public
        /// so a test can read the state the bus put the lamps in without a second source of truth.</summary>
        public bool CabinOccupied => _cabinOccupied;

        /// <summary>Where this boat's cabin light switch stands (<see cref="ICabinLights"/>). Auto = the
        /// regime decides, which is what every boat did before the switch existed.</summary>
        public CabinLightsSwitch CabinLights => _cabinSwitch;

        /// <summary>Throw the cabin light switch; the windows and any legacy cabin disc follow at once.
        /// Idempotent and allocation-free. Not saved here: the switch's owner persists it.</summary>
        public void SetCabinLights(CabinLightsSwitch state)
        {
            if (_cabinSwitch == state) return;
            _cabinSwitch = state;
            ApplyEnabled();
        }

        /// <summary>Is the cabin lit right now: the switch folded with the regime. A derelict is dark.</summary>
        public bool CabinLightsLit => CabinLitFor(_cabinSwitch, _way, _cabinOccupied);

        /// <summary>The one rule for a cabin: Off is dark, On is lit (unless derelict), Auto is
        /// <see cref="ShowsWhen"/>. Pure, for tests and for the window glow's late join.</summary>
        public static bool CabinLitFor(CabinLightsSwitch state, VesselWay way, bool cabinOccupied)
        {
            if (way == VesselWay.Derelict || state == CabinLightsSwitch.Off) return false;
            if (state == CabinLightsSwitch.On) return true;
            return ShowsWhen(HullLampKind.CabinGlow, way, cabinOccupied);
        }

        /// <summary>
        /// <b>How brightly this hull's cabin is burning</b> — her own per-placement trim times the
        /// occupancy boost, as one number.
        ///
        /// <para>Public because the cabin glow is now drawn in two places: the WINDOWS
        /// (<see cref="BoatWindowGlow"/>, since the owner's 2026-09-03 ruling) and, when the
        /// passthrough dial is thrown, the old disc here. Both must burn at the same brightness and
        /// brighten by the same step when somebody goes below, so the number is computed once, here,
        /// where the occupancy bus already lives — never twice from two readings of the same bus.</para>
        /// </summary>
        public float CabinGlowScale
        {
            get
            {
                float boost = _cabinOccupied ? Mathf.Max(0f, _cabinOccupiedBoost) : 1f;
                return CabinTrim * boost;
            }
        }

        /// <summary>
        /// Does this hull have WINDOWS to carry her cabin glow, or must it stay the disc? Read off the
        /// renderer's own pane table, for the same reason the lamps are: it is the one thing that knows
        /// which hull is currently skinned onto this root. False is an ordinary answer — see the note
        /// in <see cref="Build"/>.
        /// </summary>
        public bool HasWindows => _hull != null && _hull.Panes.Length > 0;

        /// <summary>Her lit windows (null when she has none): the glow throws their light onto her side deck.</summary>
        public BoatWindowGlow Windows => _windows != null || !HasWindows ? _windows : (_windows = GetComponent<BoatWindowGlow>());

        /// <summary>This hull's own trim on her cabin glow, from her lamp table; 1 when she declares
        /// no cabin row at all (a hull whose windows are lit by data her lamp table never mentioned
        /// is not dimmed to nothing for it).</summary>
        private float CabinTrim
        {
            get
            {
                if (_lamps == null) return 1f;
                for (int i = 0; i < _lamps.Length; i++)
                    if (_lamps[i].Kind == HullLampKind.CabinGlow) return _lamps[i].SafeIntensityScale;
                return 1f;
            }
        }

        /// <summary>
        /// <b>The boat ROOT that a node somewhere on a hull belongs to.</b>
        ///
        /// <para>The mesh renderer is installed on the hull's VISUAL CHILD, not on the boat — so
        /// anything hanging off it that needs to speak about "this boat" (which hull the cabin bus is
        /// talking about; which transform a searchlight aims along) has to climb first, and the child
        /// itself is stomped back to world-identity every LateUpdate, so its own pose says nothing
        /// about where she is pointing.</para>
        ///
        /// <para><b>The rigidbody is the mark, not <c>transform.root</c>.</b> A boat is not always the
        /// top of her own hierarchy — the arrival parents the whole hull under the opening's node, so
        /// <c>transform.root</c> there is a director, not a boat. Her PHYSICS body is the thing that
        /// is hers by construction, and this is the same climb the light menu already uses to find a
        /// boat from a selected child. Falls back to the parent, then to self, so a hull built without
        /// a body still resolves to something sane rather than to null.</para>
        /// </summary>
        public static Transform BoatRootOf(Transform node)
        {
            if (node == null) return null;
            var body = node.GetComponentInParent<Rigidbody2D>();
            if (body != null) return body.transform;
            return node.parent != null ? node.parent : node;
        }

        /// <summary>Master switch for the glows this component owns — quads disabled, nothing drawn.
        /// The searchlight is <see cref="BoatSpotlight"/>'s and keeps its own switch.</summary>
        public bool LampsOn
        {
            get => _lampsOn;
            set { _lampsOn = value; ApplyEnabled(); }
        }

        /// <summary>
        /// <b>Re-read how she is lying and re-throw the lamps to match.</b> Call it when a hull's way
        /// actually changes — she is let go and gets under way, or she is made fast.
        ///
        /// <para><b>Why this is a call and not a poll.</b> The regime is a STATE, and the only thing
        /// in the game that declares one today is a hull built moored, whose answer is fixed before
        /// she wakes; asking her again sixty times a second would buy nothing. So it is read on enable
        /// and whenever her way is rebuilt, and this is the door for the day a boat casts off. Cheap
        /// and idempotent — one <c>GetComponent</c> and a pass over the lamps.</para>
        /// </summary>
        /// <summary>The push half of the seam: the hull we hang off has declared a new way. Same work
        /// as <see cref="RefreshWay"/>, which re-reads it — either door reaches the same lamps.</summary>
        public void OnVesselWayChanged(VesselWay way)
        {
            _way = way;
            ApplyEnabled();
        }

        public void RefreshWay()
        {
            Transform root = BoatRootOf(transform);
            var source = root != null ? root.GetComponent<IVesselWay>() : null;
            // ⚠️ A hull that answers NOTHING is UNDER WAY, and that default is load-bearing: it is
            // what every lamp-bearing hull did before the regime existed, the arrival's Cape Islander
            // among them. Absence must mean "no change", never "dark".
            _way = source != null ? source.Way : VesselWay.UnderWay;
            ApplyEnabled();
        }

        private static readonly System.Collections.Generic.List<BoatLamps> s_Live = new System.Collections.Generic.List<BoatLamps>();

        /// <summary>Every enabled hull's lamps: what <see cref="BoatLampGlowSystem"/> reads each frame.</summary>
        public static System.Collections.Generic.IReadOnlyList<BoatLamps> Live => s_Live;

        /// <summary>The hull renderer these lamps hang off (null until resolved).</summary>
        public IsoFacetHullRenderer Hull => _hull;

        /// <summary>Her posed mesh: the frame every lens is pushed through (null until resolved).</summary>
        public Transform Posed => _posed;

        /// <summary>Her searchlight, when she mounts one (null otherwise, or before the first pose).</summary>
        public BoatSpotlight Beam => _beam;

        private void OnEnable()
        {
            if (!s_Live.Contains(this)) s_Live.Add(this);
            // A hop or a hull swap may have replaced the renderer under us, so nothing is cached
            // across an enable — the same reason HullLocalAnchor clears its own resolution here.
            _hull = null;
            _posed = null;
            _windows = null;
            _beam = null;
            Subscribe();
            Rebuild();
            RefreshWay();
        }

        private void OnDisable()
        {
            s_Live.Remove(this);
            Unsubscribe();
            ApplyEnabled();
        }

        // Some wheelhouses carry every added fitting on their lid. The merged
        // prop has no face-level cut tags. Lift it and its navigation glows as
        // one, leaving the working beams, cabin and switch settings intact.
        IsoFacetPropRenderer _roofFittings;
        bool _roofLifted;
        // The fittings that stand on the hull, drawn only while the roof is open
        // (closed, they are part of the merged prop), and whether their glows stay.
        IsoFacetPropRenderer _hullFittings;
        bool _hullLightsStay;
        internal void SetRoofFittings(IsoFacetPropRenderer fittings, IsoFacetPropRenderer onHull = null,
                                      bool hullLightsStay = false)
        {
            _roofFittings = fittings;
            _hullFittings = onHull;
            _hullLightsStay = hullLightsStay;
            UpdateRoofFittings();
        }

        void UpdateRoofFittings()
        {
            bool lifted = _roofFittings != null && _hull != null && _hull.CutawayShown.Opens;
            if (_roofFittings != null && _roofFittings.Visible == lifted) _roofFittings.Visible = !lifted;
            if (_hullFittings != null && _hullFittings.Visible != lifted) _hullFittings.Visible = lifted;
            if (_roofLifted == lifted) return;
            _roofLifted = lifted;
            ApplyEnabled();
        }

        private void LateUpdate() => PoseNow();

        /// <summary>
        /// Put every glow on its fitting's lens for the pose she is drawn in now, and the SEARCHLIGHT's
        /// beam on its fitting's lens too. Runs each LateUpdate after the hull poses (-110) and before
        /// the light quads pose (0); public so a fixture can pose a hull it has just turned. No allocation.
        /// </summary>
        public void PoseNow()
        {
            if (!Resolve()) return;
            if (_roofFittings != null || _roofLifted) UpdateRoofFittings();
            PoseBeam();
            if (_lights == null) return;

            for (int i = 0; i < _lights.Length; i++)
            {
                SceneLight light = _lights[i];
                if (light == null) continue;

                // The lamp's world point, straight through the frame the hull is DRAWN in. z is
                // pinned back to the root's own depth deliberately: the posed child's z carries the
                // displaced-water depth bias and the ADR 0033 shear compensation, which are answers
                // to a z-buffer question and mean nothing to a light. SceneLight re-pins the quad to
                // the camera anyway; this only keeps the node itself somewhere sane to inspect.
                Vector3 p = _posed.TransformPoint(_hull.LampLens(i));
                p.z = transform.position.z;
                light.transform.position = p;

                // A flush sidelight is shown only to its own side: once her side turns from the camera the
                // hull stands between, so its glow goes (its quad has no depth to hide it by).
                Vector3 n = _hull.LampNormal(i);
                if (n.sqrMagnitude > 1e-8f && _baseIntensity != null && i < _baseIntensity.Length)
                    light.Intensity = _baseIntensity[i] * BoatLampGlowLook.Current.SideShown(CameraFacing(n));
            }
        }

        /// <summary>How much of lamp <paramref name="i"/> is shown from the camera's side: 1 for an all-round lamp, a
        /// flush sidelight's share as its side turns away (0 once the hull stands between). Its glow on her follows it.</summary>
        public float ShownShare(int i)
        {
            if (_lights == null || i < 0 || i >= _lights.Length || _lights[i] == null) return 1f;
            if (_baseIntensity == null || i >= _baseIntensity.Length || _baseIntensity[i] <= 0f) return 1f;
            return Mathf.Clamp01(_lights[i].Intensity / _baseIntensity[i]);
        }

        /// <summary>
        /// Whether her work light of this kind burns now. The DECK LIGHT is on while she is worked: under way,
        /// or lying moored with someone on her deck. The darkness rule is the glow's, as for every lamp; the
        /// master switch and a derelict's dead power put it out like the rest.
        /// </summary>
        public bool WorkLightOn(BoatLampFittingSet.WorkLightKind kind)
        {
            if (!_lampsOn || !isActiveAndEnabled || _way == VesselWay.Derelict) return false;
            // The deck light, the pole flood and the dory's lantern burn by the same rule: while she is worked.
            bool worked = _way == VesselWay.UnderWay || (_hull != null && _hull.DeckOccupied);
            return worked;
        }

        /// <summary>The share of a rig-space normal that faces the camera through the posed frame (positive
        /// toward it). Read against her own deck's up, which always faces the camera, so the frame's mirror and
        /// the depth sign cannot invert it.</summary>
        public float CameraFacing(Vector3 rigNormal)
        {
            if (_posed == null) return 1f;
            Vector3 d = _posed.TransformVector(rigNormal);
            Vector3 up = _posed.TransformVector(Vector3.forward);
            float len = d.magnitude;
            if (len < 1e-8f || Mathf.Abs(up.z) < 1e-8f) return 1f;
            return d.z / len * Mathf.Sign(up.z);
        }

        /// <summary>
        /// The searchlight's lens, through the same posed frame as every glow: the beam starts at its
        /// fitting (the lamp's full rig point, height and all), not at that point's shadow on the boat's
        /// flat plane. The beam lives on the ROOT, so it is found there (cached; re-found after a re-skin).
        /// </summary>
        private void PoseBeam()
        {
            if (_beam == null)
            {
                if (!DeclaresSearchlight()) return;   // a hull with no searchlight fitting mounts no beam
                Transform root = BoatRootOf(transform);
                _beam = root != null ? root.GetComponent<BoatSpotlight>() : null;
                if (_beam == null) return;
            }
            if (!_beam.HullMounted) return;
            _beam.PoseLensAt(_posed.TransformPoint(_beam.HullMountRigMetres));
        }

        private BoatSpotlight _beam;

        private bool DeclaresSearchlight()
        {
            if (_lamps == null) return false;
            for (int i = 0; i < _lamps.Length; i++) if (_lamps[i].Kind == HullLampKind.Spotlight) return true;
            return false;
        }

        // -------------------------------------------------------------------------------------------
        //  building the lights
        // -------------------------------------------------------------------------------------------

        /// <summary>
        /// Find this hull's renderer and her lamp table, rebuilding the lights if the table changed.
        /// Returns false while there is nothing to pose against — a hull mid-swap, or a sprite hull —
        /// both of which are ordinary states and neither of which is an error.
        /// </summary>
        private bool Resolve()
        {
            if (_hull == null)
            {
                _hull = GetComponent<IsoFacetHullRenderer>();
                _posed = null;
            }
            if (_hull == null) return false;

            if (_posed == null) _posed = _hull.PosedMesh;
            if (_posed == null) return false;

            HullLamp[] wanted = _hull.Lamps;
            if (!ReferenceEquals(wanted, _lamps)) { _lamps = wanted; Build(); }

            return _lamps != null && _lamps.Length > 0;
        }

        private void Rebuild()
        {
            _lamps = null;      // force Resolve to rebuild against whatever the renderer now carries
            Resolve();
        }

        /// <summary>
        /// Make one child light per lamp, stamped with its kind's preset and this placement's trim.
        /// Children are named for their kind so a hierarchy at 6 a.m. reads as a boat rather than a
        /// pile of numbered quads.
        /// </summary>
        private void Build()
        {
            DestroyLights();
            if (_lamps == null || _lamps.Length == 0) { _lights = null; return; }

            _lights = new SceneLight[_lamps.Length];
            _baseIntensity = new float[_lamps.Length];
            for (int i = 0; i < _lamps.Length; i++)
            {
                HullLamp lamp = _lamps[i];

                // The SEARCHLIGHT is not one of ours. It is a steerable beam that follows the bow and
                // lights the sea from inside the water's own shader, so BoatSpotlight owns it end to
                // end — mounted by the presentation service off the same declaration. Its slot stays
                // null and the pose loop skips it, which is why that loop tests for null at all.
                if (lamp.Kind == HullLampKind.Spotlight) continue;

                // ⭐ NOR IS THE CABIN GLOW, SINCE THE OWNER'S 2026-09-03 RULING. A disc over the
                // wheelhouse is not a lit room; her WINDOWS are, and BoatWindowGlow draws them from
                // the glass her own rig publishes. The row is kept in the table — it is still where
                // the room is, and it still carries this hull's trim on how brightly that room burns
                // (CabinGlowScale) — but it builds no quad here.
                //
                // TWO cases still get the disc, and neither is an oversight:
                //   · the PASSTHROUGH (GameServices.BoatLegacyCabinGlow), which restores yesterday's
                //     picture exactly — the other arm of the owner's A/B, and the way back; and
                //   · a hull with NO WINDOWS IN HER DEF. The probe refuses to place a pane it cannot
                //     land on the boat (today: the two sport fishers, whose record publishes a flat
                //     half-width for a side that curves in plan), and a room that cannot be drawn as
                //     windows must degrade to the glow it already had — never to darkness. Same rule
                //     the presentation service states for an unusable def: fall back to the SHIPPED
                //     look, never to an invisible boat.
                bool discInstead = GameServices.BoatLegacyCabinGlow || !HasWindows;
                if (lamp.Kind == HullLampKind.CabinGlow && !discInstead) continue;

                var go = new GameObject("Lamp_" + lamp.Kind) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, worldPositionStays: false);

                var light = go.AddComponent<SceneLight>();
                // The CABIN disc is yesterday's by definition — it IS the thing being fallen back to.
                // Every OTHER lamp follows the dial alone: the 2026-09-03 shrink applies to a hull
                // whose windows could not be placed exactly as it does to one whose could, because
                // "a lamp is the size of its own fitting" has nothing to do with her glazing.
                if (GameServices.BoatLegacyCabinGlow || lamp.Kind == HullLampKind.CabinGlow)
                    BoatLampPresets.ApplyLegacy(light, lamp.Kind, lamp.SafeIntensityScale);
                else
                {
                    BoatLampPresets.Apply(light, lamp.Kind, lamp.SafeIntensityScale);
                    Vector2 own = _hull.LampSize(i);
                    if (own.x > 0f) { light.Range = own.x; light.CoreRadiusMetres = own.y; }
                }
                // The lamp's HEIGHT for the shadows it throws (ADR 0016, lights PR B): her rig's own z,
                // metres up from the KEEL. The keel is the nearest thing her data offers to the plane
                // her casters stand on — she floats about a metre above it, so a sidelight's rake is
                // read a little steeper than truth. Stated, not hidden; the def carries no waterline.
                light.LampHeightMeters = Mathf.Max(0f, lamp.RigLocalMetres.z);
                _lights[i] = light;
                _baseIntensity[i] = light.Intensity;
            }

            ApplyCabinBoost();
            // RefreshWay rather than ApplyEnabled: a rebuild is also how a hull RE-SKINNED onto
            // another boat's lamp table gets her lights, and her new root may lie differently from the
            // one she came off. Reading the regime here means the two can never disagree.
            RefreshWay();
        }

        private void DestroyLights()
        {
            if (_lights == null) return;
            for (int i = 0; i < _lights.Length; i++)
            {
                SceneLight l = _lights[i];
                if (l == null) continue;
                if (Application.isPlaying) Destroy(l.gameObject);
                else DestroyImmediate(l.gameObject);
            }
            _lights = null;
        }

        private void OnDestroy() => DestroyLights();

        /// <summary>Every lamp follows the master switch, this component's own enabled state, and the
        /// REGIME (<see cref="ShowsWhen"/>) — a moored boat may not show the lights that say she is
        /// under way. The lights are DISABLED rather than destroyed — SceneLight pools its quad across
        /// an enable cycle, so a boat that goes dark and lights up again allocates nothing, and a lamp
        /// the regime forbids costs no quad at all rather than a dark one.</summary>
        private void ApplyEnabled()
        {
            bool on = _lampsOn && isActiveAndEnabled;

            // ⚠️ THE WINDOWS FIRST, AND UNCONDITIONALLY. They are told even when this hull built no
            // lights at all — a hull whose only cabin row is the glow now builds NO quad for it, so
            // `_lights == null` is an ordinary state for a lit boat and an early return here would
            // leave her windows dark with nothing to say why.
            PushWindows(on);

            if (_lights == null) return;
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                bool allowed = _lamps != null && i < _lamps.Length
                             && (_lamps[i].Kind == HullLampKind.CabinGlow
                                 ? CabinLightsLit
                                 : (!_roofLifted || (_hullLightsStay && BoatLampFittingSet.IsHullLight(_lamps[i].Kind)))
                                   && ShowsWhen(_lamps[i].Kind, _way, _cabinOccupied));
                _lights[i].enabled = on && allowed;
            }
        }

        /// <summary>
        /// Hand the cabin's state to the component that draws her windows. One owner (this one, which
        /// holds the way and the occupancy bus), one rule (<see cref="ShowsWhen"/>), one brightness
        /// (<see cref="CabinGlowScale"/>) — the window glow computes none of them for itself, so the
        /// two can never disagree about whether a room is lit.
        /// </summary>
        private void PushWindows(bool lampsOn)
        {
            if (_windows == null) _windows = GetComponent<BoatWindowGlow>();
            if (_windows == null) return;
            _windows.SetLit(lampsOn && CabinLightsLit,
                            CabinGlowScale);
        }

        // -------------------------------------------------------------------------------------------
        //  the cabin glow
        // -------------------------------------------------------------------------------------------

        private void Subscribe()
        {
            if (_subscribed) return;
            EventBus.Subscribe<CabinEntered>(OnCabinEntered);
            EventBus.Subscribe<CabinEntryLandingEntered>(OnEntryLandingEntered);
            EventBus.Subscribe<CabinLeft>(OnCabinLeft);
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            EventBus.Unsubscribe<CabinEntered>(OnCabinEntered);
            EventBus.Unsubscribe<CabinEntryLandingEntered>(OnEntryLandingEntered);
            EventBus.Unsubscribe<CabinLeft>(OnCabinLeft);
            _subscribed = false;
        }

        // A cabin on ANOTHER boat is not this boat's business — the same trap BoatCutaway records.
        // Eighteen lobster boats can lie in one creek, most of them the same def; a hull that took
        // every CabinEntered as her own would light her wheelhouse because somebody went below on a
        // sister ship two berths down.
        private void OnCabinEntered(CabinEntered e)
        {
            if (e.HullId != HullId) return;
            _cabinOccupied = true;
            ApplyCabinBoost();
        }

        private void OnEntryLandingEntered(CabinEntryLandingEntered e)
        {
            if (e.HullId != HullId) return;
            _cabinOccupied = true;
            ApplyCabinBoost();
        }

        private void OnCabinLeft(CabinLeft e)
        {
            if (e.HullId != HullId) return;
            _cabinOccupied = false;
            ApplyCabinBoost();
        }

        /// <summary>
        /// The id the cabin bus speaks in — the boat ROOT's, exactly as <c>BoatInterior</c> publishes
        /// it and <c>BoatCutaway</c> compares it. This component lives on her VISUAL CHILD (that is
        /// where the mesh renderer is installed), whose own id is a different number, so comparing
        /// against it would match nothing at all and the cabin would simply never brighten — a silent
        /// failure with no error to find it by.
        /// </summary>
        private EntityId HullId
        {
            get
            {
                Transform root = BoatRootOf(transform);
                return root != null ? root.gameObject.GetEntityId() : gameObject.GetEntityId();
            }
        }

        /// <summary>
        /// Re-stamp the cabin lamps at whichever brightness the room is at. Written from the PRESET
        /// every time rather than multiplied onto the live value, so entering and leaving a hundred
        /// times cannot ratchet the glow up or drift it down — the standing lesson that a value
        /// derived by repeated scaling is not a state.
        /// </summary>
        private void ApplyCabinBoost()
        {
            // The disc only exists in the passthrough arm now; in the shipped one this loop finds
            // nothing and the brightness reaches the WINDOWS through ApplyEnabled -> PushWindows.
            if (_lights != null && _lamps != null)
            {
                for (int i = 0; i < _lights.Length && i < _lamps.Length; i++)
                {
                    if (_lamps[i].Kind != HullLampKind.CabinGlow || _lights[i] == null) continue;
                    BoatLampPresets.ApplyLegacy(_lights[i], HullLampKind.CabinGlow, CabinGlowScale);
                }
            }

            // ⚠️ And re-throw the switch, not just the brightness. At a berth the glow is OFF until
            // somebody is aboard, so going below has to ENABLE the light — re-stamping a preset onto a
            // disabled quad would set exactly the right intensity on a lamp nobody can see.
            ApplyEnabled();
        }
    }
}
