using UnityEngine;
using UnityEngine.InputSystem;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The walker's headlamp and optional legacy lantern. The headlamp starts in his pocket, dark, and
    /// L answers it only while he is on foot: a press with it in the pocket puts it on, lit; a tap while
    /// it is worn switches the beam; holding L (<see cref="GameConfig.WalkerHeadlampHoldSeconds"/>) takes
    /// it off into the pocket. The headlamp follows the visible mesh head after the figure poses,
    /// holds its last root-relative point through sprite poses, and retains the legacy lift until
    /// a first head point exists. Both lamps remain children of the player for the shadow carrier rule.
    /// The default-off config switch restores automatic lantern behaviour without changing the key.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WalkerLights : MonoBehaviour
    {
        // ---- the mounting, in metres up his body ------------------------------------------------
        // Both are BLOOM LIFTS (SceneLight.BloomLiftMetres): the height the lit fitting itself hangs at,
        // which is what #733 made the glow's home. The POOL each throws still lands on the ground at his
        // feet, which is where a pool belongs and where LampPoolSystem draws it.

        /// <summary>Height of the lantern on his back-sling, metres. The rod-sling anchor
        /// (<c>CarryMountKind.Back</c>) sits about here on a 1.7 m character.</summary>
        public const float LanternLiftMetres = 1.05f;

        /// <summary>Legacy lift before a visible mesh publishes its first head point, metres.</summary>
        public const float HeadlampLiftMetres = 1.55f;

        /// <summary>The key the beam answers — the SAME one the boat's searchlight uses, deliberately.
        /// See <see cref="WalksHisOwnBeam"/> for why that is safe.</summary>
        public const Key ToggleKey = Key.L;

        private SceneLight _lantern;
        private Headlamp _headlamp;
        private float _pressedAt;
        private bool _pressAnswered = true;

        /// <summary>The carried lantern (null before wake).</summary>
        public SceneLight Lantern => _lantern;

        /// <summary>The headlamp, worn or pocketed (null before wake).</summary>
        public Headlamp Beam => _headlamp;

        // =============================================================================================
        //  ⭐ WHOSE BEAM ANSWERS THE KEY — the partition, and why it needs no arbitration
        // =============================================================================================

        /// <summary>
        /// <b>Is the walker the one whose beam answers the switch right now?</b> True exactly when he is
        /// on his own two feet ashore.
        ///
        /// <para><b>⭐ The charter asked that "only ONE of the two beams may answer the key at a time", and
        /// this delivers it BY CONSTRUCTION rather than by arbitrating.</b> The boat's searchlight answers
        /// the key when <c>BoatSpotlight.PlayerSwitchesThisBeam</c> is true, which is
        /// <c>GameServices.Helm.IsPlayersBoat(...)</c> — and <c>ControlSwitcher</c> sets the player's boat
        /// to non-null for exactly <c>ControlMode.Aboard || ControlMode.OnDeck</c>. This reads the SAME
        /// underlying mode through Core's actor probe and answers for <c>OnFoot</c>. The two predicates
        /// therefore partition <see cref="ControlMode"/> and cannot both hold — not because anything
        /// negotiates, but because they are two halves of one enum. <c>Driving</c> belongs to neither: a
        /// road vehicle's headlights are the road fleet's, not his.</para>
        ///
        /// <para>The partition is asserted over every member of <c>ControlMode</c> rather than trusted to
        /// this paragraph — the enum is append-only Core contract, and the next mode added to it would
        /// otherwise silently belong to nobody or to both.</para>
        /// </summary>
        public static bool WalksHisOwnBeam =>
            InteractActorProbe.Has && InteractActorProbe.Current.Context == InteractContext.OnFoot;

        /// <summary>
        /// <b>Is the HEADLAMP his to wear and switch here?</b> (the seat's ruling, 2026-11-25: on and following
        /// his drawn head while he rows or stands in an open boat; off at a helm that has a boat spotlight.)
        ///
        /// <para>On his feet, always. Aboard (on her deck or at her oars or wheel), only when his boat carries
        /// no spotlight that the lamp key switches: a dory or a skiff has none, so the key and the light are
        /// his. A boat whose spotlight answers the key keeps the key partition of
        /// <see cref="WalksHisOwnBeam"/> whole: one key, one beam, and on that boat the beam is hers. Driving
        /// a road vehicle is neither.</para>
        /// </summary>
        public static bool HeadlampIsHis(InteractContext context, bool boatSpotlightAnswersTheKey)
        {
            if (context == InteractContext.OnFoot) return true;
            bool aboard = context == InteractContext.OnDeck || context == InteractContext.AtHelm;
            return aboard && !boatSpotlightAnswersTheKey;
        }

        // The player's boat the spotlight lookup was made for, and what it found (one lookup per boat
        // change, never per frame).
        private object _spotBoat;
        private BoatSpotlight _spotOfBoat;

        /// <summary>Does the boat he is aboard carry a spotlight the lamp key switches?</summary>
        private bool BoatSpotlightAnswersTheKey()
        {
            object boat = GameServices.Helm.PlayersBoat;
            if (!ReferenceEquals(boat, _spotBoat))
            {
                _spotBoat = boat;
                GameObject go = boat as GameObject;
                if (go == null && boat is Component c && c != null) go = c.gameObject;
                _spotOfBoat = go != null ? go.GetComponentInChildren<BoatSpotlight>(true) : null;
            }
            return _spotOfBoat != null && _spotOfBoat.isActiveAndEnabled && _spotOfBoat.PlayerSwitchesThisBeam;
        }

        /// <summary>
        /// <b>Does the walker own the decor light singleton this frame?</b> True when he is walking his
        /// own beam AND that beam is lit.
        ///
        /// <para><b>⚠️ This one DOES need a guard, and the charter's "one publisher" is why.</b> The lit
        /// decor path (<c>SpriteLitDecor.hlsl</c>) lights trees, shrubs and shore plants from ONE global
        /// lamp — <c>_BoatLightPos</c>/<c>_BoatLightDir</c> — and every <see cref="BoatSpotlight"/> in the
        /// scene writes it every frame, INCLUDING a boat whose beam is off, which writes zeros. So a
        /// moored dory forty metres away would blank his headlamp's contribution on whichever frames its
        /// Update ran last: no error, no warning, and the trees in front of him flickering unlit by script
        /// order. <see cref="BoatSpotlight"/> therefore stands off the singleton while this is true — and
        /// <see cref="Headlamp"/>'s <c>LateUpdate</c> writes it in their place. Those two are ONE change and
        /// neither is correct alone: standing the boats off without putting his lamp there would freeze the
        /// trees under whatever a boat wrote last, which reads as woods lit by a lamp that is not there.</para>
        ///
        /// <para>It is the narrowest guard that closes it: the boat's own water-light array slot is
        /// untouched, so the sea is lit exactly as before, and at the helm — where he cannot be on foot —
        /// this is false and the searchlight's every byte is unchanged.</para>
        /// </summary>
        public static bool OwnsDecorLight { get; private set; }

        // =============================================================================================
        //  THE KEY — one input, two gestures
        // =============================================================================================

        /// <summary>What one frame of the lamp key asks of the headlamp.</summary>
        public enum LampKeyAction { None, PutOn, Toggle, Pocket }

        /// <summary>
        /// <b>One key, read as a press, a tap and a hold.</b> With the lamp in his pocket the PRESS puts it
        /// on, lit, at once. With it worn, a press released before <paramref name="holdSeconds"/> is a TAP
        /// and switches the beam; held that long it goes back in the POCKET (and out), and the release that
        /// follows does nothing. <paramref name="answered"/> carries one press's state between frames.
        ///
        /// <para>Pure, so the rule is asserted in EditMode; <c>Update</c> only feeds it the keyboard.</para>
        /// </summary>
        public static LampKeyAction ReadLampKey(bool pressedThisFrame, bool isPressed, bool releasedThisFrame,
                                                float heldSeconds, float holdSeconds, bool worn, ref bool answered)
        {
            if (pressedThisFrame)
            {
                answered = false;
                if (!worn) { answered = true; return LampKeyAction.PutOn; }
            }
            if (answered) return LampKeyAction.None;
            if (isPressed && heldSeconds >= holdSeconds) { answered = true; return LampKeyAction.Pocket; }
            if (releasedThisFrame) { answered = true; return LampKeyAction.Toggle; }
            return LampKeyAction.None;
        }

        /// <summary>Apply one <see cref="LampKeyAction"/> to a headlamp.</summary>
        public static void Apply(Headlamp lamp, LampKeyAction action)
        {
            if (lamp == null) return;
            switch (action)
            {
                case LampKeyAction.PutOn: lamp.PutOn(); break;
                case LampKeyAction.Toggle: lamp.Toggle(); break;
                case LampKeyAction.Pocket: lamp.TakeOff(); break;
            }
        }

        // =============================================================================================
        //  INSTALL
        // =============================================================================================

        private static bool _installed;

        /// <summary>
        /// Self-install after the first scene loads, the shape every ambient Art system in this project
        /// uses (<see cref="PlayerShadowInstaller"/>, <c>DayNightController</c>). The player may not exist
        /// yet — the host waits for him rather than giving up.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("WalkerLights") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<WalkerLights>();
        }

        /// <summary>For fixtures: forget that the runtime host was installed.</summary>
        public static void ResetInstallForTests()
        {
            _installed = false;
            OwnsDecorLight = false;
        }

        /// <summary>
        /// For fixtures: declare who owns the decor lamp this frame, without running one.
        ///
        /// <para>The flag is assigned in <c>Update</c>, and EditMode runs no Unity messages — so the two
        /// halves of "one publisher" (the boats standing off, and <see cref="Headlamp"/> writing in their
        /// place) could otherwise only be asserted in PlayMode, where they would be a render question
        /// rather than a rule. <see cref="ResetInstallForTests"/> clears it again.</para>
        /// </summary>
        public static void SetOwnsDecorLightForTests(bool owns) => OwnsDecorLight = owns;

        private void OnDisable() => OwnsDecorLight = false;

        private void Update()
        {
            Transform him = FindWalker();
            if (him == null) { OwnsDecorLight = false; return; }
            if (_lantern == null || _headlamp == null) Build(him);

            TakeUpTheLamp();
            bool onFoot = WalksHisOwnBeam;
            bool headlampHis = InteractActorProbe.Has &&
                               HeadlampIsHis(InteractActorProbe.Current.Context,
                                             !onFoot && BoatSpotlightAnswersTheKey());

            // The SWITCH, read the way BoatSpotlight reads it — New Input System only (Keyboard.current);
            // legacy UnityEngine.Input compiles in this project and then throws at runtime.
            //
            // ⭐ ONE PLACE, so the input-intents lane (ADR 0043) can lift it. When WalkIntents grows a lamp
            // press this is the only block that changes; ReadLampKey already holds the rule.
            var kb = Keyboard.current;
            if (headlampHis && _headlamp != null)
            {
                var key = kb?[ToggleKey];
                bool pressed = (key != null && key.wasPressedThisFrame) || PadInput.Pressed(PadAct.Lamp);
                bool down = (key != null && key.isPressed) || PadInput.Held(PadAct.Lamp);
                bool up = (key != null && key.wasReleasedThisFrame) || PadInput.Released(PadAct.Lamp);
                if (pressed) _pressedAt = Time.unscaledTime;
                float hold = GameServices.Config != null
                    ? GameServices.Config.WalkerHeadlampHoldSeconds : GameConfig.DefaultWalkerHeadlampHoldSeconds;
                Apply(_headlamp, ReadLampKey(pressed, down, up,
                                             Time.unscaledTime - _pressedAt, hold, _headlamp.IsWorn, ref _pressAnswered));
            }
            else _pressAnswered = true;   // a press that leaves his feet is spent, not carried aboard
            KeepTheLamp();

            // Both lamps are his only while he is on his own two feet ashore. On a deck or at a wheel
            // the boat's own lights are the picture (boat-lights PR 2a-2c), and a carried pool on a lit
            // deck is noise; it is also the one rule that keeps the key partition and the lamps agreeing
            // about what "on foot" means.
            bool automaticLantern = GameServices.Config != null
                ? GameServices.Config.WalkerAutoLantern : GameConfig.DefaultWalkerAutoLantern;
            if (_lantern != null) _lantern.enabled = onFoot && automaticLantern;
            // The headlamp is his in an open boat too (HeadlampIsHis); the lantern stays an ashore light.
            if (_headlamp != null) _headlamp.SetLive(headlampHis);

            OwnsDecorLight = headlampHis && _headlamp != null && _headlamp.IsOn;

            // Aim: SceneLight throws its cone along transform.up, the same contract BoatSpotlight aims by.
            // Once his head is drawn the lamp aims itself by that head (Headlamp.AimsByDrawnHead: the beam
            // follows the sprite, the owner 2026-11-25); until then the probe's facing stands in.
            if (_headlamp != null && headlampHis && !_headlamp.AimsByDrawnHead)
            {
                Vector2 facing = InteractActorProbe.Current.Facing;
                if (facing.sqrMagnitude > 1e-6f)
                    _headlamp.transform.up = new Vector3(facing.x, facing.y, 0f);
            }
        }

        /// <summary>
        /// His transform, through Core. <see cref="GameServices.PlayerTransform"/> is the published seam;
        /// the name lookup is the same fallback the sibling installers keep, for a bare art scene where
        /// nothing has claimed the slot.
        ///
        /// <para>⚠️ <c>!= null</c> and not <c>?.</c> — a destroyed Unity object is fake-null, and the
        /// null-conditional operator does not see it (<c>GameServices.PlayerTransform</c>'s own note).</para>
        /// </summary>
        // ---- kept in the save: on his head or in his pocket, lit or not -------------------------------

        private SaveData _lampOf;   // the game the lamp was last set from
        private bool _keptWorn, _keptLit;

        /// <summary>Another game is being played: the lamp as it was there. No number: in his pocket, and off.</summary>
        private void TakeUpTheLamp()
        {
            SaveData game = GameServices.Save?.Current;
            if (game == null || _headlamp == null || ReferenceEquals(game, _lampOf)) return;
            _lampOf = game;
            _keptWorn = SaveNumbers.Get(game, SaveNumberKeys.HeadlampWorn(SavePlayerKeys.Local), 0d) > 0d;
            _keptLit = _keptWorn && SaveNumbers.Get(game, SaveNumberKeys.HeadlampLit(SavePlayerKeys.Local), 0d) > 0d;
            _headlamp.SetWorn(_keptWorn);
            if (_keptWorn) _headlamp.SetOn(_keptLit);
        }

        private void KeepTheLamp()
        {
            if (_headlamp == null || _lampOf == null || !ReferenceEquals(_lampOf, GameServices.Save?.Current)) return;
            if (_headlamp.IsWorn == _keptWorn && _headlamp.IsOn == _keptLit) return;
            _keptWorn = _headlamp.IsWorn;
            _keptLit = _headlamp.IsOn;
            SaveNumbers.Set(_lampOf, SaveNumberKeys.HeadlampWorn(SavePlayerKeys.Local), _keptWorn ? 1d : 0d);
            SaveNumbers.Set(_lampOf, SaveNumberKeys.HeadlampLit(SavePlayerKeys.Local), _keptLit ? 1d : 0d);
        }

        private static Transform FindWalker()
        {
            Transform t = GameServices.PlayerTransform;
            if (t != null) return t;
            var go = GameObject.Find(PlayerShadowInstaller.DefaultPlayerObjectName);
            return go != null ? go.transform : null;
        }

        /// <summary>
        /// Hang the two lamps under him. Parenting is what makes the carrier rule work — see the class
        /// note — so this is never a free-standing object tracking his position.
        /// </summary>
        private void Build(Transform him)
        {
            if (_lantern == null)
            {
                var go = new GameObject("WalkerLantern");
                go.transform.SetParent(him, worldPositionStays: false);
                _lantern = go.AddComponent<SceneLight>();
                LightPresets.Apply(_lantern, LightPresets.Kind.Lantern);
                _lantern.ReachMetres = LightPresets.ReachMetres(LightPresets.Kind.Lantern);
                _lantern.BloomLiftMetres = LanternLiftMetres;
                _lantern.LampHeightMeters = LanternLiftMetres;   // what its cast shadows are thrown from
                _lantern.CastsShadows = true;
            }

            if (_headlamp == null)
            {
                var go = new GameObject("WalkerHeadlamp");
                go.transform.SetParent(him, worldPositionStays: false);
                _headlamp = go.AddComponent<Headlamp>();
                _headlamp.Configure(HeadlampLiftMetres);
                _lampOf = null;   // a new lamp: set it from the save
            }
        }
    }
}
