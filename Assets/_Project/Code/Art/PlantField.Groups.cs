using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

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

        // Use the region's named habitat, independent of splat weights and material numbering.
        bool IsMeadow(float x, float y, PlantGroundSample g, MeadowSettings m) =>
            !g.Excluded && g.Recipe >= 0 && Recipes[g.Recipe] == m.Recipe &&
            _ground is IGroundZoneSource zones && zones.TryGetZone(new Vector2(x,y), out var zone) &&
            System.Array.IndexOf(m.Zones, zone) >= 0;

        void GrowMeadow()
        {
            var m = Definition?.Meadow;
            if (m == null || !m.Recipe || m.Step.x <= 0 || m.Step.y <= 0) return;
            var roles = new Dictionary<PlantRole, PlantGroupDef>();
            foreach (var group in Definition.Groups)
                if (group.Role != PlantRole.Patch) roles.Add(group.Role, group);

            bool Open(float x, float y)
            {
                if ((Zone(Column(x),Row(y)) & (PlantZone.Clear | PlantZone.Wood | PlantZone.Yard)) != 0) return false;
                var g = _ground.Sample(x,y);
                return IsMeadow(x,y,g,m);
            }

            // Retain the open-grown shrubs and the strongest drifts, with loose flowers at their edges.
            _sites.RemoveAll(s => Open(s.X,s.Y) && (s.Def.Family == "grass" ||
                (s.Def.Family == "flower" && s.Group == null &&
                 PlantFieldScatter.Hash(s.Col,s.Row,Seed,m.Salt) > m.SingleFlowers)));

            for (int j = 0; j * m.Step.y < Height * CellSize; j++)
            for (int i = 0; i * m.Step.x < Width * CellSize; i++)
            {
                double Roll(int offset) => PlantFieldScatter.Hash(i,j,Seed,m.Salt + offset);
                float x = Origin.x + (i + (j & 1) * .5f + (float)(Roll(1)*2-1) * m.Jitter) * m.Step.x;
                // Share a foot row inside one draw chunk. Keep true Y sorting, variants and X jitter.
                double rowOffset = PlantFieldScatter.Hash(Mathf.FloorToInt(x / m.DrawWidth),j,Seed,m.Salt + 2);
                float y = Origin.y + (j + (float)(rowOffset*2-1) * m.Jitter) * m.Step.y;
                if (!Open(x,y)) continue;
                double height = PlantClumpLaw.Lattice(x,y,m.HeightSpan,Seed,m.Salt + 3);
                height += (Roll(6)*2-1) * m.HeightVariation;
                bool flowers = PlantClumpLaw.Lattice(x,y,m.FlowerSpan,Seed,m.Salt + 4) > m.FlowersAbove;
                PlantRole role;
                if (!Open(x,y+m.Rim)) role = PlantRole.EdgeBack;
                else if (!Open(x,y-m.Rim)) role = PlantRole.EdgeFront;
                else if (!Open(x-m.Rim,y)) role = PlantRole.EdgeLeft;
                else if (!Open(x+m.Rim,y)) role = PlantRole.EdgeRight;
                else if (height < m.MiddleAbove || !Open(x,y+m.Rim*2) || !Open(x,y-m.Rim*2) ||
                         !Open(x-m.Rim*2,y) || !Open(x+m.Rim*2,y))
                    role = flowers ? PlantRole.ShortFlowers : PlantRole.Short;
                else if (height < m.TallAbove) role = flowers ? PlantRole.MiddleFlowers : PlantRole.Middle;
                else role = PlantRole.Tall;
                if ((int)role >= (int)PlantRole.EdgeBack && Roll(5) < m.RimGaps) continue;
                // Low cover does not need to line up with standing stems to batch together.
                if (role == PlantRole.Short || role == PlantRole.ShortFlowers || (int)role >= (int)PlantRole.EdgeBack)
                {
                    y = Origin.y + (j + (float)(Roll(7)*2-1) * m.LowJitter) * m.Step.y;
                    if (!Open(x,y)) continue;
                }
                var group = roles[role];
                int variant = PlantFieldScatter.Variant(i,j,Seed);
                _sites.Add(new Site { X = x, Y = y, Z = _ground.Sample(x,y).Elevation, Def = group.Main,
                    Group = group, DrawId = _drawIds[group], Variant = variant, Col = Column(x), Row = Row(y),
                    Tone = _toned ? PlantClumpLaw.ToneFor(PlantClumpLaw.Field(x,y,Seed,Clump),x,y,i,j,Seed,Clump) + 1 : 0 });
            }
        }

        int Column(float x) => Mathf.FloorToInt((x - Origin.x) / CellSize);
        int Row(float y) => Mathf.FloorToInt((y - Origin.y) / CellSize);
    }
}
