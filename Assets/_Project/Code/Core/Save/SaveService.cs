using System.IO;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// The versioned save system (VS-08). A self-installing, persistent service: it bootstraps itself
    /// before the first scene loads (no scene wiring needed), restores the save on launch, keeps the
    /// in-memory <see cref="SaveData"/> current, and autosaves on app suspend/quit
    /// (tech-architecture.md §2, §6).
    ///
    /// <para><b>What it captures, and how — staying in lane.</b> Scalars it can pull on demand through
    /// existing Core seams at save time: money (<see cref="IWallet"/>), gameTime + dayIndex
    /// (<see cref="IGameClock"/>), worldSeed (<see cref="IEnvironmentService"/>). The owned fleet + active
    /// hull have no getter, so it learns them by listening to the existing <see cref="BoatPurchased"/> /
    /// <see cref="ActiveBoatChanged"/> signals (reading the active-boat seam — no new GameSignals). The
    /// onboarding flags are consolidated here off PlayerPrefs (VS-21 → VS-08); the world reads/writes them
    /// through <see cref="GameServices.Save"/>.</para>
    ///
    /// <para>Restoring the captured fleet/clock/wallet back into the live gameplay objects is the owning
    /// lanes' follow-up (e.g. OwnedFleet's <c>TODO(VS-08)</c>); they read <see cref="Current"/>. This
    /// service's job is the durable, versioned, migratable substrate.</para>
    ///
    /// <para><b>Which file, and what is never lost.</b> It opens <see cref="SaveStore.ActivePath"/>: the
    /// player's save, or under the editor's test runner the run's own. A write that replaces a game the
    /// player did not choose to replace keeps that file first (<see cref="SaveStore.KeepReplaced"/>): a New
    /// Game keeps the game it erases, and the first write over a save that could not be read keeps it.</para>
    /// </summary>
    public sealed class SaveService : MonoBehaviour, ISaveService
    {
        private static SaveService _instance;

        private string _path;
        private int _writeDepth;
        private bool _writePending;

        // A file was at _path when it was opened but could not be read as a save (corrupt, cut short, a
        // format this build cannot parse). The first write keeps it whole before replacing it.
        private bool _unreadableOnDisk;

        public SaveData Current { get; private set; }

        public bool LoadedExistingSave { get; private set; }

        // ---- self-installing bootstrap ---------------------------------------------------------

        /// <summary>Create the persistent service before the first scene's objects awake, so flags are
        /// readable and the save is loaded by the time gameplay starts.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[SaveService]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SaveService>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            // The test runner's redirect must already be in place here, at BeforeSceneLoad: its setup sets it
            // before the runner enters play mode (SaveStore.ActivePath). The file opened now is the one every
            // later write goes to, the quit's included.
#if HH_DEVICE_TEST && !UNITY_EDITOR
            _path = Path.Combine(Application.persistentDataPath, "device-test", SaveStore.DefaultFileName);
            PrepareDeviceRun();
#else
            Open(SaveStore.ActivePath);
#endif

            GameServices.Save = this;

            EventBus.Subscribe<BoatPurchased>(OnBoatPurchased);
            EventBus.Subscribe<ActiveBoatChanged>(OnActiveBoatChanged);

            // The player's own bed is a manual save, and this is what answers it. Installed here rather
            // than by the bed, because the responder must outlive any one region's fixtures — you can
            // sail away from the bedroom and the request seam should still exist when you walk back in.
            RestSaveResponder.Install();

            // ...and this is the other half: the load that puts the player back at that bed. Installed
            // here for the same reason and with the same lifetime — the two are a pair, and a game that
            // could record where you slept but not wake you there would be the half-built version of the
            // feature that is hardest to notice is half-built.
            RestWakeRestorer.Install();

            // Cleanliness slice 1: the work, the pot haul and the sea already announce themselves on the
            // bus; this turns them into dirt. Same lifetime as the two above.
            CleanlinessResponder.Install();
        }

#if HH_DEVICE_TEST || UNITY_EDITOR
        // The single-region trial starts fresh on every launch, including after a forced quit.
        // Mirror the prepared playtest's first afternoon without loading a campaign file.
        public void PrepareDeviceRun()
        {
            Current = SaveMigration.NewGame();
            Current.WorldSeed = 12345;
            Current.GameTimeSeconds = 975;
            Current.ActiveHullId = "boat.dory";
            Current.OwnedBoats.Add(Current.ActiveHullId);
            Current.RepairedBoats.Add(Current.ActiveHullId);
            Current.OnboardingFlags.Add(new SaveFlag("arrived_st_peters", true));
            LoadedExistingSave = true;
        }
#endif

        private void OnDestroy()
        {
            EventBus.Unsubscribe<BoatPurchased>(OnBoatPurchased);
            EventBus.Unsubscribe<ActiveBoatChanged>(OnActiveBoatChanged);
            RestSaveResponder.Uninstall();
            RestWakeRestorer.Uninstall();
            CleanlinessResponder.Uninstall();

            if (ReferenceEquals(GameServices.Save, this)) GameServices.Save = null;
            if (_instance == this) _instance = null;
        }

        /// <summary>
        /// Read the save at <paramref name="path"/> into <see cref="Current"/> and write there from now on.
        /// Awake opens <see cref="SaveStore.ActivePath"/>. Tests open a temp file, so a real service can be
        /// driven without going near the player's save.
        /// </summary>
        internal void Open(string path)
        {
            _path = path;
            var loaded = SaveStore.Read(_path);                           // null when no save on disk yet
            LoadedExistingSave = loaded != null;
            if (loaded != null) loaded.WorldSeed = WorldSeeds.OrAuthored(loaded.WorldSeed);
            Current = loaded ?? SaveMigration.NewGame();                  // load on launch (or new game)
            _unreadableOnDisk = loaded == null && File.Exists(_path);
        }

        /// <summary>The file this service reads and writes.</summary>
        internal string SavePath => _path;

        // ---- autosave on suspend / exit --------------------------------------------------------

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();   // backgrounded / device sleep — the mobile-safe autosave point
        }

        private void OnApplicationQuit() => Save();

        // ---- ISaveService ----------------------------------------------------------------------

        /// <summary>
        /// May a snapshot-and-write happen right now? NO while the shell is at the title (M1 §7.8):
        /// until the world is entered, the live services still hold boot defaults — clock at the authored
        /// start hour, an empty wallet — while <see cref="Current"/> holds the player's real, loaded game.
        /// Snapshotting that and writing it would quietly overwrite a real save with an empty one, and
        /// quitting from the title is a perfectly normal thing to do.
        ///
        /// <para>New Game is deliberately NOT gated by this: <see cref="BeginNewGame"/> writes its fresh
        /// blob straight to the store, because starting over is the one write that must land while the
        /// player is still standing at the title.</para>
        /// </summary>
        public static bool WritesAllowed => !ShellFlow.AtTitle;

        public void Save()
        {
            if (_writeDepth > 0)
            {
                _writePending = true;
                return;
            }
            if (!WritesAllowed) return;
            // Mid-sleep, nothing is written (owner ruling 2026-11-15, "a sleep is a save"): an autosave on
            // quit or on a flag would keep a night half slept, and the reload must restart the day where the
            // player last woke. SleepFlow wakes (phase back to awake) BEFORE it asks for its own write.
            if (SleepFlow.InProgress) return;

            if (Current == null) Current = SaveMigration.NewGame();
            SnapshotLiveState();
            KeepAnUnreadableSave();
            SaveStore.Write(Current, _path);

            // The write landed (a failed one throws out of Write rather than reaching here), so there is now
            // a real game on disk for this blob — say so. Only Awake reads the disk, and Awake does not run
            // again for a service that SURVIVES quit-to-title, so a session that began at New Game would
            // otherwise come back to a title insisting there is nothing to continue: no Continue button, the
            // "no game yet" line under it, and New Game one keypress away with no confirm — erasing the hour
            // the quit had just written. It is also what the resume needs to be true: the shell only seeks
            // the clock to the saved instant for a game it believes is on disk.
            LoadedExistingSave = true;
        }

        public System.IDisposable DeferWrites()
        {
            _writeDepth++;
            return new DeferredSaveScope(this);
        }

        private sealed class DeferredSaveScope : System.IDisposable
        {
            private SaveService _owner;
            public DeferredSaveScope(SaveService owner) { _owner = owner; }

            public void Dispose()
            {
                SaveService owner = _owner;
                if (ReferenceEquals(owner, null)) return;
                _owner = null;
                owner._writeDepth--;
                if (owner._writeDepth != 0 || !owner._writePending) return;
                owner._writePending = false;
                owner.Save();
            }
        }

        /// <summary>
        /// Start over on the one slot (M1 §7.8). The in-memory blob is replaced by a fresh one and the
        /// file is overwritten NOW — a new game that only existed in memory would be undone by the next
        /// autosave-on-quit, or worse, resurrected whole on the next launch.
        ///
        /// <para>Deliberately no <see cref="SnapshotLiveState"/> on the way out: this is not a save of
        /// the session being abandoned, it is the erasure of it. The live services are then brought to
        /// the fresh blob's state by the shell's restore, not the other way round.</para>
        ///
        /// <para>The erased game is not thrown away: the file on disk is kept beside the save, whole, before
        /// the fresh blob replaces it (<see cref="SaveStore.KeepReplaced"/>), so a mistaken New Game can be
        /// undone by hand. If it cannot be kept, the exception stops the New Game before anything is
        /// written.</para>
        /// </summary>
        public void BeginNewGame()
        {
            SaveStore.KeepReplaced(_path);
            _unreadableOnDisk = false;

            // The new game's own seed, drawn here and nowhere else: from this line every read of the world is on it.
            SaveData fresh = SaveMigration.NewGame();
            fresh.WorldSeed = WorldSeeds.Draw(GameServices.Environment);
            Current = fresh;
            LoadedExistingSave = false;
            SaveStore.Write(Current, _path);
        }

        public bool GetFlag(string key)
        {
            if (string.IsNullOrEmpty(key) || Current?.OnboardingFlags == null) return false;
            for (int i = 0; i < Current.OnboardingFlags.Count; i++)
                if (Current.OnboardingFlags[i].Key == key) return Current.OnboardingFlags[i].Value;
            return false;
        }

        public void SetFlag(string key, bool value)
        {
            if (string.IsNullOrEmpty(key) || Current == null) return;
            Current.OnboardingFlags ??= new System.Collections.Generic.List<SaveFlag>();

            for (int i = 0; i < Current.OnboardingFlags.Count; i++)
            {
                if (Current.OnboardingFlags[i].Key == key)
                {
                    if (Current.OnboardingFlags[i].Value == value) return; // unchanged — skip the write
                    Current.OnboardingFlags[i] = new SaveFlag(key, value);
                    Save();
                    return;
                }
            }
            Current.OnboardingFlags.Add(new SaveFlag(key, value));
            Save();
        }

        // ---- capture from existing seams -------------------------------------------------------

        /// <summary>Pull the on-demand scalars from the live services into <see cref="Current"/>. Owned
        /// boats / active hull are maintained incrementally from signals, not snapshotted here.</summary>
        private void SnapshotLiveState()
        {
            // Save v30: the lanes whose live state has no change signal of their own (what is in the hands,
            // what stands on a deck) write their rows now, into the blob about to be written.
            EventBus.Publish(new SaveSnapshotting());

            var clock = GameServices.Clock;
            if (clock != null)
            {
                Current.GameTimeSeconds = clock.TotalSeconds;
                Current.DayIndex = clock.DayIndex;
                // Needs slice 1: anchor hunger/tiredness at this same instant, so a reload is exact. Body
                // slice 1: the body's mass and stomach too, and hunger at the body's own rate (exactly the
                // configured rate for the default body, so this is the needs slice's settle bit for bit).
                BodyMath.Settle(Current.PlayerBody, Current.PlayerNeeds, clock.TotalSeconds,
                                GameServices.NeedsSettings, GameServices.BodySettings,
                                GameServices.SecondsPerDay / 24d);
                // Body slice 2: fitness levels carried to the same instant (a seek then rebases them exactly).
                StrengthMath.SettleFitness(Current.PlayerBody, clock.TotalSeconds, GameServices.StrengthSettings,
                                           GameServices.SecondsPerDay);
                // Cleanliness slice 1: the same for the dirt (its stretch and stretch start are kept).
                GameServices.Cleanliness.Settle();
            }

            if (GameServices.Environment != null) Current.WorldSeed = GameServices.Environment.WorldSeed;
            if (GameServices.Wallet != null) Current.Money = GameServices.Wallet.Money;
        }

        /// <summary>
        /// Before the first write replaces a save that was there but could not be read, keep it whole
        /// (<see cref="SaveStore.KeepReplaced"/>). It may be a real game that a fixed build, or a hand, can
        /// still recover. Only the first write keeps it: after that the file is this session's own.
        /// </summary>
        private void KeepAnUnreadableSave()
        {
            if (!_unreadableOnDisk) return;
            SaveStore.KeepReplaced(_path);
            _unreadableOnDisk = false;
        }

        private void OnBoatPurchased(BoatPurchased e) => RecordActiveBoat(e.BoatId);

        private void OnActiveBoatChanged(ActiveBoatChanged e) => RecordActiveBoat(e.BoatId);

        /// <summary>Mark <paramref name="hullId"/> owned + active and persist. Idempotent on the list.</summary>
        private void RecordActiveBoat(string hullId)
        {
            if (string.IsNullOrEmpty(hullId) || Current == null) return;
            Current.OwnedBoats ??= new System.Collections.Generic.List<string>();
            if (!Current.OwnedBoats.Contains(hullId)) Current.OwnedBoats.Add(hullId);
            Current.ActiveHullId = hullId;
            Save();
        }
    }
}
