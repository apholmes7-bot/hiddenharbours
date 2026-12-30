using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    public sealed class VillageHearthHours : MonoBehaviour
    {
        [SerializeField] float _supperHour;
        SceneLight _glow;

        void Awake() => _glow = GetComponent<SceneLight>();

        void LateUpdate()
        {
            var clock = GameServices.Clock;
            bool lit = clock != null && clock.HourOfDay >= _supperHour &&
                (GameServices.Festive || clock.Season == Season.HighSummer);
            if (_glow.enabled != lit) _glow.enabled = lit;
        }
    }
}

