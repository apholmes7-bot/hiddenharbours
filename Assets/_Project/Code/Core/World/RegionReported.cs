namespace HiddenHarbours.Core
{
    /// <summary>The region now standing in the world, said by its anchor each time it is switched on. For a service
    /// that is carried from region to region and must know which place it is answering for.</summary>
    public readonly struct RegionReported
    {
        public readonly string RegionId;
        public RegionReported(string regionId) { RegionId = regionId; }
    }
}
