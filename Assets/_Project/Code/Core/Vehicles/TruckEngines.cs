using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    public interface ITruckEngine
    {
        Vector2 Position { get; }
        bool Running { get; }
        bool Moving { get; }
    }

    public static class TruckEngines
    {
        static readonly List<ITruckEngine> Engines = new();
        public static IReadOnlyList<ITruckEngine> All => Engines;
        public static void Register(ITruckEngine engine) => Engines.Add(engine);
        public static void Remove(ITruckEngine engine) => Engines.Remove(engine);
    }
}