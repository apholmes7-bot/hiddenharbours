using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    public enum PlantRole { Patch, Short, ShortFlowers, Middle, MiddleFlowers, Tall, EdgeBack, EdgeFront, EdgeLeft, EdgeRight }

    [CreateAssetMenu(menuName = "Hidden Harbours/Plant Group")]
    public sealed class PlantGroupDef : ScriptableObject
    {
        public string Id, Key;
        public PlantSpeciesDef Main;
        public PlantRole Role;
        public float[] WidthM;
        public float DepthM;
        [Range(0, 1)] public float MinimumCore = .8f, Share = .65f;
        [Range(0, 1)] public float WindScale = .4f;
        public int Salt = 81;
        public PlantSheetPage[] Pages = Array.Empty<PlantSheetPage>();
        public PlantCell[] Cells = Array.Empty<PlantCell>();
    }
}
