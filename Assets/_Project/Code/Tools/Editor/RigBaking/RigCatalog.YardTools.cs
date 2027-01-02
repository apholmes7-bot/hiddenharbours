using System.Collections.Generic;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class RigCatalog
    {
        /// <summary>
        /// Rig 13's yard things (<c>YardProps</c>, a props file without a camera) and three of its tools behind the
        /// held-prop contract (<c>YardTools.held</c>), painted by rig 13 as the tavern's hand props are.
        /// </summary>
        [RigContribution]
        static IEnumerable<KeyValuePair<string, RigEntry>> YardToolRigs() =>
            new RigRegistration
            {
                ["yardProps"] = new RigEntry(
                    $"{RigFolder}/character/rig13/Art/yardProps.js", "YardProps",
                    AzimuthConvention.Clockwise, prerequisites: new[] { "characterRig13" }),
                ["yardTools"] = new RigEntry(
                    $"{RigFolder}/character/rig13-yard-tools/Art/yardTools.js", "YardTools",
                    AzimuthConvention.Clockwise, prerequisites: new[] { "characterRig13", "yardProps" }),
            };
    }
}
