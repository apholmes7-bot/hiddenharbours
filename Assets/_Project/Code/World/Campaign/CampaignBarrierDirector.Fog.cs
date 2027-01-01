using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    // The fog in place of the storm (FogBankDef). It pushes nothing. As he goes out the view closes; when he can see
    // nothing she comes about by herself, and he has her back, heading for land, as the view opens. Only her way and
    // her rate of turn are written, never where she is or how she lies: so there is no jump, and whatever she tows or
    // carries comes with her.
    public sealed partial class CampaignBarrierDirector
    {
        private FogBankDef[] _fogs = System.Array.Empty<FogBankDef>();
        private bool _fogDrawn, _fogLineSpent;
        private double _fogNextLineAt = double.NegativeInfinity;
        private float _turnRate, _homeSpeed, _outward, _outwardRoom;
        private IHullTurnedHome _turned;
        private Component _rideOf;
        private IHullTideRide _ride;

        /// <summary>The bank standing round him, or null (the storm stands, or nothing does).</summary>
        public FogBankDef StandingFog { get; private set; }

        /// <summary>How far it has closed on him (0 clear .. 1 blind).</summary>
        public float Close01 { get; private set; }

        /// <summary>True while she is coming about by herself: the helm is not his.</summary>
        public bool TurningHome { get; private set; }

        /// <summary>How long she has been turning herself this time, seconds.</summary>
        public float TurningHomeSeconds { get; private set; }

        /// <summary>Replace the banks (fixtures). The committed set comes from Resources.</summary>
        public void LoadFog(params FogBankDef[] fogs)
        {
            _fogs = fogs ?? System.Array.Empty<FogBankDef>();
            Release();
        }

        private FogBankDef FogHere(string region)
        {
            for (int i = 0; i < _fogs.Length; i++)
                if (_fogs[i] != null && _fogs[i].StandsInsteadOfStorm && _fogs[i].RegionId == region) return _fogs[i];
            return null;
        }

        private void StepFog(FogBankDef fog, Transform at, Component hull, Rigidbody2D body, float dt)
        {
            StandingFog = fog;
            Vector2 position = body != null ? body.position : (Vector2)at.position;
            Vector3 e0 = default, e1 = default, e2 = default, e3 = default;
            int edges = 0;
            string region = GameServices.CurrentRegionId;
            for (int i = 0; i < _walls.Length && edges < LocalFog.MaxEdges; i++)
            {
                var w = _walls[i];
                if (w == null || w.RegionId != region || !Stands(w)) continue;
                Vector2 n = w.PushDirection;
                var e = new Vector3(n.x, n.y, Vector2.Dot(w.EdgePoint, n));
                if (edges == 0) e0 = e; else if (edges == 1) e1 = e; else if (edges == 2) e2 = e; else e3 = e;
                edges++;
            }

            var shape = new LocalFog(e0, e1, e2, e3, edges, 0f, 1f, 1f, position, 0f, 0f, 0f, fog.Tint);
            float inside = shape.Inside(position);
            // It closes on a boat only: ashore, on foot or on wheels, the day is whatever the day is.
            float close = hull != null ? fog.Close01At(inside) : 0f;
            float outward = body != null ? -Vector2.Dot(body.linearVelocity, shape.Inshore(position)) : 0f;
            // The view closes over a moment. Found already in it (a load), it is closed.
            Close01 = _fogDrawn && hull != null ? Mathf.MoveTowards(Close01, close, dt / fog.CloseSeconds(outward)) : close;
            _fogDrawn = true;

            bool held = GameServices.Clock != null && (GameServices.Clock.IsPaused || GameServices.Clock.IsHeld);
            var home = hull as IHullTurnedHome;
            bool herOwn = body != null && home != null && !home.LyingToAnchor;
            if (TurningHome && (!herOwn || !ReferenceEquals(home, _turned) || inside >= fog.GivenBackMetres)) GiveBack();
            if (!TurningHome && herOwn && !held && Close01 >= 1f && inside <= fog.BlindMetres)
            {
                TurningHome = true;
                TurningHomeSeconds = 0f;
                _turned = home;
                _turnRate = body.angularVelocity;
                _outward = Mathf.Max(0f, outward);
                _outwardRoom = inside - fog.NeverPastMetres;
                // From far in (a load) she goes faster, so the helm is never long out of his hands.
                _homeSpeed = Mathf.Max(fog.SpeedMetresPerSecond, (fog.GivenBackMetres - inside) / fog.MostSecondsOut);
                home.TakenInHand();
            }
            if (TurningHome && !held) TurnHome(fog, inside, shape.Inshore(position), home.OffWindDegrees, body, dt);

            // At anchor nobody is turned, so nobody is ever blind either.
            float blind = herOwn ? FogBankDef.Blind01At(Close01) : 0f;
            float see = herOwn || hull == null ? fog.SeeMetresAt(Close01) : Mathf.Max(fog.LeastSeenMetres, fog.SeeMetresAt(Close01));
            LocalWeather.SetFog(new LocalFog(e0, e1, e2, e3, edges, fog.BankMetres, fog.FeatherMetres, 1f, Drawn(hull, position), see,
                                             blind, Close01, fog.Tint, fog.KeptClear));

            if (Close01 <= 0f) _fogLineSpent = false;
            else if (hull != null && Close01 >= fog.LineAtClose01 && !_fogLineSpent)
            {
                _fogLineSpent = true;
                double now = Flow();   // the game's own running seconds: a pause holds them, a load may set them back
                if (!string.IsNullOrEmpty(fog.Line) && (now >= _fogNextLineAt || now <= _fogNextLineAt - fog.LineCooldownSeconds))
                {
                    _fogNextLineAt = now + fog.LineCooldownSeconds;
                    Think(at, fog.Line);
                }
            }
        }

        /// <summary>Where he is drawn: the tide lifts a hull's picture up the screen, and the clear lies round the picture.</summary>
        private Vector2 Drawn(Component hull, Vector2 position)
        {
            if (!ReferenceEquals(hull, _rideOf))
            {
                _rideOf = hull;
                _ride = hull != null ? hull.GetComponent<IHullTideRide>() : null;
            }
            return _ride as Object != null ? position + Vector2.up * _ride.ScreenRiseNow() : position;
        }

        private void TurnHome(FogBankDef fog, float inside, Vector2 inshore, float offWind, Rigidbody2D body, float dt)
        {
            TurningHomeSeconds += dt;
            Vector2 wind = GameServices.Environment != null ? GameServices.Environment.Sample().WindVector : Vector2.zero;
            Vector2 way = FogBankDef.WayOut(inshore, -wind, offWind > 0f ? offWind + fog.SailClearDegrees : 0f);

            Vector2 bow = body.transform.up;
            float left = Vector2.SignedAngle(bow, way);
            // Ease off as she comes on to it: the most rate she can still stop from.
            float most = Mathf.Min(fog.TurnDegreesPerSecond, Mathf.Sqrt(fog.TurnChange * Mathf.Abs(left)));
            _turnRate = Mathf.MoveTowards(_turnRate, left >= 0f ? most : -most, fog.TurnChange * dt);
            body.angularVelocity = _turnRate;

            // Laid off the straight way in (under sail) she has further to go in the same time.
            float speed = _homeSpeed / Mathf.Max(0.6f, Vector2.Dot(way, inshore));
            float a = body.rotation * Mathf.Deg2Rad;
            var ahead = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
            // One that came in far faster than that is slowed the harder for it, so his wait is no longer.
            float change = fog.SpeedChange * Mathf.Max(speed / fog.SpeedMetresPerSecond, 0.75f * _outward / fog.SpeedMetresPerSecond);
            Vector2 way1 = Vector2.MoveTowards(body.linearVelocity, ahead * speed, change * dt);
            // What she still carries outward is spent evenly over the room there is, so no speed takes her past it.
            float most1 = _outwardRoom > 0f ? Mathf.Max(_outward, fog.SpeedMetresPerSecond) * Mathf.Sqrt(Mathf.Clamp01((inside - fog.NeverPastMetres) / _outwardRoom)) : 0f;
            float over = -Vector2.Dot(way1, inshore) - most1;
            if (over > 0f) way1 += inshore * over;
            body.linearVelocity = way1;
        }

        private void GiveBack()
        {
            TurningHome = false;
            _turnRate = 0f;
            if (_turned as Component != null) _turned.HandedBack();
            _turned = null;
        }

        private void ReleaseFog()
        {
            if (TurningHome) GiveBack();
            StandingFog = null;
            Close01 = 0f;
            _fogDrawn = false;
            _fogLineSpent = false;
        }
    }
}
