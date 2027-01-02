using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    // Green slows: PlantGiveDef says by how much for each kind.
    public sealed partial class PlantField : IPlantSlowing
    {
        const float SlowCell = 2f;
        // With a Site: a plant of the field. Without: a bush the scene still draws itself, which slows like its kind.
        struct Thick { public Vector2 Middle, Half; public PlantGiveKind Kind; public Site Site; }
        readonly Dictionary<(int, int), List<Thick>> _thick = new Dictionary<(int, int), List<Thick>>();

        public float SlowingEaseSeconds => Give != null ? Give.SlowEaseSeconds : 0.35f;

        void IndexThick()
        {
            _thick.Clear();
            if (Give == null) return;
            foreach (var s in _sites) Thicken(s);
            if (!Application.isPlaying) return;
            foreach (var bush in InThisScene<SpriteLightBinder>())
            {
                if (!bush.TryGetComponent(out SpriteRenderer sprite) || sprite.sprite == null) continue;
                int cut = bush.name.IndexOf('_'); // BeakedHazelnut_2
                var kind = Give.KindOf(cut > 0 ? bush.name.Substring(0, cut) : bush.name);
                if (kind == null || !kind.Slows) continue;
                float width = sprite.sprite.bounds.size.x * Mathf.Abs(bush.transform.lossyScale.x) * CrownShare;
                Add(new Thick { Kind = kind, Middle = bush.transform.position, Half = new Vector2(width, width * IsoGround.GroundDepthScale) * 0.5f });
            }
        }

        void Thicken(Site s)
        {
            if (s.Kind == null || !s.Kind.Slows) return;
            float width = s.Group != null ? s.Group.WidthM[Mathf.Min(s.Variant, s.Group.WidthM.Length - 1)] : SingleWidth(s);
            float depth = s.Group != null ? DepthOf(s) : width * IsoGround.GroundDepthScale;
            // A patch's root is its front edge, a single plant's is its middle.
            Add(new Thick { Site = s, Kind = s.Kind, Half = new Vector2(width, depth) * 0.5f,
                Middle = new Vector2(s.X, s.Y + s.Z * HeightProjection + (s.Group != null ? depth * 0.5f : 0f)) });
        }

        void ThinOut()
        {
            foreach (var list in _thick.Values) list.RemoveAll(t => t.Site != null && t.Site.Kind == null);
        }

        // A single plant's picture is its crown; it is thick a little less far out.
        const float CrownShare = 0.75f;
        static float SingleWidth(Site s) => s.Cell != null && !s.Cell.Dormant ? s.Cell.Rect.width / PlantPixelsPerMetre * CrownShare : 0.5f;

        void Add(in Thick t)
        {
            for (int y = SlowAt(t.Middle.y - t.Half.y - Fringe); y <= SlowAt(t.Middle.y + t.Half.y + Fringe); y++)
                for (int x = SlowAt(t.Middle.x - t.Half.x - Fringe); x <= SlowAt(t.Middle.x + t.Half.x + Fringe); x++)
                {
                    if (!_thick.TryGetValue((x, y), out var list)) _thick[(x, y)] = list = new List<Thick>();
                    list.Add(t);
                }
        }
        static int SlowAt(float at) => Mathf.FloorToInt(at / SlowCell);
        const float Fringe = 0.25f;

        /// <summary>The thickest growth here: its share for this walker or machine, already less at its fringe and for
        /// a young or cut-back plant. Two plants never add up.</summary>
        float Thickest(Vector2 at, bool machine, out Site site)
        {
            site = null;
            if (!_thick.TryGetValue((SlowAt(at.x), SlowAt(at.y)), out var list)) return 0f;
            float most = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                Thick t = list[i];
                float share = machine ? t.Kind.SlowsMachines : t.Kind.SlowsOnFoot;
                if (share <= most) continue;
                if (t.Site != null)
                {
                    if (t.Site.Cell == null || t.Site.Cell.Dormant || t.Site.Order == SubmergedOrder) continue;
                    share *= Mathf.Clamp01(t.Site.Cell.HeightM / Mathf.Max(0.1f, t.Site.Def.StandingHeightM));
                }
                share *= PlantGiveMath.Inside(at - t.Middle, t.Half, Fringe);
                if (share > most) { most = share; site = t.Site; }
            }
            return most;
        }

        public float SlowingAt(Vector2 feet, bool machine)
        {
            float share = Thickest(feet, machine, out _);
            // A plant that leans over a road, a path, a yard or a track holds nobody back there.
            return share > 0f && _ground.Sample(feet.x, feet.y).Excluded ? 0f : share;
        }
    }
}
