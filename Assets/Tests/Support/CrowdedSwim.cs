using System.Reflection;
using HiddenHarbours.Environment;
using UnityEngine;

namespace HiddenHarbours.Tests.Support
{
    /// <summary>The St Peters porpoises with two groups on every lap. The game's own place brings one
    /// group one lap in three, too seldom for a test that needs animals in view. Only how often they
    /// come differs. The way, the marks and the species are the game's own.</summary>
    public static class CrowdedSwim
    {
        static SwimPlaceDef _place;

        public static SwimPlaceDef Place
        {
            get
            {
                if (_place != null) return _place;
                var live = Resources.Load<SwimPlaceDef>("SeaMammals/StPetersSwim");
                _place = Object.Instantiate(live);
                _place.hideFlags = HideFlags.HideAndDontSave;
                _place.LapShare = 1;
                _place.Groups = new[]
                {
                    live.Groups[0],
                    new SwimGroup { Id = "group.past_the_island.b", Phase = .5, Side = -1 }
                };
                return _place;
            }
        }

        /// <summary>A second host for this place. The caller puts the game's own to sleep and destroys this one.</summary>
        public static SeaMammalHost Host(SwimPlaceDef place)
        {
            var host = new GameObject("Crowded swimmers") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<SeaMammalHost>();
            typeof(SeaMammalHost).GetMethod("Build", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(host, new object[] { place });
            return host;
        }
    }
}
