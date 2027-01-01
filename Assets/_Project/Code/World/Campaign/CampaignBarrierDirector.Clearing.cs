using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    // The weather clearing (WeatherClearingDef): the last of the walls' life, played instead of cut. It starts when the
    // flag that lifts them is set, or when a scene asks (WeatherClearingRequested). The flag is what is saved, never
    // this: a game loaded after it is a clear day.
    public sealed partial class CampaignBarrierDirector
    {
        private WeatherClearingDef[] _clearings = System.Array.Empty<WeatherClearingDef>();
        private WeatherClearingDef _clearing;
        private CampaignBarrierDef _clearsWall;      // whose storm it is
        private FogBankDef _clearsFog;               // or whose fog
        private CampaignBarrierDef _stoodLast;
        private ISaveService _stoodIn, _clearsIn;
        private double _clearFrom = double.NaN;      // FlowSeconds it began; NaN = waiting for him to step out
        private float _fromBank, _fromSees, _fromBlind, _fromStorm, _fromFront;
        private Vector2 _fromToward;
        private LocalFog _clearShape;

        /// <summary>True from the moment it lies ready until the last of it has gone.</summary>
        public bool Clearing => _clearing != null;

        /// <summary>How far through it is, 0..1 (0 while it waits for him to step out).</summary>
        public float Clearing01 { get; private set; }

        /// <summary>Replace the clearings (fixtures). The committed set comes from Resources.</summary>
        public void LoadClearings(params WeatherClearingDef[] clearings)
        {
            _clearings = clearings ?? System.Array.Empty<WeatherClearingDef>();
            EndClearing(false);
        }

        private void OnClearingRequested(WeatherClearingRequested e)
        {
            if (e.RegionId == GameServices.CurrentRegionId) BeginClearing(e.FromFull, wait: false);
        }

        /// <summary>Start it over the live region. False when nothing is authored here to clear.</summary>
        public bool BeginClearing(bool fromFull, bool wait)
        {
            string region = GameServices.CurrentRegionId;
            WeatherClearingDef def = null;
            for (int i = 0; i < _clearings.Length; i++)
                if (_clearings[i] != null && _clearings[i].RegionId == region) def = _clearings[i];
            CampaignBarrierDef wall = _stoodLast;
            for (int i = 0; wall == null && i < _walls.Length; i++)
                if (_walls[i] != null && _walls[i].RegionId == region) wall = _walls[i];
            if (def == null || wall == null) return false;

            LocalFog fog = LocalWeather.Fog;
            LocalSquall squall = LocalWeather.Squall;
            _clearsFog = FogHere(region);
            _fromBank = fromFull ? def.FogFromMetres : fog.BankMetres;
            _fromSees = fromFull ? def.FogSees.x : Mathf.Max(fog.SeeMetres, 1f);
            _fromBlind = fromFull ? 0f : fog.Blind01;
            _fromStorm = fromFull ? def.StormFrom01 : LocalWeather.Current.Strength01;
            _fromFront = fromFull ? 1f : squall.Loom01;
            _fromToward = squall.Toward.sqrMagnitude > 0f ? squall.Toward : -wall.PushDirection;
            _clearShape = EdgesOf(region);
            if (TurningHome) GiveBack();
            _clearing = def;
            _clearsWall = wall;
            _clearsIn = GameServices.Save;
            _clearFrom = wait ? double.NaN : Flow();
            Clearing01 = 0f;
            return true;
        }

        private static double Flow() => GameServices.Clock != null ? GameServices.Clock.FlowSeconds : 0d;

        /// <summary>The edges of every wall authored here, standing or lifted.</summary>
        private LocalFog EdgesOf(string region)
        {
            Vector3 e0 = default, e1 = default, e2 = default, e3 = default;
            int edges = 0;
            for (int i = 0; i < _walls.Length && edges < LocalFog.MaxEdges; i++)
            {
                var w = _walls[i];
                if (w == null || w.RegionId != region) continue;
                Vector2 n = w.PushDirection;
                var e = new Vector3(n.x, n.y, Vector2.Dot(w.EdgePoint, n));
                if (edges == 0) e0 = e; else if (edges == 1) e1 = e; else if (edges == 2) e2 = e; else e3 = e;
                edges++;
            }
            return new LocalFog(e0, e1, e2, e3, edges, 0f, 1f, 1f, Vector2.zero, 0f, 0f, 0f, Color.white);
        }

        /// <summary>Has the flag that lifts the walls been set since the last step, in this same game?</summary>
        private void WatchTheGate(CampaignBarrierDef standing)
        {
            ISaveService save = GameServices.Save;
            bool sameGame = ReferenceEquals(save, _stoodIn) && save != null;
            if (_stoodLast != null && standing == null && sameGame && !DemoBuild.Enabled
                && _stoodLast.RegionId == GameServices.CurrentRegionId && !string.IsNullOrEmpty(_stoodLast.LiftedByFlag)
                && save.GetFlag(_stoodLast.LiftedByFlag) && !GameServices.OpeningCinematicRunning)
            {
                bool seen = LocalWeather.Fog.Showing && Close01 > 0f || LocalWeather.Active || LocalWeather.SquallActive;
                // Out by the bank he sees it go from where he is. Otherwise (it opens as he sleeps) it lies on the
                // island until he steps out, if the data says so.
                if (seen) BeginClearing(fromFull: false, wait: false);
                else if (MorningPlays()) BeginClearing(fromFull: true, wait: true);
            }
            _stoodLast = standing;
            _stoodIn = save;
        }

        private bool MorningPlays()
        {
            for (int i = 0; i < _clearings.Length; i++)
                if (_clearings[i] != null && _clearings[i].RegionId == GameServices.CurrentRegionId) return _clearings[i].PlayOnTheMorning;
            return false;
        }

        /// <summary>One step of it. False when it is over and the walls are to be walked as ever.</summary>
        private bool StepClearing()
        {
            if (_clearing == null) return false;
            if (GameServices.CurrentRegionId != _clearing.RegionId || GameServices.Save == null || !ReferenceEquals(GameServices.Save, _clearsIn)) { EndClearing(false); return false; }
            Component hull = (GameServices.Helm.PilotedHull ?? GameServices.Helm.PlayersBoat) as Component;
            Transform at = hull != null ? hull.transform : GameServices.PlayerTransform;
            Vector2 eyes = at != null ? (Vector2)at.position : Vector2.zero;

            if (double.IsNaN(_clearFrom) && !SleepFlow.InProgress && !PlayerStorey.Indoors) _clearFrom = Flow();
            double past = double.IsNaN(_clearFrom) ? 0d : Flow() - _clearFrom;
            float t = (float)(past / _clearing.Seconds);
            if (past < 0d || t >= 1f) { EndClearing(true); return false; }   // done, slept through, or another time altogether
            Clearing01 = t;

            if (_clearsFog != null)
            {
                float sees = _clearing.FogSeesAt(t, _fromSees), left = _clearing.FogLeftAt(t);
                LocalFog e = _clearShape;
                LocalWeather.SetFog(new LocalFog(e.E0, e.E1, e.E2, e.E3, e.Edges, _clearing.FogBankAt(t, _fromBank),
                    Mathf.Lerp(_clearsFog.FeatherMetres, _clearing.FogFeatherMetres, Mathf.Clamp01(t * 4f)), left, eyes, sees,
                    _fromBlind * (1f - Mathf.Clamp01(t * 6f)), left * Mathf.InverseLerp(_clearsFog.SeeFromMetres, 0f, sees),
                    _clearing.FogTintAt(t, _clearsFog.Tint), _clearsFog.KeptClear));
            }
            else
            {
                CampaignBarrierDef w = _clearsWall;
                float storm = _fromStorm * _clearing.StormLeftAt(t);
                LocalWeather.Set(new LocalWeatherShade(storm, w.StormWind, w.StormVisibility01, w.StormSeaState01), w.StormShadesWaterSurface);
                LocalWeather.SetSquall(new LocalSquall(_fromFront * _clearing.FrontLeftAt(t), _fromToward, w.SquallDarkness01,
                    w.SquallFeather01, w.SquallTint, w.StormRain01 * _fromStorm * _clearing.RainLeftAt(t), w.StormRainStreakScale));
            }
            _shading = true;
            return true;
        }

        private void EndClearing(bool cleared)
        {
            if (_clearing == null) return;
            string region = _clearing.RegionId;
            _clearing = null;
            _clearsWall = null;
            _clearsFog = null;
            _clearsIn = null;
            _clearFrom = double.NaN;
            Clearing01 = 0f;
            LocalWeather.Clear();
            _shading = false;
            if (cleared) EventBus.Publish(new WeatherCleared(region));
        }
    }
}
