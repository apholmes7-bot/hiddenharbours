using UnityEngine;
using UnityEngine.InputSystem;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The player at work with a long tool in both hands</b> (<see cref="WorkMoveDef"/>). He walks to his place, takes the
    /// tool up, works while the interact key or button is held, and puts it up again. What the tool does is told at the moment
    /// it meets the work and not before. Walking away, a dialogue or a pause ends it at once, with nothing half done.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(110)]   // after the body is posed for the frame: the tool is drawn in the hands it has now
    public sealed class PlayerWorkActs : MonoBehaviour, IWorkFigure
    {
        private readonly WorkActRun _run = new WorkActRun();
        private IReachingFeet _walk;
        private IsoCharacterSprite _character;
        private CarryHands _hands;
        private PlayerHandActs _acts;
        private DeckRiderMeshPresenter _body;
        private FigureClipPropMeshes _tool;
        private WorkDeed _deed;
        private Vector2 _at;
        private float _bearing;
        private bool _holdsHeading, _walkedAtFirst;
        private Transform _stoodOn;

        /// <summary>The key, as a test holds it. Null: the keyboard or the pad.</summary>
        public System.Func<bool> KeyHeld { get; set; }

        public bool IsWorking => _run.Active;
        public WorkActRun Run => _run;

        /// <summary>How many tools are drawn in his hands now.</summary>
        public int ToolsDrawn => _tool != null ? _tool.DrawnCount : 0;

        private void Awake()
        {
            _walk = GetComponent<PlayerWalkController>();
            TryGetComponent(out _character);
            TryGetComponent(out _hands);
        }

        private void OnEnable() => WorkActs.Register(InteractActor.LocalPlayerKey, this);

        private void OnDisable()
        {
            End();
            WorkActs.Unregister(InteractActor.LocalPlayerKey, this);
        }

        private void OnDestroy() => _tool?.Dispose();

        private bool OnFoot => _walk != null && _walk.OnItsFeet && !_walk.Swimming;

        public bool CanWork
        {
            get
            {
                if (!isActiveAndEnabled || _run.Active || !OnFoot) return false;
                if (_acts == null) TryGetComponent(out _acts);
                if (_acts != null && _acts.IsReaching) return false;
                if (_hands == null || _hands.Slots == null || _hands.Slots.CanTake(HandLoad.Container, true) == HandSlotRefusal.None
                    || _hands.GivesWayTo(HandLoad.Container, true) != null) return true;
                // What he can put under his arm is not in the way, nor is the rod or shovel beside it.
                CarriableLoad tucks = UnderHisArm(out ICarriable beside);
                return tucks != null && (beside == null || beside is CarriableTool { Tool: { StowOnBack: true } });
            }
        }

        private CarriableLoad _tucked;

        private CarriableLoad UnderHisArm(out ICarriable beside)
        {
            HandSlots slots = _hands.Slots;
            beside = slots.Right;
            if (slots.Left is CarriableLoad left && left != null && left.Look.Tucks) return left;
            beside = slots.Left;
            return slots.Right is CarriableLoad right && right != null && right.Look.Tucks ? right : null;
        }

        public bool TryWork(WorkMoveDef move, Vector2 at, WorkDeed contact)
        {
            if (move == null || contact == null || !CanWork) return false;
            if (_hands != null) _hands.PutLongToolOnBack();   // a rod or a shovel goes on his back first
            _deed = contact;
            _at = at;
            _stoodOn = transform.parent;
            _walkedAtFirst = Asked;
            _run.Begin(move);
            _tucked = _hands != null && _hands.Slots != null ? UnderHisArm(out _) : null;
            if (_tucked != null) _tucked.Tucked = true;
            return true;
        }

        private bool Asked => _walk.AskedMove.sqrMagnitude > 0.0001f;

        private bool Held
        {
            get
            {
                if (KeyHeld != null) return KeyHeld();
                Keyboard keys = Keyboard.current;
                return keys != null && keys[Key.E].isPressed || PadInput.Held(PadAct.Interact);
            }
        }

        private void Update()
        {
            if (!_run.Active) return;
            if (!OnFoot || transform.parent != _stoodOn || InteractionGate.IsBlocked || ControlIntentGates.WorldStopped) { End(); return; }
            bool asked = Asked;
            if (!asked) _walkedAtFirst = false;
            if (asked && !_walkedAtFirst) { End(); return; }   // he walks away
            if (_acts != null && _acts.IsReaching) return;       // the rod is on its way to his back

            Vector2 to = _at - (Vector2)transform.position;
            if (_run.Now == WorkActRun.Stage.Coming && to.sqrMagnitude > 0.0025f) _bearing = IsoGround.BearingDegrees(to);
            Vector2 way = Compass(_bearing), left = to - way * _run.Move.StandOffMeters;
            bool close = left.sqrMagnitude <= _run.Move.NearMeters * _run.Move.NearMeters;
            bool struck = _run.Step(Time.deltaTime, close, Held);
            if (!_run.Active) { End(); return; }
            Turn();
            Walk(left, way);
            if (struck) _run.Struck(_deed());
        }

        private void Turn()
        {
            if (_run.Now == WorkActRun.Stage.Coming || _holdsHeading || _character == null || _character.IsHeadingHeld) return;
            _character.HoldHeading(_bearing);
            _holdsHeading = true;
        }

        private void Walk(Vector2 left, Vector2 way)
        {
            IReachingFeet feet = _walk;
            if (_run.Now == WorkActRun.Stage.Coming) feet.Guide(left.normalized, null);
            else if (_run.Now == WorkActRun.Stage.Working && _run.Move.StepMeters > 0f)
                feet.Guide(Vector2.zero, way * (_run.Move.StepMeters / _run.Move.LoopSeconds));
            else feet.Guide(Vector2.zero, Vector2.zero);
        }

        // A metre of ground that way, as the picture draws it.
        private static Vector2 Compass(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r) * IsoGround.GroundDepthScale);
        }

        private void End()
        {
            bool was = _run.Active || _holdsHeading;
            _run.Stop();
            _deed = null;
            if (_tucked != null) _tucked.Tucked = false;
            _tucked = null;
            if (was && _walk != null) _walk.EndGuide();
            if (_holdsHeading && _character != null) _character.ReleaseHeading();
            _holdsHeading = false;
        }

        // ---- the picture ----

        /// <summary>The body's clip and frame for the work, as <see cref="PlayerHandActs.TryMeshPose"/> gives the hand's.</summary>
        public bool TryMeshPose(CharacterSkinDef skin, out string key, out int frame, out float heading)
        {
            key = null; frame = 0; heading = _character != null ? _character.HeadingDegrees : 0f;
            if (!_run.Shown || skin == null || !skin.IsUsable() || _character == null || _character.IsSuspended) return false;
            string clipKey = _run.Clip;
            if (!skin.DrawsAsMesh(clipKey) || !skin.TryGetClip(clipKey, out CharacterSkinDef.SkinClip clip)
                || !clip.KeysWellFormed(skin.BoneCount)) return false;
            key = clipKey;
            frame = _run.Frame(clip.FrameCount);
            return true;
        }

        private void LateUpdate()
        {
            if (!_run.Shown) { if (_tool != null && _tool.Drawing) _tool.Hide(); return; }
            if (_body == null) _body = GetComponentInChildren<DeckRiderMeshPresenter>();
            IsoCharacterFigureRenderer figure = _body != null ? _body.AshoreFigure : null;
            if (figure == null) return;
            _tool ??= new FigureClipPropMeshes(transform, "WorkTool");
            _tool.TryDraw(true, figure);
        }
    }
}
