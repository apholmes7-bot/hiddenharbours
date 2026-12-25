using System;

namespace HiddenHarbours.Art
{
    /// <summary>One daylight traversal at most. Day selection, hour and parallel track offset
    /// depend only on the world seed and calendar day. The camera has no role.</summary>
    [Serializable]
    public sealed class EaglePass
    {
        public BirdPoint[] Route;
        public double Chance, EarliestHour, LatestHour, Height, Reach, Drift, BeatSeconds, GlideSeconds;

        public double StartHour(int seed, int day)
        {
            if (BirdHabits.Unit(seed,0,0,day,0,1) >= Chance) return double.PositiveInfinity;
            return GullSchedule.Lerp(EarliestHour,LatestHour,BirdHabits.Unit(seed,0,0,day,0,2));
        }

        public BirdPose At(BirdProfile profile, int seed, int day, double hour, double secondsPerHour)
        {
            double seconds = (hour-StartHour(seed,day))*secondsPerHour;
            if (seconds < 0) return default;
            double distance = seconds*profile.cruise;
            for (int i = 1; i < Route.Length; i++)
            {
                var a = Route[i-1];
                var b = Route[i];
                double dx = b.x-a.x, dy = b.y-a.y, length = BirdHabits.Hyp(dx,dy);
                if (distance >= length) { distance -= length; continue; }
                double u = distance/length;
                double offset = (2*BirdHabits.Unit(seed,0,0,day,0,3)-1)*Drift;
                var point = new BirdPoint(a.x+dx*u,a.y+dy*u+offset);
                double age = seconds%(BeatSeconds+GlideSeconds);
                string state = age < BeatSeconds ? "fly" : "glide";
                if (state == "glide") age -= BeatSeconds;
                return new BirdPose(state,age,point,BirdHabits.Heading(dx,dy),Height,"air",true)
                    { Frame = profile.Clip(state).Frame(age) };
            }
            return default;
        }
    }
}
