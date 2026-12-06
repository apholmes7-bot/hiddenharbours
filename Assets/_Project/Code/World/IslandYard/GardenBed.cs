using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A garden bed's picture.</b> Sits on the garden prefab beside its SpriteRenderer and shows its
    /// <see cref="GardenBedDef"/>'s authored stage when it wakes. <see cref="Show"/> is the one door a later
    /// farming slice uses to change the picture; it never writes the Def, and nothing here is saved (the stage
    /// is recomputed from the calendar, rule 5).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class GardenBed : MonoBehaviour
    {
        [SerializeField] GardenBedDef _bed;

        FarmStage _stage;
        string _cropId;
        bool _shown;

        public GardenBedDef Bed => _bed;

        /// <summary>The stage the bed shows now.</summary>
        public FarmStage Stage => _shown ? _stage : _bed != null ? _bed.ShownStage : FarmStage.Fallow;

        /// <summary>The crop the bed shows now.</summary>
        public string CropId => _shown ? _cropId : _bed != null ? _bed.ShownCropId : null;

        void Awake()
        {
            if (_bed != null && !_shown) Apply(_bed.ShownStage, _bed.ShownCropId);
        }

        /// <summary>Show <paramref name="stage"/> of <paramref name="cropId"/>: swaps the sprite, moves nothing.</summary>
        public void Show(FarmStage stage, string cropId)
        {
            _shown = true;
            Apply(stage, cropId);
        }

        void Apply(FarmStage stage, string cropId)
        {
            _stage = stage;
            _cropId = cropId;
            if (_bed == null || _bed.Art == null) return;
            var sr = GetComponent<SpriteRenderer>();
            Sprite sprite = _bed.Art.SpriteFor(stage, cropId);
            if (sr != null && sprite != null && sr.sprite != sprite) sr.sprite = sprite;
        }
    }
}
