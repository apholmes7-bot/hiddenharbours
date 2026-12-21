using HiddenHarbours.Boats;
using UnityEngine;

namespace HiddenHarbours.Player
{
    public sealed class CarryContainerPlacement : MonoBehaviour
    {
        [SerializeField] DeckContainerDef _container;
        [SerializeField] string _key;

        void Awake() => CarriedContainerBuilder.Place(_container, transform.parent, transform.position, _key);
    }
}
