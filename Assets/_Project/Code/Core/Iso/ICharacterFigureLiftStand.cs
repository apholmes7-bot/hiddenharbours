namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A figure drawn a little above its ground point</b>: a villager seated on furniture a touch higher than
    /// the seat her seated clips were made on (the tavern's 0.46 to 0.48 m stools and benches against the clips'
    /// 0.44 m: one pixel). An optional seam beside <see cref="ICharacterFigureAshoreStand"/>, so every stand written
    /// before it compiles unchanged and draws where it always did. Presentation only; never saved.
    /// </summary>
    public interface ICharacterFigureLiftStand : ICharacterFigureAshoreStand
    {
        /// <summary>Screen pixels the figure is drawn up this frame; 0 = on its ground point.</summary>
        float FigureLiftPx { get; }
    }
}
