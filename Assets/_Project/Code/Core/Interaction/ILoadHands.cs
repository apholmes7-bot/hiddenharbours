using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What a load is and how it looks, for hands that know nothing about where it came from.</summary>
    public sealed class LoadLook
    {
        public string Id = "";
        /// <summary>Eight ways, north first and clockwise; or one picture for every way.</summary>
        public Sprite[] Cells = Array.Empty<Sprite>();
        /// <summary>1 or 2.</summary>
        public int Hands = 2;
        /// <summary>He puts it under his arm while he works with both hands.</summary>
        public bool Tucks;
        public string TakeLabel = "", PutLabel = "";
        public float ReachMeters = 1f;
    }

    /// <summary>
    /// A load in somebody's arms, or lying where he set it down. It is one thing, whoever reckons what is in it: the owner
    /// of the load listens to <see cref="Lifted"/> and <see cref="Placed"/>.
    /// </summary>
    public interface ILooseLoad
    {
        LoadLook Look { get; }
        Transform Transform { get; }
        bool IsCarried { get; }
        /// <summary>Asked while he holds it: true when something better than setting it down is in front of him.</summary>
        Func<bool> StandsBack { get; set; }
        event Action<ILooseLoad> Lifted, Placed;
        /// <summary>It is no more: used up, or put into something.</summary>
        void Spend();
    }

    /// <summary>Hands that can be given a <see cref="LoadLook"/>. The player's are; ask <see cref="GameServices.Hands"/>.</summary>
    public interface ILoadHands
    {
        /// <summary>Room for a load that takes so many hands; a rod or shovel in the way would go on his back.</summary>
        bool HasRoomFor(int hands);

        /// <summary>Tells him why not.</summary>
        void SayFull();

        /// <summary>The load is in his arms, taken from <paramref name="from"/>; if they would not have it after all, it lies there.</summary>
        ILooseLoad TakeLoad(LoadLook look, Vector2 from);

        /// <summary>The load lies there, as it lay before the game was loaded. Nobody's hands move.</summary>
        ILooseLoad LayLoad(LoadLook look, Vector2 at);
    }
}
