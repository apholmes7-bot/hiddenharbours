using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>Gives every loop that is put up its card, for as long as the loop stands.</summary>
    public static class LoopRunCardHost
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            EventBus.Unsubscribe<LoopRunPutUp>(OnPutUp);
            EventBus.Subscribe<LoopRunPutUp>(OnPutUp);
        }

        private static void OnPutUp(LoopRunPutUp e) => LoopRunCard.Show(e.Run, Camera.main);
    }
}
