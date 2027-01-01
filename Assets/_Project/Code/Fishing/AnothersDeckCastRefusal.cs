using UnityEngine;
using UnityEngine.InputSystem;
using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// Says why a cast from somebody else's boat is refused when his own boat cannot. The cast keys live on his
    /// boat (<see cref="DevFishingInput"/>), so while she is withheld or lies in another region a press aboard a
    /// neighbour's boat met silence. This is awake only while he is carried, and speaks only when no
    /// <see cref="DevFishingInput"/> is awake to do it. It starts no cast and holds no state worth saving.
    /// </summary>
    public sealed class AnothersDeckCastRefusal : MonoBehaviour
    {
        private const string RodToolId = "tool.rod";

        private bool _heldLastTick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var host = new GameObject("[AnothersDeckCastRefusal]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            host.AddComponent<AnothersDeckCastRefusal>();
        }

        private void Awake()
        {
            EventBus.Subscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            enabled = false;
        }

        private void OnDestroy() => EventBus.Unsubscribe<CarriedAboardChanged>(OnCarriedAboardChanged);

        /// <summary>Public so tests can drive it through the same path the bus uses.</summary>
        public void OnCarriedAboardChanged(CarriedAboardChanged e)
        {
            enabled = e.Carried;
            _heldLastTick = true;   // a key already down as he steps aboard is not a cast
        }

        private void Update()
            => Tick((Keyboard.current != null && Keyboard.current.spaceKey.isPressed)
                    || (Mouse.current != null && Mouse.current.leftButton.isPressed)
                    || PadInput.Held(PadAct.Work));

        /// <summary>One frame of the cast keys, free of real input so a test can drive it.</summary>
        public void Tick(bool held)
        {
            bool pressed = held && !_heldLastTick;
            _heldLastTick = held;
            if (!pressed || !enabled || DevFishingInput.LiveCount > 0) return;
            if (InteractionGate.IsBlocked || ShellFlow.WorldInputBlocked || CastActionClaim.IsClaimed) return;
            if (ToolsOnBack.Carries(HandActs.HandsOf(InteractActorProbe.Current), RodToolId) || CarriedItem.InHand(RodToolId) || CarriedRod.TryRead(GameServices.Hands, out _))
                EventBus.Publish(new DevNotice(DevFishingInput.NoticeCastOnAnothersDeck));
        }
    }
}
