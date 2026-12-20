namespace HiddenHarbours.Core
{
    public enum WeatherOutfit { Ordinary, Winter, Rain }

    /// <summary>A regional snow or weather service can supply this reading instead.</summary>
    public interface IAttireWeather
    {
        bool Cold { get; }
        bool Raining { get; }
    }

    public interface IFigureShelter
    {
        bool Indoors { get; }
    }

    public static class WeatherAttire
    {
        // VisibleRain is the rain emitter's deterministic weather reading including local squalls.
        sealed class CalendarWeather : IAttireWeather
        {
            public bool Cold => GameServices.Clock?.Season == Season.HardWinter;
            public bool Raining => VisibleRain.Intensity01 > 0f;
        }

        static readonly IAttireWeather Default = new CalendarWeather();

        public static WeatherOutfit Choose(bool indoors, IAttireWeather weather = null)
        {
            if (indoors) return WeatherOutfit.Ordinary;
            weather ??= GameServices.AttireWeather ?? Default;
            if (weather.Raining) return WeatherOutfit.Rain;
            return weather.Cold ? WeatherOutfit.Winter : WeatherOutfit.Ordinary;
        }
    }
}
