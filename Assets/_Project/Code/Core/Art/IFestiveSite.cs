using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Projected rig surfaces used by seasonal attachments.</summary>
    public interface IFestiveSite
    {
        Transform Ground { get; }
        int Facing { get; }
        SpriteRenderer ShellRenderer { get; }
        SpriteRenderer RoomRenderer { get; }
    }
}