using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>A cleat whose picture can be somewhere else than where the line is reckoned from: a hull thrown
    /// about by a hard wind. Only the drawn end of a line asks.</summary>
    public interface IDrawnCleat
    {
        Vector2 DrawnPosition { get; }
    }
}
