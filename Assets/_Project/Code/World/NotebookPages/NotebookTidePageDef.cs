using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>What the tide page is drawn by, apart from the tide itself, which is always asked of the sea.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Notebook Tide Page", fileName = "TidePage")]
    public sealed class NotebookTidePageDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (notebook_page.snake_case).")]
        public string Id = "notebook_page.";

        [Header("Page")]
        [Tooltip("The flats are bare while the water stands under this, metres: the soft-shell clam's own highest " +
                 "tide. A test holds the two together.")]
        public float FlatsBareBelowMetres;

        [Tooltip("How much of the tide's full reach the drawing holds: a little over 1 keeps the highest spring " +
                 "tide off the top edge.")]
        [Range(1f, 1.5f)] public float ReachMargin = 1.05f;
    }
}