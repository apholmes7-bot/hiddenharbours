using HiddenHarbours.Vehicles;
using UnityEngine;

/// <summary>What the program rides: made by its build step and packed into it.</summary>
public sealed class DirtLoopChoices : ScriptableObject
{
    public const string Name = "DirtLoopChoices";
    public DirtLoopDef Loop;
}
