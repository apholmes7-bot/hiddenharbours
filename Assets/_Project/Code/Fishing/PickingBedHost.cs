using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// <b>The shore's picking beds</b>: one small scene object listing the bed Defs that belong on this
    /// shore. On wake it stands one <see cref="PickingBedSite"/> per bed at the bed's authored position (its
    /// own local frame is the region frame), each drawing the bed's own state art (full, part picked, bare;
    /// <see cref="PickingBedDef.FullSprite"/>) or, without it, the stand-in marker sprite. The scene therefore
    /// carries one host and a list of Def references, never a bed: moving a bed, retuning it or adding one is
    /// a Def edit (rule 2), and the scene patch that places the host never needs to run again for it.
    ///
    /// <para><b>Idempotent.</b> <see cref="Build"/> reuses a child already named for a bed id, so calling it
    /// twice (or after a domain reload) does not stand a second bed. A Def that is invalid content or repeats
    /// an id already built is skipped and logged once, never thrown.</para>
    ///
    /// <para><b>Saving (v30).</b> Pick history lives in <see cref="PickingBedRegistry"/>. It cannot be
    /// recomputed from (world seed, game time): which shellfish he took, and when, is a player choice. So it is
    /// saved, one <see cref="PickingBedRow"/> per bed with picks still regrowing. This host is the registry's
    /// link to the save: it lists its shore's beds (<see cref="PickingBedRegistry.Declare"/>), hands the
    /// registry the loaded save on <see cref="GameLoaded"/> (and on waking, for a shore loaded after the game was
    /// entered), and writes the rows on the save's snapshot edge. Each kept pick also writes them
    /// (<see cref="PickingBedSite"/>), so a save made while this shore is not loaded still holds them.</para>
    /// </summary>
    public sealed class PickingBedHost : MonoBehaviour
    {
        [Tooltip("The bed Defs on this shore. Each bed's Position is in this object's local (region) frame.")]
        [SerializeField] private PickingBedDef[] _beds = Array.Empty<PickingBedDef>();

        private readonly List<PickingBedSite> _sites = new();

        /// <summary>The beds this host lists.</summary>
        public IReadOnlyList<PickingBedDef> Beds => _beds;

        /// <summary>The sites stood so far.</summary>
        public IReadOnlyList<PickingBedSite> Sites => _sites;

        /// <summary>Wire the host in one call (tests / tools), then build.</summary>
        public void Configure(PickingBedDef[] beds)
        {
            _beds = beds ?? Array.Empty<PickingBedDef>();
            Build();
        }

        private void Awake() => Build();

        private void OnEnable()
        {
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<SaveSnapshotting>(OnSaveSnapshotting);
            // A shore loaded after the game was entered: the beds take their rows from the save in play.
            PickingBedRegistry.EnsureLoadedFrom(GameServices.Save?.Current);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<SaveSnapshotting>(OnSaveSnapshotting);
        }

        /// <summary>A loaded game's beds are the save's: every live bed is forgotten and each bed takes its saved
        /// row back on its first ask. No save (or no row for a bed) means full.</summary>
        public void OnGameLoaded(GameLoaded _) => PickingBedRegistry.LoadFrom(GameServices.Save?.Current);

        /// <summary>Just before a save is written: the beds' rows into it.</summary>
        public void OnSaveSnapshotting(SaveSnapshotting _) => PickingBedSite.WriteBedsToSave();

        /// <summary>Stand one site per valid, distinct bed. Safe to call again.</summary>
        public void Build()
        {
            PickingBedRegistry.Declare(_beds);
            _sites.Clear();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (PickingBedDef bed in _beds)
            {
                if (bed == null || !bed.HasValidTuning)
                {
                    Debug.LogWarning($"[PickingBedHost] {name}: skipped a missing or invalid bed Def.", this);
                    continue;
                }
                if (!ids.Add(bed.Id))
                {
                    Debug.LogWarning($"[PickingBedHost] {name}: {bed.Id} is listed twice; built once.", this);
                    continue;
                }
                _sites.Add(SiteFor(bed));
            }
        }

        private PickingBedSite SiteFor(PickingBedDef bed)
        {
            Transform child = transform.Find(bed.Id);
            GameObject go = child != null ? child.gameObject : new GameObject(bed.Id);
            if (child == null) go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(bed.Position.x, bed.Position.y, 0f);
            // Bed art is drawn at its own pixel size (one pixel size on screen); the marker scale sizes the stand-in.
            float scale = bed.MarkerDrawScale;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer marker = null;
            if (bed.HasMarker)
            {
                marker = go.GetComponent<SpriteRenderer>();
                if (marker == null) marker = go.AddComponent<SpriteRenderer>();
                // The full picture to start; the site swaps in the state for the stock left (or the stand-in).
                marker.sprite = bed.LookSpriteFor(PickingBedLookState.Full);
                if (bed.MarkerMaterial != null) marker.sharedMaterial = bed.MarkerMaterial;
                marker.sortingOrder = bed.MarkerSortingOrderCovered;
            }

            PickingBedSite site = go.GetComponent<PickingBedSite>();
            if (site == null) site = go.AddComponent<PickingBedSite>();
            site.Configure(bed, marker);
            return site;
        }
    }
}
