using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One thing a neighbour tells the player, or hands them, a single time: when it is due, the words, and the yes/no
    /// note it leaves. The note is the whole of its state.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/NPC/Say Once", fileName = "SayOnce")]
    public sealed class SayOnceDef : ScriptableObject
    {
        public const string ResourcesFolder = "SayOnce";

        [Tooltip("Stable id, append-only (say_once.snake_case).")]
        public string Id = "say_once.example";
        [Tooltip("Who says it (npc.snake_case).")]
        public string NpcId = "";
        [Tooltip("Not before this day; 1 is the first.")]
        [Min(1)] public int FromDay = 1;
        [Tooltip("Notes that must all be set.")]
        public string[] NeedsFlags = Array.Empty<string>();
        [Tooltip("Notes that make it out of date: any one of them.")]
        public string[] UnlessFlags = Array.Empty<string>();
        [Tooltip("When more than one is due, the lowest is said; the next one waits for the next talk.")]
        public int Order;
        [Tooltip("Set when it has been heard to its end. Never said again after that.")]
        public string HeardFlag = "";
        [Tooltip("Said after their own words.")]
        public string[] Lines = Array.Empty<string>();

        [Header("What comes with it")]
        [Min(0)] public int Coins;
        [Tooltip("A note on the screen as it is handed over. Empty: none.")]
        public string Notice = "";
    }
}
