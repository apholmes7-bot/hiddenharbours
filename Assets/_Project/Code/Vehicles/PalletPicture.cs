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
    /// <see cref="IsoGround.HeightScale"/> (a metre of height draws cos 40 degrees of a metre), and sorts by the
    /// ground under it (<see cref="PalletLook.OrderAt"/>). On a machine's forks it draws where the machine
    /// says (<see cref="CarriedLoads"/>, Core): on her drawn tines, one rung over her picture, with the
    /// occludable sprite material and her occluder ids so her mast and fork frame cover it; the view's
    /// position already carries the lift, so the height is applied once. Set down, it is back to the plain
    /// material and the ground sort. Nothing is re-parented: the forks pose the pallet.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PalletPicture : MonoBehaviour
    {
        /// <summary>The child that carries the drawn picture.</summary>
        public const string PictureChildName = "Picture";

        private Pallet _pallet;
        private Transform _child;
        private SpriteRenderer _renderer;
        private SpriteRenderer _contact;
        private int _order = int.MinValue;

        // ---- carried: drawn in the carrying machine's picture ----
        // The occludable sprite shader a deck rider uses; a shader name is a string contract.
        private const string OccludedSpriteShader = "HiddenHarbours/DeckOccludedSprite";
        private static readonly int OccluderIdProperty = Shader.PropertyToID("_HHDeckOccluderId");
        private static readonly int OccluderIdTopProperty = Shader.PropertyToID("_HHDeckOccluderIdTop");
        private static Material s_occluded;
        private ICarriedLoadView _view;
        private bool _occluding;
        private Material _plainMaterial;
        private MaterialPropertyBlock _block;
        private float _idWritten = -1f, _topWritten = -1f;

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
            // On the forks, the machine says where the load is drawn in HER picture, at what order and
            // behind which of her parts (Core: ICarriedLoadView). Its position already carries the lift,
            // so it replaces the ground-point raise below rather than adding to it.
            bool carried = _pallet.Support != LoadSupportKind.Ground
                           && CarriedLoads.TryFor(_pallet, out _view) && _view.DrawsLoad;
            if (!carried) _view = null;
            Vector3 at;
            if (carried)
            {
                Vector2 drawn = _view.LoadDrawnWorldPosition;
                at = new Vector3(drawn.x, drawn.y, transform.position.z);
            }
            else
            {
                at = new Vector3(ground.x, ground.y + _pallet.LiftMeters * IsoGround.HeightScale,
                                 transform.position.z);
            }
            if (sprite != null && sprite.pixelsPerUnit > 0f)
            {
                float ppu = sprite.pixelsPerUnit;   // on the picture's own pixel grid
                at.x = Mathf.Round(at.x * ppu) / ppu;
                at.y = Mathf.Round(at.y * ppu) / ppu;
            }
            _child.SetPositionAndRotation(at, Quaternion.identity);

            int order = carried ? _view.LoadSortingOrder : PalletLook.OrderAt(ground.y);
            bool onBed = carried && _pallet.Support == LoadSupportKind.VehicleBed;
            if (onBed) order++;
            if (order != _order)
            {
                _order = order;
                _renderer.sortingOrder = order;
            }
            ApplyOcclusion(carried);
            DrawContact(onBed, at, order - 1);
        }

        // A dark footprint on the bed, clipped by the same body mask as the load.
        // The existing hull casters continue to project the truck onto the road.
        private void DrawContact(bool onBed, Vector3 at, int order)
        {
            if (!onBed)
            {
                if (_contact != null) _contact.enabled = false;
                return;
            }
            if (_contact == null)
            {
                _contact = new GameObject("Bed contact").AddComponent<SpriteRenderer>();
                _contact.transform.SetParent(_child, false);
            }
            var slot = _pallet.Bed.Slot;
            _contact.enabled = true;
            _contact.sprite = PalletLook.PictureFor(_pallet.Def, null, _pallet.HeadingDegrees);
            _contact.color = new Color(0, 0, 0, slot.ContactOpacity);
            _contact.transform.position = at + Vector3.down * slot.ContactOffset;
            _contact.sortingOrder = order;
            _contact.sharedMaterial = _renderer.sharedMaterial;
            _contact.SetPropertyBlock(_block);
        }

        /// <summary>The machine carrying this pallet, while it is carried (for tests and probes).</summary>
        public ICarriedLoadView CarriedBy => _view;

        /// <summary>
        /// While carried, draw with the occludable sprite material and the machine's occluder ids, so the
        /// parts of her nearer the camera than the heel (mast, fork frame) cover the load and the tines under
        /// it do not; on the ground, the plain material and no ids, exactly as before. Writes only on a
        /// change; the material is built once and shared by every pallet, the property block is reused.
        /// </summary>
        private void ApplyOcclusion(bool carried)
        {
            if (!carried)
            {
                if (!_occluding) return;
                _occluding = false;
                _renderer.SetPropertyBlock(null);
                _renderer.sharedMaterial = _plainMaterial;
                _idWritten = _topWritten = -1f;
                return;
            }

            Material occluded = OccludedMaterial();
            if (occluded == null) return;   // shader missing: the load draws un-occluded at the view's order
            if (!_occluding)
            {
                _occluding = true;
                _plainMaterial = _renderer.sharedMaterial;
                _renderer.sharedMaterial = occluded;
            }
            float id = _view.LoadOccluderId, top = _view.LoadOccluderIdTop;
            if (id == _idWritten && top == _topWritten) return;
            _block ??= new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(OccluderIdProperty, id);
            _block.SetFloat(OccluderIdTopProperty, top);
            _renderer.SetPropertyBlock(_block);
            _idWritten = id;
            _topWritten = top;
        }

        private static Material OccludedMaterial()
        {
            if (s_occluded != null) return s_occluded;
            Shader shader = Shader.Find(OccludedSpriteShader);
            if (shader == null) return null;
            s_occluded = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return s_occluded;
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
