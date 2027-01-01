using System.Collections.Generic;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenHarbours.App
{
    public sealed partial class ArrivalOpening
    {
        public enum LessonStep { None, Creating, Tradition, Rod, Fishing, Retry, Bucket, Approach, Question, Return, Depart }
        public LessonStep Lesson { get; private set; }
        public bool Teaching => Lesson != LessonStep.None;
        public FishingState Line => _line != null ? _line.State : FishingState.Idle;
        public DialoguePresenter Instructor => _talk;
        public int OnIce => _ice.Count;
        public bool LidClosed => _pail.UsedUnits == 0 && OnIce > 0 &&
            _ice[OnIce - 1].Freshness.Mode == StorageMode.Iced;

        // The captain's equipment is local to this voyage. ShipHold would mirror into the
        // player's OWN hull on every add, even though she is a passenger here.
        readonly Pail _pail = new Pail();
        readonly List<CatchItem> _ice = new List<CatchItem>();
        sealed class Pail : IHold
        {
            readonly List<CatchItem> _items = new List<CatchItem>(1);
            public int CapacityUnits => 1;
            public int UsedUnits => _items.Count;
            public IReadOnlyList<CatchItem> Items => _items;
            public bool TryAdd(CatchItem item)
            {
                if (_items.Count != 0 || !CatchKeep.MayKeep(in item)) return false;
                _items.Add(item);
                return true;
            }
            public void Clear() => _items.Clear();
        }

        // Only the first fish is the passenger's. Repeated practice cannot finance a boat.
        // Take it out of ice at handover, before the existing arrived flag and save write.
        CatchItem? _firstCatch;

        void GiveFirstCatch()
        {
            if (!_firstCatch.HasValue) return;
            var bucket = _player.GetComponentInParent<ClamBucket>();
            var fish = _firstCatch.Value;
            var spoil = SpoilContext.Capture();
            var fresh = Freshness.WithMode(fish.Freshness, spoil.NowGameSeconds,
                fish.SpoilPerDay, spoil.SecondsPerDay, spoil.Policy, StorageMode.Ambient);
            if (bucket != null && bucket.TryAdd(fish.WithFreshness(fresh))) _firstCatch = null;
            else Debug.LogError("[ArrivalOpening] No room for the first fish in the starting bucket.");
        }

        FishingController _line;
        DialoguePresenter _talk;
        string _hint;
        CarryHands _hands;
        PlayerHandActs _acts;
        LessonStep _triedFor;
        CatchItem _lessonFish;
        CarriableTool _loan;
        SpriteRenderer _bucket, _tub, _rack;
        Rigidbody2D _lying;
        RigidbodyConstraints2D _free;
        Vector2 _instructor;
        Camera _lens;
        bool _headIn;

        void BeginLesson()
        {
            if (_seaOpening.LoanRod == null || _seaOpening.LessonFish == null) return;
            _hands = _player.GetComponentInParent<CarryHands>();
            _acts = _player.GetComponentInParent<PlayerHandActs>();
            _lying = _boat.GetComponent<Rigidbody2D>();
            _free = _lying.constraints;
            _lying.constraints = RigidbodyConstraints2D.FreezeAll;
            _deckWalk.SeedFromDeckPoint(_seaOpening.Passenger, DrawnHeadingDegrees(), DrawnHeadingDegrees());
            _instructor = _seaOpening.Skipper;
            Lesson = LessonStep.Creating;
            Hint(string.Empty);
            _talk = gameObject.AddComponent<DialoguePresenter>();
            _talk.WireKitArt(_seaOpening.BubblePanel, _seaOpening.ChoiceGold, _seaOpening.BubbleTails);
            var rig = new GameObject("Borrowed line");
            rig.transform.SetParent(transform, false);
            rig.SetActive(false);
            _line = rig.AddComponent<FishingController>();
            _line.ConfigureLesson(_pail, _seaOpening.LessonFish, _seaOpening.SeaRegion.Id, GameServices.Config);
            _line.Angler = _player;
            _line.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            var profile = _seaOpening.LoanRod.RodFishing;
            profile.TakeWindowMultiplier *= _seaOpening.StrikeWindowScale;
            profile.LineStrengthMultiplier *= _seaOpening.LineStrengthScale;
            _line.ConfigureRod(profile);
            // Tick explicitly. Do not install a different school model over the live region.
            EventBus.Subscribe<DialogueOptionPicked>(OnLessonAnswer);
        }

        void EndLesson()
        {
            if (!Teaching) return;
            Lesson = LessonStep.None;
            EventBus.Unsubscribe<DialogueOptionPicked>(OnLessonAnswer);
            Hint(null);
            if (_lying != null) _lying.constraints = _free;
            if (_loan != null && _hands != null) _hands.TryStowInto(_loan, _boatRoot);
            if (_loan != null) Destroy(_loan.gameObject);
            if (_skipperSkin != null) _skipperSkin.HoldSpeed(0f);
            if (_rack != null) _rack.enabled = false;
            if (_bucket != null) _bucket.enabled = false;
            if (_tub != null) _tub.enabled = false;
        }

        SpriteRenderer Fitting(Sprite sprite, float scale, Vector3 point)
        {
            var image = new GameObject(sprite != null ? sprite.name : nameof(SpriteRenderer)).AddComponent<SpriteRenderer>();
            image.transform.SetParent(_skipperFigure != null ? _skipperFigure.parent : _boatRoot, false);
            if (sprite == null || _skipperRenderer == null) return image;
            image.sprite = sprite;
            image.sortingLayerID = _skipperRenderer.sortingLayerID;
            image.sortingOrder = _skipperRenderer.sortingOrder;
            // The rig sheets include transparent margins and a measured foot pivot.
            image.transform.localScale = Vector3.one * scale;
            Vector2 at = DeckAreaMath.DeckToWorld(new Vector2(point.x, point.y), point.z,
                                                DrawnHeadingDegrees(), BakeElevationDegrees());
            image.transform.localPosition = new Vector3(at.x, at.y, _skipperRestPosition.z);
            return image;
        }

        void PoseInstructor(ref Vector3 helm, float heading)
        {
            bool moving = Lesson == LessonStep.Approach || Lesson == LessonStep.Return || Lesson == LessonStep.Depart;
            Vector2 target = Lesson == LessonStep.Depart ? (Vector2)helm :
                Lesson == LessonStep.Return ? _seaOpening.Skipper : _seaOpening.BesidePassenger;
            Vector2 direction = (moving ? target : _seaOpening.Passenger) - _instructor;
            if (_skipperSkin != null)
            {
                _skipperSkin.HoldHeading(heading + ArrivalPilot.CompassOf(direction));
                _skipperSkin.HoldSpeed(moving ? _deckWalkSpeed : 0f);
            }
            helm = new Vector3(_instructor.x, _instructor.y, _deckWalk.HeightMetres);
        }

        void ReadLessonInput()
        {
            if (_characterCreatorOpen || ShellFlow.WorldInputBlocked) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool use = (kb != null && kb.eKey.wasPressedThisFrame)
                       || PadInput.Pressed(_talk != null && _talk.IsShowing ? PadAct.Advance : PadAct.Interact);
            bool held = (kb != null && kb.spaceKey.isPressed) || (mouse != null && mouse.leftButton.isPressed);
            int axis = kb == null ? 0 : (kb.downArrowKey.isPressed || kb.sKey.isPressed ? -1 :
                                           kb.upArrowKey.isPressed || kb.wKey.isPressed ? 1 : 0);
            if (axis == 0) axis = PadInput.MenuStep;
            if (_lens == null || !_lens.isActiveAndEnabled) _lens = Camera.main;
            bool valid = mouse != null && _lens != null;
            Vector2 pointer = valid ? (Vector2)_lens.ScreenToWorldPoint(mouse.position.ReadValue()) : default;
            GameConfig config = GameServices.Config;
            bool padHeld = PadInput.Held(PadAct.Work);
            Vector2 angler = _player != null ? (Vector2)_player.position : default;
            Vector2 rod = _padRod.Tick(Time.deltaTime, PadInput.Aim, Line.Phase == FishingPhase.WindBack, angler,
                config != null ? config.PadRodReachMetres : GameConfig.DefaultPadRodReachMetres,
                config != null ? config.PadRodSwingSeconds : GameConfig.DefaultPadRodSwingSeconds,
                config != null ? config.PadRodLeastDraw : GameConfig.DefaultPadRodLeastDraw, ref padHeld);
            if (PadInput.Device != null && (padHeld || ActiveControlDevice.Current == ControlDevice.Gamepad))
            {
                pointer = rod;
                valid = _player != null;
            }
            held |= padHeld;
            Hint(_hintKeys, _hintPad);   // the device may have changed since the line was said
            TickLesson(Time.deltaTime, use, axis, held, pointer, valid);
        }

        public void TickLesson(float dt, bool use, int axis, bool held, Vector2 pointer, bool valid)
        {
            if (!Teaching || _characterCreatorOpen) return;
            if (Lesson != LessonStep.Fishing && Line.IsActive)
                _line.Tick(dt, false);
            if (_talk.IsShowing)
            {
                _talk.MoveSelection(axis);
                if (use) _talk.Advance();
                return;
            }
            if (InteractionGate.IsBlocked) return;
            var d = _seaOpening;
            switch (Lesson)
            {
                case LessonStep.Creating:
                    FindTheSkipper();
                    _rack = Fitting(d.StowedRod, d.RodScale, d.RackPoint);
                    _bucket = Fitting(d.EmptyBucket, d.BucketScale, d.BucketPoint);
                    _tub = Fitting(d.ClosedTub, d.TubScale, d.TubPoint);
                    Lesson = LessonStep.Tradition;
                    Say(d.Tradition, TakeRodNext);
                    break;
                case LessonStep.Rod:
                    if (!use) return;
                    if (_loan == null)
                    {
                        _loan = _rack.gameObject.AddComponent<CarriableTool>();
                        _loan.Configure(d.LoanRod, _rack, null);
                        Interactables.Unregister(_loan);
                    }
                    if (_hands == null) return;
                    ByHand(new HandReach(HandMove.Take, HandPlace.Waist, _rack.transform.position, _loan, comesUp: true),
                           (in InteractActor _) =>
                    {
                        if (Lesson != LessonStep.Rod || _hands.TryPickUp(_loan) != CarryRefusal.None) return;
                        _rack.transform.localScale = Vector3.one;
                        _rack.enabled = false;
                        FishAgain();
                    });
                    break;
                case LessonStep.Fishing:
                    // A fast reader may finish the captain's line before the last result fades.
                    // Drain that result without treating it as another loss or another catch.
                    if (Line.Phase == FishingPhase.Snapped || Line.Phase == FishingPhase.NoBite ||
                        Line.Phase == FishingPhase.Landed)
                    {
                        _line.Tick(dt, false);
                        return;
                    }
                    _line.Tick(dt, held, pointer, valid);
                    ReadLine();
                    break;
                case LessonStep.Bucket:
                    // One press: out of the bucket into his hand, and from his hand into the tub.
                    if (_pail.UsedUnits > 0)
                    {
                        if (use) ByHand(new HandReach(HandMove.Take, HandPlace.Ground, _bucket.transform.position, needsHand: true), FishInHand);
                    }
                    else if (_hands != null && _hands.Slots.FirstOf(HandLoad.Catch) is CarriableCatch fish)
                        ByHand(new HandReach(HandMove.Put, HandPlace.Ground, _tub.transform.position, fish), FishOnIce);
                    else if (_acts == null || !_acts.IsReaching) TakeBackFromHisBucket();
                    break;
                case LessonStep.Approach:
                    if (!Reached(d.BesidePassenger, dt)) return;
                    Lesson = LessonStep.Question;
                    _headIn = false;
                    Say(d.Question, Answered, new[] { d.HeadIn, d.KeepFishing });
                    break;
                case LessonStep.Return:
                    if (Reached(d.Skipper, dt)) FishAgain();
                    break;
                case LessonStep.Depart:
                    if (!TryHelmStation(out var helm) || Reached(helm, dt)) EndLesson();
                    break;
            }
        }

        // His hand goes to it, and only when it is there does the thing move. A place his feet cannot bring him to must
        // not end the lesson there: after one try that never met it, it is done where he stands.
        void ByHand(in HandReach reach, HandDeed deed)
        {
            if (_acts != null && _acts.IsReaching) return;
            if (_acts != null && _triedFor != Lesson && _acts.TryReach(in reach, (in InteractActor now) => { _triedFor = LessonStep.None; deed(in now); }))
            {
                _triedFor = Lesson;
                return;
            }
            _triedFor = LessonStep.None;
            deed(default);
        }

        void FishInHand(in InteractActor _)
        {
            if (Lesson != LessonStep.Bucket || _pail.UsedUnits == 0) return;
            CatchItem fish = _pail.Items[0];
            _pail.Clear();
            _bucket.sprite = _seaOpening.EmptyBucket;
            _lessonFish = fish;
            IntoHisHand(in fish);
        }

        // From here it goes on the ice by itself: a second press of the same key must not put it anywhere else.
        void IntoHisHand(in CatchItem fish)
        {
            if (_hands == null || !_hands.TryReceiveCatch(in fish)) OnIceNow(in fish);
            else if (_hands.Slots.FirstOf(HandLoad.Catch) is CarriableCatch held) held.SpokenFor = true;
        }

        // However it came into his own bucket, the lesson has it back out of there rather than wait for it for ever.
        void TakeBackFromHisBucket()
        {
            var bucket = _player.GetComponentInParent<ClamBucket>();
            if (bucket == null) return;
            for (int i = bucket.Items.Count - 1; i >= 0; i--)
            {
                CatchItem fish = bucket.Items[i];
                if (fish.SpeciesId != _lessonFish.SpeciesId || fish.WeightKg != _lessonFish.WeightKg || !bucket.TryRemoveAt(i)) continue;
                IntoHisHand(in fish);
                return;
            }
        }

        void FishOnIce(in InteractActor _)
        {
            if (Lesson != LessonStep.Bucket || _hands == null || !_hands.TryTakeFromHand(out CatchItem fish)) return;
            OnIceNow(in fish);
        }

        void OnIceNow(in CatchItem fish)
        {
            var spoil = SpoilContext.Capture();
            _ice.Add(fish.WithFreshness(Freshness.WithMode(fish.Freshness, spoil.NowGameSeconds,
                fish.SpoilPerDay, spoil.SecondsPerDay, spoil.Policy, StorageMode.Iced)));
            Lesson = LessonStep.Approach;
            Hint(_seaOpening.Iced);
        }

        bool Reached(Vector2 target, float dt)
        {
            _instructor = Vector2.MoveTowards(_instructor, target, _deckWalkSpeed * dt);
            return _instructor == target;
        }

        void ReadLine()
        {
            var d = _seaOpening;
            var state = Line;
            if (state.IsFightPhase)
            {
                if (state.Tension01 >= d.RestAtTension) Hint(d.Rest, d.PadRest);
                else Hint(d.Pull, d.PadPull);
                return;
            }
            switch (state.Phase)
            {
                case FishingPhase.Idle: Hint(d.Cast, d.PadCast); break;
                case FishingPhase.WindBack: Hint(d.WindBack, d.PadWindBack); break;
                case FishingPhase.Bite: Hint(d.Strike, d.PadStrike); break;
                case FishingPhase.Landed:
                    if (_pail.UsedUnits == 0) goto case FishingPhase.NoBite;
                    Lesson = LessonStep.Bucket;
                    _bucket.sprite = d.FishBucket;
                    Hint(d.Stow, d.PadStow);
                    break;
                case FishingPhase.NoBite:
                case FishingPhase.Snapped:
                    Lesson = LessonStep.Retry;
                    Say(d.Encouragement, FishAgain);
                    break;
                default: Hint(d.Wait); break;
            }
        }

        PadRodPointer _padRod;
        string _hintKeys, _hintPad;

        /// <summary>A line that names a control: the words for the device in use.</summary>
        void Hint(string keys, string pad)
        {
            string text = string.IsNullOrEmpty(pad) ? keys : KeyNames.Pick(keys, pad);
            if (text != null || _hint != null) Hint(text);
            _hintKeys = keys;
            _hintPad = pad;
        }

        void Hint(string text)
        {
            _hintKeys = text;
            _hintPad = null;
            if (text == _hint) return;
            _hint = text;
            EventBus.Publish(new ArrivalLessonHint(_player, text));
        }

        void Say(string text, System.Action next, DialogueOption[] options = null)
        {
            Hint(string.Empty);
            var line = new DialogueLine(_skipper.DisplayName, text);
            _talk.Play(new DialogueRequest(new[] { line }, _skipperFigure,
                Vector3.up * Interactable.DefaultBubbleHeightMetres, DialogueVoice.Default, options,
                _seaOpening.Id, _skipper.Id), next);
        }

        void TakeRodNext()
        {
            Lesson = LessonStep.Rod;
            Hint(_seaOpening.TakeRod, _seaOpening.PadTakeRod);
        }

        void FishAgain()
        {
            Lesson = LessonStep.Fishing;
            Hint(_seaOpening.Cast, _seaOpening.PadCast);
        }

        void OnLessonAnswer(DialogueOptionPicked answer)
        {
            if (answer.DialogueId == _seaOpening.Id)
                _headIn = answer.OptionId == _seaOpening.HeadIn.Id;
        }

        void Answered()
        {
            Lesson = _headIn ? LessonStep.Depart : LessonStep.Return;
        }
    }
}
