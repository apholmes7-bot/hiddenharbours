using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>All her lines at once</b>: a boat put back at a berth after a load has the set a skipper would have put on
    /// her. Worked out from where she lies and the cleats there; the save goes on holding one line at most. And the
    /// other end of it: nobody is kept at a berth by lines he forgot (<see cref="PulledFree"/>).
    /// </summary>
    public partial class BoatMooring
    {
        // Physics steps a boat put back goes on looking for cleats: her region's may wake after she does.
        private const int StepsToLook = 25;

        private static readonly List<DockLine> Plan = new List<DockLine>(3), OtherSide = new List<DockLine>(3);
        private int _linesOwed;
        private Vector2 _owedAt;
        private float _pulling;

        /// <summary>A line between two cleats without a sound or a word.</summary>
        private void HoldQuietly(IMooringCleat hers, IMooringCleat ashore, float scopeMetres)
        {
            _boatCleat = hers;
            _shoreCleat = ashore;
            _madeFastVisual = transform.Find(BoatHullSkinner.VisualChildName);
            _scopeMetres = ClampScope(scopeMetres);
            _anchor = new CleatAnchor(ashore);
            State = MooringState.MadeFastToCleat;
            _overloadSeconds = 0f;
            _load01 = ComputeLoad01();
        }

        private void LayAllHerLines()
        {
            _linesOwed = 0;
            if (TryLayFullSet()) return;
            _linesOwed = StepsToLook;
            _owedAt = transform.position;
        }

        private void LayOwedLines()
        {
            bool stillThere = ((Vector2)transform.position - _owedAt).sqrMagnitude < 1f && State != MooringState.HeldByPlayer
                              && (_boat == null || !_boat.enabled);
            if (!stillThere) { _linesOwed = 0; return; }
            _linesOwed--;
            if (TryLayFullSet()) _linesOwed = 0;
        }

        /// <summary>The bow, stern and spring lines of a boat lying here, kept to the line she already has. False when
        /// she lies at no berth, or has no fittings.</summary>
        private bool TryLayFullSet()
        {
            BoatHullDef hull = _boat != null ? _boat.Hull : TryGetComponent(out LaidUpBoat laidUp) ? laidUp.Hull : null;
            PrivateHullCleat[] hers = hull != null
                ? PrivateHullCleat.Of(transform, hull, BoatDeckAreas.Resolve(gameObject)) : null;
            if (hers == null || hers.Length == 0) return false;
            var fittings = new Vector2[hers.Length];
            int first = -1;
            for (int i = 0; i < hers.Length; i++)
            {
                fittings[i] = hers[i].LocalMetres;
                if (IsMadeFast && hers[i].Id == _boatCleat.Id) first = i;
            }

            DockLineSettings s = GameServices.DockLines;
            Vector2 place = transform.position;
            float heading = -transform.eulerAngles.z;
            if (IsMadeFast)
            {
                float side = DockLinePlan.ToLocal(_shoreCleat.WorldPosition, place, heading).x;
                DockLinePlan.Choose(fittings, hull.LengthMeters, place, heading, side, MooringCleats.Active, s, Plan);
            }
            else
            {
                DockLinePlan.Choose(fittings, hull.LengthMeters, place, heading, 1f, MooringCleats.Active, s, Plan);
                DockLinePlan.Choose(fittings, hull.LengthMeters, place, heading, -1f, MooringCleats.Active, s, OtherSide);
                if (Shortest(OtherSide, fittings, place, heading) < Shortest(Plan, fittings, place, heading))
                {
                    Plan.Clear();
                    Plan.AddRange(OtherSide);
                }
                if (Shortest(Plan, fittings, place, heading) > s.BerthedWithinMetres) return false;
            }

            if (first >= 0) _boatCleat = hers[first];       // the same fitting, drawn where her picture has it
            for (int i = 0; i < Plan.Count; i++)
            {
                DockLine line = Plan[i];
                // The end he tied himself stays as he tied it.
                if (IsMadeFast && first >= 0 && line.Kind != DockLineKind.Spring
                    && line.Kind == DockLineHand.KindOf(first, fittings)) continue;
                if (line.Fitting == first) continue;
                PrivateHullCleat at = hers[line.Fitting];
                float scope = MooringLineMath.Span(at.WorldPosition, at.ElevationMeters, line.Ashore.WorldPosition,
                                                   line.Ashore.ElevationMeters) + s.FirstSlackMetres;
                if (!IsMadeFast)
                {
                    HoldQuietly(at, line.Ashore, scope);
                    _scopeMetres = ClampScope(ScopeFor(at, line.Ashore, FallTo(LowestWater()), Vector2.zero));
                    _load01 = ComputeLoad01();
                    continue;
                }
                var more = new ExtraLine { Boat = at, Shore = line.Ashore, Scope = ClampScope(scope) };
                more.Load01 = LoadOf(more);
                _extras.Add(more);
            }
            if (_extras.Count > 0)
            {
                LieAt(place, heading);
                EaseExtraLines(LowestWater());
            }
            return IsMadeFast;
        }

        private static float Shortest(List<DockLine> lines, Vector2[] fittings, Vector2 place, float heading)
        {
            float least = float.PositiveInfinity;
            for (int i = 0; i < lines.Count; i++)
                least = Mathf.Min(least, Vector2.Distance(fittings[lines[i].Fitting],
                    DockLinePlan.ToLocal(lines[i].Ashore.WorldPosition, place, heading)));
            return least;
        }

        /// <summary>The lowest the water goes here.</summary>
        public static float LowestWater()
        {
            IEnvironmentService env = GameServices.Environment;
            if (env == null) return 0f;
            TideProfile tide = env.ActiveTideProfile;
            return Mathf.Min(env.WaterLevelAt(GameServices.Clock?.TotalSeconds ?? 0.0),
                             tide.MeanLevel - Mathf.Abs(tide.Amplitude));
        }

        /// <summary>Under way with her lines on: after a while they slip off her, one and all. Nobody is trapped at a
        /// berth for not knowing of them. Only for the one at her helm; an idle hull's controller is off.</summary>
        private bool PulledFree(float dt)
        {
            float after = GameServices.DockLines.PullFreeSeconds;
            bool pulls = after > 0f && IsMadeFast && _boat != null && _boat.enabled
                         && (Mathf.Abs(_boat.Throttle) >= 0.5f || _boat.Hoist >= 0.5f);
            _pulling = pulls ? _pulling + Mathf.Max(0f, dt) : 0f;
            if (!pulls || _pulling < after) return false;
            _pulling = 0f;
            Publish(MooringLineEvent.Slipped);
            ClearExtraLines();
            State = MooringState.Stowed;
            _anchor = null;
            ClearLine();
            UpdateRopeVisual();
            return true;
        }
    }
}
