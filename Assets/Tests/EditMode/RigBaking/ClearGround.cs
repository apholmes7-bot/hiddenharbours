using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// For fixtures that render a hull or figure on a clear background and count what has alpha. The calm mirror marks
    /// the ground by setting the alpha of every game camera's background to one half, and it is on by default, with no
    /// config too: the whole empty frame would count as drawn. Only the mirror is held off.
    /// </summary>
    static class ClearGround
    {
        /// <summary>The default config with the calm mirror off. The fixture puts it on <see cref="GameServices.Config"/>
        /// in its SetUp, and puts the old one back and destroys this one in its TearDown.</summary>
        internal static GameConfig NewConfig()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.WaterMirrorStrength = 0f;
            return config;
        }
    }
}
