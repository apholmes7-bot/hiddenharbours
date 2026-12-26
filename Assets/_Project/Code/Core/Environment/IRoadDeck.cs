namespace HiddenHarbours.Core
{
    /// <summary>
    /// A standable surface a road runs over: a road bridge's deck. Wheeled things treat it as road, where
    /// a float, a gangway or a plank walk (a plain <see cref="IStandableSurface"/>) stays closed to them.
    /// A marker, so nothing a vehicle could not use before becomes a road by being walkable.
    /// </summary>
    public interface IRoadDeck : IStandableSurface { }
}
