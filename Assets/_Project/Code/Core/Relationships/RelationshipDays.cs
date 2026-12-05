using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The relationship web's day tick and save binding</b> (relationships slice 2). The production caller of
    /// <see cref="IRelationshipService.ApplyDay"/>, and the one place the web meets the save. Everything goes
    /// through Core: it hears the clock's <see cref="DayStarted"/> and the save's <see cref="GameLoaded"/> on
    /// the <see cref="EventBus"/>, asks <see cref="GameServices.Relationships"/> and writes
    /// <see cref="ISaveService.Current"/>; no feature module is named (rule 4).
    ///
    /// <list type="bullet">
    ///   <item><b>Each midnight</b> (<see cref="DayStarted"/>, once per day, every midnight a rest sleeps through
    ///   included): apply the day's recorded events, which announces each stage crossing as
    ///   <see cref="RelationshipStageChanged"/>, then write the web's strengths into the live save so the next
    ///   write carries them. Once a day, never per frame (rule 7); a night slept through several midnights
    ///   applies on the first and finds nothing queued on the rest.</item>
    ///   <item><b>On a load or a new game</b> (<see cref="GameLoaded"/>): rebuild the web from the shipped seeds
    ///   and lay the save's rows over them (<see cref="IRelationshipPersistence.Restore"/>). A pre-v29 save or a
    ///   new game has no rows, so everyone stands as seeded. A restore seeks the clock without replaying the
    ///   days, so nothing is applied here.</item>
    /// </list>
    ///
    /// <para><b>Deterministic</b> (rule 5): no clock read, no randomness. The web moves only by recorded events
    /// at midnight, through the config's rule table.</para>
    ///
    /// <para>Installs itself before the first scene loads; EditMode tests call <see cref="Install"/> and
    /// <see cref="Uninstall"/> themselves. A service that is not <see cref="IRelationshipPersistence"/> (a test
    /// fake) is still ticked, just never saved.</para>
    /// FLAG lead-architect: new Core binding (relationships slice 2, save v29).
    /// </summary>
    public static class RelationshipDays
    {
        private static bool _installed;

        /// <summary>True while it is listening.</summary>
        public static bool IsInstalled => _installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Uninstall();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => Install();

        /// <summary>Start listening. Idempotent, and a re-arm: it drops any earlier subscription before adding
        /// one, so calling it again after a test's <c>EventBus.Clear</c> never subscribes twice.</summary>
        public static void Install()
        {
            _installed = true;
            Unsubscribe();
            EventBus.Subscribe<DayStarted>(OnDayStarted);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
        }

        /// <summary>Stop listening. Idempotent.</summary>
        public static void Uninstall()
        {
            _installed = false;
            Unsubscribe();
        }

        private static void Unsubscribe()
        {
            EventBus.Unsubscribe<DayStarted>(OnDayStarted);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
        }

        private static void OnDayStarted(DayStarted _) => ApplyDay(GameServices.Relationships, GameServices.Save?.Current);

        private static void OnGameLoaded(GameLoaded _) => Restore(GameServices.Relationships, GameServices.Save?.Current);

        /// <summary>Apply the queued events of <paramref name="relationships"/> and write its strengths into
        /// <paramref name="save"/> (when it can be saved and there is a save). Returns how many pairs crossed a
        /// stage. Public so a test drives the tick without the bus.</summary>
        public static int ApplyDay(IRelationshipService relationships, SaveData save)
        {
            if (relationships == null) return 0;
            int crossed = relationships.ApplyDay();
            if (save != null && relationships is IRelationshipPersistence persistence)
                RelationshipSaveRows.Write(save, persistence.Snapshot());
            return crossed;
        }

        /// <summary>Rebuild <paramref name="relationships"/> from its seeds with <paramref name="save"/>'s rows
        /// laid over them. With no save the web is simply reseeded (a new game). Public for tests.</summary>
        public static void Restore(IRelationshipService relationships, SaveData save)
        {
            if (relationships is IRelationshipPersistence persistence)
                persistence.Restore(RelationshipSaveRows.Read(save));
        }
    }
}
