using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>What the drawn pages are made from</b>: the authored animals, how-tos and tide page, and the running
    /// game's save, camera and sea. Everything is asked again each time the book is opened, so a page is never
    /// behind the game.
    /// </summary>
    public sealed class NotebookPageSource
    {
        public const string AnimalsFolder = "NotebookAnimals";
        public const string HowToFolder = "NotebookHowTo";
        public const string TidePageKey = NotebookContentSource.NotebookPagesFolder + "/TidePage";

        public IReadOnlyList<NotebookAnimalDef> Animals = Array.Empty<NotebookAnimalDef>();
        public IReadOnlyList<NotebookHowToDef> HowTos = Array.Empty<NotebookHowToDef>();
        public NotebookTidePageDef TidePage;
        public Func<SaveData> Save = () => null;
        public Func<PhotoCameraDef> Camera = () => null;
        public Func<NotebookSea> Sea = () => null;

        /// <summary>The clock, read every frame the tide page is open.</summary>
        public Func<double> Seconds = () => 0d;
        public Func<float> LengthCoefficient = () => GameConfig.DefaultFishLengthPerKgCubeRootMeters;
        public Func<float> SecondsPerDay = () => GameConfig.DefaultSecondsPerDay;

        /// <summary>Which regions' maps are in the book; the only place that decides it.</summary>
        public ILocalMapRegions Reached = new PresentRegionOnly();
        public Func<string, LocalMapDef> Map = _ => null;
        /// <summary>Where she is as the map knows it; the book sets it to its own.</summary>
        public Func<LocalMapSpot> Spot = () => default;

        /// <summary>The shipped pages over the running game.</summary>
        public static NotebookPageSource Game()
        {
            NotebookTidePageDef tide = Resources.Load<NotebookTidePageDef>(TidePageKey);
            return new NotebookPageSource
            {
                Animals = Sorted(Resources.LoadAll<NotebookAnimalDef>(AnimalsFolder), a => a.Order, a => a.Id),
                HowTos = Sorted(Resources.LoadAll<NotebookHowToDef>(HowToFolder), h => h.Order, h => h.Id),
                TidePage = tide != null ? tide : null,
                Save = () => GameServices.Save?.Current,
                Camera = PhotoCameraDef.Load,
                Sea = SeaNow,
                Seconds = () => GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0d,
                LengthCoefficient = () => GameServices.FishLengthPerKgCubeRootMeters,
                SecondsPerDay = () => GameServices.SecondsPerDay,
                Reached = new ReachedRegions(NotebookContentSource.Flags(), MappedRegions()),
                Map = region => Resources.Load<LocalMapDef>(LocalMapDef.KeyFor(region)),
            };
        }

        private static IReadOnlyList<string> MappedRegions()
        {
            LocalMapDef[] maps = Resources.LoadAll<LocalMapDef>(LocalMapDef.ResourcesFolder);
            Array.Sort(maps, (a, b) => string.CompareOrdinal(a.Title, b.Title));
            return Array.ConvertAll(maps, m => m.RegionId);
        }

        private static NotebookSea SeaNow()
        {
            IGameClock clock = GameServices.Clock;
            IEnvironmentService sea = GameServices.Environment;
            if (clock == null || sea == null) return null;
            TideProfile here = sea.ActiveTideProfile;
            return new NotebookSea(sea.TideHeightAt, clock.TotalSeconds, GameServices.SecondsPerDay, here.MeanLevel,
                                   here.Amplitude, GameServices.TideTable);
        }

        /// <summary>
        /// The book's tabs with the drawn pages in them. CATCH, SEEN, PHOTO, TIDE and HOW are drawn; what was
        /// written on a tab before stays in the book, after the drawings (the tide's reading lesson behind the
        /// tide, the gear lessons behind the how-tos). While she has last stood ashore in a region without a paper map there is no MAP tab.
        /// </summary>
        public List<NotebookTab> Weave(IReadOnlyList<NotebookTab> written, IReadOnlyList<CaughtSpeciesEntry> caught,
                                       IReadOnlyList<NotebookPhotoEntry> photos, NotebookFit fit)
        {
            var tabs = new List<NotebookTab>();
            var lessons = new List<NotebookBlock>();
            var tideNotes = new List<NotebookBlock>();
            foreach (NotebookTab tab in written)
            {
                if (tab.Kind == NotebookPageKind.Caught || tab.Kind == NotebookPageKind.Photos) continue;
                if (tab.Kind == NotebookPageKind.Knowledge)
                    (tab.Key == NotebookContent.TabTide ? tideNotes : lessons).AddRange(tab.Blocks);
                else tabs.Add(tab);
            }

            SaveData save = Save();
            int cols = fit.Cols, lines = fit.Lines;
            float coefficient = LengthCoefficient(), secondsPerDay = SecondsPerDay();

            // The map of the shore she last stood on is the one that opens; where that region has none, there is no tab.
            string shore = Spot().Region;
            List<LocalMapView> maps = LocalMapPages.Views(Reached.Reached(shore), Map, fit);
            if (maps.Exists(m => m.Map.RegionId == shore))
                tabs.Add(new NotebookTab(NotebookContent.TabMap, NotebookPageStrings.TabMap, NotebookPageKind.Map, null,
                                         () => LocalMapPages.Draw(maps, cols, lines),
                                         () => LocalMapPages.OpensAt(maps, Spot())));

            if (Sea() != null || tideNotes.Count > 0)
                tabs.Add(new NotebookTab(NotebookContent.TabTide, NotebookPageStrings.TabTide, NotebookPageKind.Tide,
                                         tideNotes, () =>
                                         {
                                             NotebookSea sea = Sea();
                                             return sea != null ? NotebookTidePage.Draw(sea, TidePage, cols, lines) : null;
                                         }));

            List<NotebookMet> catches = NotebookFieldGuide.Catches(caught, Animals);
            tabs.Add(new NotebookTab(NotebookContent.TabCaught, NotebookContent.LabelCaught, NotebookPageKind.Caught, null,
                                     () => NotebookFieldGuide.Draw(catches, coefficient, cols, lines)));

            PhotoCameraDef camera = Camera();
            List<NotebookMet> sightings = NotebookFieldGuide.Sightings(save, SavePlayerKeys.Local, camera, secondsPerDay, Animals);
            if (sightings.Count > 0)
                tabs.Add(new NotebookTab(NotebookContent.TabSeen, NotebookPageStrings.TabSeen, NotebookPageKind.Seen, null,
                                         () => NotebookFieldGuide.Draw(sightings, coefficient, cols, lines)));

            if (photos != null && photos.Count > 0 && camera != null)
                tabs.Add(new NotebookTab(NotebookContent.TabPhotos, NotebookContent.LabelPhotos, NotebookPageKind.Photos, null,
                                         () => NotebookAlbumPages.Draw(photos, camera.ThumbnailWidthPx,
                                                                       camera.ThumbnailHeightPx, cols, lines)));

            var known = new List<NotebookHowToDef>();
            foreach (NotebookHowToDef page in HowTos)
                if (page != null && page.IsKnown(save)) known.Add(page);
            if (known.Count > 0 || lessons.Count > 0)
            {
                int first = tabs.FindIndex(t => NotebookTabGroups.GroupOf(t) == NotebookTabGroups.Mine);
                tabs.Insert(first < 0 ? tabs.Count : first,
                            new NotebookTab(NotebookContent.TabHow, NotebookPageStrings.TabHow, NotebookPageKind.HowTo, lessons,
                                            () => NotebookHowToPages.Draw(known, cols, lines)));
            }
            return tabs;
        }

        private static List<T> Sorted<T>(T[] loaded, Func<T, int> order, Func<T, string> id) where T : UnityEngine.Object
        {
            var list = new List<T>();
            foreach (T item in loaded) if (item != null) list.Add(item);
            list.Sort((a, b) =>
            {
                int by = order(a).CompareTo(order(b));
                return by != 0 ? by : string.CompareOrdinal(id(a), id(b));
            });
            return list;
        }
    }
}
