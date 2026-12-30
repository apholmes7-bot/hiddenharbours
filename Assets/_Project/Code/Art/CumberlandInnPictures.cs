using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>The two large sheets belong exclusively to this building in Cumberland.
    /// Additive region travel destroys the scene without collecting its unused textures.
    /// Keep both while parked and release them on actual departure, including a warm load.</summary>
    public sealed class CumberlandInnPictures : MonoBehaviour
    {
        [SerializeField] Texture2D _day;
        [SerializeField] Texture2D _glass;

        public void Configure(Texture2D day, Texture2D glass)
        {
            _day = day;
            _glass = glass;
        }

        void OnDestroy()
        {
            if (!Application.isPlaying) return;
            if (_day != null) Resources.UnloadAsset(_day);
            if (_glass != null) Resources.UnloadAsset(_glass);
        }
    }
}
