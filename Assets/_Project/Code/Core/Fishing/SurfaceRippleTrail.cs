using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Rings left on the water where something broke it</b>: a hooked fish working under the surface, a line
    /// slicing in. Each ring is BORN at a world point and a time, STAYS on that point, and plays once through a
    /// few stepped frames (spreading, fading) before it ends. Nothing about a ring follows what made it or turns
    /// with it: a moving fish leaves a trail of rings behind her, and that trail is what says which way she runs.
    ///
    /// <para><b>Pure and presentation only.</b> It reads no clock: its owner passes the seconds on its own
    /// presentation clock to every call. A fixed number of rings; a new one past that takes the oldest's slot.
    /// Nothing is saved.</para>
    /// </summary>
    public sealed class SurfaceRippleTrail
    {
        private readonly Vector2[] _at;
        private readonly float[] _born;
        private readonly bool[] _live;
        private int _next;
        private float _lastBirth;
        private bool _anyBirth;

        /// <param name="capacity">How many rings can be on the water at once (at least 1).</param>
        public SurfaceRippleTrail(int capacity)
        {
            int n = Mathf.Max(1, capacity);
            _at = new Vector2[n];
            _born = new float[n];
            _live = new bool[n];
        }

        /// <summary>How many ring slots there are.</summary>
        public int Capacity => _at.Length;

        /// <summary>Bear a ring at <paramref name="at"/> (world m) at <paramref name="now"/> (s), in the oldest slot.</summary>
        public void Birth(Vector2 at, float now)
        {
            _at[_next] = at;
            _born[_next] = now;
            _live[_next] = true;
            _next = (_next + 1) % _at.Length;
            _lastBirth = now;
            _anyBirth = true;
        }

        /// <summary>
        /// Bear a ring at <paramref name="at"/> when <paramref name="intervalSeconds"/> have passed since the last
        /// birth (or there has been none). True when one was born. A non-positive interval never bears one.
        /// </summary>
        public bool TryBirth(Vector2 at, float now, float intervalSeconds)
        {
            if (!(intervalSeconds > 0f)) return false;
            if (_anyBirth && now - _lastBirth < intervalSeconds && now >= _lastBirth) return false;
            Birth(at, now);
            return true;
        }

        /// <summary>
        /// Which of <paramref name="frameCount"/> frames, each <paramref name="frameSeconds"/> long, the ring
        /// <paramref name="ageSeconds"/> old shows; <paramref name="frameCount"/> or more once it has played through.
        /// </summary>
        public static int FrameAt(float ageSeconds, float frameSeconds, int frameCount)
        {
            if (frameCount <= 0) return 0;
            float spf = Mathf.Max(1e-3f, frameSeconds);
            return Mathf.Min(Mathf.FloorToInt(Mathf.Max(0f, ageSeconds) / spf), frameCount);
        }

        /// <summary>
        /// The ring in <paramref name="slot"/> at <paramref name="now"/>: where it was born and which frame it shows.
        /// False when the slot is empty or its ring has played through (it ends there and stays ended).
        /// </summary>
        public bool TryGet(int slot, float now, float frameSeconds, int frameCount, out Vector2 at, out int frame)
        {
            at = default;
            frame = 0;
            if (slot < 0 || slot >= _at.Length || !_live[slot]) return false;
            frame = FrameAt(now - _born[slot], frameSeconds, frameCount);
            if (frame >= frameCount) { _live[slot] = false; return false; }
            at = _at[slot];
            return true;
        }

        /// <summary>Is any ring still on the water at <paramref name="now"/>.</summary>
        public bool AnyLive(float now, float frameSeconds, int frameCount)
        {
            for (int i = 0; i < _at.Length; i++)
                if (_live[i] && FrameAt(now - _born[i], frameSeconds, frameCount) < frameCount) return true;
            return false;
        }

        /// <summary>Take every ring off the water and forget the last birth.</summary>
        public void Clear()
        {
            for (int i = 0; i < _live.Length; i++) _live[i] = false;
            _next = 0;
            _anyBirth = false;
        }
    }
}
