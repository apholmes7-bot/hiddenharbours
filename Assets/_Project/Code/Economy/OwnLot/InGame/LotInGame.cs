using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// <b>Opens the lots of the region he is in</b>, while <see cref="GameConfig.CamperLotInGame"/> is on. Off, it loads
    /// nothing and the game is as it was. The scene is never written to. A
    /// game that is loaded has its lot from the save (<see cref="LotHere"/>).
    /// </summary>
    public sealed class LotInGame : MonoBehaviour
    {
        private readonly Dictionary<LotPlaceDef, LotHere> _open = new Dictionary<LotPlaceDef, LotHere>();
        private LotPlaceDef[] _places;
        private string _standing, _region;   // the region now standing in the world, and the one the lots were opened for

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var go = new GameObject("[LotInGame]");
            DontDestroyOnLoad(go);
            go.AddComponent<LotInGame>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<RegionReported>(OnRegionReported);
            EventBus.Subscribe<SleepReachedMorning>(OnMorning);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<RegionReported>(OnRegionReported);
            EventBus.Unsubscribe<SleepReachedMorning>(OnMorning);
            CloseAll();
        }

        private void OnGameLoaded(GameLoaded _) => CloseAll();
        // At once, so that the meadow of a region just standing up is grown with the lot already laid out.
        private void OnRegionReported(RegionReported now) { _standing = now.RegionId; OpenWhatIsHere(); }

        private void Update() => OpenWhatIsHere();

        private void OnMorning(SleepReachedMorning _)
        {
            if (_open.Count == 0) return;   // switched off, or no lot seen yet: it is given when it opens
            foreach (LotPlaceDef place in _places) Give(place, GameServices.Save);
        }

        /// <summary>A lot that is given is his once he has slept a night anywhere. Nothing is paid and nothing said here.</summary>
        public static bool Give(LotPlaceDef place, ISaveService save)
            => place.GivenAfterFirstNight && RestLocker.Anchor(save?.Current).IsSet && HomeDeeds.Grant(save, place.Home);

        private void OpenWhatIsHere()
        {
            GameConfig config = GameServices.Config;
            bool wanted = config != null && config.CamperLotInGame;
            // Its pictures are read once, behind the title, while the island is still being loaded there.
            if (wanted && _standing != null && _places == null) _places = Resources.LoadAll<LotPlaceDef>(LotPlaceDef.ResourcesFolder);
            bool on = wanted && GameServices.Clock != null && !ShellFlow.AtTitle;
            string region = _standing;
            if (!on) { if (_open.Count > 0) CloseAll(); return; }
            if (region == null || string.Equals(region, _region, StringComparison.Ordinal)) return;
            _region = region;
            foreach (LotPlaceDef place in _places)
            {
                bool here = string.Equals(place.Region, region, StringComparison.Ordinal);
                if (_open.TryGetValue(place, out LotHere lot)) { if (lot.gameObject.activeSelf != here) lot.gameObject.SetActive(here); }
                else if (here) { Give(place, GameServices.Save); _open[place] = LotHere.Open(place, transform); }
            }
        }

        private void CloseAll()
        {
            foreach (LotHere lot in _open.Values)
            {
                if (lot == null) continue;
                lot.gameObject.SetActive(false);
                Destroy(lot.gameObject);
            }
            _open.Clear();
            _region = null;
        }

        /// <summary>The lot open at a place, or null.</summary>
        public LotHere At(string placeId)
        {
            foreach (KeyValuePair<LotPlaceDef, LotHere> it in _open) if (it.Key.Id == placeId) return it.Value;
            return null;
        }
    }
}
