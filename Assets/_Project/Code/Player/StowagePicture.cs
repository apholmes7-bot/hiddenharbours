using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// What a <see cref="StowageRack"/> with a door looks like: shut, and open for a moment when a hand puts something
    /// in or takes something out, with gear in it or without. A picture only; what is in it is the rack's.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class StowagePicture : MonoBehaviour
    {
        [SerializeField] private Sprite _shut;
        [SerializeField] private Sprite _open;
        [SerializeField] private Sprite _openWithGear;
        [Tooltip("How long the door stands open once the hand has been in (s).")]
        [SerializeField, Min(0f)] private float _openSeconds = 0.6f;

        private SpriteRenderer _renderer;
        private float _left;

        /// <summary>True while the door stands open.</summary>
        public bool IsOpen => _left > 0f;

        /// <summary>The door opens, on gear or on none, and shuts by itself.</summary>
        public void Open(bool withGear)
        {
            _left = _openSeconds;
            Show(withGear ? _openWithGear : _open);
            enabled = true;
        }

        /// <summary>The door is shut.</summary>
        public void Shut()
        {
            _left = 0f;
            Show(_shut);
            enabled = false;
        }

        private void OnDisable()
        {
            if (_left > 0f) Shut();
        }

        private void Update()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f) Shut();
        }

        private void Show(Sprite s)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (s != null) _renderer.sprite = s;
        }

        /// <summary>Wire it (the prefab builder, tests).</summary>
        public void Configure(Sprite shut, Sprite open, Sprite openWithGear)
        {
            _shut = shut;
            _open = open;
            _openWithGear = openWithGear;
            Shut();
        }
    }
}
