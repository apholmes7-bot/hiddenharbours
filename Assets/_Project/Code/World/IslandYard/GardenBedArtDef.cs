using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One crop's three growing pictures of a garden bed.</summary>
    [Serializable]
    public sealed class GardenBedCropArt
    {
        [Tooltip("The CropDef id (`crop.potato`).")]
        public string CropId;
        public Sprite Seedlings;
        public Sprite Grown;
        public Sprite Ready;
    }

    /// <summary>
    /// <b>The pictures of a kitchen garden bed</b>, one per <see cref="FarmStage"/> and crop. One asset per bed
    /// size, id <c>gardenart.snake_case</c> (rule 2). Every picture shares one size and pivot, so changing the
    /// stage swaps a sprite and never moves the bed.
    ///
    /// <para><b>Which picture a stage shows</b> (the island-yard import list): Fallow, Tilled, Planted and Stubble
    /// show the bare bed; Sprouting the crop's seedlings; Growing its grown rows; Ready its ready rows. A crop
    /// with no pictures here shows the bare bed.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Garden Bed Art", fileName = "GardenBedArt")]
    public sealed class GardenBedArtDef : ScriptableObject
    {
        [Tooltip("Stable id, `gardenart.snake_case`.")]
        public string Id;
        [Tooltip("The dug, raked bed: any crop before it shows, and after it is lifted.")]
        public Sprite Bare;
        public GardenBedCropArt[] Crops = new GardenBedCropArt[0];

        /// <summary>The crop's pictures, or null.</summary>
        public GardenBedCropArt Find(string cropId)
        {
            if (Crops == null || string.IsNullOrEmpty(cropId)) return null;
            for (int i = 0; i < Crops.Length; i++)
                if (Crops[i] != null && string.Equals(Crops[i].CropId, cropId, StringComparison.Ordinal)) return Crops[i];
            return null;
        }

        /// <summary>The picture for <paramref name="stage"/> of <paramref name="cropId"/>.</summary>
        public Sprite SpriteFor(FarmStage stage, string cropId)
        {
            GardenBedCropArt crop = Find(cropId);
            if (crop == null) return Bare;
            switch (stage)
            {
                case FarmStage.Sprouting: return crop.Seedlings != null ? crop.Seedlings : Bare;
                case FarmStage.Growing: return crop.Grown != null ? crop.Grown : Bare;
                case FarmStage.Ready: return crop.Ready != null ? crop.Ready : Bare;
                default: return Bare;
            }
        }
    }
}
