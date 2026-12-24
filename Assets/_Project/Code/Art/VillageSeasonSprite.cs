using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class VillageSeasonSprite : MonoBehaviour
    {
        [SerializeField] Sprite[] _season;
        [SerializeField] Sprite _evening;
        [SerializeField] bool _summerFire;
        [SerializeField] float _supperHour;
        SpriteRenderer _target;
        MaterialPropertyBlock _block;

        void Awake()
        {
            _target = GetComponent<SpriteRenderer>();
            _block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            var clock = GameServices.Clock;
            if (clock == null) return;
            bool evening = clock.HourOfDay >= _supperHour &&
                (GameServices.Festive || (_summerFire && clock.Season == Season.HighSummer));
            var next = evening && _evening != null ? _evening : _season[(int)clock.Season];
            if (next == null || next == _target.sprite) return;
            _target.sprite = next;
            var mask = Resources.Load<Texture2D>("HouseSnow/" + next.texture.name);
            if (mask == null) return;
            _target.GetPropertyBlock(_block);
            _block.SetTexture("_SnowMask", mask);
            _target.SetPropertyBlock(_block);
        }
    }
}