using UnityEngine;
using UnityEngine.InputSystem;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// PLACEHOLDER dev controls so you can feel the boat in the greybox. The scheme follows the active
    /// hull's <see cref="PropulsionType"/>:
    ///   • Oars (the dory) — per the owner's rowing table (each oar is forward +1 / back -1 / idle 0):
    ///     W = both ahead · S = both astern · A = port-oar stroke · D = starboard-oar stroke ·
    ///     W+A = port oar only ahead · W+D = stbd only · S+A = port only astern · S+D = stbd only ·
    ///     A or D with no W/S = a stationary pivot (oars opposite) · Space = brace (both oars → brake).
    ///     UNCHANGED — the stepped throttle below is motorised hulls ONLY (owner directive 2026-08-03).
    ///     ⭐ EVERY one of those strokes is gated on <see cref="RowingStationManned"/> — she rows only
    ///     from the thwart (owner ruling 2026-09-09). Standing on the sole, W/A/S/D and Space reach
    ///     the hull as a ZERO stroke: no thrust, no yaw, no oar swing.
    ///   • Engine (boats you buy) — the STEPPED-AND-HELD notched throttle (ADR 0025 S1, owner directive
    ///     2026-08-03: a key can't hold an analog position, so each press bumps a detent and the drive
    ///     STAYS there): W/Up press = +1 detent, S/Down press = −1 detent, the drive HOLDS between
    ///     presses; holding a key auto-repeats after a data-driven delay (GameConfig.HelmThrottle);
    ///     Z snaps to neutral. A/D = steer: still MOMENTARY (release returns to centre), but the keys
    ///     now set a TARGET the commanded steer EASES toward over GameConfig.HelmWheel
    ///     .SteerEaseSeconds (S4.5) instead of slamming lock-to-lock in a frame — so the dash wheel,
    ///     which mirrors the steer, winds round like a wheel. Gamepad rides the SAME actions: D-pad
    ///     up/down = detents, B (east) = neutral, left stick X = steer (analog, passed through undamped).
    ///   • Sail (a hull with a usable sail plan, <see cref="BoatHullDef.HasSailPlan"/> — the sloops) —
    ///     the RUDDER only, on the SAME steer read as the engine helm: A/D/←/→ = the eased momentary
    ///     target, left stick X = analog. W/S/Z/Space do nothing — the wind is her drive, so there is
    ///     no throttle to step and no oar to pull, and <see cref="DriveSailHelm"/> writes the throttle
    ///     0 every frame. ⭐ Gated on the helm slot exactly as the oars are
    ///     (<see cref="RowingStationManned"/>): unmanned, the rudder is written to centre.
    ///   • Autopilot (a hull whose Def has one) — the Helm/Autopilot press (P), read through the
    ///     intents seam (<see cref="ReadAutopilotSwitch"/>), holds the heading; while it does, the steer
    ///     read passes its helm through, and a real steer input takes the helm back
    ///     (<see cref="ArbitrateAutopilotSteer"/>).
    /// The drive value lives in <see cref="BoatController"/> alone (read back through
    /// <see cref="BoatController.Throttle"/> each frame) — this component holds only repeat TIMERS,
    /// so the mouse drag path (HelmControlRelay) and these keys can never fight over a second copy.
    /// To ship, replace this with the control scheme through an InputService (design/ux-and-mobile-
    /// controls.md, owned by ui-ux); a gamepad maps analog oar effort through <see cref="DriveOars"/>,
    /// which is where the seat rule lives — never straight to BoatController.SetOarInput.
    ///
    /// Uses the new Input System (Keyboard.current/Gamepad.current), matching this project's input setting.
    /// </summary>
    [RequireComponent(typeof(BoatController))]
    public class DevBoatInput : MonoBehaviour
    {
        [Header("Keys (owner-editable)")]
        [Tooltip("Snap the notched throttle straight to NEUTRAL (motorised hulls). Z — verified free " +
                 "of every other binding by a project-wide Key./KeyControl/.inputactions sweep " +
                 "(WASD/arrows helm, Space brace/haul, E interact, Q mooring, " +
                 "T trap-drop, G grant, H haul, Y auto-yaw, L spotlight/ice, F fleet/freezer/bucket, " +
                 "V variant, I icebox, O displaced-water, N tide table, R anchor/rode, P autopilot, " +
                 "X DUMP SPOILED — " +
                 "CatchDumpInput listens scene-wide, so X here would dump the catch on every chop " +
                 "to neutral).")]
        [SerializeField] private Key _neutralKey = Key.Z;

        private BoatController _boat;
        private HelmControlRelay _relay;   // steer-session arbitration (S2a) — same GameObject

        // Auto-repeat timers for the held throttle keys (transient input state — never saved, rule 5).
        private HeldRepeatState _aheadRepeat;
        private HeldRepeatState _asternRepeat;

        private void Awake()
        {
            _boat = GetComponent<BoatController>();
            _relay = GetComponent<HelmControlRelay>();
        }

        /// <summary>
        /// True while these helm KEYS may actually reach the hull — false while a text field owns the
        /// keyboard (<see cref="HiddenHarbours.Core.HelmKeyCapture"/>, ADR 0025 S6 PR 4: naming a
        /// waypoint on the chartplotter's MAX face types W/A/S/D like any other letters).
        ///
        /// <para>Exposed as a property for the reason <c>DevFishingInput.GearKeysLive</c> and
        /// <c>TrapHaulController.GearKeysLive</c> are: headless batchmode drops key events, so a test
        /// cannot press W and watch the rudder — but it CAN assert that the gate the read consults says
        /// the right thing, in both directions, on the live component.</para>
        /// </summary>
        public bool HelmKeysLive => !HiddenHarbours.Core.HelmKeyCapture.IsCapturing;

        /// <summary>
        /// <b>She is SITTING at the rowing station</b> - the single gate every oar stroke passes, and
        /// the only thing on this component that decides whether the dory moves under oar.
        ///
        /// <para><b>Owner's ruling, 2026-09-09:</b> "she can walk while standing in the dory in its
        /// narrow deck, sits at the helm with e and <b>rows only from that position</b>." So an oar is
        /// not a thing you can reach from anywhere on the sole: she takes the thwart the deck def
        /// publishes as her helm station (<c>BoatDeckDef.HelmStationLocalMeters</c> - the dory's
        /// <c>STATIONS[id=helm]</c> at hull-local (0, -0.72, 0.3056), the AFTER thwart, with the thole
        /// pins 0.369 m abaft it), and until she does, W/A/S/D and Space do nothing at all.</para>
        ///
        /// <para><b>The read is the helm slot, not a second copy of the answer.</b>
        /// <see cref="HiddenHarbours.Core.HelmSlot.PilotedHull"/> is the project's arbiter of "who is
        /// at this wheel" (#642): the Player lane writes it from exactly one place - the mode setter's
        /// <c>ControlSwitcher.PublishBoatOwnership</c>, which names this hull while and only while the
        /// mode is <see cref="HiddenHarbours.Core.ControlMode.Aboard"/>, i.e. while she is seated at
        /// the station E put her on. Asking it here is the same question <c>BoatCutaway</c> asks of the
        /// same slot, so the oars and the picture can never disagree about who is aboard. A hull nobody
        /// is piloting reads null and this is false; a hull somebody ELSE is piloting (the arrival
        /// skipper, the ambient fleet) is not this <c>_boat</c> and this is still false.</para>
        ///
        /// <para>Exposed as a property for the reason <see cref="HelmKeysLive"/> is: headless batchmode
        /// drops key events, so a test cannot press W and watch the oars - but it CAN assert that the
        /// gate the read consults says the right thing, in both directions, on the live component, and
        /// then drive <see cref="DriveOars"/> across it and watch the thrust.</para>
        /// </summary>
        public bool RowingStationManned
            => _boat != null && ReferenceEquals(GameServices.Helm.PilotedHull, _boat);

        /// <summary>
        /// <b>The one way an oar stroke reaches the hull.</b> Every read that wants to row goes through
        /// here - <see cref="ReadOars"/> today, an InputService later - so the "only from the seat" rule
        /// is stated ONCE rather than at each caller.
        ///
        /// <para>Unmanned, it does not simply decline: it writes a ZERO stroke. That is deliberate and
        /// it is what makes the refusal total. <see cref="BoatController.SetOarInput"/> is the single
        /// surface behind BOTH the drive (<c>ApplyOarDrive</c>, thrust and yaw) and the picture
        /// (<c>BoatRowAnimator</c> reads <c>LeftOar</c>/<c>RightOar</c> to swing the looms), so one zero
        /// write kills stroke, thrust and oar animation together and cannot leave a blade waving over a
        /// hull that is refusing to move. Returning early would instead LEAVE the last stroke standing
        /// on the controller - a boat that keeps rowing because she was rowing when the rower stood up.</para>
        ///
        /// <para>Public so a fixture can vary the ONE gate under test (the helm slot) and observe the
        /// ONE thing it guards, without going through the component's <c>Update</c> - which is behind a
        /// second gate the switcher owns (<c>_boatInput.enabled</c>) and an input device headless CI
        /// does not have. Two gates in series cannot be told apart by one observation.</para>
        /// </summary>
        public void DriveOars(float left, float right, bool brace)
        {
            if (_boat == null) return;

            if (!RowingStationManned)
            {
                _boat.SetOarInput(0f, 0f, false);
                return;
            }

            // The player rows the game's player style (GameConfig.PlayerRowingStyle): one field to
            // switch him to another. A repeat of the same style is a reference compare.
            _boat.SetRowingStyle(RowingStyle.ChooseForPlayer(GameServices.Config));
            _boat.SetOarInput(left, right, brace);
        }

        // ---- the autopilot switch (Helm/Autopilot, through the intents seam — ADR 0043) ----------

        private IControlIntentSource<AutopilotIntents> _autopilotOverride;

        /// <summary>The source the autopilot press is read from: a configured one, else the bindings
        /// asset's (installed in Core by the device layer), else nothing.</summary>
        public IControlIntentSource<AutopilotIntents> AutopilotInputSource
            => _autopilotOverride ?? AutopilotInput.Device;

        /// <summary>Hand the autopilot press a scripted source (a test, a journey); null restores the
        /// bindings asset's.</summary>
        public void ConfigureAutopilotInput(IControlIntentSource<AutopilotIntents> source)
            => _autopilotOverride = source;

        /// <summary>
        /// Read the autopilot press once and flick the switch on it. Public for the reason
        /// <see cref="DriveOars"/> is: a fixture can drive the one read without an input device.
        /// This component runs only while the player is at the helm (the switcher disables it
        /// otherwise), so the press means nothing on foot or on deck.
        /// </summary>
        public void ReadAutopilotSwitch()
        {
            if (_boat == null) return;
            IControlIntentSource<AutopilotIntents> source = AutopilotInputSource;
            if (source == null || !source.Read().Toggle) return;
            if (!_boat.ToggleAutopilot()) return;

            // Engaged: close any wheel steer session. A wheel left coasting under a live session writes
            // the steer every frame, which is a hand on the wheel and would hand the helm straight back.
            if (_relay == null) _relay = GetComponent<HelmControlRelay>();
            if (_relay != null) _relay.EndSteerDrag();
        }

        /// <summary>
        /// The steer the helm writes while the autopilot may hold it. Off, the read is the helm's own.
        /// On, a real steer input (past <see cref="HelmAutopilotSettings.SteerOverrideThreshold"/>)
        /// hands the helm back and is used at once; anything less passes the autopilot's last helm
        /// through, so this layer never fights it. Pure + static: the truth table is a test.
        /// </summary>
        public static float ArbitrateAutopilotSteer(float momentarySteer, bool autopilotEngaged,
                                                    float autopilotHelm, in HelmAutopilotSettings cfg,
                                                    out bool takeBack)
        {
            takeBack = false;
            if (!autopilotEngaged) return momentarySteer;
            if (HeadingHoldAutopilot.IsSteerOverride(momentarySteer, in cfg))
            {
                takeBack = true;
                return momentarySteer;
            }
            return autopilotHelm;
        }

        private void Update()
        {
            if (_boat == null) return;
            ReadAutopilotSwitch();

            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if (kb == null && gp == null) return;

            // A text field owns the keyboard (naming a waypoint on the plotter) — the helm's KEY reads
            // go deaf for as long as it does, on the RAW momentary read, before the steer ease and
            // before the wheel-session arbitration below (HelmKeyCapture's remarks say why that
            // ordering is the load-bearing part). The GAMEPAD stays live: you cannot type on one.
            if (!HelmKeysLive) kb = null;
            if (kb == null && gp == null) return;

            // The propulsion branch is the SAME decision the controller's physics uses (one source of
            // truth in BoatController.UsesEngineHelm) so input + physics can never disagree about a hull:
            // the Punt (Engine) gets the outboard helm, the Dory (Oars) keeps per-oar rowing.
            // ⚠️ Sail is tested FIRST and on HasSailPlan, in the order StepPhysics tests it: a sloop read
            // as oars would never write her steer, so a rudder left over on the controller (a hull swap,
            // an earlier writer) would keep turning her with nobody at the helm.
            BoatHullDef hull = _boat.Hull;
            if (hull != null && hull.HasSailPlan)
                ReadSail(kb, gp);
            else if (hull == null || BoatController.UsesEngineHelm(hull.Propulsion))
                ReadEngine(kb, gp);
            else
                ReadOars(kb);
        }

        /// <summary>
        /// The wheel steer-session arbitration (S2a, the <see cref="HiddenHarbours.Core.IHelmControl"/>
        /// contract): while the focused wheel holds a live session, a ZERO momentary read PRESERVES
        /// the wheel's held steer instead of stomping it back to centre; a REAL key/stick input ends
        /// the session and takes the channel back — one decisive handover, keys win, never a
        /// per-frame fight. Pure + static so the truth table is EditMode-testable without input
        /// devices (headless batchmode drops key events, so the PlayMode key-press check can only
        /// run opportunistically).
        /// </summary>
        public static float ArbitrateSteer(float momentarySteer, bool sessionActive, float heldSteer,
                                           out bool endSession)
        {
            endSession = false;
            if (!sessionActive) return momentarySteer;
            if (momentarySteer == 0f) return heldSteer;
            endSession = true;
            return momentarySteer;
        }

        /// <summary>
        /// Map the keyboard combo to each oar's stroke state (forward +1 / backward -1 / idle 0), per the
        /// owner's rowing table. W/S drive both oars ahead/astern; A engages the PORT (left) oar, D the
        /// STARBOARD (right). A one-sided key rows just that oar in the W/S direction; with no W/S it rows
        /// that oar forward and back-waters the other for a stationary pivot. Both (or neither) of A/D →
        /// both oars track the W/S drive. Pure + static so the table is unit-testable without the input loop.
        /// </summary>
        public static (float left, float right) OarStateFor(bool ahead, bool astern, bool portKey, bool stbdKey)
        {
            float drive = (ahead ? 1f : 0f) - (astern ? 1f : 0f);   // -1 / 0 / +1
            bool portOnly = portKey && !stbdKey;
            bool stbdOnly = stbdKey && !portKey;
            if (portOnly) return drive != 0f ? (drive, 0f) : (1f, -1f);   // port oar in drive dir, else pivot bow-right
            if (stbdOnly) return drive != 0f ? (0f, drive) : (-1f, 1f);   // stbd oar in drive dir, else pivot bow-left
            return (drive, drive);                                        // both oars together (or A+D cancel) → straight
        }

        /// <summary>The same strokes from a stick, but the stick says where she should go and not which oar to
        /// pull: pushed left she goes left, which is the starboard oar's work (owner 2026-12-31, pad only; the
        /// keys stay one key to one oar). Zero (the stick's dead zone, in the bindings asset) is no stroke.</summary>
        public static (float left, float right) OarStateFor(Vector2 stick)
        {
            if (stick == Vector2.zero) return (0f, 0f);
            Vector2 way = stick.normalized;
            const float eighth = 0.38268343f;   // sin 22.5: the edge between straight and a diagonal
            return OarStateFor(way.y > eighth, way.y < -eighth, portKey: way.x > eighth, stbdKey: way.x < -eighth);
        }

        // Differential hand-rowing (the dory): each oar's state comes from the combo table, then goes
        // through DriveOars, which is where the seat rule lives (owner 2026-09-09: rows only from
        // the thwart). Space braces both oars (a strong braking drag). The keys are read WHETHER OR
        // NOT she is seated: the gate is on the WRITE, so there is exactly one place a stroke can
        // get through, and it is the same place for every future input surface.
        private void ReadOars(Keyboard kb)
        {
            bool ahead  = kb != null && (kb.wKey.isPressed || kb.upArrowKey.isPressed);
            bool astern = kb != null && (kb.sKey.isPressed || kb.downArrowKey.isPressed);
            bool portKey = kb != null && (kb.aKey.isPressed || kb.leftArrowKey.isPressed);
            bool stbdKey = kb != null && (kb.dKey.isPressed || kb.rightArrowKey.isPressed);
            bool keys = ahead || astern || portKey || stbdKey;
            var (left, right) = keys ? OarStateFor(ahead, astern, portKey, stbdKey) : OarStateFor(PadInput.Row);
            // Space (RT on a pad) = brace = brake/stop
            DriveOars(left, right, (kb != null && kb.spaceKey.isPressed) || PadInput.Held(PadAct.Work));
        }

        // Engine helm — the STEPPED-AND-HELD notched throttle (owner directive 2026-08-03). Presses
        // step a detent; the drive HOLDS between presses (read back from the controller — the ONE
        // owner); held keys walk on after a data-driven delay; Z (or gamepad B) chops to neutral.
        // Steer stays momentary: keys full-lock, gamepad stick analog.
        private void ReadEngine(Keyboard kb, Gamepad gp)
        {
            HelmThrottleSettings cfg = GameServices.HelmThrottle;
            HelmControlRelay.EffectiveNotches(_boat.Hull, in cfg, out int aheadN, out int asternN);

            bool aheadEdge  = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                           || (gp != null && gp.dpad.up.wasPressedThisFrame);
            bool aheadHeld  = (kb != null && (kb.wKey.isPressed || kb.upArrowKey.isPressed))
                           || (gp != null && gp.dpad.up.isPressed);
            bool asternEdge = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame))
                           || (gp != null && gp.dpad.down.wasPressedThisFrame);
            bool asternHeld = (kb != null && (kb.sKey.isPressed || kb.downArrowKey.isPressed))
                           || (gp != null && gp.dpad.down.isPressed);
            bool neutral    = (kb != null && kb[_neutralKey].wasPressedThisFrame)
                           || (gp != null && gp.buttonEast.wasPressedThisFrame);

            float dt = Time.deltaTime;
            int steps = HelmThrottleStepMath.TickRepeat(ref _aheadRepeat, aheadEdge, aheadHeld,
                                                        dt, cfg.HoldRepeatDelaySec, cfg.HoldRepeatPerSec)
                      - HelmThrottleStepMath.TickRepeat(ref _asternRepeat, asternEdge, asternHeld,
                                                        dt, cfg.HoldRepeatDelaySec, cfg.HoldRepeatPerSec);

            // The drive is read back from the controller — whoever moved it last (these keys, the
            // gamepad, or the overlay's mouse drag) — then stepped. No second copy, no drift.
            float drive = _boat.Throttle;
            if (neutral) drive = 0f;
            else if (steps != 0) drive = HelmThrottleStepMath.StepMany(drive, steps, aheadN, asternN);

            _boat.SetControl(drive, ReadSteer(kb, gp, dt));
        }

        // The steer read the engine helm and the sail helm SHARE — the momentary key target, the
        // analog stick, the wheel-session arbitration and the ease, in that order. One read, so the
        // rudder answers A/D the same way whatever is driving her.
        private float ReadSteer(Keyboard kb, Gamepad gp, float dt)
        {
            // Steer keys are a momentary TARGET (−1/0/+1), not the command itself (S4.5).
            float target = ((kb != null && (kb.dKey.isPressed || kb.rightArrowKey.isPressed)) ? 1f : 0f)
                         - ((kb != null && (kb.aKey.isPressed || kb.leftArrowKey.isPressed)) ? 1f : 0f);
            bool analog = false;
            if (gp != null && target == 0f)
            {
                float stick = gp.leftStick.x.ReadValue();
                // A DEFLECTED stick is already an analog position — easing it would only add lag, so
                // it goes straight through. At rest it is indistinguishable from "no key", and falls
                // through to the ease, which winds a partial deflection out in a fraction of a lock.
                if (stick != 0f) { target = stick; analog = true; }
            }

            // The autopilot, when it holds the helm, comes BEFORE the wheel session and the ease: its
            // helm is passed through untouched unless a real steer input takes the helm back, and then
            // that input steers from this frame on, eased from the autopilot's own angle (no snap).
            if (_boat.AutopilotEngaged)
            {
                float held = ArbitrateAutopilotSteer(target, true, _boat.Steer, _boat.AutopilotSettings,
                                                     out bool takeBack);
                if (!takeBack) return held;
                _boat.DisengageAutopilot(AutopilotDisengage.SteerInput);
            }

            // Wheel steer-session arbitration (S2a, the IHelmControl contract) runs on the RAW
            // momentary read, BEFORE the ease: the eased tail after a key release is this component's
            // own follow-through, not a fresh input, and must never read as one and break a wheel
            // session it never touched.
            if (_relay == null) _relay = GetComponent<HelmControlRelay>();
            bool sessionActive = _relay != null && _relay.SteerDragActive;
            target = ArbitrateSteer(target, sessionActive, _boat.Steer, out bool endSession);
            if (endSession) _relay.EndSteerDrag();

            // Ease the COMMAND toward the target — never the wheel graphic, which mirrors Steer and
            // would otherwise show less lock than the rudder has (a lying instrument). The ease reads
            // the live steer back from the ONE owner rather than keeping a copy, so taking the channel
            // over from a held wheel session starts at the wheel's own angle and cannot snap, and a
            // live session (whose arbitrated target IS the held steer) is passed through untouched.
            return analog
                ? target
                : HelmSteerEase.Step(_boat.Steer, target, dt, GameServices.HelmWheel.SteerEaseSeconds);
        }

        // Sail helm — the rudder and nothing else (see DriveSailHelm).
        private void ReadSail(Keyboard kb, Gamepad gp) => DriveSailHelm(ReadSteer(kb, gp, Time.deltaTime));

        /// <summary>
        /// <b>The one way a sail hull's helm reaches her.</b> The sail twin of <see cref="DriveOars"/>,
        /// behind the same gate and for the same reason: every read that wants to steer a sloop comes
        /// through here, so "only from the helm" is stated once.
        ///
        /// <para><b>Manned</b> (<see cref="RowingStationManned"/> — the helm slot names this hull), the
        /// steer goes to the controller and the throttle is written <b>0</b>. The wind is her drive
        /// (<c>ApplySailDrive</c> never reads the throttle), and the zero is not decoration: a throttle
        /// carried in from an engine hull by a hull swap would otherwise sit on the controller, and the
        /// next engine hull she swaps to reads her drive back from there.</para>
        ///
        /// <para><b>Unmanned</b>, it writes a ZERO steer and throttle rather than declining — the
        /// DriveOars rule: returning early would leave the last rudder standing, a sloop that keeps
        /// turning because she was turning when the helmsman stood up.</para>
        ///
        /// <para><b>⚠ It writes only the controller on its own GameObject.</b> A hull another writer
        /// drives — the arrival skipper's (<c>HelmedBoat</c>), an NPC's later — carries no
        /// DevBoatInput, so this zero cannot reach her; and on the player's own hull the Player lane's
        /// <c>ControlSwitcher</c> disables this component whenever she is not Aboard.</para>
        ///
        /// <para>Arbitration: on a sail hull the relay reports no engine helm, so
        /// <c>HelmControlRelay.SteerDragActive</c> is false and <see cref="ArbitrateSteer"/> passes the
        /// key read straight through. Public for the reason DriveOars is: a fixture can vary the gate
        /// and watch the rudder without an input device headless CI does not have.</para>
        /// </summary>
        public void DriveSailHelm(float steer)
        {
            if (_boat == null) return;

            if (!RowingStationManned)
            {
                _boat.SetControl(0f, 0f);
                return;
            }

            _boat.SetControl(0f, steer);
        }
    }
}
