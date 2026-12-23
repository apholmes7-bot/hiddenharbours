using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A picture that is there until something has been done.</b> Draws its renderer while the save's flag
    /// <see cref="Flag"/> is unset and hides it once the flag is set. Ned's letter in the mailbox uses it with
    /// <c>read_logbook</c>: the paper shows in the box until the letter has been read.
    ///
    /// <para>It reads the flag through <see cref="GameServices.Save"/> each frame rather than listening for the
    /// moment the flag is written. Loading a save that already holds the flag, a new game, and the read itself
    /// all come out the same way, and nothing new is saved. The read is a lookup in the save's short flag list
    /// and allocates nothing. With no save service up (an editor scene without the bootstrap) the flag reads
    /// unset and the picture shows.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShownWhileFlagUnset : MonoBehaviour
    {
        [Tooltip("The save flag that hides the picture once set (e.g. read_logbook).")]
        [SerializeField] private string _flag;

        [Tooltip("The renderer drawn while the flag is unset.")]
        [SerializeField] private Renderer _renderer;

        /// <summary>The flag that hides the picture.</summary>
        public string Flag => _flag;

        /// <summary>The renderer it shows and hides.</summary>
        public Renderer Target => _renderer;

        /// <summary>True while the picture should be drawn: the flag is not set in the live save.</summary>
        public bool ShouldShow
        {
            get
            {
                ISaveService save = GameServices.Save;
                return save == null || string.IsNullOrEmpty(_flag) || !save.GetFlag(_flag);
            }
        }

        /// <summary>Builder and test seam: the flag and the renderer.</summary>
        public void Configure(string flag, Renderer target)
        {
            _flag = flag;
            _renderer = target;
            Refresh();
        }

        private void OnEnable() => Refresh();

        private void LateUpdate() => Refresh();

        /// <summary>Shows or hides the renderer to match the flag now.</summary>
        public void Refresh()
        {
            if (_renderer == null) return;
            bool show = ShouldShow;
            if (_renderer.enabled != show) _renderer.enabled = show;
        }
    }
}
