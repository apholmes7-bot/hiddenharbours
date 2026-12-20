using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // A region's paved centrelines and widths, independent of streamed decorative textures.
    public sealed class PavedRoads : MonoBehaviour
    {
        [SerializeField] TextAsset _network;
        struct Strip
        {
            public Vector2 A, Span;
            public float InverseLengthSquared, RadiusSquared;
            public Rect Bounds;
        }

        readonly List<Strip> _strips = new();
        static readonly List<PavedRoads> Maps = new();

        void OnEnable()
        {
            if (_network == null) return;
            if (_strips.Count == 0)
            {
                // Read the region's existing road kit v4 data once, never the texture cache.
                var network = Newtonsoft.Json.Linq.JObject.Parse(_network.text);
                Read(network["routes"]);
                Read(network["flares"]);
                Read(network["forecourt"]?["routes"]);
            }
            Maps.Add(this);
        }

        void OnDisable() => Maps.Remove(this);

        void Read(Newtonsoft.Json.Linq.JToken routes)
        {
            if (routes == null) return;
            foreach (var route in routes)
            {
                string surface = (string)route["surf"];
                string kind = (string)route["cls"];
                if (surface != null ? surface != "asphalt" :
                    kind != "route" && kind != "town" && kind != "paved" && kind != "street") continue;
                float r = (float)route["w"] / 2;
                bool first = true;
                Vector2 a = default;
                foreach (var point in route["pts"])
                {
                    Vector2 b = new Vector2((float)point[0], (float)point[1]);
                    if (!first && a != b)
                    {
                        Vector2 min = Vector2.Min(a, b) - Vector2.one * r;
                        Vector2 max = Vector2.Max(a, b) + Vector2.one * r;
                        _strips.Add(new Strip { A = a, Span = b - a, Bounds = new Rect(min, max - min),
                            RadiusSquared = r * r, InverseLengthSquared = 1 / (b - a).sqrMagnitude });
                    }
                    a = b;
                    first = false;
                }
            }
        }

        public static bool Contains(GameObject vehicle)
        {
            Vector2 p = vehicle.transform.position;
            foreach (var map in Maps)
            {
                if (map.gameObject.scene != vehicle.scene) continue;
                foreach (var strip in map._strips)
                {
                    if (!strip.Bounds.Contains(p)) continue;
                    float u = Vector2.Dot(p - strip.A, strip.Span) * strip.InverseLengthSquared;
                    if (u >= 0 && u <= 1 && (strip.A + u * strip.Span - p).sqrMagnitude <= strip.RadiusSquared)
                        return true;
                }
            }
            return false;
        }
    }
}