namespace HiddenHarbours.Core
{
    /// <summary>The yes/no notes a loop leaves in the save, all under its own id. The talk's data names them by the same words.</summary>
    public static class LoopNotes
    {
        /// <summary>Somebody has told the player about it.</summary>
        public static string Told(string loopId) => loopId + ".told";
        /// <summary>The first prize has been handed over.</summary>
        public static string TinHen(string loopId) => loopId + ".tin_hen";
        /// <summary>Every posted time of one machine has been beaten in one lap.</summary>
        public static string Won(string loopId) => loopId + ".won";
        /// <summary>The last lap beat nobody.</summary>
        public static string Slow(string loopId) => loopId + ".slow";
        /// <summary>A lap was finished on this machine.</summary>
        public static string Rode(string loopId, string vehicleId) => loopId + ".rode." + vehicleId;
    }
}
