using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    public enum RoadMotor { None, Truck, Van, Petrol }

    public interface IRoadEngine
    {
        Vector2 Position { get; }
        RoadMotor Sound { get; }
        bool Paved { get; }
        bool Running { get; }
        bool Moving { get; }
    }

    public static class RoadEngines
    {
        static readonly List<IRoadEngine> Engines = new();
        public static IReadOnlyList<IRoadEngine> All => Engines;
        public static void Register(IRoadEngine engine) => Engines.Add(engine);
        public static void Remove(IRoadEngine engine) => Engines.Remove(engine);
    }
}