using Color32 = UnityEngine.Color32;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The inks and papers of the drawn pages: the notebook kit's own day palette (its rig's <c>DAY</c>), so a
    /// drawn page and the pieces baked from that rig are one book. Nothing here is tuned; a colour that looks
    /// wrong is changed in the rig first.
    /// </summary>
    public static class NotebookPageInk
    {
        public static readonly Color32 Page = new Color32(0xd9, 0xd3, 0xc2, 255);
        public static readonly Color32 PageLit = new Color32(0xe5, 0xdf, 0xcf, 255);
        public static readonly Color32 Rule = new Color32(0xa9, 0xb0, 0xad, 255);
        public static readonly Color32 Ink = new Color32(0x22, 0x30, 0x3c, 255);
        public static readonly Color32 Pencil = new Color32(0x4d, 0x52, 0x5a, 255);
        public static readonly Color32 PencilFaint = new Color32(0x66, 0x6c, 0x75, 255);
        public static readonly Color32 Tab = new Color32(0xc9, 0xbf, 0xa4, 255);
        public static readonly Color32 TabOpenGroup = new Color32(0xcf, 0xc7, 0xb6, 255);
        public static readonly Color32 TabInk = new Color32(0x2b, 0x37, 0x42, 255);
        public static readonly Color32 Sand = new Color32(0xc8, 0xb9, 0x8f, 255);
        public static readonly Color32 Cloth = new Color32(0xb0, 0x9e, 0x80, 255);
        public static readonly Color32 Shadow = new Color32(0xb3, 0xab, 0x98, 255);
        public static readonly Color32 Red = new Color32(0xa8, 0x65, 0x4c, 255);
        public static readonly Color32 RedDeep = new Color32(0x8e, 0x45, 0x34, 255);
    }
}