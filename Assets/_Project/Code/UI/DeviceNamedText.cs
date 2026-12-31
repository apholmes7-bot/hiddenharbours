using UnityEngine;
using UnityEngine.UI;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>A fixed hint that names a control: it shows the key's words or the pad's, by the device last
    /// used, and changes only when that does.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class DeviceNamedText : MonoBehaviour
    {
        private Text _text;
        private string _keys, _pad;

        public static void Bind(Text text, string keys, string pad)
        {
            var named = text.gameObject.AddComponent<DeviceNamedText>();
            named._text = text;
            named._keys = keys;
            named._pad = pad;
            named.Show();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ActiveControlDeviceChanged>(OnDevice);
            Show();
        }

        private void OnDisable() => EventBus.Unsubscribe<ActiveControlDeviceChanged>(OnDevice);

        private void OnDevice(ActiveControlDeviceChanged _) => Show();

        private void Show()
        {
            if (_text != null) _text.text = KeyNames.Pick(_keys, _pad);
        }
    }
}
