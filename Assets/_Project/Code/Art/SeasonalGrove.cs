using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    // References only. The existing pass-six sheets, year tables and material remain authoritative.
    public sealed class SeasonalGrove : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public TreeSpeciesDef Species;
            public Texture2D Ramps;
            public int Variant;
            public TreeStateRenderer.ShapeSheets[] Shapes;
        }

        public Material Material;
        public Entry[] Entries;
    }
}
