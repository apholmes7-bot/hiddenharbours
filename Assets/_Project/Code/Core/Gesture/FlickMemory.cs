using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>What a hand remembers of a pull</b>: the last stretch of a cast gesture, kept by TIME, so the same pull
    /// comes out the same on a slow screen and on a fast one. (It was 256 frames: 4.3 s at 60 pictures a second,
    /// barely 1 s at 240, and a careful pull there forgot its own wind-back and threw nothing.)
    ///
    /// <para>At 60 pictures a second every sample is kept and the stretch is the old one, sample for sample. On a
    /// faster screen samples closer together than <see cref="StepSeconds"/> share a place, the newest taking it, so
    /// the point of release is always exact and the store stays small. Nothing is allocated after it is made.</para>
    /// </summary>
    public sealed class FlickMemory
    {
        /// <summary>How far back it remembers: the 256 samples a 60 Hz screen used to keep, the edge laid between two
        /// of them so that rounding never decides.</summary>
        public const float Seconds = 255.5f / 60f;

        /// <summary>The closest two kept samples lie. Under a 60 Hz frame with room for an uneven one.</summary>
        public const float StepSeconds = 1f / 90f;

        private const int Capacity = 512;   // more than Seconds / StepSeconds can ever fill

        private readonly FlickSample[] _ring = new FlickSample[Capacity];
        private readonly FlickSample[] _inOrder = new FlickSample[Capacity];
        private int _first;

        public int Count { get; private set; }

        public void Clear() { _first = 0; Count = 0; }

        public void Add(in FlickSample sample)
        {
            bool closeBehind = Count >= 2 && At(Count - 1).Time - At(Count - 2).Time < StepSeconds;
            if (!closeBehind)
            {
                if (Count == Capacity) DropFirst();
                Count++;
            }
            _ring[(_first + Count - 1) % Capacity] = sample;
            while (Count > 1 && sample.Time - At(0).Time > Seconds) DropFirst();
        }

        /// <summary>The remembered samples, oldest first, in a buffer that is good until the next call.</summary>
        public FlickSample[] InOrder()
        {
            for (int i = 0; i < Count; i++) _inOrder[i] = At(i);
            return _inOrder;
        }

        private FlickSample At(int i) => _ring[(_first + i) % Capacity];

        private void DropFirst() { _first = (_first + 1) % Capacity; Count--; }
    }
}
