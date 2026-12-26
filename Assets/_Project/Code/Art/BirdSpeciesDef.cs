using UnityEngine;

namespace HiddenHarbours.Art
{
    [CreateAssetMenu(menuName = "Hidden Harbours/Birds/BirdSpeciesDef")]
    public sealed class BirdSpeciesDef : ScriptableObject
    {
        public string Id;
        public BirdProfile Profile;
        public float Waterline;
        public Sprite[] Cells;

        [Tooltip("What each clip is to his camera.")]
        public BirdPhotoState[] Photo;

        // Rows clockwise from north. Columns follow the profile's clip order.
        public Sprite Cell(in BirdPose pose)
        {
            int index = pose.Dir * (Cells.Length / 8);
            foreach (var c in Profile.clips)
            {
                if (pose.State == c.state) return Cells[index + pose.Frame];
                index += c.frames;
            }
            return null;
        }
    }
}
