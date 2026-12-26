using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// A lamp somebody puts out on the way to bed. It comes on at dusk with every other lamp and burns until
    /// its hour; lamps without this burn until morning. Read off the game clock only, so the same night is
    /// always the same, in fog and in a gale too. Drives nothing and saves nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LampLateHours : MonoBehaviour
    {
        /// <summary>Lamps come back on their own at dusk; from noon on the hour no longer holds them out.</summary>
        const float NoonHour = 12f;

        [Tooltip("The hour it is put out, 0..24. Half past midnight is 0.5.")]
        [Range(0f, 24f)] [SerializeField] float _outAtHour = 23.5f;
        SceneLight _light;

        public float OutAtHour { get => _outAtHour; set => _outAtHour = value; }

        /// <summary>Has a lamp put out at <paramref name="outAt"/> gone out by <paramref name="hour"/> of the night?</summary>
        public static bool IsOut(float hour, float outAt)
        {
            float sinceNoon = Mathf.Repeat(hour - NoonHour, 24f), out01 = Mathf.Repeat(outAt - NoonHour, 24f);
            return sinceNoon >= out01;
        }

        void OnEnable() { _light = GetComponent<SceneLight>(); Refresh(); }
        void LateUpdate() => Refresh();

        void Refresh()
        {
            var clock = GameServices.Clock;
            if (!_light || clock == null) return;
            bool lit = !IsOut(clock.HourOfDay, _outAtHour);
            if (_light.enabled != lit) _light.enabled = lit;
        }
    }
}