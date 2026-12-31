using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Where the ferry is boarded.</b> One spot, all of it data (<see cref="DemoFerryDef"/>): it can be used in
    /// her region from the day she is mended. In her hours the press asks whether to go aboard, "no" the row it
    /// starts on, with the same small list a home's door uses; outside them it says when she goes. Yes is
    /// <see cref="DemoWeek.Board"/>; no, and closing the list, do nothing.
    ///
    /// <para>Self-installing and scene-free, and only where she stands: with the switch off nothing is made.
    /// Nothing here runs per frame.</para>
    /// </summary>
    public sealed class FerryBoarding : MonoBehaviour, IInteractable
    {
        private readonly InteractChoiceList _rows = new InteractChoiceList();
        private FerryQuestion _question;
        private string _region;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (!DemoFerry.Stands) return;
            var host = new GameObject("FerryBoarding") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<FerryBoarding>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RegionReported>(OnRegion);
            Interactables.Register(this);
        }

        private void OnDisable()
        {
            Interactables.Unregister(this);
            EventBus.Unsubscribe<RegionReported>(OnRegion);
        }

        /// <summary>The region now standing. Public so a fixture without a region anchor can say it.</summary>
        public void OnRegion(RegionReported now) => _region = now.RegionId;

        private bool HereAndMended
        {
            get
            {
                IGameClock clock = GameServices.Clock;
                return clock != null && DemoFerry.MendedOn(clock.DayIndex) && _region == DemoFerry.Def.RegionId;
            }
        }

        public string Id => DemoFerry.Def != null ? DemoFerry.Def.Id : string.Empty;
        public string VerbLabel => DemoFerry.Def != null ? DemoFerry.Def.BoardLabel : string.Empty;
        public Vector2 WorldPosition => DemoFerry.Def != null ? DemoFerry.Def.BoardAt : Vector2.zero;
        public float ReachMeters => DemoFerry.Def != null ? DemoFerry.Def.ReachMeters : 0f;
        public int Priority => InteractPriority.Fixture;
        public InteractContext Contexts => InteractContext.OnFoot;
        public bool RequiresFacing => false;
        public bool IsAvailable => isActiveAndEnabled && HereAndMended && !DemoWeek.Sailing;

        public void Interact(in InteractActor actor)
        {
            if (!IsAvailable) return;
            if (!DemoFerry.BoardingNow)
            {
                EventBus.Publish(new DevNotice(DemoFerry.Def.OutsideHoursLine));
                return;
            }
            _question ??= new FerryQuestion(this);
            _rows.BuildActionsOf(_question, _question.ActionCount);
            if (InteractChooser.OpenUnregistered(_rows, actor, FullCircle))
                EventBus.Publish(new DevNotice(DemoFerry.Def.QuestionText));
        }

        private const float FullCircle = 360f;

        /// <summary>The question as the small list asks it. Hours can run out while it is open: the list looks at
        /// <see cref="IsAvailable"/> again before it acts.</summary>
        private sealed class FerryQuestion : IInteractable, IMultiActionInteractable
        {
            private const int No = 0, Yes = 1;
            private readonly FerryBoarding _place;

            public FerryQuestion(FerryBoarding place) => _place = place;

            public string Id => _place.Id;
            public string VerbLabel => ActionLabel(No);
            public Vector2 WorldPosition => _place.WorldPosition;
            public float ReachMeters => _place.ReachMeters;
            public int Priority => _place.Priority;
            public InteractContext Contexts => _place.Contexts;
            public bool RequiresFacing => false;
            public bool IsAvailable => _place != null && _place.IsAvailable && DemoFerry.BoardingNow;
            public int ActionCount => 2;
            public string ActionLabel(int index) => index == Yes ? DemoFerry.Def.YesLabel : DemoFerry.Def.NoLabel;
            public bool ActionAvailable(int index) => index == No || index == Yes;
            public void Interact(in InteractActor actor) => Interact(actor, No);
            public void Interact(in InteractActor actor, int index) { if (index == Yes) DemoWeek.Board(); }
        }
    }
}
