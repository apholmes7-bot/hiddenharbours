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
        public double[] Depth, Ahead, Up;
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

    [CreateAssetMenu(menuName = "Hidden Harbours/Sea Mammal")]
    public sealed class SeaMammalDef : ScriptableObject
    {
        public string Id;
        public double Length, Cruise, Deep, Belly, MinWater, LeadScale, Sink, Sunk;
        public double Calm, Rough, FromHour, UntilHour, MinLag, MaxLag;
        public Season FirstSeason, LastSeason;
        public int MinGroup;
        public SwimPoint[] Slots;
        public SwimClip Travel, Roll, Dive, VeerLeft, VeerRight;
        public double FleeSpeed, ReturnSpeed, SinkSpeed, UnderSeconds, GiveUpSeconds, ShySeconds, TurnRate;
        public double Clearance, PathClearance, JumpSpeed;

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
