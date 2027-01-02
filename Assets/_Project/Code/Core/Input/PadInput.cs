using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// What a gamepad button asks for, named by MEANING. One row per action the first week needs that is
    /// still read off a raw key by its owner (ADR 0043's later slices); the button behind each row is data,
    /// in <c>HiddenHarbours.inputactions</c>.
    /// </summary>
    public enum PadAct
    {
        /// <summary>Interact with the world (E): never the press that closed a menu, a talk or a book.</summary>
        Interact,
        /// <summary>The next line of a talk (E while one is up).</summary>
        Advance,
        /// <summary>The working hold (Space / left mouse): cast, strike, reel, haul, work a pot, stop the oars.</summary>
        Work,
        /// <summary>The rope (Q): the painter ashore, the anchor aboard.</summary>
        Rope,
        /// <summary>Buy a home at its door (F).</summary>
        BuyHome,
        /// <summary>The headlamp or the boat's searchlight (L).</summary>
        Lamp,
        /// <summary>Open the notebook (N).</summary>
        Notebook,
        /// <summary>The tide table (Tab).</summary>
        TideTable,
        /// <summary>Fold the TASKS note (J).</summary>
        FoldTasks,
        /// <summary>Hide or show the readouts (M).</summary>
        HideReadouts,
        /// <summary>Set a pot over the side (T).</summary>
        SetPot,
        /// <summary>Haul the pot alongside (H).</summary>
        HaulPot,
        /// <summary>Throw out what has spoiled (X), a hold on the pad.</summary>
        ThrowOutSpoiled,
        /// <summary>Round the loop again, from the start (Backspace).</summary>
        RaceAgain,
    }

    /// <summary>The gamepad, as the readers outside the device layer see it.</summary>
    public interface IPadInput
    {
        /// <summary>The act happened this frame: the press, or for a tap or a hold the moment it is one.</summary>
        bool Pressed(PadAct act);
        bool Held(PadAct act);
        bool Released(PadAct act);

        /// <summary>The rowing stick, dead zone taken off: zero is at rest.</summary>
        Vector2 Row { get; }
        /// <summary>The rod stick, dead zone taken off.</summary>
        Vector2 Aim { get; }
        /// <summary>The push up and down (y) or across (x) a list.</summary>
        Vector2 Menu { get; }
    }

    /// <summary>
    /// Where the device layer installs the gamepad (ADR 0043, rule 4): the readers are in Boats, Fishing,
    /// World, Economy, Art, App and UI, none of which may name a Player type. Nothing installed, or no pad
    /// plugged in, reads as nothing pressed, so a keyboard read stands exactly as it was.
    /// </summary>
    public static class PadInput
    {
        public static IPadInput Device { get; private set; }

        public static void InstallDevice(IPadInput device) => Device = device;

        public static bool Pressed(PadAct act) => Device != null && Device.Pressed(act);
        public static bool Held(PadAct act) => Device != null && Device.Held(act);
        public static bool Released(PadAct act) => Device != null && Device.Released(act);

        public static Vector2 Row => Device != null ? Device.Row : Vector2.zero;
        public static Vector2 Aim => Device != null ? Device.Aim : Vector2.zero;
        public static Vector2 Menu => Device != null ? Device.Menu : Vector2.zero;

        /// <summary>The list push as the keyboard gives it: -1, 0 or +1, past the chooser's own threshold.</summary>
        public static int MenuStep
        {
            get
            {
                float push = GameServices.Config != null ? GameServices.Config.InteractChooserPushThreshold
                                                         : GameConfig.DefaultInteractChooserPushThreshold;
                float y = Menu.y;
                return y >= push ? 1 : y <= -push ? -1 : 0;
            }
        }
    }
}
