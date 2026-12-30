using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>Instantiate under the posed hull mesh. The sockets and the fitting share rig metres.</summary>
    public sealed class DeckMortarRack : MonoBehaviour
    {
        public HullPropMeshDef Fitting;
        public Transform[] LaunchPoints;

        void Awake()
        {
            if (Fitting == null || !Fitting.IsUsable()) return;
            var renderer = gameObject.AddComponent<IsoFacetPropRenderer>();
            renderer.Configure(IsoFacetHullPresentationService.ToPropSetup(Fitting));
        }
    }
}
