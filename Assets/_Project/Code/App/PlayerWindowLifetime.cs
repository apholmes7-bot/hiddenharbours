using System;
#if UNITY_STANDALONE_WIN && UNITY_6000_5_0 && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;
#endif

namespace HiddenHarbours.App
{
    /// <summary>
    /// Windows Mono 6000.5.0f1. Answering a UI Automation root request makes Unity's
    /// PlatformAccessibilityManager use the player window after it has been destroyed
    /// (release UnityPlayer.dll + 0x109401). This game supplies no accessibility hierarchy.
    /// Leave that one provider to Windows' default proxy. Retest without this on upgrade.
    /// </summary>
    internal static class PlayerWindowLifetime
    {
        private const uint GetObject = 0x003D;
        private const int UiaRootObjectId = -25;

        // WM_GETOBJECT uses the signed low 32 bits even in a 64-bit player.
        internal static bool UseDefaultProvider(uint message, IntPtr objectId) =>
            message == GetObject && unchecked((int)objectId.ToInt64()) == UiaRootObjectId;

#if UNITY_STANDALONE_WIN && UNITY_6000_5_0 && !UNITY_EDITOR
        private const uint Close = 0x0010;
        private const uint NonClientDestroy = 0x0082;
        private static readonly WindowProc Callback = HandleMessage;
        private static IntPtr _window;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            if (Application.isBatchMode || Application.unityVersion != "6000.5.0f1") return;
            var window = FindWindow("UnityWndClass", Application.productName);
            // SetWindowSubclass is restricted to the calling thread's own windows.
            if (window == IntPtr.Zero || !SetWindowSubclass(window, Callback, UIntPtr.Zero, UIntPtr.Zero))
            {
                Debug.LogWarning("Could not install the Windows player shutdown workaround.");
                return;
            }
            _window = window;
            Application.quitting += Detach;
        }

        private static void Detach()
        {
            Application.quitting -= Detach;
            if (_window == IntPtr.Zero) return;
            RemoveWindowSubclass(_window, Callback, UIntPtr.Zero);
            _window = IntPtr.Zero;
        }

        [AOT.MonoPInvokeCallback(typeof(WindowProc))]
        private static IntPtr HandleMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam,
            UIntPtr id, UIntPtr data)
        {
            if (UseDefaultProvider(message, lParam)) return IntPtr.Zero;
            if (message == Close)
            {
                // Unity can tear down Mono inside WM_CLOSE. Unwind this managed callback
                // before Unity receives the close, including its regular save and veto path.
                Detach();
                if (PostMessage(window, message, wParam, lParam)) return IntPtr.Zero;
            }
            if (message == NonClientDestroy) Detach();
            return DefSubclassProc(window, message, wParam, lParam);
        }

        private delegate IntPtr WindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam,
            UIntPtr id, UIntPtr data);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
        [DllImport("comctl32.dll")]
        private static extern bool SetWindowSubclass(IntPtr window, WindowProc callback, UIntPtr id, UIntPtr data);
        [DllImport("comctl32.dll")]
        private static extern bool RemoveWindowSubclass(IntPtr window, WindowProc callback, UIntPtr id);
        [DllImport("comctl32.dll")]
        private static extern IntPtr DefSubclassProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
#endif
    }
}
