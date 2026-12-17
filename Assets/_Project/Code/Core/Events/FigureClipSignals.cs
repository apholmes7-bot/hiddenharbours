using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A drawn clip reached a contact frame</b>: the frame a villager's mug meets the table, two glasses meet in
    /// a toast, the keeper's jug starts to pour. Published by whatever draws the figure (the mesh figure presenter),
    /// on the frame you see, so a sound tied to it lands with the picture whatever the frame rate. Only the frames
    /// someone asked to hear (<see cref="ClipContacts"/>) are reported, so a room of figures costs nothing for the
    /// clips nobody listens to. It reports what was drawn and where; what it sounds like is the listener's.
    /// </summary>
    public readonly struct FigureClipContact
    {
        /// <summary>The clip's state key as the figure drew it (<c>drinkSeated</c>, <c>barPour</c>).</summary>
        public readonly string StateKey;

        /// <summary>The contact frame that was reached.</summary>
        public readonly int Frame;

        /// <summary>Where the figure stands (world metres, its ground point).</summary>
        public readonly Vector2 Position;

        /// <summary>A stable id for this figure for the session, so a listener can keep per-figure state.</summary>
        public readonly int WalkerId;

        /// <summary>How many contacts this figure already reached since it began drawing this clip: 0 for the
        /// first, 1 for the next (a looped clip's second time round), and so on. A listener that wants one sound
        /// per run of a looped clip (one pour, however many times the jug tips) answers only 0.</summary>
        public readonly int Repeat;

        public FigureClipContact(string stateKey, int frame, Vector2 position, int walkerId)
            : this(stateKey, frame, position, walkerId, 0) { }

        public FigureClipContact(string stateKey, int frame, Vector2 position, int walkerId, int repeat)
        {
            StateKey = stateKey; Frame = frame; Position = position; WalkerId = walkerId; Repeat = repeat;
        }
    }

    /// <summary>
    /// <b>Which clip frames are contacts someone listens for.</b> The listener (the Audio module, from its data)
    /// registers a state key and a frame at boot; the figures' <see cref="FigureClipTracker"/> reads it. Presentation
    /// only: nothing here is saved, and no game state may be decided off a contact.
    /// </summary>
    public static class ClipContacts
    {
        private static readonly Dictionary<string, int[]> Frames = new Dictionary<string, int[]>(StringComparer.Ordinal);

        /// <summary>How many clips have contact frames registered.</summary>
        public static int Count => Frames.Count;

        /// <summary>Listen for <paramref name="frame"/> of the clip <paramref name="stateKey"/>. Idempotent.</summary>
        public static void Register(string stateKey, int frame)
        {
            if (string.IsNullOrEmpty(stateKey) || frame < 0) return;
            if (Frames.TryGetValue(stateKey, out int[] had))
            {
                if (Array.IndexOf(had, frame) >= 0) return;
                var grown = new int[had.Length + 1];
                Array.Copy(had, grown, had.Length);
                grown[had.Length] = frame;
                Frames[stateKey] = grown;
            }
            else Frames[stateKey] = new[] { frame };
        }

        /// <summary>The contact frames registered for <paramref name="stateKey"/>, or false.</summary>
        public static bool TryGet(string stateKey, out int[] frames)
        {
            frames = null;
            return !string.IsNullOrEmpty(stateKey) && Frames.TryGetValue(stateKey, out frames);
        }

        /// <summary>Forget every registration (tests; a director that is rebuilt).</summary>
        public static void Clear() => Frames.Clear();

        /// <summary>True when going from drawn frame <paramref name="previous"/> to <paramref name="current"/> of a
        /// clip reached <paramref name="contact"/>: it lies in (previous, current], or, when the clip came round
        /// again (current below previous), in (previous, end) or [0, current]. No move is no contact.</summary>
        public static bool Crossed(int previous, int current, int contact, int frameCount)
        {
            if (current == previous || contact < 0) return false;
            if (frameCount > 0 && contact >= frameCount) return false;
            if (current > previous) return contact > previous && contact <= current;
            return contact > previous || contact <= current;
        }
    }

    /// <summary>
    /// <b>One figure's contacts</b>: hold one per drawn character and call <see cref="Step"/> with the clip and frame
    /// drawn this frame. Publishes <see cref="FigureClipContact"/> when the drawn frame reaches a registered contact.
    /// Entering a clip ON a contact frame counts; entering it past one waits for the next time round.
    /// Allocation-free.
    /// </summary>
    public sealed class FigureClipTracker
    {
        private string _key;
        private int _frame = -1;
        private int _reached;   // contacts published since this clip began

        /// <summary>Contacts published so far (tests).</summary>
        public int Published { get; private set; }

        /// <summary>Forget the clip: the next one starts fresh.</summary>
        public void Reset()
        {
            _key = null;
            _frame = -1;
            _reached = 0;
        }

        /// <summary>The clip <paramref name="stateKey"/> is drawn at <paramref name="frame"/> of
        /// <paramref name="frameCount"/>. True when at least one contact was published.</summary>
        public bool Step(string stateKey, int frame, int frameCount, Vector2 position, int walkerId)
        {
            if (!ClipContacts.TryGet(stateKey, out int[] contacts)) { Reset(); return false; }
            bool sameClip = _frame >= 0 && string.Equals(_key, stateKey, StringComparison.Ordinal);
            int previous = _frame;
            if (!sameClip) _reached = 0;
            _key = stateKey;
            _frame = frame;
            bool any = false;
            for (int i = 0; i < contacts.Length; i++)
            {
                int c = contacts[i];
                bool hit = sameClip ? ClipContacts.Crossed(previous, frame, c, frameCount) : frame == c;
                if (!hit) continue;
                Published++;
                any = true;
                EventBus.Publish(new FigureClipContact(stateKey, c, position, walkerId, _reached));
                _reached++;
            }
            return any;
        }
    }
}
