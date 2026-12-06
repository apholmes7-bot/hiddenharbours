using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>Draws a pallet</b>: the bare pallet, or the load its goods call for (<see cref="PalletLook"/>), at
    /// its facing, on a screen-aligned child sprite. Visual only: it reads the <see cref="Pallet"/> beside it
    /// and writes nothing back (no sim, no save).
    ///
    /// <para><b>Event driven.</b> No Update: the pallet calls <see cref="Refresh"/> when its goods, support
    /// or pose change (a carried pallet is posed once a frame by its forks, so it refreshes once a frame
    /// while carried and never while it stands). A refresh allocates nothing and writes the sprite and the
    /// order only when they differ.</para>
    ///
    /// <para><b>Where it draws.</b> The pallet's root carries its heading (the forks turn it); the picture
    /// child is held upright at the pallet's ground point, raised up the screen by the pallet's lift times
    /// <see cref="IsoGround.HeightScale"/> (a metre of height draws cos 40 degrees of a metre). It sorts by the
    /// ground under it (<see cref="PalletLook.OrderAt"/>), on the ground and on the forks alike, so it keeps
    /// <see cref="ForkCarrier"/>'s contract: the forks pose the pallet, nothing is re-parented.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PalletPicture : MonoBehaviour
    {
        /// <summary>The child that carries the drawn picture.</summary>
        public const string PictureChildName = "Picture";

        private Pallet _pallet;
        private Transform _child;
        private SpriteRenderer _renderer;
        private int _order = int.MinValue;

        /// <summary>The renderer the picture is drawn on (created on first use).</summary>
        public SpriteRenderer Renderer
        {
            get
            {
                EnsureChild();
                return _renderer;
            }
        }

        /// <summary>The picture shown now, or null.</summary>
        public Sprite Shown => _renderer != null ? _renderer.sprite : null;

        private void OnEnable() => Refresh();

        /// <summary>Pick the picture, pose it and sort it, from the pallet as it is now.</summary>
        public void Refresh()
        {
            if (_pallet == null) _pallet = GetComponent<Pallet>();
            if (_pallet == null) return;
            EnsureChild();

            Sprite sprite = PalletLook.PictureFor(_pallet.Def, _pallet, _pallet.HeadingDegrees);
            if (_renderer.sprite != sprite) _renderer.sprite = sprite;

            Vector2 ground = _pallet.Position;
            Vector3 at = new Vector3(ground.x, ground.y + _pallet.LiftMeters * IsoGround.HeightScale,
                                     transform.position.z);
            if (sprite != null && sprite.pixelsPerUnit > 0f)
            {
                float ppu = sprite.pixelsPerUnit;   // on the picture's own pixel grid
                at.x = Mathf.Round(at.x * ppu) / ppu;
                at.y = Mathf.Round(at.y * ppu) / ppu;
            }
            _child.SetPositionAndRotation(at, Quaternion.identity);

            int order = PalletLook.OrderAt(ground.y);
            if (order != _order)
            {
                _order = order;
                _renderer.sortingOrder = order;
            }
        }

        private void EnsureChild()
        {
            if (_renderer != null) return;
            _child = transform.Find(PictureChildName);
            if (_child == null)
            {
                var go = new GameObject(PictureChildName);
                _child = go.transform;
                _child.SetParent(transform, false);
            }
            _renderer = _child.GetComponent<SpriteRenderer>();
            if (_renderer == null) _renderer = _child.gameObject.AddComponent<SpriteRenderer>();
        }
    }
}
