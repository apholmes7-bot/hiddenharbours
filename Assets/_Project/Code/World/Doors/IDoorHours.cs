namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Whether a building lets the player in from outside right now</b>: a shop or a tavern's opening hours. A
    /// <see cref="DoorLeaf"/> asks the one beside it (on the same building); with none, the door is always open to
    /// him. Whoever is already inside may always leave, and villagers keep their own days, so it is asked about
    /// the player outside alone.
    /// </summary>
    public interface IDoorHours
    {
        /// <summary>True while the player outside may come in.</summary>
        bool LetsInFromOutside { get; }
    }
}
