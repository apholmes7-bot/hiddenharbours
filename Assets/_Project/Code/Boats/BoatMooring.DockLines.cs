using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>More than one line.</b> The first line made fast is the one <see cref="BoatMooring"/> always held; the
    /// others are kept here under the same law of tide, reach and load. On one she swings; on two or more she lies
    /// still, hauled in to her place (<see cref="LieAt"/>) and held within a hand's breadth of it, while she goes on
    /// floating up and down. When a line goes, the rest hold; when the first goes, the next takes its place.
    /// </summary>
    public partial class BoatMooring
    {
        private sealed class ExtraLine
        {
            public IMooringCleat Boat, Shore;
            public float Scope, Load01, Overload;
            public LineRenderer Rope;
            public Vector2[] Curve;
        }

        private readonly List<ExtraLine> _extras = new List<ExtraLine>(2);
        private readonly Stack<LineRenderer> _spareRopes = new Stack<LineRenderer>(2);
        private bool _hasLie;
        private Vector2 _lieAt;
        private float _lieWithin;
        private float? _lieHeading;
        private float _easedFor = float.NaN;    // the lowest water her lines are to reach; paid out again when she lies

        /// <summary>How many lines are made fast between cleats.</summary>
        public int LineCount => IsMadeFast ? 1 + _extras.Count : 0;

        /// <summary>Held at both ends of her, so she does not swing.</summary>
        public bool LiesStill => _hasLie && LineCount > 1;

        public IMooringCleat LineBoatCleat(int line) => line == 0 ? _boatCleat : _extras[line - 1].Boat;
        public IMooringCleat LineShoreCleat(int line) => line == 0 ? _shoreCleat : _extras[line - 1].Shore;
        public float LineScope(int line) => line == 0 ? _scopeMetres : _extras[line - 1].Scope;
        public float LineLoad01(int line) => line == 0 ? _load01 : _extras[line - 1].Load01;

        /// <summary>Put on one more line. The first is <see cref="MakeFast"/> itself. False, and nothing changed,
        /// when either end is missing or that fitting of hers already goes to that cleat.</summary>
        public bool AddLine(IMooringCleat boatCleat, IMooringCleat shoreCleat, float scopeMetres)
        {
            if (!IsMadeFast) return MakeFast(boatCleat, shoreCleat, scopeMetres);
            if (boatCleat == null || shoreCleat == null) return false;
            if (boatCleat.Side != CleatSide.Boat || shoreCleat.Side != CleatSide.Shore) return false;
            for (int i = 0; i < LineCount; i++)
                if (ReferenceEquals(LineBoatCleat(i), boatCleat) && ReferenceEquals(LineShoreCleat(i), shoreCleat))
                    return false;

            var line = new ExtraLine { Boat = boatCleat, Shore = shoreCleat, Scope = ClampScope(scopeMetres) };
            line.Load01 = LoadOf(line);
            _extras.Add(line);
            if (!_hasLie) LieAt(transform.position);
            Publish(MooringLineEvent.MadeFast, line);
            UpdateRopeVisual();
            return true;
        }

        /// <summary>Let go the line on this fitting of hers, and no other. False when there is none.</summary>
        public bool LetGo(IMooringCleat boatCleat)
        {
            if (!IsMadeFast || boatCleat == null) return false;
            if (ReferenceEquals(boatCleat, _boatCleat))
            {
                if (_extras.Count == 0) return CastOff();
                Publish(MooringLineEvent.CastOff);
                NextLineTakesOver();
                UpdateRopeVisual();
                return true;
            }
            for (int i = 0; i < _extras.Count; i++)
            {
                if (!ReferenceEquals(_extras[i].Boat, boatCleat)) continue;
                Publish(MooringLineEvent.CastOff, _extras[i]);
                DropExtra(i);
                UpdateRopeVisual();
                return true;
            }
            return false;
        }

        /// <summary>Where two lines or more hold her. She is hauled there from where she is, never put there.</summary>
        public void LieAt(Vector2 place, float? headingDegrees = null)
        {
            _hasLie = true;
            _lieHeading = headingDegrees;
            _lieAt = place;
            _lieWithin = Mathf.Max(GameServices.DockLines.PlayMetres, Vector2.Distance(transform.position, place));
        }

        /// <summary>She lies where she is, turned along the dock when she is near enough along it already.</summary>
        public void LieAlongTheDock()
        {
            float heading = -transform.eulerAngles.z;
            Vector2 along = Vector2.zero;
            for (int i = 1; i < LineCount; i++)
            {
                Vector2 to = LineShoreCleat(i).WorldPosition - LineShoreCleat(0).WorldPosition;
                if (to.sqrMagnitude > along.sqrMagnitude) along = to;
            }
            if (along.sqrMagnitude > 1f)
            {
                float dock = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg;
                float off = Mathf.DeltaAngle(heading, dock);
                if (Mathf.Abs(off) > 90f) off = Mathf.DeltaAngle(heading, dock + 180f);
                if (Mathf.Abs(off) <= 20f) heading += off;
            }
            LieAt(transform.position, heading);
        }

        /// <summary>Pay out every line until it still reaches at <paramref name="lowestWater"/>, from where she is
        /// to lie, with the config's least and most scope. What keeps an ebb from hanging her.</summary>
        public void EaseForTheTide(float lowestWater)
        {
            if (!IsMadeFast) return;
            _easedFor = lowestWater;
            SetScope(ScopeFor(_boatCleat, _shoreCleat, FallTo(lowestWater), ToHerPlace));
            EaseExtraLines(lowestWater);
            UpdateRopeVisual();
        }

        private Vector2 ToHerPlace => _hasLie ? _lieAt - (Vector2)transform.position : Vector2.zero;

        private static float FallTo(float lowestWater)
            => Mathf.Max(0f, (GameServices.Environment != null
                ? GameServices.Environment.WaterLevelAt(GameServices.Clock?.TotalSeconds ?? 0.0) : 0f) - lowestWater);

        private void EaseExtraLines(float lowestWater)
        {
            float fall = FallTo(lowestWater);
            Vector2 toPlace = ToHerPlace;
            for (int i = 0; i < _extras.Count; i++)
            {
                ExtraLine e = _extras[i];
                e.Scope = ClampScope(ScopeFor(e.Boat, e.Shore, fall, toPlace));
                e.Overload = 0f;
                e.Load01 = LoadOf(e);
            }
        }

        private float ScopeFor(IMooringCleat boat, IMooringCleat shore, float fall, Vector2 toPlace)
            => MooringLineMath.ScopeForFall(
                // Her end goes down with the water, so the drop at the bottom of the tide is signed.
                shore.ElevationMeters - (boat.ElevationMeters - fall), 0f,
                // Long enough where she is and where she is being hauled to.
                Mathf.Max(Vector2.Distance(boat.WorldPosition + PlanSide, shore.WorldPosition),
                          Vector2.Distance(boat.WorldPosition + PlanSide + toPlace, shore.WorldPosition))
                + GameServices.DockLines.PlayMetres);

        private float LoadOf(ExtraLine e)
            => MooringLineMath.Load01(MooringLineMath.Span(e.Boat.WorldPosition + PlanSide, e.Boat.ElevationMeters,
                                                           e.Shore.WorldPosition, e.Shore.ElevationMeters), e.Scope);

        // ---- the physics step: after the first line has had its say --------------------------------------

        private void TickExtraLines(float dt)
        {
            for (int i = _extras.Count - 1; i >= 0; i--)
            {
                ExtraLine e = _extras[i];
                if (!Stands(e.Boat) || !Stands(e.Shore)) { DropExtra(i); continue; }
                e.Load01 = LoadOf(e);
                e.Overload = e.Load01 > Mathf.Max(1f, Settings.WorkingLoadFactor) ? e.Overload + Mathf.Max(0f, dt) : 0f;
                if (e.Overload >= Mathf.Max(0f, Settings.SlipGraceSeconds) && e.Overload > 0f)
                {
                    Publish(MooringLineEvent.Slipped, e);
                    DropExtra(i);
                }
            }
            if (_extras.Count == 0) return;

            if (_hasLie)
            {
                DockLineSettings s = GameServices.DockLines;
                _lieWithin = Mathf.Max(s.PlayMetres, _lieWithin - s.HaulMetresPerSecond * Mathf.Max(0f, dt));
                Restrain(_lieAt, _lieWithin, 0f);
                bool straight = Straighten(s.StraightenDegreesPerSecond * Mathf.Max(0f, dt));
                if (straight && _lieWithin <= s.PlayMetres && !float.IsNaN(_easedFor))
                {
                    EaseForTheTide(_easedFor);      // her fittings have come to where they will lie
                    _easedFor = float.NaN;
                }
            }
            for (int i = 0; i < _extras.Count; i++)
            {
                ExtraLine e = _extras[i];
                float reach = MooringLineMath.HorizontalReach(e.Scope,
                    MooringLineMath.VerticalDrop(e.Boat.ElevationMeters, e.Shore.ElevationMeters));
                if (reach <= 0f) continue;      // hanging: the first line's rule, no clamp to a point
                Restrain(e.Shore.WorldPosition - PlanSide - (e.Boat.WorldPosition - _rb.position), reach, _ropeGive);
            }
        }

        /// <summary>Turns her along the dock on her two lines. True when she lies straight.</summary>
        private bool Straighten(float degrees)
        {
            if (!_lieHeading.HasValue) return true;
            float left = Mathf.DeltaAngle(_rb.rotation, -_lieHeading.Value);
            _rb.angularVelocity = 0f;
            _rb.rotation += Mathf.Clamp(left, -degrees, degrees);
            return Mathf.Abs(left) <= degrees;
        }

        private void Restrain(Vector2 tie, float reach, float give)
        {
            Vector2 force = TetherForce(_rb.position, tie, reach, _limitStiffness, _rb.linearVelocity, _limitDamping, give);
            if (force != Vector2.zero) _rb.AddForce(force * _driftFeelScale, ForceMode2D.Force);
            Vector2 held = ConstrainToRope(_rb.position, tie, reach, give);
            if (held == _rb.position) return;
            _rb.position = held;
            RemoveOutwardVelocity(_rb, tie);
        }

        // ---- lines going ----------------------------------------------------------------------------------

        /// <summary>The first line is gone: the next one is the first now. False when there was none.</summary>
        private bool NextLineTakesOver()
        {
            if (_extras.Count == 0) return false;
            ExtraLine e = _extras[0];
            DropExtra(0);
            _boatCleat = e.Boat;
            _shoreCleat = e.Shore;
            _scopeMetres = e.Scope;
            _load01 = e.Load01;
            _overloadSeconds = e.Overload;
            _anchor = new CleatAnchor(e.Shore);
            return true;
        }

        private void DropExtra(int i)
        {
            LineRenderer rope = _extras[i].Rope;
            _extras.RemoveAt(i);
            if (rope != null)
            {
                rope.enabled = false;
                _spareRopes.Push(rope);
            }
            if (_extras.Count == 0) _hasLie = false;
        }

        private void ClearExtraLines()
        {
            for (int i = _extras.Count - 1; i >= 0; i--) DropExtra(i);
            _hasLie = false;
        }

        private void Publish(MooringLineEvent evt, ExtraLine e)
            => EventBus.Publish(new MooringLineChanged(evt, e.Boat.Id, e.Shore.Id, e.Scope, e.Load01));

        // ---- the picture ----------------------------------------------------------------------------------

        private static Vector2 DrawnAt(IMooringCleat cleat)
            => cleat is IDrawnCleat drawn ? drawn.DrawnPosition : cleat.WorldPosition;

        private Vector2 DrawnBoatEnd(IMooringCleat cleat)
        {
            if (cleat is PrivateHullCleat hers && hers.TryPosed(out Vector2 posed)) return posed;
            if (_cleats == null) TryGetComponent(out _cleats);
            if (_cleats == null || !_cleats.TryPicturedAt(cleat, out Vector2 at)) at = DrawnAt(cleat);
            if (_madeFastVisual != null) at.y += _madeFastVisual.position.y - DrawnHull.RootOf(transform).y;
            return at;
        }

        /// <summary>Where the picture of this fitting of hers is now: the end of a line still in somebody's hands.</summary>
        public Vector2 PicturedFitting(IMooringCleat cleat)
        {
            if (_madeFastVisual == null) _madeFastVisual = transform.Find(BoatHullSkinner.VisualChildName);
            return DrawnBoatEnd(cleat);
        }

        private void UpdateExtraRopes()
        {
            for (int i = 0; i < _extras.Count; i++)
            {
                ExtraLine e = _extras[i];
                if (e.Rope == null && !TryTakeRope(out e.Rope)) return;
                bool show = Stands(e.Boat) && Stands(e.Shore);
                if (e.Rope.enabled != show) e.Rope.enabled = show;
                if (!show) continue;
                int n = Mathf.Max(2, _ropeSegments);
                if (e.Curve == null || e.Curve.Length != n) e.Curve = new Vector2[n];
                SampleRopeCurveBySlack(e.Shore.WorldPosition, DrawnBoatEnd(e.Boat), Mathf.Clamp01(1f - e.Load01),
                                       _slackSagAmount, e.Curve);
                DrawRope(e.Rope, e.Curve);
            }
        }

        private static void DrawRope(LineRenderer rope, Vector2[] curve)
        {
            if (rope.positionCount != curve.Length) rope.positionCount = curve.Length;
            for (int i = 0; i < curve.Length; i++) rope.SetPosition(i, curve[i]);
        }

        /// <summary>One more rope, drawn as the first is and with its material, so they go in one batch.</summary>
        private bool TryTakeRope(out LineRenderer rope)
        {
            rope = null;
            if (_rope == null) return false;
            if (_spareRopes.Count > 0) { rope = _spareRopes.Pop(); return true; }
            var go = new GameObject("MooringRope+");
            go.transform.SetParent(transform, false);
            rope = go.AddComponent<LineRenderer>();
            rope.useWorldSpace = true;
            rope.numCapVertices = _rope.numCapVertices;
            rope.startWidth = rope.endWidth = _ropeWidth;
            rope.sharedMaterial = _rope.sharedMaterial;
            rope.startColor = rope.endColor = _ropeColor;
            rope.sortingOrder = _rope.sortingOrder;
            HullSorting.EscapeTheBoat(go, SortingBands.AboveDecor);
            return true;
        }

        // ---- a line being thrown --------------------------------------------------------------------------

        private LineRenderer _thrown;
        private Vector2[] _thrownCurve;

        /// <summary>Draw a line that is not fast yet, from a fitting of hers, or from the cleat ashore, to <paramref name="tip"/> (a hand, or
        /// the loop in the air).</summary>
        public void ShowLooseLine(IMooringCleat boatCleat, Vector2 tip, float sag01, bool coilInHand = false)
        {
            if (coilInHand) ShowHeldCoil(tip); else HideHeldCoil();
            if (boatCleat == null || (_thrown == null && !TryTakeRope(out _thrown))) return;
            Vector2 standing = boatCleat.Side == CleatSide.Shore ? boatCleat.WorldPosition : PicturedFitting(boatCleat);
            int n = Mathf.Max(2, _ropeSegments);
            if (_thrownCurve == null || _thrownCurve.Length != n) _thrownCurve = new Vector2[n];
            SampleRopeCurveBySlack(tip, standing, sag01, _slackSagAmount, _thrownCurve);
            DrawRope(_thrown, _thrownCurve);
            if (!_thrown.enabled) _thrown.enabled = true;
        }

        public void HideLooseLine()
        {
            HideHeldCoil();
            if (_thrown == null) return;
            _thrown.enabled = false;
            _spareRopes.Push(_thrown);
            _thrown = null;
        }

        /// <summary>The way of a thrown line's end: straight across, and up and over by <paramref name="rise"/>.</summary>
        public static Vector2 FlightAt(Vector2 from, Vector2 to, float rise, float t01)
        {
            float t = Mathf.Clamp01(t01);
            return Vector2.Lerp(from, to, t) + Vector2.up * (4f * Mathf.Max(0f, rise) * t * (1f - t));
        }
    }
}
