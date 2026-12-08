using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Lit window glass at night</b>: shows a building's lit-window overlay (its <c>_glow</c> picture: warm glass
    /// only, same size, rect and pivot as the day picture) over the night's darkness from dusk to dawn, and hides it
    /// by day.
    ///
    /// <para>The day/night look is a whole-frame multiply at sorting order ~32760, so a pane drawn under it goes as
    /// dark as the wall round it. The overlay is drawn at the top order instead, the way a store front's night
    /// pictures and a lit sign's glow are, and pinned in depth between the lamps' ground pools and their glows
    /// (<see cref="LitSignSchedule.PinGlowDepth"/>), so a pool on the glass never washes it white.</para>
    ///
    /// <para>Put it on the object that holds the overlay's renderer (the scene step places it as a child of the
    /// building). Time comes through Core (<see cref="GameServices.Clock"/> and <see cref="WatchFaceState.NightAt"/>),
    /// never a timer of its own, so it is deterministic from game time; with no clock the glass shows lit (the
    /// edit-mode and demo case, as the lamps and lit signs do). Cost: one hour read and one bool a frame; the renderer
    /// toggles only when the answer changes. No allocation. Visual only: drives no simulation and saves nothing.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NightGlass : MonoBehaviour
    {
        [Tooltip("The renderer drawing the lit-window overlay (its own, normally).")]
        [SerializeField] private SpriteRenderer _glass;

        private int _lit = -1;   // -1 undecided, 0 dark, 1 lit

        /// <summary>The overlay's renderer. Tests and plates.</summary>
        public SpriteRenderer Glass => _glass;
        /// <summary>Is the glass lit now?</summary>
        public bool IsLit => _lit == 1;

        /// <summary>Give it its renderer (a builder or a test) and decide at once.</summary>
        public void Bind(SpriteRenderer glass)
        {
            _glass = glass;
            _lit = -1;
            Refresh();
        }

        private void Reset() => _glass = GetComponent<SpriteRenderer>();

        private void OnEnable()
        {
            _lit = -1;
            Refresh();
        }

        private void LateUpdate()
        {
            Refresh();
            if (_lit == 1) LitSignSchedule.PinGlowDepth(_glass.transform, Camera.main);
        }

        private void Refresh()
        {
            if (_glass == null) return;
            IGameClock clock = GameServices.Clock;
            int want = clock == null || WatchFaceState.NightAt(clock.HourOfDay) ? 1 : 0;
            if (want == _lit) return;
            _lit = want;
            _glass.enabled = want == 1;
        }
    }
}
