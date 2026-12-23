using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Whose foot came down: the player's own (heard clearly), or anyone else's (a villager, heard
    /// quieter and only nearby). The figure that draws the walker says which; nothing looks up "the" player.</summary>
    public enum FootfallSource
    {
        Villager = 0,
        Player = 1,
    }

    /// <summary>
    /// <b>A foot came down</b>, on the frame the walk you see plants it. Published by whatever draws the walker
    /// (the mesh figure, or the sprite sheet when no mesh draws), so a step is heard exactly when the drawn foot
    /// lands, whatever the speed or the frame rate. It reports geometry only: the ground under it is resolved by
    /// whoever listens (the Audio module), through the same Core registries the print layer reads.
    ///
    /// <para>Separate from <see cref="GroundPrintMade"/> on purpose. Prints are laid by distance walked
    /// (<see cref="GroundPrintSettings.StrideMetres"/>, 0.75 m), not by the drawn walk: at the player's 3 m/s
    /// walk that is four prints a second, while the walk clip plants a foot every 0.4 s (8 frames at 10 fps, two
    /// plants a cycle). A sound on each print would be out of step with the feet on screen.</para>
    /// </summary>
    public readonly struct FootPlanted
    {
        /// <summary>Where the walker stands (world metres, the drawn character's ground point).</summary>
        public readonly Vector2 Position;

        /// <summary>True for the left foot, false for the right.</summary>
        public readonly bool Left;

        /// <summary>True when the clip is a run.</summary>
        public readonly bool Running;

        /// <summary>True when the walker is on a boat's deck.</summary>
        public readonly bool Aboard;

        public readonly FootfallSource Source;

        /// <summary>A stable id for this walker for the session (the publishing object's instance id), so a
        /// listener can keep per-walker state without holding a reference.</summary>
        public readonly int WalkerId;

        public FootPlanted(Vector2 position, bool left, bool running, bool aboard, FootfallSource source, int walkerId)
        {
            Position = position; Left = left; Running = running; Aboard = aboard; Source = source; WalkerId = walkerId;
        }
    }

    /// <summary>
    /// <b>Where a walk or run clip plants a foot</b>, read off the character rigs' own contact flags
    /// (<c>docs/art/rigs/character/rig12/gameplay/*.gameplay.json</c>, per-frame <c>contact</c> L/R): the walk is
    /// 8 frames <c>BLLLBRRR</c> (both feet down at 0 and 4, the right lifting 1-3 and landing at 4, the left
    /// lifting 5-7 and landing at 0), the run 6 frames <c>LLLRRR</c> (the left lands at 0, the right at 3). So
    /// in both: the LEFT foot lands on frame 0 and the RIGHT on frame <c>frameCount / 2</c>. An EditMode test
    /// reads the rigs and holds this.
    /// </summary>
    public static class FootPlants
    {
        public const string WalkKey = "walk";
        public const string RunKey = "run";

        /// <summary>True for a clip whose feet step: <c>walk</c>, <c>run</c> and their variants, named by a
        /// separator or a capital after the stem (<c>walk_buckets</c>, <c>run_buckets</c>, <c>walk+tray</c>,
        /// <c>walkCarry</c>, <c>walkStooped</c>). Idle, balance, work and seated clips do not, and neither does a
        /// longer word on the same stem (<c>walkway</c>).</summary>
        public static bool IsStepClip(string stateKey) => IsKey(stateKey, WalkKey) || IsRun(stateKey) ||
            stateKey is "hungryWalk" or "wornWalk" or "schoolWalk" or "displayCarryWalk" or "crewCarryWalk" or
                "crewCarryBack" or "skip" or "carryBucketWalk" or "carryParcelWalk" or "carryCrateWalk" or "twoHandWalk";

        /// <summary>True when <paramref name="stateKey"/> is a run.</summary>
        public static bool IsRun(string stateKey) => IsKey(stateKey, RunKey) || stateKey is "chaseRun" or "chaseFlee";

        private static bool IsKey(string stateKey, string anim)
        {
            if (stateKey == null || !stateKey.StartsWith(anim, StringComparison.Ordinal)) return false;
            if (stateKey.Length == anim.Length) return true;
            char next = stateKey[anim.Length];
            return next == '_' || next == '+' || char.IsUpper(next);
        }

        /// <summary>True when <paramref name="frame"/> of an <paramref name="frameCount"/>-frame step clip plants
        /// a foot; <paramref name="left"/> says which.</summary>
        public static bool IsPlantFrame(int frame, int frameCount, out bool left) =>
            IsPlantFrame(null, frame, frameCount, out left);

        public static bool IsPlantFrame(string clip, int frame, int frameCount, out bool left)
        {
            left = false;
            if (frameCount < 2) return false;
            int f = ((frame % frameCount) + frameCount) % frameCount;
            // A skip lands a second time on the same foot after the hop.
            if (clip == "skip" && (f == 3 || f == 8)) { left = f == 3; return true; }
            if (f == 0) { left = true; return true; }
            return f == frameCount / 2;
        }

        /// <summary>
        /// The plant crossed going from <paramref name="previous"/> to <paramref name="current"/> (forward,
        /// wrapping): the LAST one crossed when a long frame skipped several (a hitch is one step, never a burst).
        /// False when the frame did not move or no plant frame lies in (previous, current].
        /// </summary>
        public static bool PlantCrossed(int previous, int current, int frameCount, out bool left) =>
            PlantCrossed(null, previous, current, frameCount, out left);

        public static bool PlantCrossed(string clip, int previous, int current, int frameCount, out bool left)
        {
            left = false;
            if (frameCount < 2) return false;
            int from = ((previous % frameCount) + frameCount) % frameCount;
            int to = ((current % frameCount) + frameCount) % frameCount;
            int steps = (to - from + frameCount) % frameCount;
            bool found = false;
            for (int k = 1; k <= steps; k++)
                if (IsPlantFrame(clip, from + k, frameCount, out bool l)) { found = true; left = l; }
            return found;
        }
    }

    /// <summary>
    /// <b>One walker's feet</b>: hold one per drawn character and call <see cref="Step"/> with the clip and frame
    /// drawn this frame. Publishes <see cref="FootPlanted"/> when the drawn frame reaches a plant. Entering a step
    /// clip ON a plant frame plants; entering it mid-stride waits for the next. Anything that is not a step clip
    /// forgets the stride. Allocation-free.
    /// </summary>
    public sealed class FootPlantTracker
    {
        private string _key;
        private int _frame = -1;

        /// <summary>Plants published so far (tests).</summary>
        public int Planted { get; private set; }

        /// <summary>Forget the stride: the next step clip starts fresh.</summary>
        public void Reset()
        {
            _key = null;
            _frame = -1;
        }

        /// <summary>The clip <paramref name="stateKey"/> is drawn at <paramref name="frame"/> of
        /// <paramref name="frameCount"/>. True (and <see cref="FootPlanted"/> published) when a foot lands.</summary>
        public bool Step(string stateKey, int frame, int frameCount, Vector2 position, FootfallSource source,
                         bool aboard, int walkerId)
        {
            if (!FootPlants.IsStepClip(stateKey) || frameCount < 2) { Reset(); return false; }

            bool sameClip = _frame >= 0 && string.Equals(_key, stateKey, StringComparison.Ordinal);
            bool left = false;
            bool plant = sameClip
                ? frame != _frame && FootPlants.PlantCrossed(stateKey, _frame, frame, frameCount, out left)
                : FootPlants.IsPlantFrame(stateKey, frame, frameCount, out left);
            _key = stateKey;
            _frame = frame;
            if (!plant) return false;

            Planted++;
            EventBus.Publish(new FootPlanted(position, left, FootPlants.IsRun(stateKey), aboard, source, walkerId));
            return true;
        }
    }
}
