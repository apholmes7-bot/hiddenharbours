namespace HiddenHarbours.World
{
    /// <summary>The local map's own words, in one place. Names of places are not here: they are read from the
    /// places' own data.</summary>
    public static class LocalMapStrings
    {
        /// <summary>Written beside each small drawing in the map's key; nothing for one that needs no line there.</summary>
        public static string Kind(LocalPlaceKind kind) => kind switch
        {
            LocalPlaceKind.Store => "store",
            LocalPlaceKind.Buyer => "buys fish",
            LocalPlaceKind.Tavern => "tavern",
            LocalPlaceKind.Hall => "hall",
            LocalPlaceKind.BoatYard => "boat yard",
            LocalPlaceKind.Fuel => "fuel",
            LocalPlaceKind.Post => "post",
            LocalPlaceKind.Church => "church",
            LocalPlaceKind.Light => "light",
            LocalPlaceKind.Washroom => "washroom",
            LocalPlaceKind.Bed => "your bed",
            LocalPlaceKind.School => "school",
            LocalPlaceKind.Wharf => "wharf",
            LocalPlaceKind.Works => "works",
            LocalPlaceKind.PhotoStudio => "photographs",
            LocalPlaceKind.Ruin => "",      // its name says it
            LocalPlaceKind.Meals => "meals",
            LocalPlaceKind.Office => "office",
            LocalPlaceKind.Camp => "campground",
            LocalPlaceKind.Lodging => "rooms",
            LocalPlaceKind.Golf => "golf",
            _ => "house",
        };

        /// <summary>A buyer who stands apart from any store and has no name of his own in data.</summary>
        public const string FishBuyer = "Fish buyer";
    }
}
