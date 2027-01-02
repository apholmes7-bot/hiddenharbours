using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>Stands in a region's scene and puts its loop up while that region is there.</summary>
    public sealed class DirtLoopGround : MonoBehaviour
    {
        [SerializeField] private DirtLoopDef _loop;
        private DirtLoopTrial _trial;

        public DirtLoopDef Loop => _loop;
        public DirtLoopTrial Trial => _trial;
        public void Configure(DirtLoopDef loop) => _loop = loop;

        private void Start()
        {
            if (_loop == null) return;
            _trial = DirtLoopTrial.PutUp(_loop);
            _trial.transform.SetParent(transform, true);
        }

        private void OnEnable() { if (_trial != null) _trial.gameObject.SetActive(true); }
        private void OnDisable() { if (_trial != null) _trial.gameObject.SetActive(false); }
    }
}
