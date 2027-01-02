using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>What the grey floor sounds like, borrowed from sounds the game already has.</summary>
    [Serializable]
    public sealed class FactoryGreySounds
    {
        [Serializable]
        public struct Cue
        {
            public AudioClip[] Clips;
            [Range(0f, 1f)] public float Volume;
        }

        [SerializeField] private Cue _slide, _joined, _turned, _refused, _trayLands, _rinsed, _packed, _crateFull,
            _weightDown, _clipboard, _winding, _step;
        [SerializeField, Min(0.05f)] private float _stepSeconds = 0.36f, _slideEvery = 0.6f, _windEvery = 1.9f;

        private AudioSource _source;
        private long _heard;
        private int _turn, _comingHome;
        private float _sinceStep, _sinceSlide, _sinceWind;
        private string _holder;
        private FactoryGoods _carried;

        /// <summary>Told of every sound as it starts, with its loudness.</summary>
        public Action<AudioClip, float> Started { get; set; }

        internal void Open(GameObject on, FactoryFloor floor)
        {
            if (_source == null && !on.TryGetComponent(out _source)) _source = on.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _heard = floor.EventCount;
            _comingHome = 0;
            _holder = floor.ClipboardHolder;
            _carried = FactoryGoods.None;
            _sinceStep = _sinceSlide = _sinceWind = 100f;
        }

        internal void Hear(FactoryFloor floor, FactoryWalker walker, float seconds)
        {
            _sinceStep += seconds; _sinceSlide += seconds; _sinceWind += seconds;
            for (; _heard < floor.EventCount; _heard++)
            {
                if (!floor.TryReadEvent(_heard, out FloorEvent it)) continue;
                switch (it.Kind)
                {
                    case FloorEventKind.Moved:
                        if (_sinceSlide >= _slideEvery) { _sinceSlide = 0f; Play(_slide); }
                        break;
                    case FloorEventKind.Joined: _comingHome = it.Piece; break;
                    case FloorEventKind.Turned: Play(_turned); break;
                    case FloorEventKind.Refused: Play(_refused); break;
                    case FloorEventKind.TrayMoved: Play(_trayLands); break;
                    case FloorEventKind.TrayRinsed: Play(_rinsed); break;
                    case FloorEventKind.LayerPacked: Play(_packed); break;
                    case FloorEventKind.CrateFilled: Play(_crateFull); break;
                    case FloorEventKind.WeightDown: Play(_weightDown); break;
                    case FloorEventKind.ToteSet: Play(_trayLands); break;
                    case FloorEventKind.WornOut: Play(_weightDown); break;
                    case FloorEventKind.ShookHead: Play(_refused); break;
                    case FloorEventKind.Mended: Play(_turned); break;
                }
            }
            // The clunk belongs to the moment it lands, not to the start of its last slide.
            if (_comingHome != 0 && !walker.StillSliding(_comingHome)) { _comingHome = 0; Play(_joined); }
            if (_holder != floor.ClipboardHolder) { _holder = floor.ClipboardHolder; Play(_clipboard); }
            FactoryFloor.Person me = floor.FindPerson(walker.Who);
            if (me == null) return;
            if (_carried != me.Carrying) { _carried = me.Carrying; Play(_trayLands); }
            if (walker.Walks && _sinceStep >= _stepSeconds) { _sinceStep = 0f; Play(_step); }
            bool winds = me.Working && me.Post != null && me.Post.Kind == FactoryPieceKind.Crank;
            if (winds && _sinceWind >= _windEvery) { _sinceWind = 0f; Play(_winding); }
        }

        private void Play(in Cue cue)
        {
            if (cue.Clips == null || cue.Clips.Length == 0) return;
            AudioClip clip = cue.Clips[_turn++ % cue.Clips.Length];
            if (clip == null) return;
            IAudioMix mix = GameServices.AudioMix;
            float loud = cue.Volume * (mix == null ? 1f : mix.MasterVolume * mix.SfxVolume);
            _source.PlayOneShot(clip, loud);
            Started?.Invoke(clip, loud);
        }
    }
}
