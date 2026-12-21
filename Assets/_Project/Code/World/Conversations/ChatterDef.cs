using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    public enum ChatterPlace { Any, Tavern, Store, Wharf, Flats, Green, Doorstep }
    public enum ChatterActivity { Any, Seated, Digging, Closing, Working, OffDuty }
    public enum ChatterWeather { Any, Quiet, Blowing }

    [System.Serializable]
    public struct ChatterLine
    {
        public string Words;
        public ChatterIcon Icon;

        public bool Valid()
        {
            if (Icon != ChatterIcon.None)
                return System.Enum.IsDefined(typeof(ChatterIcon), Icon) && string.IsNullOrEmpty(Words);
            if (string.IsNullOrWhiteSpace(Words) || Words.Length > 16) return false;
            string[] words = Words.Split(' ');
            if (words.Length > 3) return false;
            foreach (string word in words)
                if (word.Length == 0 || word.Length > 9) return false;
            foreach (char c in Words)
                if (c < ' ' || c > '~') return false;
            return true;
        }
    }

    // One subject and its natural answer. Restrictions apply to the opening speaker.
    [CreateAssetMenu(menuName = "Hidden Harbours/Chatter")]
    public sealed class ChatterDef : ScriptableObject
    {
        public string Id;
        public ChatterLine Opening, Answer;
        [Tooltip("Empty lets anyone ask. Otherwise use the speaker's npc id.")]
        public string Speaker;
        public ChatterPlace Place;
        public ChatterActivity Activity;
        public ChatterWeather Weather;
        public bool Seasonal;
        public Season Season;
        [Range(0, 24)] public float FromHour, UntilHour = 24;

        public bool Fits(string npc, ChatterPlace place, ChatterActivity activity,
                         float hour, Season season, SeaState sea)
        {
            return (string.IsNullOrEmpty(Speaker) || Speaker == npc)
                && (Place == ChatterPlace.Any || Place == place)
                && (Activity == ChatterActivity.Any || Activity == activity)
                && hour >= FromHour && hour < UntilHour && (!Seasonal || Season == season)
                && (Weather == ChatterWeather.Any ||
                    (Weather == ChatterWeather.Quiet ? sea <= SeaState.Calm : sea >= SeaState.Lively));
        }
    }
}
