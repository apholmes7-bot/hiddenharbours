using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// The drawn pictures of one thing: the same thing in each of its states, from each of its eight sides.
    /// Every picture hangs by the middle of the thing's squares, on the ground. Filled in by the art import.
    /// </summary>
    [Serializable]
    public sealed class LotPicture
    {
        [Serializable]
        public sealed class State
        {
            public string Name;
            [Tooltip("Eight sides, clockwise, the first as seen from behind; or one picture for every side.")]
            public Sprite[] Cells = Array.Empty<Sprite>();
            [Tooltip("What shines at night, laid out like the sheet of colours.")]
            public Texture2D Shines;

            public Sprite Cell(int cell) => Cells[Cells.Length == 1 ? 0 : cell];
        }

        public List<State> States = new List<State>();
        [Tooltip("A lamp on it, in metres from its middle as it faces the watcher: right, away and up.")]
        public Vector3 Lamp;
        [Tooltip("How far that lamp shines on the ground, in metres. 0: no lamp.")]
        [Min(0f)] public float LampReach;

        public bool IsDrawn => States.Count > 0;

        /// <summary>The state by its name, or the first one.</summary>
        public State Find(string name)
        {
            for (int i = 0; i < States.Count; i++) if (States[i].Name == name) return States[i];
            return States[0];
        }

        public bool Has(string name)
        {
            for (int i = 0; i < States.Count; i++) if (States[i].Name == name) return true;
            return false;
        }
    }
}
