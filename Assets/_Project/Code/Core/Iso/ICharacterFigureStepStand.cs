namespace HiddenHarbours.Core
{
    /// <summary>A visual offset on the ground, independent of the direction a villager turns
    /// to perform a clip. The station, walk, sort and save stay at the authored point.</summary>
    public interface ICharacterFigureStepStand : ICharacterFigureAshoreStand
    {
        /// <summary>Ground metres east and north, before camera foreshortening.</summary>
        UnityEngine.Vector2 FigureStepMetres { get; }
    }
}
