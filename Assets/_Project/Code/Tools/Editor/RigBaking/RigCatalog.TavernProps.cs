using System.Collections.Generic;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class RigCatalog
    {
        /// <summary>
        /// The tavern's hand props (rig 12's tavern-life clips, 2026-12): mugs, glasses, cloth, jug, bottle, the
        /// band's instruments and the cards, each a piece in the held-prop contract (<c>TavernProps.held</c>). The
        /// file draws nothing and has no camera, so it is painted by rig 12's painter: rig 12 is its prerequisite,
        /// and the held bake reads the cell, scale, elevation and light off <c>CharacterIso12</c>
        /// (<see cref="RigMeshSymbols.Reconstructions"/>, the tavernProps entry). Not directional: the convention
        /// is rig 12's, and a held mesh turns with the figure that holds it.
        /// </summary>
        [RigContribution]
        static IEnumerable<KeyValuePair<string, RigEntry>> TavernPropsRigs() =>
            new RigRegistration
            {
                [HeldPropFleet.TavernPropsRigKey] = new RigEntry(
                    $"{RigFolder}/character/rig12-tavern-clips/Art/tavernProps.js", "TavernProps",
                    AzimuthConvention.Clockwise, prerequisites: new[] { "characterRig12" }),
            };
    }
}
