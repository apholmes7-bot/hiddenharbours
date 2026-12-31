using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Art's side of Core's <see cref="IMoverSortingService"/>: a walker built at runtime gets the same dynamic
    /// <see cref="YSortSprite"/> the region builders give every placed villager. Registered before the first scene.
    /// </summary>
    public sealed class MoverSortingService : IMoverSortingService
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterAtLoad() => EnsureRegistered();

        /// <summary>Register, unless a service already is.</summary>
        public static void EnsureRegistered()
        {
            MoverSorting.Service ??= new MoverSortingService();
        }

        public void MakeMover(GameObject host)
        {
            if (host == null || host.GetComponent<SpriteRenderer>() == null) return;
            YSortSprite sort = host.GetComponent<YSortSprite>();
            if (sort == null) sort = host.AddComponent<YSortSprite>();
            sort.Dynamic = true;
            PlantMover.Fit(host);
        }
    }
}
