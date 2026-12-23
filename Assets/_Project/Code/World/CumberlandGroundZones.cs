using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Footsteps and prints read the same lines as the road layer and the existing ground paint.
    /// Roads leave the ground unpainted for the gravel fallback. Decks and water take precedence in Core.</summary>
    public sealed class CumberlandGroundZones : MonoBehaviour, IGroundZoneSource
    {
        [Serializable]
        public struct Way
        {
            public string Id;
            public Vector2[] Line;
            public float Radius;
            public bool Footpath;
        }

        public Way[] Ways => _ways;
        [SerializeField] Way[] _ways;
        [SerializeField] Texture2D[] _paint;
        [SerializeField] Vector2 _size;

        public void Configure(Way[] ways, Texture2D[] paint, Vector2 size)
        {
            _ways = ways;
            _paint = paint;
            _size = size;
        }

        void OnEnable() => GroundZoneSources.Register(this);
        void OnDisable() => GroundZoneSources.Unregister(this);

        public bool TryGetZone(Vector2 worldPos, out string zone)
        {
            zone = null;
            if (_paint == null || _paint.Length < 5) return false;
            float u = worldPos.x / _size.x + .5f, v = worldPos.y / _size.y + .5f;
            if (u < 0 || v < 0 || u >= 1 || v >= 1) return false;
            foreach (var way in _ways)
                for (int i = 1; i < way.Line.Length; ++i)
                {
                    Vector2 d = way.Line[i] - way.Line[i - 1], p = worldPos - way.Line[i - 1];
                    float t = d.sqrMagnitude == 0 ? 0 : Mathf.Clamp01(Vector2.Dot(d, p) / d.sqrMagnitude);
                    if ((p - t * d).sqrMagnitude > way.Radius * way.Radius) continue;
                    if (!way.Footpath) return false;
                    zone = "path";
                    return true;
                }
            // CumberlandGround/surface-rules.json channels 0,1,2,4,6,18,19.
            Color a = _paint[0].GetPixelBilinear(u, v);
            Color b = _paint[1].GetPixelBilinear(u, v);
            Color e = _paint[4].GetPixelBilinear(u, v);
            zone = e.a > .5f ? "mud" : e.b > .5f ? "lawn" : a.b > .5f ? "sand" :
                a.g > .5f ? "marram" : b.r > .5f ? "ripple" : b.b > .5f ? "silt" : "grass";
            return true;
        }
    }
}
