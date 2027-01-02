using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The ground a standing thing of somebody's work takes up (a work table, a barrel), which nobody walks through. It is
    /// on the thing itself, never on the person, and only on a thing that stays where it is. It has no body, and a region's
    /// door fires only for a collider with a body behind it, so it can fire none.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GroundSolid : MonoBehaviour
    {
        private BoxCollider2D _box;

        /// <summary>Takes up <paramref name="size"/> metres of ground at its middle; zero takes up none.</summary>
        public void Take(Vector2 size)
        {
            bool wanted = size.x > 0f && size.y > 0f;
            if (_box == null)
            {
                if (!wanted) return;
                _box = gameObject.AddComponent<BoxCollider2D>();
            }
            _box.enabled = wanted;
            if (wanted) _box.size = size;
        }
    }
}
