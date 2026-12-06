using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// Stands one container lifted by hand (a fish tray, a clam tote, a lobster crate) in the world from its
    /// Def: the same shape the dev pail has (a Y-sorted sprite, the pail component as its hold and its press)
    /// with the container's own presenter in place of the bucket's. Placing these on wharves and decks is
    /// world content; this is the one way they are built, for that and for tests.
    /// </summary>
    public static class CarriedContainerBuilder
    {
        /// <summary>
        /// Build the container under <paramref name="parent"/> at <paramref name="position"/>. Null (and a
        /// warning) for a Def that is not liftable. <paramref name="interactId"/> must be unique among live
        /// interactables, as for every carriable.
        /// </summary>
        public static CarriableBucket Place(DeckContainerDef def, Transform parent, Vector2 position, string interactId)
        {
            if (def == null || !def.IsLiftable)
            {
                Debug.LogWarning($"[{nameof(CarriedContainerBuilder)}] {(def != null ? def.Id : "null")} is not liftable; nothing built.");
                return null;
            }
            var go = new GameObject(def.Id);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            go.AddComponent<YSortSprite>();
            var presenter = go.AddComponent<CarriedContainerPresenter>();
            var container = go.AddComponent<CarriableBucket>();
            container.ConfigureContainer(def, sr, interactId);
            presenter.Configure(def, sr);
            return container;
        }
    }
}
