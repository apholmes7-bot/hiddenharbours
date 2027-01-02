using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Told where a figure's own hands are drawn</b>, once each time it is posed and before anything sorts: what its
    /// work puts in its hands then goes where they are, not where the body stands. Unlike <see cref="IFigureLoad"/> it has
    /// no say in which clip the figure plays. Not called while the figure is drawn from its sheet.
    /// </summary>
    public interface IFigureHands
    {
        /// <summary>The figure's bones that are its two hands and its body.</summary>
        CharacterCarryPoseDef.Row Sockets { get; }

        /// <summary>The hands and the body as drawn this frame, in <paramref name="figure"/>'s own space.</summary>
        void HandsAt(in Matrix4x4 figure, Vector3 left, Vector3 right, Vector3 body);
    }
}
