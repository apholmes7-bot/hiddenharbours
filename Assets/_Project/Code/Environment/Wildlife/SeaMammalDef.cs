using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Environment
{
    public enum SwimStroke { Travel, Roll, Dive, VeerLeft, VeerRight }

    [Serializable]
    public struct SwimClip
    {
        public double Speed, Milliseconds;
        public double[] Depth, Ahead, Up, FinAhead, FinHeight;
        [Tooltip("Clockwise from north. All frames of a heading together.")]
        public SwimFrame[] Pictures;
        public SwimFrame Picture(double heading, int frame)
        {
            if (Pictures == null || Pictures.Length == 0) return default;
            int directions = Pictures.Length / Depth.Length;
            int row = (int)SwimRoute.Mod(Math.Floor(heading * directions / (2 * Math.PI) + .5), directions);
            return Pictures[row * Depth.Length + frame];
        }
        public int FirstPhoto, LastPhoto;
        public double Seconds => Depth.Length * Milliseconds / 1000;
        public int Frame(double t) => Math.Min(Depth.Length - 1, (int)Math.Floor(t * 1000 / Milliseconds));
    }

    [Serializable]
    public struct SwimMarkClip
    {
        public int Milliseconds, Columns;
        public Sprite[] Frames;

        public Sprite At(double heading, double seconds, bool loop)
        {
            if (Frames == null || Columns <= 0 || Milliseconds <= 0 || seconds < 0) return null;
            int frame = (int)(seconds * 1000 / Milliseconds);
            if (!loop && frame >= Columns) return null;
            int rows = Frames.Length / Columns;
            int row = (int)SwimRoute.Mod(Math.Floor(heading * rows / (2 * Math.PI) + .5), rows);
            return Frames[row * Columns + frame % Columns];
        }
    }

    [CreateAssetMenu(menuName = "Hidden Harbours/Sea Mammal")]
    public sealed class SeaMammalDef : ScriptableObject
    {
        public string Id;
        public double Length, Cruise, Deep, Belly, MinWater, LeadScale, Sink, Sunk;
        public double Calm, Rough, FromHour, UntilHour, MinLag, MaxLag;
        public Season FirstSeason, LastSeason;
        public int MinGroup;
        public SwimPoint[] Slots;
        public SwimMarkClip Ring, Wake;
        public SwimClip Travel, Roll, Dive, VeerLeft, VeerRight;
        public double FleeSpeed, ReturnSpeed, SinkSpeed, UnderSeconds, GiveUpSeconds, ShySeconds, TurnRate;
        public double Clearance, PathClearance, JumpSpeed;
        [Tooltip("A frame up to this long is made up half second by half second. A longer gap is a sleep or a load, and forgets every fright.")]
        public double CatchUpSeconds;
        [Tooltip("Coming from the deep and going back into it, at the ends of a pass no other pass joins.")]
        public double FadeSeconds;

        public double Room(double level, double bed) => Math.Max(.4, level - bed - Belly - .3);

        public SwimClip Clip(SwimStroke stroke) => stroke switch
        {
            SwimStroke.Roll => Roll,
            SwimStroke.Dive => Dive,
            SwimStroke.VeerLeft => VeerLeft,
            SwimStroke.VeerRight => VeerRight,
            _ => Travel
        };
    }
}
