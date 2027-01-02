using System;
using HiddenHarbours.Core;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>What the test lot sounds like, borrowed from sounds the game already has.</summary>
    [Serializable]
    public sealed class LotSounds
    {
        [Serializable]
        public struct Cue
        {
            public AudioClip[] Clips;
            [Range(0f, 1f)] public float Volume;
        }

        [SerializeField] private Cue _stroke, _cleared, _putDown, _takes, _water, _built, _slide, _turned, _refused, _coins, _clipboard, _door, _news, _sold, _step;
        [SerializeField, Min(0.05f)] private float _stepSeconds = 0.36f, _slideEvery = 0.6f;

        private AudioSource _source;
        private long _heard, _floorHeard;
        private int _turn;
        private float _sinceStep, _sinceSlide;
        private string _holder;

        /// <summary>Told of every sound as it starts, with its loudness.</summary>
        public Action<AudioClip, float> Started { get; set; }

        internal void Open(GameObject on, Lot lot)
        {
            if (_source == null && !on.TryGetComponent(out _source)) _source = on.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _heard = lot.EventCount; _floorHeard = lot.Floor.EventCount; _holder = null;
            _sinceStep = _sinceSlide = 100f;
        }

        internal void Door() => Play(_door);
        internal void News() => Play(_news);

        internal void Hear(Lot lot, FactoryWalker walker, float seconds)
        {
            _sinceStep += seconds; _sinceSlide += seconds;
            for (; _heard < lot.EventCount; _heard++)
            {
                if (!lot.TryReadEvent(_heard, out LotEvent it)) continue;
                switch (it.Kind)
                {
                    case LotEventKind.Stroke: case LotEventKind.Mown: case LotEventKind.Chopped: Play(_stroke); break;
                    case LotEventKind.Cleared: case LotEventKind.Loosened: Play(_cleared); break;
                    case LotEventKind.PutDown: case LotEventKind.Salted: case LotEventKind.Sown: Play(_putDown); break;
                    case LotEventKind.Took: case LotEventKind.Gathered: case LotEventKind.Pulled: Play(_takes); break;
                    case LotEventKind.Watered: Play(_water); break;
                    case LotEventKind.Built: case LotEventKind.Washed: case LotEventKind.Painted: case LotEventKind.Mended: Play(_built); break;
                    case LotEventKind.PriceChanged: case LotEventKind.GateMoved: Play(_turned); break;
                    case LotEventKind.CoinsTaken: Play(_coins); break;
                    case LotEventKind.Sold: Play(_sold); break;
                    case LotEventKind.Refused: Play(_refused); break;
                }
            }
            for (; _floorHeard < lot.Floor.EventCount; _floorHeard++)
            {
                if (!lot.Floor.TryReadEvent(_floorHeard, out FloorEvent it)) continue;
                if (it.Kind == FloorEventKind.Moved && _sinceSlide >= _slideEvery) { _sinceSlide = 0f; Play(_slide); }
                else if (it.Kind == FloorEventKind.Turned) Play(_turned);
                else if (it.Kind == FloorEventKind.Refused) Play(_refused);
            }
            if (_holder != lot.Floor.ClipboardHolder) { _holder = lot.Floor.ClipboardHolder; Play(_clipboard); }
            if (walker.Walks && _sinceStep >= _stepSeconds) { _sinceStep = 0f; Play(_step); }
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
