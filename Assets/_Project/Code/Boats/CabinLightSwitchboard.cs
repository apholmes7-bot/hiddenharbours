using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>The one cabin-light state a boat has</b>, on her ROOT, and the thing every one of her switches
    /// throws. The helm switch and the door switch are two buttons on this one state; neither holds
    /// anything of its own, so they can never disagree. In co-op the state is the boat's, not a
    /// player's: whoever is aboard and presses a switch changes it for everyone.
    ///
    /// <para><b>Per boat, not per hull.</b> A root can wear several of the player's boats in a session
    /// (a purchase or a swap goes through <see cref="BoatController.SetHull"/>). Each boat keeps her own
    /// setting under her owned-boat key, so swapping away and back finds her lights as she was left.</para>
    ///
    /// <para><b>Change-driven.</b> Nothing here runs per frame: a press sets the state, hands it to the
    /// boat's lights through <see cref="ICabinLightsOutlet"/>, and publishes
    /// <see cref="CabinLightSwitchThrown"/> once. A rebuilt cabin hands it over again.</para>
    ///
    /// <para><b>Saved, for the player's boats.</b> The board on the hull of his fleet writes a press into the
    /// save by boat (<see cref="BoatLightsRows"/>, ADR 0072) and reads it back after a load. Any other
    /// boat's board, and a boat whose switch he never pressed, starts on
    /// <see cref="CabinLightSwitchSetting.Auto"/>.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CabinLightSwitchboard : MonoBehaviour
    {
        private readonly Dictionary<string, CabinLightSwitchSetting> _byBoat =
            new Dictionary<string, CabinLightSwitchSetting>(System.StringComparer.Ordinal);

        private string _boatKey = "";
        private CabinLightSwitchSetting _setting = CabinLightSwitchSetting.Auto;
        private ICabinLightsOutlet _outlet;
        private bool _outletInjected;

        /// <summary>What the switch is set to on the boat she is wearing now.</summary>
        public CabinLightSwitchSetting Setting => _setting;

        /// <summary>The owned-boat key the current setting belongs to ("" before the first cabin is built).</summary>
        public string BoatKey => _boatKey;

        /// <summary>
        /// Hand the board an outlet explicitly (a test, or a lights component that registers itself).
        /// Null returns the board to finding its outlet under its own root.
        /// </summary>
        public void SetOutlet(ICabinLightsOutlet outlet)
        {
            _outlet = outlet;
            _outletInjected = outlet != null;
            Push();
        }

        /// <summary>
        /// Her cabin has been (re)built for the boat with this key. Remembers the old boat's setting,
        /// picks up the new one's (Auto for a boat never pressed), and hands it to the lights.
        /// </summary>
        public void BeginBoat(string boatKey)
        {
            string key = boatKey ?? "";
            if (!string.Equals(key, _boatKey, System.StringComparison.Ordinal))
            {
                if (_boatKey.Length > 0) _byBoat[_boatKey] = _setting;
                _boatKey = key;
                _setting = Kept(key);
            }
            if (!_outletInjected) _outlet = null;   // the lights may have been rebuilt with the hull
            Push();
        }

        /// <summary>
        /// <b>A switch was pressed.</b> Flips the setting by <see cref="CabinLightSwitchRule.Toggled"/>,
        /// hands it to the lights, publishes one <see cref="CabinLightSwitchThrown"/>, and returns
        /// whether the lights are now on.
        /// </summary>
        public bool Throw(string switchId)
        {
            ICabinLightsOutlet outlet = Outlet;
            bool lit = false;
            bool litKnown = outlet != null && outlet.TryReadLit(out lit);
            _setting = CabinLightSwitchRule.Toggled(_setting, litKnown, lit);
            if (_boatKey.Length > 0) _byBoat[_boatKey] = _setting;
            if (IsHis) BoatLightsRows.Write(GameServices.Save?.Current, _boatKey, (int)_setting);
            outlet?.Apply(_setting);

            bool on = _setting == CabinLightSwitchSetting.On;
            EventBus.Publish(new CabinLightSwitchThrown(gameObject.GetEntityId(), switchId, on));
            return on;
        }

        /// <summary>The setting a boat with this key was last left at in this session (Auto if never).</summary>
        public CabinLightSwitchSetting SettingFor(string boatKey)
        {
            string key = boatKey ?? "";
            if (string.Equals(key, _boatKey, System.StringComparison.Ordinal)) return _setting;
            return Kept(key);
        }

        private CabinLightSwitchSetting Kept(string key)
        {
            if (_byBoat.TryGetValue(key, out CabinLightSwitchSetting kept)) return kept;
            return IsHis ? (CabinLightSwitchSetting)BoatLightsRows.Of(GameServices.Save?.Current, key) : CabinLightSwitchSetting.Auto;
        }

        // The hull his fleet wears. A skipper's boat of the same kind has the same key, and is not his.
        private bool IsHis => TryGetComponent(out OwnedFleet _);

        private void OnEnable() => EventBus.Subscribe<GameLoaded>(OnGameLoaded);
        private void OnDisable() => EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);

        /// <summary>Another game: what was pressed in the last one is forgotten and the save's settings hold. Public so
        /// a test can drive it through the same path the bus uses.</summary>
        public void OnGameLoaded(GameLoaded _)
        {
            _byBoat.Clear();
            _setting = Kept(_boatKey);
            Push();
        }

        private ICabinLightsOutlet Outlet
        {
            get
            {
                if (_outlet == null && !_outletInjected) _outlet = CabinLightsOutlet.ForRoot(transform);
                return _outlet;
            }
        }

        private void Push() => Outlet?.Apply(_setting);
    }
}
