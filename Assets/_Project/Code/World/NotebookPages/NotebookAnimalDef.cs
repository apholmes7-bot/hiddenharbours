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

        [Tooltip("The animal as the records name it: a fish id (fish.atlantic_cod) or a camera subject (wildlife.grey_seal).")]
        public string SubjectId = "";

        [Header("Page")]
        [Tooltip("The name lettered at the head of the page.")]
        public string Name = "";

        public NotebookChapter Chapter;

        [Tooltip("Place in the chapter, smallest first.")]
        public int Order;

        [Tooltip("Seen animals only: the length of a grown one, centimetres. A caught one is measured from its weight.")]
        [Min(0f)] public float GrownCm;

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