using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>One person aboard putting her lines on</b>: walks to her bow fitting, throws, makes fast, walks aft and
    /// does the next. Only the plan and its clock: where he is on her deck, which way he looks, what he is doing and
    /// where the thrown end is. Whoever owns the boat draws him and puts the lines on the mooring. Pure from the
    /// seconds fed to it.
    /// </summary>
    public sealed class RopeWork
    {
        public enum Beat { Walking, Throwing, MakingFast, Done }

        /// <summary>One line to put on: where he stands for it is found from where he was before.</summary>
        public readonly struct Job
        {
            public readonly Vector2 Fitting;      // hull-local plan metres
            public readonly Vector2 Towards;      // the cleat ashore, hull-local plan metres
            public Job(Vector2 fitting, Vector2 towards) { Fitting = fitting; Towards = towards; }
        }

        private struct Leg { public Vector3 A, B; public float Seconds; public bool Climb; }

        private readonly BoatDeckDef _deck;
        private readonly IReadOnlyList<Job> _jobs;
        private readonly DockLineSettings _s;
        private readonly List<Vector3> _way = new List<Vector3>(16);
        private readonly List<Leg> _legs = new List<Leg>(16);
        private int _leg;
        private float _beatSeconds;

        public Beat Now { get; private set; }
        /// <summary>The line he is at.</summary>
        public int Line { get; private set; }
        /// <summary>Where he stands, hull-local metres.</summary>
        public Vector3 Stand { get; private set; }
        /// <summary>Which way he looks, degrees clockwise from her bow.</summary>
        public float Bearing { get; private set; }
        public float WalkSpeed { get; private set; }
        public bool Climbing { get; private set; }
        public bool ClimbingUp { get; private set; }
        /// <summary>How far through the climb, the throw or the making fast he is, 0 to 1.</summary>
        public float Beat01 { get; private set; }
        /// <summary>The line is out of his hand and in the air, or already lying on the cleat.</summary>
        public bool InTheAir { get; private set; }
        public float Flight01 { get; private set; }
        public float TotalSeconds { get; private set; }

        public RopeWork(BoatDeckDef deck, Vector3 from, IReadOnlyList<Job> jobs, in DockLineSettings settings)
        {
            _deck = deck;
            _jobs = jobs;
            _s = settings;
            Stand = from;
            Line = -1;
            NextLine();
        }

        /// <summary>One frame on. True on the frame the line at <see cref="Line"/> has caught its cleat.</summary>
        public bool Tick(float dt)
        {
            if (Now == Beat.Done) return false;
            dt = Mathf.Max(0f, dt);
            TotalSeconds += dt;
            _beatSeconds += dt;
            switch (Now)
            {
                case Beat.Walking:
                    Walk();
                    return false;
                case Beat.Throwing:
                {
                    float release = _s.ThrowSeconds * _s.ReleaseAt01;
                    Beat01 = Mathf.Clamp01(_beatSeconds / _s.ThrowSeconds);
                    InTheAir = _beatSeconds >= release;
                    Flight01 = Mathf.Clamp01((_beatSeconds - release) / _s.FlightSeconds);
                    if (_beatSeconds < Mathf.Max(_s.ThrowSeconds, release + _s.FlightSeconds)) return false;
                    Begin(Beat.MakingFast);
                    return true;
                }
                default:
                    Beat01 = _s.MakeFastSeconds > 0f ? Mathf.Clamp01(_beatSeconds / _s.MakeFastSeconds) : 1f;
                    if (_beatSeconds >= _s.MakeFastSeconds) NextLine();
                    return false;
            }
        }

        /// <summary>His lines are on: walk to somewhere else aboard, and no throw at the end of it.</summary>
        public void GoTo(Vector2 deckPoint)
        {
            if (Now != Beat.Done) return;
            LayTheWay(deckPoint, 0f);
            if (_legs.Count == 0) return;
            Begin(Beat.Walking);
            _leg = 0;
        }

        private void Begin(Beat beat)
        {
            Now = beat;
            _beatSeconds = 0f;
            Beat01 = 0f;
            WalkSpeed = 0f;
            Climbing = false;
            InTheAir = false;
            Flight01 = 0f;
        }

        private void NextLine()
        {
            Line++;
            if (Line >= _jobs.Count) { Begin(Beat.Done); return; }
            LayTheWay(_jobs[Line].Fitting, _s.StandOffMetres);
            Begin(Beat.Walking);
            _leg = 0;
            if (_legs.Count == 0) FaceTheCleat();
        }

        private void LayTheWay(Vector2 to, float standOff)
        {
            _legs.Clear();
            // No measured deck, or no way over it: he throws from where he stands.
            if (!DeckPath.TryFind(_deck, Stand, to, standOff, _way)) return;
            for (int i = 1; i < _way.Count; i++)
            {
                Vector3 a = _way[i - 1], b = _way[i];
                bool climb = DeckPath.IsClimb(a, b);
                float metres = Vector2.Distance(a, b);
                if (!climb && metres < 1e-3f) continue;
                _legs.Add(new Leg { A = a, B = b, Climb = climb,
                                    Seconds = climb ? _s.ClimbSeconds : metres / _s.WalkMetresPerSecond });
            }
        }

        private void Walk()
        {
            while (_leg < _legs.Count && _beatSeconds >= _legs[_leg].Seconds)
            {
                _beatSeconds -= _legs[_leg].Seconds;
                Stand = _legs[_leg].B;
                _leg++;
            }
            if (_leg >= _legs.Count)
            {
                if (Line >= _jobs.Count) { Begin(Beat.Done); return; }
                FaceTheCleat();
                Begin(Beat.Throwing);
                return;
            }

            Leg leg = _legs[_leg];
            float t = leg.Seconds > 0f ? _beatSeconds / leg.Seconds : 1f;
            Climbing = leg.Climb;
            ClimbingUp = leg.B.z > leg.A.z;
            Beat01 = t;
            WalkSpeed = leg.Climb ? 0f : _s.WalkMetresPerSecond;
            Bearing = BearingOf((Vector2)(leg.B - leg.A));
            if (!leg.Climb) { Stand = Vector3.Lerp(leg.A, leg.B, t); return; }
            // Up before over, and over before down: his feet never go through the coaming (the washboard crossing's way).
            float high = Mathf.Max(leg.A.z, leg.B.z);
            float over = Mathf.SmoothStep(0f, 1f, ClimbingUp ? t * 2f - 1f : t * 2f);
            float rise = Mathf.SmoothStep(0f, 1f, ClimbingUp ? t * 2f : t * 2f - 1f);
            Vector2 at = Vector2.Lerp(leg.A, leg.B, over);
            Stand = new Vector3(at.x, at.y, ClimbingUp ? Mathf.Lerp(leg.A.z, high, rise) : Mathf.Lerp(high, leg.B.z, rise));
        }

        private void FaceTheCleat() => Bearing = BearingOf(_jobs[Line].Towards - (Vector2)Stand);

        private static float BearingOf(Vector2 d)
            => d.sqrMagnitude > 1e-8f ? Mathf.Repeat(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 360f) : 0f;
    }
}
