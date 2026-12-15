using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>An NPC pot boat's wake</b>: put on her hull root when <see cref="NpcPotBoats"/> binds her day, and told
    /// each frame how fast her day has her going (<see cref="HiddenHarbours.Fishing.NpcPotDay.VelocityAt"/>, a
    /// read of the plan, never a difference of frames). It registers with Core's <see cref="WakeSources"/>, which
    /// the wake emitter reads, so the presenter and the emitter never name each other (rule 4). Zero velocity
    /// while she lies still, so no wake then. Presentation only; nothing saved.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NpcPotWakeSource : MonoBehaviour, IWakeSource
    {
        private Vector2 _velocity;
        private float _length, _mass;

        public Transform WakeRoot => this != null ? transform : null;
        public Vector2 WakeVelocity => _velocity;
        public float WakeHullLengthMeters => _length;
        public float WakeHullMassKg => _mass;

        /// <summary>Her hull's size and weight, read once from her hull Def at binding.</summary>
        public void Configure(float lengthMeters, float massKg)
        {
            _length = lengthMeters;
            _mass = massKg;
        }

        /// <summary>This frame's velocity over the ground, world metres per real second.</summary>
        public void SetVelocity(Vector2 metersPerSecond) => _velocity = metersPerSecond;

        private void OnEnable() => WakeSources.Register(this);

        private void OnDisable()
        {
            _velocity = Vector2.zero;
            WakeSources.Unregister(this);
        }
    }
}
