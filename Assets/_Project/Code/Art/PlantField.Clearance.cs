using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace HiddenHarbours.Art
{
    [Flags]
    public enum PlantZone : byte { Clear = 1, Verge = 2, Wood = 4, Edge = 8, Yard = 16 }

    // A separate, editor-derived clearance layer. No new values in either byte plane.
    [Serializable]
    public sealed class PlantClearance
    {
        [Min(1)] public float Verge = 1;
        [Min(0)] public float Fixture = 1, Yard = 4, Canopy = 2.8f, Edge = 4.8f, Route = .45f;
        [Range(0, .5f)] public float LowHeight = .5f;
        [HideInInspector] public string Mask;

        public static string Encode(byte[] cells)
        {
            using var stream = new MemoryStream();
            using (var zip = new DeflateStream(stream, System.IO.Compression.CompressionLevel.Optimal, true))
                zip.Write(cells, 0, cells.Length);
            return Convert.ToBase64String(stream.ToArray());
        }

        public byte[] Decode(int length)
        {
            if (string.IsNullOrEmpty(Mask)) return null;
            using var source = new MemoryStream(Convert.FromBase64String(Mask));
            using var zip = new DeflateStream(source, CompressionMode.Decompress);
            var cells = new byte[length];
            int at = 0;
            while (at < length)
            {
                int count = zip.Read(cells, at, length-at);
                if (count == 0) throw new InvalidDataException("Short plant clearance layer");
                at += count;
            }
            if (zip.ReadByte() != -1) throw new InvalidDataException("Long plant clearance layer");
            return cells;
        }
    }

    public sealed partial class PlantField
    {
        byte[] _zones;
        PlantZone Zone(int x, int y) => _zones == null || x < 0 || y < 0 || x >= Width || y >= Height
            ? 0 : (PlantZone)_zones[y * Width + x];

        // Test the union of all seasonal silhouettes, projected from the front foot. A tall
        // shrub south of the road may obscure it even with its root well outside the verge.
        void ClearSightLines()
        {
            if (_zones == null) return;
            var bounds = new Dictionary<(int,int,int),Vector4>();
            foreach (var entry in _cells)
            {
                var c = entry.Value;
                if (c.Dormant) continue;
                var key = (entry.Key.Item1,c.Stage,c.Variant);
                bounds.TryGetValue(key, out var b);
                bounds[key] = Vector4.Max(b,new Vector4(c.Pivot.x / PlantPixelsPerMetre,
                    (c.Rect.width-c.Pivot.x) / PlantPixelsPerMetre, (c.Rect.height-c.Pivot.y) / PlantPixelsPerMetre, c.HeightM));
            }
            _sites.RemoveAll(s =>
            {
                var b = bounds[(s.Sheet,s.Stage,s.Variant)];
                var flags = PlantZone.Clear;
                if (b.w > Definition.Clearance.LowHeight) flags |= PlantZone.Verge;
                if (s.Group != null && s.Group.Role != PlantRole.Patch) flags |= PlantZone.Wood | PlantZone.Yard;
                int top = Row(s.Y+b.z), right = Column(s.X+b.y);
                for (int y = Row(s.Y); y <= top; y++)
                    for (int x = Column(s.X-b.x); x <= right; x++)
                        if ((Zone(x,y) & flags) != 0) return true;
                return false;
            });
        }

#if UNITY_EDITOR
        public IEnumerable<(Vector2 root, PlantSpeciesDef species, PlantGroupDef group, int stage, int variant)> Placements()
        {
            foreach (var s in _sites) yield return (new Vector2(s.X,s.Y),s.Def,s.Group,s.Stage,s.Variant);
        }
#endif
    }
}
