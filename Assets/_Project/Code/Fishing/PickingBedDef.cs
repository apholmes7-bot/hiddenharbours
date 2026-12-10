using System.Text.RegularExpressions;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>One hand-picking bed. Its location and replenishment are content, with no scene dependency.</summary>
    [CreateAssetMenu(menuName = "Fishing/Picking Bed")]
    public sealed class PickingBedDef : ScriptableObject
    {
        public string Id;
        public string RegionId;
        public Vector2 Position;
        public FishSpeciesDef Species;
        [Min(1)] public int Capacity;
        [Min(0f)] public float RegrowDays;
        [Tooltip("Water level must be strictly below this height, in metres above chart datum.")]
        public float UncoveredBelowMetres;
        [Min(0f)] public float ReachMetres;

        [Header("Bed look: the shellfish as they stand, one picture per state")]
        [Tooltip("The bed with its stock at or above Full At Or Above (of Capacity). Set this and the bed shows " +
                 "its own art; leave it empty and the stand-in Marker Sprite is drawn instead.")]
        public Sprite FullSprite;
        [Tooltip("The bed part picked. Empty falls back to the full picture.")]
        public Sprite PartPickedSprite;
        [Tooltip("The bed picked down to spat and litter, at or below Bare At Or Below. Empty falls back to " +
                 "the part-picked picture, then the full one.")]
        public Sprite BareSprite;
        [Tooltip("Fraction of Capacity still on the bed at or above which it shows full.")]
        [Range(0f, 1f)] public float FullAtOrAboveFraction = 0.75f;
        [Tooltip("Fraction of Capacity still on the bed at or below which it shows bare. Must be below " +
                 "Full At Or Above; an empty bed (none left) always reads bare.")]
        [Range(0f, 1f)] public float BareAtOrBelowFraction = 0.25f;
        [Tooltip("Bare ground kept round the bed's drawn picture (metres), so no shore plant is rooted on the " +
                 "bed and hides it. Read by the island's plant clearing step; 0 keeps only the picture itself clear.")]
        [Min(0f)] public float PlantClearanceMetres;

        [Header("Stand-in look and how the marker sits (material and sorting are used by the bed art too)")]
        [Tooltip("Stand-in drawn when the bed has no Full Sprite (an existing shore-plant sprite).")]
        public Sprite MarkerSprite;
        [Tooltip("Optional material for the marker. Empty uses the renderer's default sprite material.")]
        public Material MarkerMaterial;
        [Tooltip("Uniform scale of the stand-in marker sprite. The bed's own state art is always drawn at its " +
                 "own pixel size, so it keeps one pixel size with the shore around it.")]
        [Min(0f)] public float MarkerScale = 1f;
        [Tooltip("Sorting order while the tide covers the bed (under the water surface, like submerged weed).")]
        public int MarkerSortingOrderCovered;
        [Tooltip("Sorting order while the bed is bare.")]
        public int MarkerSortingOrderUncovered;

        /// <summary>True when the bed draws its own state art rather than the stand-in.</summary>
        public bool HasStateLook => FullSprite != null;

        /// <summary>True when the bed can be shown: a picture (state art or stand-in) and a positive, finite scale.</summary>
        public bool HasMarker => (HasStateLook || MarkerSprite != null) && Positive(MarkerScale);

        /// <summary>The scale the bed's picture is drawn at: native (1) for state art, so its pixels match the
        /// shore's; <see cref="MarkerScale"/> for the stand-in; 1 when nothing is drawn.</summary>
        public float MarkerDrawScale => HasStateLook || !HasMarker ? 1f : MarkerScale;

        /// <summary>
        /// The ground the bed's own pictures cover, in the region frame: every state picture's bounds at
        /// <see cref="Position"/>, at the scale they draw at. False for a bed without its own art.
        /// </summary>
        public bool TryGetDrawnFootprint(out Rect footprint)
        {
            footprint = default;
            if (!HasStateLook) return false;
            bool any = false;
            float scale = MarkerDrawScale;
            foreach (Sprite sprite in new[] { FullSprite, PartPickedSprite, BareSprite })
            {
                if (sprite == null) continue;
                Bounds b = sprite.bounds;
                var r = Rect.MinMaxRect(Position.x + b.min.x * scale, Position.y + b.min.y * scale,
                                        Position.x + b.max.x * scale, Position.y + b.max.y * scale);
                footprint = any ? Rect.MinMaxRect(Mathf.Min(footprint.xMin, r.xMin), Mathf.Min(footprint.yMin, r.yMin),
                                                  Mathf.Max(footprint.xMax, r.xMax), Mathf.Max(footprint.yMax, r.yMax)) : r;
                any = true;
            }
            return any;
        }

        /// <summary>The drawn footprint grown by <see cref="PlantClearanceMetres"/> on every side: the ground no
        /// shore plant may be rooted on. False for a bed without its own art.</summary>
        public bool TryGetPlantKeepOut(out Rect keepOut)
        {
            if (!TryGetDrawnFootprint(out Rect f)) { keepOut = default; return false; }
            float pad = Mathf.Max(0f, PlantClearanceMetres);
            keepOut = Rect.MinMaxRect(f.xMin - pad, f.yMin - pad, f.xMax + pad, f.yMax + pad);
            return true;
        }

        /// <summary>The thresholds make sense: both in 0..1 and bare strictly below full.</summary>
        public bool HasValidLookTuning => BareAtOrBelowFraction >= 0f && FullAtOrAboveFraction <= 1f
            && BareAtOrBelowFraction < FullAtOrAboveFraction;

        /// <summary>Which picture this bed shows with <paramref name="remaining"/> of its stock left.</summary>
        public PickingBedLookState LookStateFor(int remaining)
            => PickingBedLook.StateFor(remaining, Capacity, FullAtOrAboveFraction, BareAtOrBelowFraction);

        /// <summary>The picture for a state, falling back toward the full picture, then the stand-in.</summary>
        public Sprite LookSpriteFor(PickingBedLookState state)
        {
            if (!HasStateLook) return MarkerSprite;
            switch (state)
            {
                case PickingBedLookState.Bare:
                    return BareSprite != null ? BareSprite : PartPickedSprite != null ? PartPickedSprite : FullSprite;
                case PickingBedLookState.PartPicked:
                    return PartPickedSprite != null ? PartPickedSprite : FullSprite;
                default:
                    return FullSprite;
            }
        }

        /// <summary>Is the bed bare at this water level? The same strict rule the session applies.</summary>
        public bool IsUncoveredAt(float waterLevelMetres)
            => Finite(waterLevelMetres) && waterLevelMetres < UncoveredBelowMetres;

        public bool HasValidTuning => ValidId(Id, "pickingbed") && ValidId(RegionId, "region")
            && Finite(Position.x) && Finite(Position.y)
            && Capacity > 0 && Positive(RegrowDays) && Positive(ReachMetres)
            && Finite(UncoveredBelowMetres)
            && Species != null && ValidId(Species.Id, "fish")
            && Species.Category == FishCategory.Shellfish && Species.AllowedGear == Gear.ClamFork
            && Species.RegionAllowed(RegionId) && !Species.Protected
            && Positive(Species.MinWeightKg) && Finite(Species.MaxWeightKg)
            && Species.MaxWeightKg >= Species.MinWeightKg
            && Finite(Species.MinTide) && Finite(Species.MaxTide)
            && UncoveredBelowMetres > Species.MinTide && UncoveredBelowMetres <= Species.MaxTide;

        private static bool ValidId(string value, string prefix) => value != null
            && Regex.IsMatch(value, @"\A" + prefix + @"\.[a-z][a-z0-9_]*\z");
        private static bool Positive(float value) => Finite(value) && value > 0f;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
