using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>What the people at a door ask of it this moment</b>, gathered by <see cref="DoorLeaf"/> and handed to
    /// <see cref="DoorSwing.Step"/>. Pure data: tests build it by hand.
    /// </summary>
    public struct DoorCall
    {
        /// <summary>Someone the door opens for is at it (in reach, and let through at this hour).</summary>
        public bool Wanted;

        /// <summary>Someone (let through or not) stands where the leaf swings or in the doorway itself: it must not
        /// shut on them.</summary>
        public bool InTheWay;

        /// <summary>Of those it opens for who are still coming, the soonest any reaches the threshold at the pace they
        /// are walking, seconds. Infinity when nobody is coming (they are standing, or already through).</summary>
        public float SoonestArrivalSeconds;

        /// <summary>Nobody at the door.</summary>
        public static DoorCall Nobody => new DoorCall { SoonestArrivalSeconds = float.PositiveInfinity };
    }

    /// <summary>
    /// <b>A door's swing</b>, from who is at it: open as someone it lets through comes up to it, held open while
    /// anyone is in the doorway or the leaf's sweep, shut a moment after the last one is clear. Pure: no engine
    /// object, no clock, no random source, nothing saved, so a door is the same for the same comings and goings on
    /// every run (rule 5) and every case is an EditMode test away.
    ///
    /// <para><b>Never in the way.</b> Walking never waits for it: it starts opening at the edge of the reach, at its
    /// own pace for someone walking, and faster for someone who would otherwise reach the threshold first, so it is
    /// open by the time they get there (at most <see cref="DoorLeafDef.FastestOpenSeconds"/> end to end). It never
    /// starts to shut while anyone stands in it, and someone coming back to it while it shuts turns it round where it
    /// is.</para>
    /// </summary>
    public sealed class DoorSwing
    {
        /// <summary>What changed at an edge.</summary>
        public enum Edge { None, BeganOpening, Shut }

        /// <summary>How open the door is, 0 shut to 1 fully open.</summary>
        public float Openness { get; private set; }

        /// <summary>Seconds since the door was last wanted or had anyone in the way (0 while either holds).</summary>
        public float ClearSeconds { get; private set; }

        /// <summary>True while the door is anything but shut.</summary>
        public bool IsOpen => Openness > 0f;

        /// <summary>Shut, as nobody has been at it.</summary>
        public void Reset()
        {
            Openness = 0f;
            ClearSeconds = 0f;
        }

        /// <summary>
        /// Move the door on by <paramref name="dt"/> seconds for <paramref name="call"/>, by <paramref name="def"/>'s
        /// numbers. Returns the edge crossed, if any: it began to open (from shut), or it came to rest shut.
        /// </summary>
        public Edge Step(float dt, in DoorCall call, DoorLeafDef def)
        {
            if (def == null || !(dt > 0f)) return Edge.None;
            float was = Openness;

            if (call.Wanted)
            {
                ClearSeconds = 0f;
                Openness = Mathf.Min(1f, Openness + dt * OpenRate(Openness, call.SoonestArrivalSeconds, def));
            }
            else if (call.InTheWay)
            {
                ClearSeconds = 0f;   // held where it is: it neither opens for someone it does not let in nor shuts on them
            }
            else
            {
                ClearSeconds += dt;
                if (ClearSeconds >= def.LingerSeconds && Openness > 0f)
                    Openness = Mathf.Max(0f, Openness - dt / def.CloseSeconds);
            }

            if (was <= 0f && Openness > 0f) return Edge.BeganOpening;
            if (was > 0f && Openness <= 0f) return Edge.Shut;
            return Edge.None;
        }

        /// <summary>
        /// How fast the door opens from <paramref name="openness"/>, per second: its own pace, or the pace that has it
        /// fully open as the soonest person reaches the threshold, whichever is faster, but never faster than the
        /// def's fastest.
        /// </summary>
        public static float OpenRate(float openness, float soonestArrivalSeconds, DoorLeafDef def)
        {
            float own = 1f / def.OpenSeconds;
            float fastest = 1f / Mathf.Min(def.FastestOpenSeconds, def.OpenSeconds);
            if (float.IsNaN(soonestArrivalSeconds) || float.IsInfinity(soonestArrivalSeconds)) return own;
            // Aim to be fully open a moment (LeastArrivalSeconds) before they get there; inside that moment, flat out.
            float left = soonestArrivalSeconds - def.LeastArrivalSeconds;
            if (!(left > 0f)) return fastest;
            float need = (1f - Mathf.Clamp01(openness)) / left;
            return Mathf.Clamp(need, own, fastest);
        }

        /// <summary>
        /// The picture for <paramref name="openness"/> out of <paramref name="frames"/> open pictures: -1 for the shut
        /// door (the building's own picture), else 0 to frames - 1. Any opening at all shows at least the first open
        /// picture, so a door that has begun to open never still looks shut.
        /// </summary>
        public static int FrameFor(float openness, int frames)
        {
            if (frames <= 0 || !(openness > 0f)) return -1;
            float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(openness));
            return Mathf.Clamp(Mathf.CeilToInt(eased * frames) - 1, 0, frames - 1);
        }
    }
}
