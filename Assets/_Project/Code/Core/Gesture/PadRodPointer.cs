using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// The right stick as the hand on the rod. The rod reads a POINTER in the world around the angler
    /// (<see cref="FlickCastMath"/>, the strike's yank, the fight's lean); this gives it one: the angler plus
    /// the stick at full reach, so the stick at rest is the hand at rest.
    ///
    /// <para><b>The cast.</b> Drawn back and flicked forward works as the mouse does. Drawn back and simply
    /// let go works too: the hold is kept for one short sweep while the pointer runs through the angler to the
    /// other side, so the rod flies away from where it was drawn. Only a wind-back does this; a fight's
    /// release is a release at once.</para>
    ///
    /// <para>Pure and allocation-free.</para>
    /// </summary>
    public struct PadRodPointer
    {
        private Vector2 _drawn;      // the far end of the draw: follows a slow turn, not a jump across the middle
        private float _sweep;        // seconds into the sweep
        private bool _heldLast, _sweeping;

        /// <summary>One frame. <paramref name="held"/> goes in as the button and comes out as the hold the rod
        /// should see. <paramref name="minDraw"/> (0..1 of full tilt) is the least draw that casts.</summary>
        public Vector2 Tick(float dt, Vector2 stick, bool windingBack, Vector2 angler, float reachMetres,
                            float sweepSeconds, float minDraw, ref bool held)
        {
            if (_sweeping)
            {
                bool over = _sweep >= sweepSeconds || !windingBack;
                _sweep += dt;
                _sweeping = held = !over;
                _heldLast = held;
                float t = over ? 1f : Mathf.Clamp01(_sweep / Mathf.Max(1e-3f, sweepSeconds));
                return angler + _drawn * (reachMetres * (1f - 2f * t));
            }

            bool drawn = stick.sqrMagnitude >= minDraw * minDraw;
            if (held && !_heldLast) _drawn = Vector2.zero;
            bool sameSide = _drawn == Vector2.zero || Vector2.Dot(stick, _drawn) > 0f;
            if (held && drawn && sameSide) _drawn = stick;

            // Let go with the rod still drawn: keep the hold for one sweep through the angler.
            if (!held && _heldLast && windingBack && drawn && sameSide)
            {
                _drawn = stick;
                _sweeping = held = true;
                _sweep = 0f;
            }
            _heldLast = held;
            return angler + stick * reachMetres;
        }
    }
}
