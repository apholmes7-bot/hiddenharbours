using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Both facades share one footprint. The closed one has no lamps or night glass.</summary>
    public sealed class SeasonalCanteen : MonoBehaviour
    {
        [SerializeField] GameObject _summer;
        [SerializeField] GameObject _closed;

        public void Configure(GameObject summer, GameObject closed)
        {
            _summer = summer;
            _closed = closed;
        }

        void LateUpdate()
        {
            if (GameServices.Clock == null) return;
            bool open = GameServices.Clock.Season == Season.HighSummer;
            if (_summer.activeSelf != open) _summer.SetActive(open);
            if (_closed.activeSelf == open) _closed.SetActive(!open);
        }
    }
}
