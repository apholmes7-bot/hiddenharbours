namespace HiddenHarbours.Core
{
    /// <summary>
    /// The Core contract for the running save system. Feature modules talk to it through
    /// <see cref="GameServices.Save"/> rather than the concrete <c>SaveService</c>, so (per
    /// tech-architecture.md §10) a cloud or binary backend can slot in behind the same interface.
    ///
    /// <para>It owns the in-memory <see cref="Current"/> blob, persists flags on behalf of the world
    /// (the VS-08 consolidation of the VS-21 onboarding flags off PlayerPrefs), and writes to disk on
    /// demand and on app suspend/quit.</para>
    /// </summary>
    public interface ISaveService
    {
        /// <summary>The live save blob — loaded on launch, kept up to date in memory, written on save.
        /// Never null once the service is running. Consumers may read it to restore their own state.</summary>
        SaveData Current { get; }

        /// <summary>True iff there is a real game on disk behind <see cref="Current"/> — read from an existing
        /// save file at launch, or written there by a <see cref="Save"/> since — rather than a blob that has
        /// only ever been freshly minted for a new game. The load-restore path (<see cref="SaveRestore"/>)
        /// uses this to decide whether to seek the clock to the saved time: a NEW game must keep its authored
        /// start hour (its blob's gameTime is 0), so only a game that has been written seeks. False until the
        /// service has loaded (e.g. EditMode before bootstrap).
        /// <para>It is also the shell's "is there anything to Continue?" (<c>ShellFlow.HasGameToContinue</c>),
        /// which is why a save has to move it: the service outlives quit-to-title, so a launch-time answer
        /// would go stale the moment a new game was played and quit.</para>
        /// <para><b>Additive &amp; non-breaking:</b> a default interface property (defaults to <c>false</c>)
        /// so existing test fakes implementing <see cref="ISaveService"/> compile unchanged; the real
        /// <c>SaveService</c> overrides it.</para></summary>
        bool LoadedExistingSave => false;

        /// <summary>Read a persisted boolean flag by stable key (backs the world's onboarding flags).</summary>
        bool GetFlag(string key);

        /// <summary>Set a persisted boolean flag by stable key and persist it. No-op on a null/empty key.</summary>
        void SetFlag(string key, bool value);

        /// <summary>Snapshot the live services into <see cref="Current"/> and write it to disk now.</summary>
        void Save();

        /// <summary>Group several Core writers into one atomic file write when the outermost scope
        /// ends. This does not roll back live state: live state is the truth and the disk follows it
        /// in one write. Implementations without deferral keep saving immediately.</summary>
        System.IDisposable DeferWrites() => ImmediateSaveScope.Instance;

        /// <summary>
        /// Discard the loaded game and start over: <see cref="Current"/> becomes a fresh
        /// <see cref="SaveMigration.NewGame"/> blob, <see cref="LoadedExistingSave"/> goes false, and the
        /// new blob is written to disk immediately — so "I started a new game" survives a crash in the
        /// next second rather than resurrecting the old one on relaunch (M1 §7.8's New Game).
        ///
        /// <para><b>Destructive and unguarded.</b> The one slot is overwritten with no undo in the game. The
        /// real service keeps the replaced file beside the save first (<see cref="SaveStore.KeepReplaced"/>),
        /// so a mistaken New Game can be recovered by hand, but the CONFIRM still
        /// belongs to the surface that offers the button (the title page), not to the service. Nothing
        /// is snapshotted from the live services on the way out — a new game starts from the blob's own
        /// defaults, not from whatever the previous session had in its wallet.</para>
        ///
        /// <para><b>Additive &amp; non-breaking:</b> a default interface method (a no-op) so existing
        /// test fakes implementing <see cref="ISaveService"/> compile unchanged; the real
        /// <c>SaveService</c> overrides it. A context with no real save service has no save to
        /// overwrite, which is exactly what the no-op means.</para>
        /// </summary>
        void BeginNewGame() { }
    }

    public static class SaveServiceSales
    {
        /// <summary>Run <paramref name="sale"/> and write all it changed in one file at its end. Once the money is
        /// paid and the thing is his, a file that cannot be written does not undo it: that is logged, and the next
        /// write has it. True when the sale says it was made.</summary>
        public static bool InOneWrite(this ISaveService save, System.Func<bool> sale)
        {
            System.IDisposable write = save?.DeferWrites();
            try { return sale(); }
            finally
            {
                try { write?.Dispose(); }
                catch (System.Exception failed) { UnityEngine.Debug.LogException(failed); }
            }
        }
    }

    internal sealed class ImmediateSaveScope : System.IDisposable
    {
        internal static readonly ImmediateSaveScope Instance = new ImmediateSaveScope();
        public void Dispose() { }
    }
}
