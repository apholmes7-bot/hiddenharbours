using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What the camera does with the part of a picture that is not its subject.</summary>
    public enum PhotoSoftLook
    {
        /// <summary>A: nothing goes soft, and nothing is drawn for it.</summary>
        Off = 0,
        /// <summary>B: the background goes soft; the animal stays as it is.</summary>
        Soft = 1,
        /// <summary>C: the background goes soft, a little darker and greyer; the animal a touch lighter.</summary>
        SoftAndCalm = 2,
    }

    /// <summary>
    /// <b>The soft background of the camera</b>, as data. While the camera is up and an animal it can name is in
    /// the frame and near enough, everything but the animals goes soft, in flat steps on the picture's own pixels;
    /// the kept picture is the same. Lengths are metres of the world, so the picture in the album and the view he
    /// aims with are softened alike.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Photography/Soft Background", fileName = "PhotoSoftBackground")]
    public sealed class PhotoSoftBackgroundDef : ScriptableObject
    {
        [Tooltip("Stable id.")]
        public string Id = "photo_soft_background.box_camera";

        [Tooltip("Off: as it is, and it costs nothing. Soft: the background goes soft. SoftAndCalm: and a little darker and greyer, with the animal a touch lighter.")]
        public PhotoSoftLook Look = PhotoSoftLook.Off;

        [Header("How soft")]
        [Tooltip("How far the background's colours run together, metres of the world.")]
        [Range(0.03f, 0.25f)] public float BlurMetres = 0.12f;
        [Tooltip("How many steps of light the soft background has, dark to bright; few steps give flat patches. 0: no steps.")]
        [Range(0, 64)] public int LightSteps = 32;
        [Tooltip("How soft the ground right at the animal is (its shadow, its perch), so it is not cut out and pasted.")]
        [Range(0f, 1f)] public float SoftAtTheAnimal = 0.25f;

        [Header("SoftAndCalm only (1 = as it is)")]
        [Tooltip("How much of its colour the background keeps.")]
        [Range(0f, 1f)] public float GroundColour = 0.7f;
        [Tooltip("How much of its light the background keeps.")]
        [Range(0f, 1f)] public float GroundLight = 0.82f;
        [Tooltip("How much lighter the animal is, in its own colours.")]
        [Range(1f, 1.5f)] public float AnimalLight = 1.2f;
        [Tooltip("Animals darker than what they are seen against. Darkening the sea would hide them, so with only these in focus it goes greyer and no darker, and they keep their own light.")]
        public string[] DarkAnimals =
        {
            "wildlife.harbour_porpoise", "wildlife.humpback_whale", "wildlife.long_finned_pilot_whale", "wildlife.minke_whale",
        };

        [Header("An animal lost against its ground (the kept picture only)")]
        [Tooltip("When much of the animal is as dark as what lies behind it, the whole ground comes out lighter by steps of this much light. 0: never.")]
        [Range(0f, 0.15f)] public float ApartStep = 0.05f;
        [Tooltip("At most so many of those steps.")]
        [Range(0, 3)] public int ApartMostSteps = 2;
        [Tooltip("A part of the animal is lost when its light is nearer than this to the light behind it.")]
        [Range(0f, 0.2f)] public float LostWithin = 0.05f;
        [Tooltip("The ground is only touched when at least this share of the animal is lost.")]
        [Range(0f, 1f)] public float LostShare = 0.2f;
        [Tooltip("What a step costs: it must win back more than this share of the animal.")]
        [Range(0f, 0.2f)] public float ApartCosts = 0.03f;

        [Header("When")]
        [Tooltip("An animal is in focus when it is in the frame and no farther from him than this, metres.")]
        [Min(0f)] public float FocusWithinMetres = 26f;
        [Tooltip("An animal in focus stays so until it is this far outside the frame or the distance, metres.")]
        [Min(0f)] public float KeepMarginMetres = 0.6f;
        [Tooltip("While something is in focus, an animal up to this far outside the frame is sharp too: part of it may show, metres.")]
        [Min(0f)] public float EdgeMetres = 1.5f;
        [Tooltip("An animal lost (it went out, or under) stays in focus this long, seconds.")]
        [Min(0f)] public float KeepSeconds = 0.25f;
        [Tooltip("The background goes soft over this long, seconds.")]
        [Min(0f)] public float ComeSeconds = 0.35f;
        [Tooltip("The background comes back over this long, seconds.")]
        [Min(0f)] public float GoSeconds = 0.35f;
        [Tooltip("On: the whole view goes soft while he aims. Off: only what is inside the brackets.")]
        public bool WholeView;
        [Tooltip("The view while he aims is soft from this quality level up (Project Settings > Quality, 0 = the lowest). The kept picture is soft at every level.")]
        [Min(0)] public int ViewFromQualityLevel;

        /// <summary>Is there anything to do at all?</summary>
        public bool IsOn => Look != PhotoSoftLook.Off;

        /// <summary>Colour and light the background keeps, and the light of the animal, in this look.</summary>
        public Vector3 Calm => Look == PhotoSoftLook.SoftAndCalm ? new Vector3(GroundColour, GroundLight, AnimalLight) : Vector3.one;

        /// <summary>The same with only dark animals in focus.</summary>
        public Vector3 CalmForDark => new Vector3(Calm.x, 1f, 1f);

        /// <summary>Is this one of the <see cref="DarkAnimals"/>?</summary>
        public bool IsDark(string subjectId)
        {
            for (int i = 0; DarkAnimals != null && i < DarkAnimals.Length; i++)
                if (string.Equals(DarkAnimals[i], subjectId, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>The blur's spread in pixels of a picture with <paramref name="pixelsPerMetre"/>.</summary>
        public float Spread(float pixelsPerMetre) => Mathf.Max(0.5f, BlurMetres * pixelsPerMetre);

        /// <summary>How many pixels each way the blur reads.</summary>
        public static int Reach(float spread) => Mathf.Clamp(Mathf.CeilToInt(spread * 2f), 1, MaxReach);

        public const int MaxReach = 16;

        /// <summary>Up to where the ground counts as right at the animal, and as near it: how much of what the
        /// blur gathers there is ground.</summary>
        public const float AtTheAnimal = 0.62f, NearTheAnimal = 0.84f;

        /// <summary>How soft the ground is where <paramref name="open"/> of what surrounds it is ground: three
        /// flat steps.</summary>
        public float SoftnessWhere(float open) => open < AtTheAnimal ? SoftAtTheAnimal
            : open < NearTheAnimal ? (SoftAtTheAnimal + 1f) * 0.5f : 1f;

        private static PhotoSoftBackgroundDef _loaded;

        /// <summary>The game's one, from Resources, or null.</summary>
        public static PhotoSoftBackgroundDef Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PhotoSoftBackgroundDef>("Photography/PhotoSoftBackground");
            return _loaded;
        }
    }
}