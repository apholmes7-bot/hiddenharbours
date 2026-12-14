namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A figure drawn a step ahead of its ground point</b>: a villager whose station stands where the walk can
    /// reach it but whose clip was made for a counter closer than that (the keeper behind the bar, a drinker at it).
    /// The step is along the way the figure faces, in ground metres. An optional seam beside
    /// <see cref="ICharacterFigureAshoreStand"/>, so every stand written before it draws where it always did.
    /// Presentation only; the villager's own position, sort and save are untouched.
    /// </summary>
    public interface ICharacterFigureStepStand : ICharacterFigureAshoreStand
    {
        /// <summary>Ground metres the figure is drawn forward of its ground point this frame; 0 = on it.</summary>
        float FigureStepMetres { get; }
    }
}
