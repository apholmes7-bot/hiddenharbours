using System;
using UnityEngine;

namespace HiddenHarbours.Environment
{
    [Serializable]
    public struct SwimPoint
    {
        public double X, Y;
        public SwimPoint(double x, double y) { X = x; Y = y; }
        public double Length => Math.Sqrt(X * X + Y * Y);
        public SwimPoint Unit => Length > 0 ? this * (1 / Length) : default;
        public SwimPoint Right => new SwimPoint(Y, -X);
        public double Bearing => SwimRoute.Mod(Math.Atan2(X, Y), 2 * Math.PI);
        public static SwimPoint Forward(double angle) => new SwimPoint(Math.Sin(angle), Math.Cos(angle));
        public static SwimPoint operator +(SwimPoint a, SwimPoint b) => new SwimPoint(a.X + b.X, a.Y + b.Y);
        public static SwimPoint operator -(SwimPoint a, SwimPoint b) => new SwimPoint(a.X - b.X, a.Y - b.Y);
        public static SwimPoint operator *(SwimPoint a, double k) => new SwimPoint(a.X * k, a.Y * k);
        public static SwimPoint Blend(SwimPoint a, SwimPoint b, double t) => a + (b - a) * t;
        public double Dot(SwimPoint b) => X * b.X + Y * b.Y;
        public Vector2 World => new Vector2((float)X, (float)Y);
    }

    [Serializable]
    public struct SwimMark
    {
        public double Distance, Chance;
        public SwimStroke Stroke;
        public string StandsWhileFlag, LiftedByFlag;
    }

    [Serializable]
    public struct SwimGroup
    {
        public string Id;
        public double Phase, Side;
    }

    [Serializable]
    public struct SwimExclusion
    {
        public SwimPoint Centre, Half;
        public double Margin;
        public bool Contains(SwimPoint p)
        {
            double x = Math.Abs(p.X - Centre.X) - Half.X, y = Math.Abs(p.Y - Centre.Y) - Half.Y;
            return (x < 0 && y < 0) || new SwimPoint(Math.Max(0, x), Math.Max(0, y)).Length < Margin;
        }
    }

    [CreateAssetMenu(menuName = "Hidden Harbours/Swimming Place")]
    public sealed class SwimPlaceDef : ScriptableObject
    {
        public string Id, RegionId, RouteId;
        public SeaMammalDef Species;
        public double Seconds, Start, Reach, Shut, Open;
        [Range(0, 1)] public float LapShare = 1;
        public SwimPoint[] Loop, LowWater;
        public double[] Bed;
        public SwimGroup[] Groups;
        public SwimExclusion[] KeepOff;
        public SwimMark[] Marks;
    }
}
