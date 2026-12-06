using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>Which two-hand beat the body is in this frame.</summary>
    public enum TwoHandBeat
    {
        /// <summary>Nothing held takes both hands: the ordinary clips.</summary>
        None = 0,
        /// <summary>One held thing takes both hands: the two-hand idle or walk.</summary>
        Hold = 1,
        /// <summary>The lift, once, the moment that thing came into both hands.</summary>
        Lift = 2,
        /// <summary>The set-down, once, the moment it left them.</summary>
        Set = 3,
    }

    /// <summary>
    /// <b>The body clips for ONE held thing in both hands</b> (a tote, a fish box): the two-hand idle and
    /// walk while it is held, the lift once when it is taken and the set-down once when it is put down.
    ///
    /// <para><b>Keyed off the hands data, never an id.</b> The thing must span the pair
    /// (<see cref="HandSlots.SpansBoth"/>) AND say it needs both hands (<see cref="IHandsNeeded"/>, read by
    /// <see cref="HandSlots.NeedsBothHands(ICarriable)"/>). A cradled fish spans both hands without asking
    /// for them, so it keeps its own cradle; a pail in one hand is never two-handed.</para>
    ///
    /// <para><b>The clip names are data</b>: <see cref="CharacterCarryPoseDef"/>'s two-hand fields, the
    /// same table the bucket stance lives in. A step cuts a one-shot short, so the clips never hold him in
    /// place; the pick-up and the put-down themselves are the hands' own, untouched and instant.</para>
    ///
    /// <para><b>Deterministic.</b> One-shots run from the game clock at the moment the hands changed, and
    /// the first frame a figure is seen counts as already holding (a reload never replays the lift).</para>
    /// </summary>
    public sealed class TwoHandCarryClips
    {
        private bool _known;
        private bool _held;
        private TwoHandBeat _oneShot;
        private double _oneShotStart;

        /// <summary>True when one held thing takes both hands. Allocation-free.</summary>
        public static bool OneThingInBothHands(ICarrier hands)
        {
            if (hands is not IHandsCarrier two || two.Slots == null) return false;
            HandSlots slots = two.Slots;
            return slots.SpansBoth && HandSlots.NeedsBothHands(slots.Left);
        }

        /// <summary>The skin state for a beat and a gait, from the table; null for <see cref="TwoHandBeat.None"/>,
        /// a missing table or an empty name (the ordinary clip then plays).</summary>
        public static string StateFor(CharacterCarryPoseDef table, TwoHandBeat beat, CharacterGait gait)
        {
            if (table == null) return null;
            string key = beat switch
            {
                TwoHandBeat.Lift => table.TwoHandLiftState,
                TwoHandBeat.Set => table.TwoHandSetState,
                TwoHandBeat.Hold => gait == CharacterGait.Idle ? table.TwoHandIdleState : table.TwoHandWalkState,
                _ => null,
            };
            return string.IsNullOrEmpty(key) ? null : key;
        }

        // ---- where the load is drawn (the carry table's TwoHandItem row) ----------------------------

        /// <summary>
        /// The load's sprite pivot in the figure's own frame (rig metres, z up): its grip is the midpoint of
        /// the two hands' sockets on the frame drawn, or the row's rest grip while it lies on the ground, and
        /// the pivot is the grip less <see cref="CharacterCarryPoseDef.Row.GripAbovePivotMeters"/> down the
        /// figure's up. Pure.
        /// </summary>
        public static Vector3 PivotInFigure(Vector3 leftSocket, Vector3 rightSocket,
                                            in CharacterCarryPoseDef.Row row, bool resting)
            => GripInFigure(leftSocket, rightSocket, in row, resting) - new Vector3(0f, 0f, row.GripAbovePivotMeters);

        /// <summary>The figure-frame grip (between the hands, or at rest): its depth against the body bone
        /// decides which side of him the load draws on.</summary>
        public static Vector3 GripInFigure(Vector3 leftSocket, Vector3 rightSocket,
                                           in CharacterCarryPoseDef.Row row, bool resting)
            => resting ? row.RestGripMetres : (leftSocket + rightSocket) * 0.5f;

        /// <summary>True while the lift is drawn on a frame before his hands reach the load: it still lies
        /// on the ground in front of him.</summary>
        public static bool RestsOnGround(CharacterCarryPoseDef table, TwoHandBeat beat, string drawnKey, int frame)
            => table != null && beat == TwoHandBeat.Lift && frame >= 0 && frame < table.TwoHandLiftGripFrame
               && string.Equals(drawnKey, table.TwoHandLiftState, System.StringComparison.Ordinal);

        /// <summary>True while the set-down is drawn on a frame before its release: the put-down load is still
        /// in his hands. Any other picture (a step, another clip, the sprite body) is false: it lets go.</summary>
        public static bool StillInHands(CharacterCarryPoseDef table, TwoHandBeat beat, string drawnKey, int frame)
            => table != null && beat == TwoHandBeat.Set && frame >= 0 && frame < table.TwoHandSetReleaseFrame
               && string.Equals(drawnKey, table.TwoHandSetState, System.StringComparison.Ordinal);

        /// <summary>The beat running now (no step taken).</summary>
        public TwoHandBeat Beat => _oneShot != TwoHandBeat.None ? _oneShot : _held ? TwoHandBeat.Hold : TwoHandBeat.None;

        /// <summary>Game seconds the running one-shot began at (meaningless with none running).</summary>
        public double OneShotStartSeconds => _oneShotStart;

        /// <summary>
        /// One frame: whether one thing is in both hands now, whether he is stepping, the game clock, and
        /// the lift's and set-down's lengths in seconds (0 = that one-shot is skipped). Returns the beat.
        /// </summary>
        public TwoHandBeat Step(bool heldNow, bool moving, double now, double liftSeconds, double setSeconds)
        {
            if (!_known)
            {
                _known = true;
                _held = heldNow;
                return Beat;
            }
            if (heldNow != _held)
            {
                _held = heldNow;
                _oneShot = heldNow ? TwoHandBeat.Lift : TwoHandBeat.Set;
                _oneShotStart = now;
            }
            if (_oneShot != TwoHandBeat.None)
            {
                double length = _oneShot == TwoHandBeat.Lift ? liftSeconds : setSeconds;
                double run = now - _oneShotStart;
                if (moving || length <= 0d || run < 0d || run >= length) _oneShot = TwoHandBeat.None;
            }
            return Beat;
        }

        /// <summary>Forget everything (the figure stood down): the next frame seen is a fresh start.</summary>
        public void Reset()
        {
            _known = false;
            _held = false;
            _oneShot = TwoHandBeat.None;
        }
    }
}
