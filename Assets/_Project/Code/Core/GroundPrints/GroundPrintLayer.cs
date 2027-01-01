using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>The two ground questions the print layer asks. Live: <see cref="LiveGroundPrintGround"/>;
    /// tests hand in a fake.</summary>
    public interface IGroundPrintGround
    {
        /// <summary>The print surface at <paramref name="worldPos"/>; <see cref="GroundSurface.None"/>
        /// where the ground takes no print (rock, planks, a deck, no ground known).</summary>
        GroundSurface SurfaceAt(Vector2 worldPos);

        /// <summary>Is the water over <paramref name="worldPos"/> at game time <paramref name="now"/>?</summary>
        bool IsWashed(Vector2 worldPos, double now);
    }

    /// <summary>
    /// The live answers: the zone the world registered (<see cref="GroundZoneSources"/>) mapped through
    /// <see cref="GroundPrintSettings.Zones"/>; a built deck (<see cref="StandableSurfaces"/>) takes no
    /// print; the water is the active region's tide over its authored terrain.
    /// </summary>
    public sealed class LiveGroundPrintGround : IGroundPrintGround
    {
        public GroundSurface SurfaceAt(Vector2 worldPos)
        {
            if (StandableSurfaces.TryGetDeckElevationNow(worldPos, out _)) return GroundSurface.None;
            if (!GroundZoneSources.TryGetZoneNow(worldPos, out string zone)) return GroundSurface.None;
            return GroundPrintSettings.Current.SurfaceForZone(zone);
        }

        public bool IsWashed(Vector2 worldPos, double now)
        {
            ITidalTerrain terrain = GameServices.TidalTerrain;
            IEnvironmentService environment = GameServices.Environment;
            if (terrain == null || environment == null) return false;
            return GroundPrintMath.IsWashed(environment.WaterLevelAt(now), terrain.ElevationAt(worldPos));
        }
    }

    /// <summary>
    /// <b>The print layer's rules, engine-light.</b> Accepts signals onto the ring (refusing ground that
    /// takes no print and ground under water), and sweeps the ring a slice at a time: expired prints
    /// and prints the tide has covered go dead. The renderer only draws what this keeps.
    /// </summary>
    public sealed class GroundPrintLayer
    {
        private readonly GroundPrintRing _ring;
        private int _sweepCursor;

        /// <summary>Where a wheel's newest mark is, so it can grow in its place.</summary>
        private struct Trail { public int Slot; public Vector2 Tip; public float TipRise, TipWidth, TipAlong; public bool Broken; }
        private readonly System.Collections.Generic.Dictionary<int, Trail> _trails = new System.Collections.Generic.Dictionary<int, Trail>(64);
        private readonly int[] _changed = new int[Kept];
        private const int Kept = 256;

        /// <summary>Slots written since <see cref="TakeChanges"/>; more than fit = look at them all.</summary>
        public int ChangedCount { get; private set; }
        public bool ChangedOverflow => ChangedCount > Kept;
        public int ChangedKept => Kept;
        public int ChangedSlot(int index) => _changed[index];
        public void TakeChanges() => ChangedCount = 0;

        private void Changed(int slot) { if (ChangedCount < Kept) _changed[ChangedCount] = slot; ChangedCount++; }

        public GroundPrintLayer(int capacity) { _ring = new GroundPrintRing(capacity); }

        public GroundPrintRing Ring => _ring;

        public void Clear() { _ring.Clear(); _sweepCursor = 0; _trails.Clear(); ChangedCount = 0; }

        /// <summary>Put a signal's mark(s) on the ring. Returns how many were kept (0, 1, or 2 for a tyre pair).</summary>
        public int Accept(in GroundPrintMade m, IGroundPrintGround ground)
        {
            if (m.Kind == GroundPrintKind.TirePair)
            {
                Vector2 right = new Vector2(m.Heading.y, -m.Heading.x) * (m.GaugeMetres * 0.5f);
                return AcceptOne(m.Position - right, m, ground) + AcceptOne(m.Position + right, m, ground);
            }
            return m.Kind == GroundPrintKind.Tire ? AcceptWheel(m, ground) : AcceptOne(m.Position, m, ground);
        }

        /// <summary>A wheel's mark, new or grown. Where the ground stops taking prints (boards, rock, water) the mark stops at the
        /// tyre's last good place; where it changes (dirt to grass) a new one is begun there.</summary>
        private int AcceptWheel(in GroundPrintMade m, IGroundPrintGround ground)
        {
            bool known = _trails.TryGetValue(m.TrailId, out Trail trail);
            GroundSurface surface = ground.SurfaceAt(m.To);
            if (surface == GroundSurface.None || ground.IsWashed(m.To, m.GameTime))
            {
                trail.Broken = true;
                _trails[m.TrailId] = trail;
                return 0;
            }
            var print = new GroundPrint
            {
                Position = m.Position, Heading = m.Heading, LengthMetres = m.LengthMetres, WidthMetres = m.WidthMetres,
                Kind = m.Kind, Surface = surface, MadeAt = m.GameTime, TrailId = m.TrailId, Torn = m.Torn,
                From = m.From, To = m.To, RiseFrom = m.RiseFromMetres, RiseTo = m.RiseToMetres, WidthFrom = m.WidthFromMetres, Along = m.AlongMetres,
            };
            bool there = known && !trail.Broken && _ring[trail.Slot].Alive && _ring[trail.Slot].TrailId == m.TrailId;
            bool same = there && m.Grows && _ring[trail.Slot].Surface == surface;
            if (same) Start(ref print, _ring[trail.Slot].From, _ring[trail.Slot].RiseFrom, _ring[trail.Slot].WidthFrom, _ring[trail.Slot].Along);
            else if (known && trail.Broken) Start(ref print, m.To, m.RiseToMetres, m.WidthMetres, m.AlongMetres + m.LengthMetres);
            else if (known && m.Grows) Start(ref print, trail.Tip, trail.TipRise, trail.TipWidth, trail.TipAlong);
            if (same) { _ring[trail.Slot] = print; _ring[trail.Slot].Alive = true; }
            else trail.Slot = _ring.Add(print);
            Changed(trail.Slot);
            trail.Tip = m.To; trail.TipRise = m.RiseToMetres; trail.TipWidth = m.WidthMetres;
            trail.TipAlong = print.Along + print.LengthMetres; trail.Broken = false;
            _trails[m.TrailId] = trail;
            return 1;
        }

        private static void Start(ref GroundPrint print, Vector2 from, float rise, float width, float along)
        {
            Vector2 way = print.To - from;
            print.From = from; print.RiseFrom = rise; print.WidthFrom = width; print.Along = along;
            print.LengthMetres = way.magnitude; print.Position = (from + print.To) * 0.5f;
            if (print.LengthMetres > 0f) print.Heading = way / print.LengthMetres;
        }

        private int AcceptOne(Vector2 at, in GroundPrintMade m, IGroundPrintGround ground)
        {
            GroundSurface surface = ground.SurfaceAt(at);
            if (surface == GroundSurface.None) return 0;
            if (ground.IsWashed(at, m.GameTime)) return 0;   // wading: the water takes no print
            Changed(_ring.Add(new GroundPrint
            {
                Position = at,
                Heading = m.Heading,
                LengthMetres = m.LengthMetres,
                WidthMetres = m.WidthMetres,
                Kind = m.Kind,
                Surface = surface,
                MadeAt = m.GameTime,
            }));
            return 1;
        }

        /// <summary>
        /// Look at up to <paramref name="budget"/> slots (round robin) and kill any print that has faded
        /// out, cannot exist yet, or is under water now. Returns how many were killed.
        /// </summary>
        public int Sweep(double now, double lifetimeSeconds, IGroundPrintGround ground, int budget)
        {
            int written = _ring.Written;
            if (written == 0) return 0;
            int killed = 0;
            int looks = budget < written ? budget : written;
            for (int k = 0; k < looks; k++)
            {
                if (_sweepCursor >= written) _sweepCursor = 0;
                ref GroundPrint p = ref _ring[_sweepCursor];
                if (p.Alive &&
                    (GroundPrintMath.IsGone(p.MadeAt, now, lifetimeSeconds) || ground.IsWashed(p.Position, now)))
                {
                    p.Alive = false;
                    Changed(_sweepCursor);
                    killed++;
                }
                _sweepCursor++;
            }
            return killed;
        }
    }
}
