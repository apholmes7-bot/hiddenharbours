using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    public sealed partial class PlantField
    {
        // Temporary draw identities live above the codec range. The byte plane stays untouched.
        readonly Dictionary<PlantGroupDef, int> _drawIds = new Dictionary<PlantGroupDef, int>();

        void RegisterGroups()
        {
            _drawIds.Clear();
            if (Definition == null) return;
            foreach (var group in Definition.Groups)
            {
                int id = PlantFieldScatter.MaxSpecies + 1 + _drawIds.Count;
                _drawIds.Add(group, id);
                foreach (var cell in group.Cells)
                    _cells.Add((id, cell.Stage, cell.Season, cell.Variant, cell.Tide), cell);
            }
        }

        void ComposePatches()
        {
            if (_drawIds.Count == 0 || !PlantClumpLaw.IsOn(Clump)) return;
            var patch = new PlantGroupDef[_codes.Length];
            foreach (var group in Definition.Groups)
                if (group.Role == PlantRole.Patch) patch[group.Main.Code] = group;
            var covered = new HashSet<int>();
            var candidates = new List<(double rank, Site site)>();
            foreach (var s in _sites)
            {
                var group = patch[s.Def.Code];
                if (!group || s.Stage != 0) continue;
                double core = PlantClumpLaw.Core(PlantClumpLaw.Field(s.X, s.Y, Seed, Clump), Clump);
                double rank = PlantFieldScatter.Hash(s.Col, s.Row, Seed, group.Salt);
                if (core >= group.MinimumCore && rank < group.Share)
                    candidates.Add((rank, s));
            }
            candidates.Sort((a,b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) :
                (a.site.Row * Width + a.site.Col).CompareTo(b.site.Row * Width + b.site.Col));
            foreach (var candidate in candidates)
            {
                var s = candidate.site;
                var group = patch[s.Def.Code];
                float radius = group.WidthM[s.Variant] / 2;
                float depth = group.DepthM / GroundMetresPerY;
                int x0 = Column(s.X - radius), x1 = Column(s.X + radius), y1 = Row(s.Y + depth);
                var center = _ground.Sample(s.X, s.Y);
                bool fits = true;
                for (int y = s.Row; fits && y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var sample = _ground.Sample(Origin.x + (x + .5f) * CellSize, Origin.y + (y + .5f) * CellSize);
                        if (sample.Excluded || sample.Material != center.Material || covered.Contains(y * Width + x))
                        { fits = false; break; }
                    }
                if (!fits) continue;
                s.Group = group;
                s.DrawId = _drawIds[group];
                for (int y = s.Row; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) covered.Add(y * Width + x);
            }
            _sites.RemoveAll(s => s.Group == null && covered.Contains(s.Row * Width + s.Col));
        }

        int Column(float x) => Mathf.FloorToInt((x - Origin.x) / CellSize);
        int Row(float y) => Mathf.FloorToInt((y - Origin.y) / CellSize);
    }
}
