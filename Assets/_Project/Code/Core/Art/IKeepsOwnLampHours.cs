namespace HiddenHarbours.Core
{
    /// <summary>
    /// A marker for a building that decides WHEN its own lamps are lit (the tavern's opening hours). Its fixed
    /// lamps keep the one shared dusk ramp and do not take a staggered turn of their own on top of its hours
    /// (the village's dusk stagger lives in Art; a lamp there looks up for this, and a feature module that may
    /// not name Art implements it). Visual only: nothing is simulated or saved.
    /// </summary>
    public interface IKeepsOwnLampHours
    {
    }
}
