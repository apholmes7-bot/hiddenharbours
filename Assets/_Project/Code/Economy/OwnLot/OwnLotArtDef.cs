using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// The drawn pictures of a lot that belong to no single thing on it: grass, string, marks, people, hens, what
    /// hands carry, and the ground. What a thing itself looks like is on its own definition.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lot/Lot pictures")]
    public sealed class OwnLotArtDef : ScriptableObject
    {
        /// <summary>One movement: eight ways round, the first away from the watcher, then clockwise.</summary>
        [Serializable]
        public sealed class Clip
        {
            public string Name;
            public Sprite[] Cells = Array.Empty<Sprite>();
            [Min(0.01f)] public float FrameSeconds = 0.1f;
            [Tooltip("The frame in which the hand touches.")]
            [Min(0)] public int Touch;
            [Tooltip("A tool drawn with it, frame by frame, or empty.")]
            public Sprite[] Tool = Array.Empty<Sprite>();

            public int Frames => Cells.Length / 8;
            public Sprite Cell(int way, int frame) => Cells[way * Frames + frame];
        }

        [Serializable]
        public sealed class Person
        {
            public string Name;
            public List<Clip> Clips = new List<Clip>();

            public Clip Find(string clip)
            {
                for (int i = 0; i < Clips.Count; i++) if (Clips[i].Name == clip) return Clips[i];
                return Clips[0];
            }
        }

        [Serializable]
        public sealed class Load
        {
            public LotGoods Goods;
            public Sprite[] Cells = Array.Empty<Sprite>();
            [Tooltip("Pulled along the ground behind, not carried.")]
            public bool Dragged;
            [Tooltip("How high its under side is held and how far ahead, in metres. 0: where the hands usually are.")]
            [Min(0f)] public float High, Out;
            [Tooltip("The same thing rolled along: eight ways, each with its turns. Empty: it is never rolled.")]
            public Sprite[] Rolled = Array.Empty<Sprite>();

            public Sprite Cell(int way) => Cells[Cells.Length == 1 ? 0 : way];
        }

        [Serializable]
        public struct Scenery
        {
            [Tooltip("Where it grows, in squares from the lot's back left corner. Outside the lot.")]
            public Vector2 At;
            public Sprite Picture;
        }

        [Serializable]
        public sealed class Hour
        {
            [Range(0f, 24f)] public float At;
            [Tooltip("What the light does to every colour. More than 1 brightens.")]
            public Vector3 Light = Vector3.one;
            [Range(0f, 1f)] public float Lamps;
        }

        [Tooltip("Stable id, ownlotart.snake_case. Never changed once used.")]
        public string Id;
        [TextArea(6, 14)] public string Card;

        [Header("Ground and light")]
        public Shader Things;
        public Shader Ground;
        public Texture2D GroundPicture, PathPicture;
        [Tooltip("Metres covered by one ground picture.")]
        [Min(0.1f)] public float GroundMetres = 8f;
        [Min(0f)] public float PathHalfWidth = 0.5f, LaneHalfWidth = 0.9f;
        [Tooltip("The middle of the lane, in squares below the lot.")]
        public float LaneBelow = 2f;
        public List<Hour> Hours = new List<Hour>();

        [Header("Grass, square by square")]
        public Sprite Bare;
        public Sprite Sprout, Thin, Low, Middle, Tall, Hay;
        public Sprite[] Stubble = Array.Empty<Sprite>();
        [Tooltip("Mown ground in the game: short tufts that reach past their square, each look different, and the bare spots where something stood.")]
        public Sprite[] Lawn = Array.Empty<Sprite>(), Spots = Array.Empty<Sprite>();
        [Tooltip("Metres of rough grass drawn round the lot, and how much of it there is.")]
        [Min(0)] public int RoughAround = 5;
        [Range(0f, 1f)] public float RoughShare = 0.9f;
        public List<Scenery> Around = new List<Scenery>();

        [Header("Stakes, string and marks, eight ways")]
        public Sprite[] String = Array.Empty<Sprite>();
        public Sprite[] Stake = Array.Empty<Sprite>(), Corner = Array.Empty<Sprite>(), End = Array.Empty<Sprite>();
        public Sprite[] Free = Array.Empty<Sprite>(), Fits = Array.Empty<Sprite>(), No = Array.Empty<Sprite>(), Stand = Array.Empty<Sprite>();

        [Header("Inside the camper")]
        [Tooltip("As it was found, washed, painted, and painted with the lamp lit.")]
        public LotPicture Room = new LotPicture();
        [Tooltip("In metres from its middle, right and away: just inside the door, beside the bed, and in it.")]
        public Vector2 InsideDoor;
        public Vector2 BesideBed, InBed;
        [Min(0f)] public float RoomFloorHigh, BedHigh;
        [Tooltip("How the sleeper lies, seen from the camper's own front.")]
        [Range(0, 7)] public int SleepsWay;

        [Header("People, hens and what hands carry")]
        public Person Me = new Person();
        public List<Person> Neighbours = new List<Person>();
        public List<Load> Loads = new List<Load>();
        [Tooltip("Hens by plumage. Each: standing, pecking, walking.")]
        public List<Person> Hens = new List<Person>();
        [Tooltip("The scythe as it stands, eight ways, and where the hands hold it above its foot.")]
        [Min(0f)] public float HandsHigh = 0.62f, HandsOut = 0.3f;

        public Load LoadOf(LotGoods goods)
        {
            for (int i = 0; i < Loads.Count; i++) if (Loads[i].Goods == goods) return Loads[i];
            return Loads.Count > 0 ? Loads[0] : null;
        }
    }
}
