using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Alternate bind geometry. The wearer owns the bones, face tracks and all animation.</summary>
    public sealed class CharacterAttireDef : ScriptableObject
    {
        public string Id;
        public CharacterSkinDef Wearer;
        public Mesh BindMesh;
        public CharacterSkinDef.Material[] Materials;
    }
}
