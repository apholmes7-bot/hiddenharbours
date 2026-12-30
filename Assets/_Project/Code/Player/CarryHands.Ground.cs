using System;
using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A thing he sets down ashore is where he left it after a load</b> (save v35,
    /// <see cref="SaveData.GroundItems"/>, ADR 0071). The row is written the moment he lets go of it and removed
    /// the moment he takes it up; a can's litres are read again just before a save.
    ///
    /// <para><b>Put back</b> once per thing, when the save, the region he is in or the set of loaded things
    /// changes. A thing whose row names another region waits out of sight until he goes there, so it is never
    /// also at its scene spot. A thing whose own region has not loaded yet is put down as soon as it is there.</para>
    /// </summary>
    public sealed partial class CarryHands
    {
        private static readonly IReadOnlyList<HeldCatchDto> NoCatch = Array.Empty<HeldCatchDto>();

        private SaveData _groundSave;
        private string _groundRegion;
        private int _groundArrivals = -1;
        private Transform _outOfSight;

        private void NoteSetDownAshore(ICarriable thing, Vector2 at, float bearing)
        {
            string region = GameServices.CurrentRegionId;
            if (!(thing is ISavedCarriable saved) || string.IsNullOrEmpty(saved.SaveInstanceId) ||
                string.IsNullOrEmpty(region)) return;
            SavedCarriables.MarkSetDown(saved, true);
            GroundItemRows.Put(GameServices.Save?.Current, RowFor(saved, region, at, bearing));
        }

        private static GroundItemDto RowFor(ISavedCarriable thing, string region, Vector2 at, float bearing)
            => new GroundItemDto
            {
                RegionId = region, KindId = thing.DefId ?? "", InstanceId = thing.SaveInstanceId,
                X = at.x, Y = at.y, Bearing = bearing, Litres = LitresIn(thing),
            };

        // The tool tucked under his arm has no hand to be saved in: after a load it lies at his feet, not back
        // where the region first put it. Afloat there is no ground to name, so there it does go home.
        private void WriteSlungAtHisFeet(SaveData save)
        {
            string region = _groundRegion;   // the region KeepGround last found him in, for this same game
            if (!(Slung is ISavedCarriable slung) || string.IsNullOrEmpty(slung.SaveInstanceId) ||
                string.IsNullOrEmpty(region) || !ReferenceEquals(save, _groundSave)) return;
            Vector2 feet = transform.position;
            if (TryDeckUnderfoot(out _, out _, out _) || !TidalWalkability.IsWalkableNow(feet)) return;
            GroundItemRows.Put(save, RowFor(slung, region, feet, DrawnHeadingDegrees));
        }

        private static void NoteTakenUp(ICarriable thing)
        {
            if (!(thing is ISavedCarriable saved)) return;
            SavedCarriables.MarkSetDown(saved, false);
            GroundItemRows.Remove(GameServices.Save?.Current, saved.SaveInstanceId);
        }

        private static float LitresIn(ISavedCarriable thing)
        {
            if (thing is IHold) return 0f;
            thing.SaveContents(null, out float litres);
            return litres;
        }

        /// <summary>Bring the rows up to date with what stands there now. Public so a test drives it.</summary>
        public void WriteGround(SaveData save)
        {
            if (save?.GroundItems == null) return;
            for (int i = save.GroundItems.Count - 1; i >= 0; i--)
            {
                GroundItemDto row = save.GroundItems[i];
                if (!SavedCarriables.TryGet(row.InstanceId, out ISavedCarriable thing)) continue;
                if (thing.AwayFromItsSpot) save.GroundItems.RemoveAt(i);
                else if (SavedCarriables.IsSetDown(thing)) row.Litres = LitresIn(thing);
            }
            WriteSlungAtHisFeet(save);
        }

        /// <summary>Put back what the save says lies ashore, when something that matters has changed since the
        /// last time. Called once a frame: three compares. Public so a test settles it without a frame.</summary>
        public void KeepGround()
        {
            SaveData save = GameServices.Save?.Current;
            string here = GameServices.CurrentRegionId;
            if (save?.GroundItems == null || string.IsNullOrEmpty(here) || ShellFlow.AtTitle ||
                !ReferenceEquals(GameServices.Hands, this)) return;
            if (ReferenceEquals(save, _groundSave) && _groundArrivals == SavedCarriables.Arrivals &&
                string.Equals(here, _groundRegion, StringComparison.Ordinal)) return;
            if (!ReferenceEquals(save, _groundSave))   // another game: lay everything again
            {
                SavedCarriables.ClearSetDown();
                ForgetLooseCatch();
            }
            _groundSave = save;
            _groundRegion = here;
            _groundArrivals = SavedCarriables.Arrivals;

            for (int i = 0; i < save.GroundItems.Count; i++)
            {
                GroundItemDto row = save.GroundItems[i];
                if (IsLooseCatch(row.InstanceId))
                {
                    if (!LayLooseCatch(save, row, here)) _groundArrivals = -1;   // no fish can be rebuilt yet: ask again
                    continue;
                }
                if (!SavedCarriables.TryGet(row.InstanceId, out ISavedCarriable thing) || thing.Transform == null ||
                    thing.AwayFromItsSpot || SavedCarriables.IsSetDown(thing)) continue;
                if (string.Equals(row.RegionId, here, StringComparison.Ordinal)) LayBack(thing, row);
                else if (thing.Transform.parent != OutOfSight)
                    thing.Transform.SetParent(OutOfSight, worldPositionStays: true);
            }
        }

        private void LayBack(ISavedCarriable thing, GroundItemDto row)
        {
            Transform parent = thing.Transform.parent;
            if (parent == null || !parent.gameObject.activeInHierarchy)
            {
                thing.Transform.SetParent(null, worldPositionStays: true);
                LeaveInThisRegion(thing.Transform.gameObject);
            }
            thing.Transform.position = new Vector3(row.X, row.Y, thing.Transform.position.z);
            if (!(thing is IHold)) thing.LoadContents(NoCatch, row.Litres);
            if (thing is ILaidFlatItem laid) laid.LayFlat(row.Bearing);
            SavedCarriables.MarkSetDown(thing, true);
        }

        private Transform OutOfSight
        {
            get
            {
                if (_outOfSight != null) return _outOfSight;
                var go = new GameObject("Things left in another region");
                go.SetActive(false);
                go.transform.SetParent(transform, false);
                return _outOfSight = go.transform;
            }
        }
    }
}
