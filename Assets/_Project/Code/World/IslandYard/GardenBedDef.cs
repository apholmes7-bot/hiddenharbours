using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>One kitchen garden bed in the world</b>: which farm plot it draws, the crop it shows and the stage it
    /// shows. One asset per bed, id <c>gardenbed.snake_case</c> (rule 2).
    ///
    /// <para><b>No farming here.</b> <see cref="ShownStage"/> and <see cref="ShownCropId"/> are authored, set to a
    /// sensible picture for the game's starting season. The plot's real stage already exists as a pure function
    /// of the calendar (<see cref="IFarmService.TryGetState"/>); a later farming slice drives the bed by calling
    /// <see cref="GardenBed.Show"/> with it, and these two fields become what the bed shows before that.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Garden Bed", fileName = "GardenBed")]
    public sealed class GardenBedDef : ScriptableObject
    {
        [Tooltip("Stable id, `gardenbed.snake_case`.")]
        public string Id;
        [Tooltip("The region the bed is in (`region.snake_case`).")]
        public string RegionId;
        [Tooltip("The FarmPlotDef this bed is the picture of (`plot.snake_case`).")]
        public string PlotId;
        [Tooltip("The crop the bed shows (`crop.snake_case`), until farming drives it.")]
        public string ShownCropId;
        [Tooltip("The stage the bed shows, until farming drives it.")]
        public FarmStage ShownStage = FarmStage.Tilled;
        [Tooltip("The bed's pictures.")]
        public GardenBedArtDef Art;

        /// <summary>The picture the authored stage and crop show.</summary>
        public Sprite ShownSprite => Art != null ? Art.SpriteFor(ShownStage, ShownCropId) : null;
    }
}
