using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>Where the bales and boards are between races: a stack by the start under a tarp, and the tarp left lying while
    /// they are out.</summary>
    public sealed class TrackStack : MonoBehaviour
    {
        private DirtLoopDef _loop;
        private SpriteRenderer _stack;

        public bool Covered { get; private set; }

        public static TrackStack PutUp(DirtLoopDef loop, Transform under)
        {
            var stack = new GameObject("TrackStack").AddComponent<TrackStack>();
            stack.transform.SetParent(under, false);
            stack.transform.position = loop.StackPlace;
            stack._loop = loop;
            stack._stack = stack.gameObject.AddComponent<SpriteRenderer>();
            if (loop.StakeMaterial != null) stack._stack.sharedMaterial = loop.StakeMaterial;
            stack._stack.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - loop.StackPlace.y * SortingBands.OrdersPerMetre),
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            if (loop.StackSolid.x > 0f) stack.gameObject.AddComponent<BoxCollider2D>().size = loop.StackSolid;
            stack.Show(covered: true);
            return stack;
        }

        public void Show(bool covered)
        {
            Covered = covered;
            if (_stack != null) _stack.sprite = covered ? _loop.StackCovered : _loop.StackOpen;
        }
    }
}
