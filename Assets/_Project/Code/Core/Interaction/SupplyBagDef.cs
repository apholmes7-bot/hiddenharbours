using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>A bag of something he owns that he carries in both arms and empties into a place for it (the ice).
    /// Which of his supplies it is one of, its pictures, how it tips, and what is said.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Supply Bag", fileName = "SupplyBag")]
    public sealed class SupplyBagDef : ScriptableObject
    {
        /// <summary>The Resources folder the bags ship in.</summary>
        public const string ResourcesPath = "SupplyBags";

        [Tooltip("Stable id, append-only (supply_bag.ice).")]
        public string Id;
        [Tooltip("The supply one bag is one of (supply.ice).")]
        public string SupplyId;

        [Header("Pictures, pivot at the middle of its foot")]
        [Tooltip("Carried or standing: one, or eight by the way he faces.")]
        public Sprite[] Held = Array.Empty<Sprite>();
        [Tooltip("Tipping: the stages one after another, each as many as Held. Empty = it does not change.")]
        public Sprite[] Tipping = Array.Empty<Sprite>();
        [Tooltip("What falls out of it: stages as Tipping.")]
        public Sprite[] Falling = Array.Empty<Sprite>();

        [Header("Time (s)")]
        [Tooltip("From the first stage of tipping until the empty bag is gone. His hands stay that long (HandActs, HoldSeconds).")]
        [Min(0f)] public float TipSeconds = 0.5f;
        [Min(0f)] public float FallsFromSeconds = 0.125f;
        [Min(0f)] public float FallsUntilSeconds = 0.375f;

        [Min(0f)] public float PickUpReachMeters = 1.2f;

        [Header("Words")]
        public string TakeLabel;
        public string PickUpLabel;
        public string SetDownLabel;
        public string PourLabel;
        [Tooltip("He owns one and has it not with him.")]
        public string NotWithHimNote;
        public string FullNote;
        [Tooltip("The box is shut, and both his arms are full.")]
        public string LidOnNote;
        public string PouredNote;

        public int Ways => Held != null && Held.Length == 8 ? 8 : 1;

        /// <summary>The picture <paramref name="seconds"/> into the tipping (below 0: carried), for a facing.</summary>
        public Sprite PictureAt(float seconds, int facing)
            => seconds >= 0f && Stage(Tipping, seconds / Mathf.Max(TipSeconds, 1e-3f), facing) is { } tips ? tips : Stage(Held, 0f, facing);

        /// <summary>What falls then, or null.</summary>
        public Sprite FallingAt(float seconds, int facing)
            => seconds < FallsFromSeconds || seconds >= FallsUntilSeconds ? null
               : Stage(Falling, (seconds - FallsFromSeconds) / (FallsUntilSeconds - FallsFromSeconds), facing);

        private Sprite Stage(Sprite[] sheet, float part01, int facing)
        {
            int ways = Ways, stages = sheet != null ? sheet.Length / ways : 0;
            if (stages == 0) return null;
            int stage = Mathf.Clamp((int)(part01 * stages), 0, stages - 1);
            return sheet[stage * ways + (ways == 1 ? 0 : ((facing % ways) + ways) % ways)];
        }

        private static SupplyBagDef[] _shipped;

        /// <summary>The shipped bag of <paramref name="supplyId"/>, or null.</summary>
        public static SupplyBagDef Of(string supplyId)
        {
            _shipped ??= Resources.LoadAll<SupplyBagDef>(ResourcesPath);
            for (int i = 0; i < _shipped.Length; i++)
                if (_shipped[i] != null && string.Equals(_shipped[i].SupplyId, supplyId, StringComparison.Ordinal)) return _shipped[i];
            return null;
        }
    }

    /// <summary>One such bag in the world. It is still one of his supplies, and is only spent when it is emptied:
    /// a game loaded again has it back among them.</summary>
    public interface ISupplyBag : ICarriable
    {
        SupplyBagDef Def { get; }

        /// <summary>It is in somebody's arms, full.</summary>
        bool IsFullInHands { get; }

        /// <summary>It tips, runs empty and is gone. What was in it is already spent.</summary>
        void Empty();
    }

    /// <summary>The bags that are out.</summary>
    public static class SupplyBags
    {
        public static readonly List<ISupplyBag> Out = new List<ISupplyBag>();

        public static int CountOut(string supplyId)
        {
            int n = 0;
            for (int i = 0; i < Out.Count; i++)
                if (Out[i].Def != null && Out[i].Def.SupplyId == supplyId) n++;
            return n;
        }

        /// <summary>A full one in the arms of whoever stands under <paramref name="place"/> (on that boat), or null.</summary>
        public static ISupplyBag InHandsOn(Transform place, string supplyId)
        {
            for (int i = 0; i < Out.Count; i++)
                if (Out[i].IsFullInHands && Out[i].Def.SupplyId == supplyId && Out[i].Transform.IsChildOf(place)) return Out[i];
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Out.Clear();
    }
}
