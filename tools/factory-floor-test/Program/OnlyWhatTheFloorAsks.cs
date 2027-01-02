namespace HiddenHarbours.Core
{
    /// <summary>Stands in for the game's services: the reference body's strength, and no volume settings.</summary>
    public static class GameServices
    {
        public static StrengthSettings StrengthSettings => StrengthSettings.Default;
        public static IAudioMix AudioMix => null;
    }
}
