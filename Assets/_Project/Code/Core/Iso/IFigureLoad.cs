using UnityEngine;

namespace HiddenHarbours.Core
{
    public interface IFigureLoad
    {
        string State { get; }
        int Frame { get; }
        CharacterCarryPoseDef.Row Sockets { get; }
        void Place(Matrix4x4 figure, Vector3 left, Vector3 right, Vector3 body, int drawnFrame);
    }
}
