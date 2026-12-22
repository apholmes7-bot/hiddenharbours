using UnityEngine;

namespace HiddenHarbours.Core
{
    // A stowed prop can take the solved hand pose for this frame, in the hull's own depth pass.
    public interface IFigureLoadMesh
    {
        bool Hold(Matrix4x4 pose, Vector3 size);
    }

    public interface IFigureLoad
    {
        string State { get; }
        int Frame { get; }
        CharacterCarryPoseDef.Row Sockets { get; }
        void Place(Matrix4x4 figure, Vector3 left, Vector3 right, Vector3 body, int drawnFrame);
    }
}
