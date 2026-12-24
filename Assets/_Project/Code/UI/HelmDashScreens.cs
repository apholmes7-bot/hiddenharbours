using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>One return on the strip's radar: where it stands on the glass.</summary>
    public readonly struct HelmDashEcho
    {
        /// <summary>Degrees clockwise from the top of the glass.</summary>
        public readonly float BearingDeg;
        /// <summary>0 at the boat, 1 at the edge of the range.</summary>
        public readonly float Range01;
        public readonly bool Land;

        public HelmDashEcho(float bearingDeg, float range01, bool land)
        {
            BearingDeg = bearingDeg; Range01 = range01; Land = land;
        }
    }

    /// <summary>
    /// What the three drawn screens on a hull's own strip show: the sounder's echo, the radar's sweep and
    /// returns, the plotter's chart. Everything is read from the same places the raised cards read, on the
    /// slow step of <see cref="HelmOverlaySettings.DashScreenHz"/>; each screen has a stamp that moves only
    /// when its picture does, so a steady screen repaints nothing.
    ///
    /// <para>The chart is not the raised card's: that one surveys the whole region at once, which is a
    /// noticeable stop. This one asks the seabed for its own few thousand pixels, a slice a frame
    /// (<see cref="HelmOverlaySettings.DashChartSamplesPerFrame"/>), and shows them when all are in. The
    /// radar's coast is asked for out of the same share, and goes first.</para>
    /// </summary>
    public sealed class HelmDashScreens
    {
        // ---- the sounder ---------------------------------------------------------------------------
        public bool HasDepth { get; private set; }
        public float DepthMetres { get; private set; }
        public float SounderRangeMetres { get; private set; } = 1f;
        /// <summary>The bottom's kind. Nothing in the game tells the helm yet, so it stays Unknown.</summary>
        public BottomType Bottom { get; private set; }
        public int Scroll { get; private set; }
        public int SounderStamp { get; private set; }

        // ---- the radar -----------------------------------------------------------------------------
        public bool Transmitting { get; private set; }
        public float SweepDeg { get; private set; }
        public int RadarRangeStep { get; private set; }
        public IReadOnlyList<HelmDashEcho> Echoes => _echoes;
        public int RadarStamp { get; private set; }

        // ---- the plotter ---------------------------------------------------------------------------
        public const int Water = 0, Land = 1, Line = 2, Contour = 3;
        public bool HasChart { get; private set; }
        public int ChartRangeStep { get; private set; }
        /// <summary>The boat mark's heading on the glass (0 = up).</summary>
        public float BoatDeg { get; private set; }
        public int ChartStamp { get; private set; }
        /// <summary>Her waypoints, in chart px from the glass's top left.</summary>
        public IReadOnlyList<Vector2Int> Marks => _marks;
        /// <summary>How many times a whole chart has been drawn up (test seam).</summary>
        public int ChartsDrawn { get; private set; }

        private const int NoHeight = -1;            // a pixel past the survey: drawn as water, with no contour to it
        private const float HeadingSlackDeg = 3f;   // the chart is not drawn up again for less than this

        private readonly List<HelmDashEcho> _echoes = new List<HelmDashEcho>();
        private readonly List<RadarContact> _contacts = new List<RadarContact>();
        private readonly RadarLandEcho _land = new RadarLandEcho();
        private ITidalTerrain _scanned;
        private bool _chartDue;                     // the chart's step has come and waits for the radar's coast
        private readonly List<NavWaypoint> _waypoints = new List<NavWaypoint>();
        private readonly List<Vector2Int> _marks = new List<Vector2Int>();
        private float _next;
        private bool _fresh = true;
        private int[] _bands = System.Array.Empty<int>();
        private byte[] _chart = System.Array.Empty<byte>();
        private int _w, _h, _row = -1;
        private NavRigGeometry.View _view;
        private Vector2 _drawnAt;
        private float _drawnHeading, _drawnRange = -1f;
        private bool _drawnUp;
        private object _drawnTerrain;

        /// <summary>A new strip, or none: the next read is taken at once and starts from nothing.</summary>
        public void Reset()
        {
            _fresh = true;
            _echoes.Clear();
            _contacts.Clear();
            _land.Forget();
            _marks.Clear();
            HasChart = HasDepth = false;
            _row = -1;
            _drawnRange = -1f;
            _drawnTerrain = null;
            _scanned = null;
            SounderRangeMetres = 1f;
            SounderStamp++; RadarStamp++; ChartStamp++;
        }

        /// <summary>The chart's tone at a pixel of the glass (<see cref="Water"/>, <see cref="Land"/>,
        /// <see cref="Line"/> for the coast, <see cref="Contour"/>).</summary>
        public int ChartAt(int x, int y) => HasChart ? _chart[y * _w + x] : Water;

        /// <summary>Read what the strip's fitted screens show. <paramref name="glass"/> is the plotter's
        /// glass, px (zero for a strip with no plotter).</summary>
        public void Read(IHelmInstruments seat, in HelmFit fit, float headingDeg, float time, Vector2Int glass,
                         in HelmOverlaySettings cfg)
        {
            if (seat == null) return;
            bool step = _fresh || time >= _next;
            if (step)
            {
                _fresh = false;
                _next = time + (cfg.DashScreenHz > 0f ? 1f / cfg.DashScreenHz : 0f);
                if (fit.Sounder != SounderKind.None) ReadSounder(seat, fit.Sounder);
                if (fit.Radar) ReadRadar(seat, headingDeg, time);
            }
            _chartDue |= step;
            if (fit.Radar && _land.Scanning)
            {
                RadarSettings radar = GameServices.Radar;
                if (ReferenceEquals(GameServices.TidalTerrain, _scanned)) _land.Continue(cfg.DashChartSamplesPerFrame, in radar);
                else _land.Forget();                 // she crossed into other waters
                return;                              // this frame's share of the seabed is spent
            }
            if (fit.Gps && glass.x > 0) ReadChart(seat, headingDeg, glass, _chartDue, cfg.DashChartSamplesPerFrame);
            _chartDue = false;
        }

        // A plain sounder has no range pushers, so it picks its own step: the first the bottom stands well inside,
        // and back to a finer one only when the bottom stands well inside that, so it does not hunt.
        private const float StepOutAt = 0.95f, StepInAt = 0.8f;

        /// <summary>The range step a plain sounder shows at <paramref name="depth"/>, from the one it shows now.</summary>
        public static float OwnRange(float depth, float now)
        {
            float[] steps = FishRigGeometry.RangeSteps;
            int at = System.Array.IndexOf(steps, now);
            if (at < 0) at = 0;
            while (at > 0 && depth < steps[at - 1] * StepInAt) at--;
            while (at < steps.Length - 1 && depth > steps[at] * StepOutAt) at++;
            return steps[at];
        }

        private void ReadSounder(IHelmInstruments seat, SounderKind kind)
        {
            bool had = HasDepth;
            HasDepth = seat.TryReadDepth(out float depth);
            DepthMetres = depth;
            if (kind == SounderKind.Fish)
                SounderRangeMetres = FishRigGeometry.SafeRange(seat.SounderPrefs.RangeMetres, GameServices.FishFinder.DefaultRangeMetres);
            else if (HasDepth) SounderRangeMetres = OwnRange(depth, SounderRangeMetres);
            if (HasDepth) Scroll++;
            if (HasDepth || had) SounderStamp++;
        }

        private void ReadRadar(IHelmInstruments seat, float headingDeg, float time)
        {
            RadarSettings cfg = GameServices.Radar;
            RadarPrefs prefs = InstrumentLocker.RadarPrefsFor(GameServices.Save?.Current, seat.HullId, RadarPrefs.FromDefaults(in cfg));
            bool was = Transmitting;
            int step = RadarRangeStep;
            Transmitting = prefs.Transmitting;
            RadarRangeStep = prefs.RangeStep;
            _echoes.Clear();
            if (Transmitting)
            {
                SweepDeg = NavMath.Norm360(time * cfg.SweepDegreesPerSecond);
                if (seat.TryReadPosition(out Vector2 boat) && NavMath.IsFinite(boat))
                {
                    float range = NavMath.NMToMetres(prefs.RangeNM(in cfg));
                    double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
                    float water = GameServices.Environment != null ? GameServices.Environment.WaterLevelAt(now) : 0f;
                    float up = prefs.HeadUp ? headingDeg : 0f;
                    _scanned = GameServices.TidalTerrain;
                    _land.Begin(boat, range, water, _scanned, in cfg);
                    for (int i = 0; i < _land.Echoes.Count; i++) Add(boat, _land.Echoes[i], range, up, true);
                    GameServices.RadarContacts.ContactsAt(boat, range, now, _contacts);
                    for (int i = 0; i < _contacts.Count; i++) Add(boat, _contacts[i], range, up, false);
                }
            }
            if (Transmitting || was || step != RadarRangeStep) RadarStamp++;
        }

        private void Add(Vector2 boat, in RadarContact c, float range, float up, bool land)
        {
            float r = NavMath.DistanceMetres(boat, c.WorldPos) / range;
            if (r <= 1f) _echoes.Add(new HelmDashEcho(NavMath.Norm360(NavMath.BearingDegrees(boat, c.WorldPos) - up), r, land));
        }

        private void ReadChart(IHelmInstruments seat, float headingDeg, Vector2Int glass, bool step, int samples)
        {
            ITidalTerrain terrain = GameServices.TidalTerrain;
            if (step && _row < 0)
            {
                ChartplotterSettings cfg = GameServices.Chartplotter;
                ChartplotterPrefs prefs = InstrumentLocker.ChartplotterPrefsFor(GameServices.Save?.Current, seat.HullId,
                                                                               ChartplotterPrefs.FromDefaults(in cfg));
                float range = prefs.RangeNM(in cfg);
                if (terrain == null || !seat.TryReadPosition(out Vector2 boat) || !NavMath.IsFinite(boat))
                {
                    if (HasChart) { HasChart = false; ChartStamp++; }
                    return;
                }
                // Drawn up again when she has moved a pixel, or turned with the chart turning under her.
                float px = NavMath.NMToMetres(range) / glass.x;
                bool same = HasChart && ReferenceEquals(terrain, _drawnTerrain) && range == _drawnRange && prefs.HeadUp == _drawnUp
                            && (boat - _drawnAt).sqrMagnitude < px * px
                            && Mathf.Abs(Mathf.DeltaAngle(headingDeg, _drawnHeading)) < HeadingSlackDeg;
                if (same) { ReadMarks(); return; }
                if (_w != glass.x || _h != glass.y)
                {
                    _w = glass.x; _h = glass.y;
                    _bands = new int[_w * _h];
                    _chart = new byte[_w * _h];
                    HasChart = false;
                }
                _view = NavRigGeometry.MakeView(new RectInt(0, 0, _w, _h), boat, range,
                    prefs.HeadUp ? NavRigGeometry.Orient.Head : NavRigGeometry.Orient.North, headingDeg);
                _drawnAt = boat; _drawnHeading = headingDeg; _drawnRange = range; _drawnUp = prefs.HeadUp; _drawnTerrain = terrain;
                ChartRangeStep = prefs.RangeStep;
                _row = 0;
            }
            if (_row < 0) return;
            if (!ReferenceEquals(terrain, _drawnTerrain)) { _row = -1; return; }      // she crossed into other waters
            Rect survey = ChartplotterOverlayHost.Instance != null ? ChartplotterOverlayHost.Instance.Survey : default;
            for (int budget = Mathf.Max(samples, _w); budget >= _w && _row < _h; budget -= _w, _row++)
                for (int x = 0; x < _w; x++)
                {
                    Vector2 at = NavRigGeometry.ScreenToWorld(in _view, new Vector2(x + 0.5f, _row + 0.5f));
                    int band = NoHeight;
                    if (survey.width <= 0f || survey.Contains(at))
                    {
                        float depth = -terrain.ElevationAt(at);
                        band = depth <= 0f ? 0 : 1 + NavChartSource.BandOf(depth);
                    }
                    _bands[_row * _w + x] = band;
                }
            if (_row < _h) return;
            _row = -1;
            DrawChart();
            BoatDeg = _drawnUp ? 0f : _drawnHeading;
            HasChart = true;
            ChartsDrawn++;
            ChartStamp++;
            ReadMarks();
        }

        // Band 0 is ground. The coast is ground that touches water; a contour is broken, two on, two off.
        private void DrawChart()
        {
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    int here = _bands[y * _w + x], right = Band(x + 1, y, here), below = Band(x, y + 1, here);
                    int tone = Water;
                    if (here == 0)
                        tone = right > 0 || below > 0 || Band(x - 1, y, here) > 0 || Band(x, y - 1, here) > 0 ? Line : Land;
                    else if (here > 0 && ((right > 0 && right != here) || (below > 0 && below != here)) && ((x + y) & 3) < 2)
                        tone = Contour;
                    _chart[y * _w + x] = (byte)tone;
                }
        }

        private int Band(int x, int y, int outside) => x < 0 || y < 0 || x >= _w || y >= _h ? outside : _bands[y * _w + x];

        private void ReadMarks()
        {
            int hash = Hash();
            string region = ChartplotterOverlayHost.Instance != null ? ChartplotterOverlayHost.Instance.RegionId : null;
            NavLocker.WaypointsIn(GameServices.Save?.Current, region, _waypoints);
            _marks.Clear();
            for (int i = 0; i < _waypoints.Count; i++)
            {
                Vector2 p = NavRigGeometry.WorldToScreen(in _view, _waypoints[i].Pos);
                if (p.x >= 0f && p.y >= 0f && p.x < _w && p.y < _h) _marks.Add(new Vector2Int((int)p.x, (int)p.y));
            }
            if (Hash() != hash) ChartStamp++;
        }

        private int Hash()
        {
            int hash = _marks.Count;
            for (int i = 0; i < _marks.Count; i++) hash = (hash * 31 + _marks[i].x) * 31 + _marks[i].y;
            return hash;
        }
    }
}
