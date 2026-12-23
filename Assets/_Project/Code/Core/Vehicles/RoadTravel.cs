using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Plan in travel order, in ground metres. Build each direction from the centre line.</summary>
    public static class RoadTravel
    {
        // A five metre single track cannot pass two of the working trucks.
        public const float MinimumTwoWayWidth = 5f;

        public static Vector2[] KeepRight(IReadOnlyList<Vector2> line, float width, float bodyLength,
            float bodyWidth, bool startAtBay = true, bool endAtBay = true)
        {
            var result = new Vector2[line.Count];
            if (line.Count < 2 || bodyLength <= 0 || bodyWidth <= 0) throw new ArgumentException();
            var run = new float[line.Count];
            for (int i = 1; i < line.Count; i++)
                run[i] = run[i - 1] + Vector2.Distance(line[i - 1], line[i]);
            float nominal = width < MinimumTwoWayWidth ? 0 : Mathf.Min(width / 4, (width - bodyWidth) / 2);
            nominal = Mathf.Max(0, nominal);
            float ease = 2 * bodyLength;
            var normal = new Vector2[line.Count];
            var outside = new float[line.Count];
            for (int i = 0; i < line.Count; i++)
            {
                // Look a half body each way. On an outside bend the nose and tail run
                // wider than the centre by the depth of the chord. Allow for both ends.
                int a = i, b = i;
                while (a > 0 && run[i] - run[a] < bodyLength / 2) a--;
                while (b + 1 < line.Count && run[b] - run[i] < bodyLength / 2) b++;
                var tangent = (line[b] - line[a]).normalized;
                normal[i] = new Vector2(tangent.y, -tangent.x);
                outside[i] = Vector2.Dot(2 * line[i] - line[a] - line[b], normal[i]);
            }
            for (int i = 0; i < line.Count; i++)
            {
                // Begin tucking in before the corner, then release over the same distance.
                float tuck = 0;
                for (int j = i; j >= 0 && run[i] - run[j] < ease; j--) Consider(j);
                for (int j = i + 1; j < line.Count && run[j] - run[i] < ease; j++) Consider(j);
                void Consider(int j) => tuck = Mathf.Max(tuck, outside[j] * (1 - Mathf.Abs(run[i] - run[j]) / ease));

                float shift = Mathf.Max(nominal - tuck, nominal / 10);
                float toBay = Mathf.Min(startAtBay ? run[i] : ease, endAtBay ? run[run.Length - 1] - run[i] : ease);
                result[i] = line[i] + normal[i] * Mathf.SmoothStep(0, shift, toBay / ease);
            }
            return result;
        }
    }
}
