using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Which way a thing goes when a hand moves it.</summary>
    public enum HandMove { Take, Put }

    /// <summary>Where the hand has to go. Each has its own movement in <see cref="HandActDef"/>.</summary>
    public enum HandPlace
    {
        /// <summary>The ground, or something low that stands on it.</summary>
        Ground = 0,
        /// <summary>A shelf, a rack, a counter, a chest with its lid up.</summary>
        Waist = 1,
        /// <summary>The bucket or bag in the figure's own other hand, or on its belt.</summary>
        OtherHand = 2,
        /// <summary>The handle or the rim of something knee-high that stands on the ground: a bucket, a can, a bag.</summary>
        Handle = 3,
        /// <summary>The figure's own back, where a rod or a shovel is slung.</summary>
        Back = 4,
        /// <summary>Over the rim of an open box, where what both arms hold is emptied into it.</summary>
        Pour = 5,
        /// <summary>Nowhere near: what is in the hand is thrown there, and leaves the hand at the contact.</summary>
        Throw = 6,
    }

    /// <summary>Where a load for both arms stands when it is not in them: on a stack, on a truck. In the picture, foot of
    /// the thing; asked every frame, since a deck moves.</summary>
    public interface IStandingPlace
    {
        /// <param name="heading">Which way he would face to hold it lying as it lies there (degrees, 0 = north).</param>
        bool TryStand(out Vector2 drawn, out float heading);
    }

    /// <summary>One thing about to change place by hand: which way, where, and what it is.</summary>
    public readonly struct HandReach
    {
        public readonly HandMove Move;
        public readonly HandPlace Place;
        /// <summary>Where the thing is, or is to go (world).</summary>
        public readonly Vector2 At;
        /// <summary>The thing itself where it can be held; null for one that goes straight into a bag.</summary>
        public readonly ICarriable Thing;
        /// <summary>A catch that goes between there and the bucket he has with him, never his to hold: his hand is seen
        /// to carry it across. Only a picture; whose it is changes once, at <see cref="At"/>.</summary>
        public readonly CatchItem Across;
        public readonly bool GoesAcross;
        /// <summary>It takes both arms, though he has nothing in them yet (a pot still on its stack).</summary>
        public readonly bool BothArms;
        /// <summary>Where it goes to, or comes from, when that is not the ground at his feet.</summary>
        public readonly IStandingPlace Stands;
        /// <summary>He walks up to it, where that place is one he otherwise only turns to (a locker on the wall, not a
        /// counter somebody stands behind).</summary>
        public readonly bool ComesUp;

        /// <summary>It ends with something new in his hand that <see cref="Thing"/> does not name (goods off a shelf).</summary>
        public readonly bool NeedsHand;

        /// <summary>A movement of its own for this one deed (<see cref="HandActDef.Row.Way"/>); null = the place's.</summary>
        public readonly string Way;
        /// <summary>He does it from one spot, facing one way: <see cref="Feet"/>, <see cref="Facing"/> (degrees, 0 = north).</summary>
        public readonly bool HasFeet;
        public readonly Vector2 Feet;
        public readonly float Facing;

        private HandReach(in HandReach as_, string way, bool hasFeet, Vector2 feet, float facing)
        {
            this = as_;
            Way = way;
            HasFeet = hasFeet;
            Feet = feet;
            Facing = facing;
        }

        /// <summary>The same reach, made with a movement of its own.</summary>
        public HandReach By(string way) => new HandReach(in this, way, HasFeet, Feet, Facing);

        /// <summary>The same reach, made from this spot and facing this way.</summary>
        public HandReach From(Vector2 feet, float facingDegrees) => new HandReach(in this, Way, true, feet, facingDegrees);

        public HandReach(HandMove move, HandPlace place, Vector2 at, ICarriable thing = null, bool comesUp = false, bool bothArms = false, IStandingPlace stands = null, bool needsHand = false)
        {
            Way = null;
            HasFeet = false;
            Feet = default;
            Facing = 0f;
            NeedsHand = needsHand;
            BothArms = bothArms;
            Stands = stands;
            ComesUp = comesUp;
            Move = move;
            Place = place;
            At = at;
            Thing = thing;
            Across = default;
            GoesAcross = false;
        }

        public HandReach(HandMove move, HandPlace place, Vector2 at, in CatchItem across) : this(move, place, at)
        {
            Across = across;
            GoesAcross = true;
        }
    }

    /// <summary>
    /// <b>Something whose press moves a thing by hand.</b> It says where the hand must go; the figure goes
    /// there, and only when the hand meets the thing does the press do its work. False = this press moves
    /// nothing (it would be refused, or it opens a list), so it acts at once and says its own line.
    /// </summary>
    public interface IHandAct
    {
        bool TryHandReach(in InteractActor actor, int action, out HandReach reach);
    }

    /// <summary>What happens at the moment of contact.</summary>
    public delegate void HandDeed(in InteractActor actor);

    /// <summary>One whose act must be fixed at the press, because its list may read differently by the time
    /// the hand gets there.</summary>
    public interface IHandDeed : IHandAct
    {
        HandDeed DeedFor(int action);
    }

    /// <summary>A body that can reach: the player's today, any figure's tomorrow.</summary>
    public interface IHandFigure
    {
        /// <summary>He is at a movement of its own now (<see cref="HandActDef.Row.Way"/>), and whether its clip shows the
        /// thing in his hands itself.</summary>
        bool TryWay(out string way, out bool clipShowsIt) { way = null; clipShowsIt = false; return false; }

        bool IsReaching { get; }

        /// <summary>What this body carries with: the hands that act, never whoever else is about.</summary>
        ICarrier Hands { get; }

        /// <summary>Begin. False = this body cannot show it now, and the caller acts at once.</summary>
        bool TryReach(in HandReach reach, HandDeed atContact);

        /// <summary>A press made while the hands are busy: done when they are free, never lost.</summary>
        void RememberPress(float facingArcDegrees);
    }

    /// <summary>
    /// <b>The one way a thing changes place by hand.</b> Until the hand meets it the thing has not moved and
    /// its owner has not changed, so an act broken off early leaves nothing to undo; at contact the ordinary
    /// deed runs, whole, in one call. There is no in-between in which a thing has two owners or none.
    /// </summary>
    public static class HandActs
    {
        private static readonly Dictionary<string, IHandFigure> Figures = new(StringComparer.Ordinal);

        public static void Register(string actorKey, IHandFigure figure)
        {
            if (!string.IsNullOrEmpty(actorKey) && figure != null) Figures[actorKey] = figure;
        }

        public static void Unregister(string actorKey, IHandFigure figure)
        {
            if (!string.IsNullOrEmpty(actorKey) && Figures.TryGetValue(actorKey, out IHandFigure f) && ReferenceEquals(f, figure))
                Figures.Remove(actorKey);
        }

        public static IHandFigure FigureOf(in InteractActor actor)
        {
            if (!Figures.TryGetValue(actor.PlayerKey, out IHandFigure f)) return null;
            return f is UnityEngine.Object o && o == null ? null : f;
        }

        /// <summary>The hands of whoever is acting. Null = he has no body that reaches.</summary>
        public static ICarrier HandsOf(in InteractActor actor) => FigureOf(actor)?.Hands;

        public static void Reset() => Figures.Clear();

        /// <summary>Every body with hands in play, whoever's it is (for what each of them is given, never to choose one).</summary>
        public static Dictionary<string, IHandFigure>.ValueCollection Everyone => Figures.Values;

        /// <summary>True when his hands are busy and the press is kept for when they are free.</summary>
        internal static bool Remembers(in InteractActor actor, float facingArcDegrees)
        {
            IHandFigure figure = FigureOf(actor);
            if (figure == null || !figure.IsReaching) return false;
            figure.RememberPress(facingArcDegrees);
            return true;
        }

        /// <summary>Begin the movement a press on <paramref name="target"/> asks for. False = nothing to show.</summary>
        internal static bool Begin(IInteractable target, int action, in InteractActor actor)
        {
            IHandFigure figure = FigureOf(actor);
            if (figure == null || target is not IHandAct act || !act.TryHandReach(actor, action, out HandReach reach)) return false;
            HandDeed own = target is IHandDeed deeds ? deeds.DeedFor(action) : null;
            string label = action >= 0 && target is IMultiActionInteractable multi ? multi.ActionLabel(action) : null;
            return figure.TryReach(reach, (in InteractActor now) =>
            {
                if (target is UnityEngine.Object o && o == null) return;
                if (own != null) { own(now); return; }
                // The world may have moved on while he bent: the same row, still there, still in reach, or nothing.
                if (!InteractResolver.Qualifies(target, now, now.Facing, InteractArc.CosHalfArc(360f), out _)) return;
                if (label != null && ((IMultiActionInteractable)target).ActionLabel(action) != label) return;
                InteractVerb.PerformNow(target, action, now);
            });
        }

        /// <summary>The same for a deed that is no press on a candidate. Acts at once when nothing can show it.</summary>
        public static void Do(in InteractActor actor, in HandReach reach, HandDeed deed)
        {
            IHandFigure figure = FigureOf(actor);
            if (figure == null || figure.IsReaching || !figure.TryReach(reach, deed)) deed(actor);
        }
    }

    /// <summary>
    /// <b>One reach, as time passes.</b> No body, no input and no camera in it: whoever owns the figure tells
    /// it how much time went by, whether the figure is close enough, and whether it is leaving.
    /// </summary>
    public sealed class HandActRun
    {
        public enum Stage { Idle, Coming, Reaching, Rising }

        private HandActDef.Row _row;
        private HandDeed _deed;
        private float _comeSeconds, _comeLimit;
        private float _clipContact, _clipLength;   // as the clip was made, without the turn

        public Stage Now { get; private set; }
        public HandReach Reach { get; private set; }
        public CarryHandSide Hand { get; private set; }
        public float Seconds { get; private set; }
        public bool Active => Now != Stage.Idle;
        /// <summary>The body is in the clip (not still walking up).</summary>
        public bool Bending => Now == Stage.Reaching || Now == Stage.Rising;
        public ref readonly HandActDef.Row Row => ref _row;
        public string ClipKey => Hand == CarryHandSide.Left ? _row.ClipLeft : _row.ClipRight;
        public float SecondsToContact => Mathf.Max(0f, _row.ContactSeconds - Seconds);

        public void Begin(in HandReach reach, in HandActDef.Row row, CarryHandSide hand, float comeLimitSeconds, HandDeed deed)
        {
            Reach = reach;
            _row = row;
            _clipContact = row.ContactSeconds;
            _clipLength = row.LengthSeconds;
            if (reach.Move == HandMove.Put) _row.ContactSeconds += row.TurnSeconds;
            _row.FreeSeconds += row.TurnSeconds + row.HoldSeconds;
            _row.LengthSeconds = row.HoldSeconds > 0f ? row.ContactSeconds * 2f + row.HoldSeconds : row.LengthSeconds + row.TurnSeconds;
            Hand = hand;
            _deed = deed;
            _comeSeconds = 0f;
            _comeLimit = comeLimitSeconds;
            Seconds = 0f;
            Now = Stage.Coming;
        }

        /// <summary>Broken off. Before contact nothing has happened and nothing will; after it all has.</summary>
        public void Stop()
        {
            Now = Stage.Idle;
            _deed = null;
        }

        /// <summary>Time passes. Returns the deed on the one step the hand meets the thing, else null.</summary>
        public HandDeed Step(float seconds, bool close, bool leaving)
        {
            switch (Now)
            {
                case Stage.Coming:
                    if (leaving) { Stop(); return null; }
                    _comeSeconds += seconds;
                    // Something stands between: he reaches from where he is rather than walk on the spot.
                    if (!close && _comeSeconds < _comeLimit) return null;
                    Now = Stage.Reaching;
                    return Meet();
                case Stage.Reaching:
                    if (leaving) { Stop(); return null; }
                    Seconds += seconds;
                    return Meet();
                case Stage.Rising:
                    Seconds += seconds;
                    if (Seconds >= _row.LengthSeconds || (leaving && Seconds >= _row.FreeSeconds)) Stop();
                    return null;
                default:
                    return null;
            }
        }

        private HandDeed Meet()
        {
            if (Seconds < _row.ContactSeconds) return null;
            HandDeed deed = _deed;
            _deed = null;
            Now = Stage.Rising;
            return deed;
        }

        /// <summary>
        /// 1 as the thing lies on the ground, 0 as it hangs from his hand: taken up it comes round after the
        /// contact, put down it goes over before it, over the row's <see cref="HandActDef.Row.LieSeconds"/>.
        /// </summary>
        public float Lying01
        {
            get
            {
                if (!Bending || (Reach.Place != HandPlace.Ground && Reach.Stands == null) || _row.LieSeconds <= 0f) return 0f;
                bool take = Reach.Move == HandMove.Take;
                if (take != (Now == Stage.Rising)) return 0f;
                return Mathf.SmoothStep(1f, 0f, Mathf.Abs(Seconds - _row.ContactSeconds) / _row.LieSeconds);
            }
        }

        /// <summary>The clip's frame now.</summary>
        public int Frame(int frames) => FrameAt(ClipSeconds, _clipLength, frames);

        // The clip's contact frame is drawn at the contact; the time for the turn goes before it or after it.
        private float ClipSeconds
        {
            get
            {
                if (_row.HoldSeconds > 0f) return _clipContact - Mathf.Max(0f, Mathf.Abs(Seconds - _clipContact - _row.HoldSeconds * 0.5f) - _row.HoldSeconds * 0.5f);
                if (_row.TurnSeconds <= 0f) return Seconds;
                float contact = _row.ContactSeconds;
                if (Seconds < contact) return Seconds * _clipContact / contact;
                float rest = _row.LengthSeconds - contact;
                return rest <= 0f ? _clipLength : _clipContact + (Seconds - contact) * (_clipLength - _clipContact) / rest;
            }
        }

        /// <summary>How far the tool he takes to or from his back has turned from the way he carries it to the way it
        /// hangs there: his hand is on it for the whole of the turn, up to the contact going, from the contact on coming.</summary>
        public float OnBack01
        {
            get
            {
                bool put = Reach.Move == HandMove.Put;
                if (put != (Now == Stage.Reaching)) return 1f;
                float from = put ? 0f : _row.ContactSeconds, to = put ? _row.ContactSeconds : _row.LengthSeconds;
                float x = to > from ? Mathf.Clamp01((Seconds - from) / (to - from)) : 1f;
                return put ? x : 1f - x;
            }
        }


        public static int FrameAt(float seconds, float lengthSeconds, int frames)
            => lengthSeconds <= 0f ? 0 : Mathf.Clamp(Mathf.FloorToInt(seconds / lengthSeconds * frames + 1e-4f), 0, frames - 1);

        /// <summary>How far round from straight ahead the palm lies, clockwise degrees: his right hand's mark is
        /// a little to his right, so he squares up a little to its left.</summary>
        public float PalmTurnDegrees
            => (Hand == CarryHandSide.Left ? -1f : Hand == CarryHandSide.Right ? 1f : 0f) * _row.PalmTurnDegrees;
    }
}
