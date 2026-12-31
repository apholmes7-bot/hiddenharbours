namespace HiddenHarbours.Core
{
    /// <summary>A machine sat astride (quad, trike, dirt bike), as far as her rider's pose needs to know her. What she
    /// is doing this frame, in her own terms; which picture of the rider that calls for is <see cref="RiderPose"/>'s.</summary>
    public interface IRiddenMachine
    {
        /// <summary>The front of her rider's clip names ("ride_bike"); empty on a machine nobody sits astride.</summary>
        string RideClips { get; }
        RideNow Riding { get; }
        /// <summary>x the most she speeds up, y the most she brakes, metres a second each second.</summary>
        UnityEngine.Vector2 HardestPace { get; }
    }

    public readonly struct RideNow
    {
        /// <summary>The bars as drawn, -1 to 1, positive to the right.</summary>
        public readonly float Bars;
        /// <summary>Share of the furthest she slides, -1 to 1, positive in a bend to the right.</summary>
        public readonly float Slide;
        /// <summary>Along her nose, metres a second.</summary>
        public readonly float Speed;
        /// <summary>Metres over the level world, and how much of it is the mound under her.</summary>
        public readonly float Height, Mound;
        public readonly bool InAir;

        public RideNow(float bars, float slide, float speed, float height, float mound, bool inAir)
        {
            Bars = bars; Slide = slide; Speed = speed; Height = height; Mound = mound; InAir = inAir;
        }
    }
}
