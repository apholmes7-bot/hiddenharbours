using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Which part of the field guide an animal stands in. <see cref="Seen"/> is for looking at: it is
    /// never listed among the catches, whatever the save says.</summary>
    public enum NotebookChapter
    {
        Fish = 0,
        Shells = 1,
        Claws = 2,
        Seen = 3,
    }

    /// <summary>What a length of this animal is measured over, and so what the page calls it.</summary>
    public enum NotebookMeasure
    {
        /// <summary>Nose to tail: the page gives the length alone.</summary>
        NoseToTail = 0,
        /// <summary>Across the shell at its widest.</summary>
        Shell = 1,
        /// <summary>By weight alone. The gauge on deck reads a lobster's or a crab's length off the animal in his
        /// hand, and the record does not keep that reading: the page gives no length rather than another one.</summary>
        ByWeight = 2,
    }

    /// <summary>One drawing of an animal: the picture's Resources key and the part of it that is drawn on,
    /// from its top left corner. The picture itself is loaded only while a page shows it.</summary>
    [Serializable]
    public struct NotebookPlate
    {
        [Tooltip("The picture's Resources key (NotebookPages/FishPlate_cod_large).")]
        public string Key;

        [Tooltip("The drawn part, pixels from the picture's top left corner. A test measures it off the picture.")]
        public RectInt Drawn;
    }

    /// <summary>
    /// <b>One animal's page in the field guide</b>: what it is called, which chapter it stands in, its pictures
    /// from the largest to the smallest, and what is written about it. One asset an animal (ADR 0003). The page
    /// is shown only once he has met the animal, so this list is never counted for the player.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Notebook Animal", fileName = "Animal")]
    public sealed class NotebookAnimalDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (notebook_animal.snake_case).")]
        public string Id = "notebook_animal.";

        [Tooltip("The animal as the records name it: a fish id (fish.atlantic_cod) or a camera subject (wildlife.grey_seal, bird.american_crow).")]
        public string SubjectId = "";

        [Header("Page")]
        [Tooltip("The name lettered at the head of the page.")]
        public string Name = "";

        public NotebookChapter Chapter;

        [Tooltip("Seen animals only: the page waits for his first good picture (the camera's GoodScore), not just any.")]
        public bool WaitsForAGoodPicture;

        [Tooltip("Place in the chapter, smallest first.")]
        public int Order;

        [Tooltip("Seen animals only: the length of a grown one, centimetres. A caught one is measured from its weight.")]
        [Min(0f)] public float GrownCm;

        [Tooltip("Caught animals: how long one of 1 kg is, centimetres, over the measure below. Length goes as the cube " +
                 "root of the weight. For the page only: the hands and the art have their own numbers. 0 for one kept by weight alone.")]
        [Min(0f)] public float CmAtOneKg;

        [Tooltip("What that length is measured over. Anything but nose to tail is named beside the measuring stick.")]
        public NotebookMeasure Measure;

        [Tooltip("The part of the drawn width the length runs over (a clam without its neck).")]
        [Range(0f, 1f)] public float SpanFrom;
        [Range(0f, 1f)] public float SpanTo = 1f;

        [Tooltip("Two lines of at most 18 letters, for a small book.")]
        public string[] ShortText = Array.Empty<string>();

        [Tooltip("Two lines of at most 33 letters.")]
        public string[] LongText = Array.Empty<string>();

        [Tooltip("Largest first. The largest that stands in the room at its own size is drawn; nothing is shrunk.")]
        public NotebookPlate[] Plates = Array.Empty<NotebookPlate>();

        [Tooltip("The small picture beside its name in the list.")]
        public NotebookPlate Icon;
    }
}