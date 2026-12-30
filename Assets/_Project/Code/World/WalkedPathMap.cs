using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    public sealed class WalkedPathMap : ScriptableObject, IWalkedPathSource
    {
        [System.Serializable]
        public struct Line
        {
            public string PathId;
            public float Width;
            public Vector2[] Points;
        }

        public string RegionId;
        [Min(0)] public float Margin = .6f;
        public Line[] Paths;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() => WalkedPaths.Register(Resources.Load<WalkedPathMap>("StPetersWalkedPaths"));

        public bool Contains(string regionId, Vector2 position)
        {
            if (regionId != RegionId) return false;
            foreach (var line in Paths)
                if (DistanceSquared(line, position) <= Mathf.Pow(line.Width * .5f + Margin, 2)) return true;
            return false;
        }

        public static float DistanceSquared(in Line line, Vector2 p)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < line.Points.Length; i++)
            {
                var a = line.Points[i - 1];
                var delta = line.Points[i] - a;
                float lengthSq = delta.sqrMagnitude;
                float t = lengthSq > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, delta) / lengthSq) : 0;
                best = Mathf.Min(best, (p - (a + delta * t)).sqrMagnitude);
            }
            return best;
        }
    }
}
