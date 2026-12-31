using HiddenHarbours.Vehicles;
using UnityEngine;

/// <summary>What the program rides: made by its build step and packed into it.</summary>
public sealed class DirtLoopChoices : ScriptableObject
{
    public const string Name = "DirtLoopChoices";
    public DirtLoopDef Loop;
    public VehicleSlideDef[] Slides;
    public VehicleJumpDef[] Jumps;
    /// <summary>What the third slide setting asks for, against the first.</summary>
    public float Stronger = 1.5f;
    /// <summary>How hard the shown rain falls when the ground is set wet.</summary>
    public float WetRain = 0.6f;
    /// <summary>How much wider and longer its streaks are than ordinary rain, which is under a pixel wide.</summary>
    public Vector2 WetStreaks = new Vector2(10f, 1.8f);
}
