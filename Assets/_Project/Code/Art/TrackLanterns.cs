using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>Stands a race's lanterns out and takes them away with its bales. Each is a <see cref="LitSign"/>: its light is at
    /// its own glass, and lit only at night.</summary>
    public sealed class TrackLanterns : MonoBehaviour
    {
        public const string ResourcePath = "TrackLanterns/TrackLantern";
        private ILoopRunReadout _run;
        private GameObject _all;

        public bool Out => _all != null && _all.activeSelf;
        public IReadOnlyList<LitSign> Lanterns => _all != null ? _all.GetComponentsInChildren<LitSign>(true) : System.Array.Empty<LitSign>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            EventBus.Unsubscribe<LoopRunPutUp>(OnPutUp);
            EventBus.Subscribe<LoopRunPutUp>(OnPutUp);
        }

        private static void OnPutUp(LoopRunPutUp e)
        {
            if (!(e.Run is Component loop) || e.Run.LanternPlaces.Count == 0) return;
            loop.gameObject.AddComponent<TrackLanterns>()._run = e.Run;
        }

        private void LateUpdate()
        {
            bool want = _run != null && _run.LanternsOut;
            if (want && _all == null) Make();
            if (_all != null && _all.activeSelf != want) _all.SetActive(want);
        }

        private void Make()
        {
            _all = new GameObject("TrackLanterns");
            _all.transform.SetParent(transform, false);
            var lantern = Resources.Load<GameObject>(ResourcePath);
            if (lantern == null) return;
            foreach (Vector2 at in _run.LanternPlaces)
                Instantiate(lantern, at, Quaternion.identity, _all.transform).GetComponent<SpriteRenderer>().sortingOrder = Mathf.Clamp(
                    Mathf.RoundToInt(SortingBands.DecorBase - at.y * SortingBands.OrdersPerMetre), SortingBands.DecorFloor, SortingBands.DecorCeiling);
        }
    }
}
