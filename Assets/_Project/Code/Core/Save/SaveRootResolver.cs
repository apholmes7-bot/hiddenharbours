using System;
using System.IO;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Unwired proposal: selects a save file from caller-supplied directories and build mode.
    /// Does not read launch arguments, environment variables, Unity state, preferences or files.
    /// SaveStore still owns the running game's path; this class has no startup hook.
    /// </summary>
    public static class SaveRootResolver
    {
        /// <summary>
        /// With no <paramref name="saveRoot"/>, uses the exact Path.Combine expression used by
        /// SaveStore.DefaultPath, without normalizing <paramref name="persistentDataPath"/>.
        /// An explicit root is a directory, not a save file, and must be fully qualified for the
        /// host OS. Invalid explicit roots throw; they never fall back to the player's default.
        /// Demo mode always appends its own "demo" directory, including with an explicit root.
        /// </summary>
        /// <remarks>
        /// Absolute-root normalization is lexical only. This is not an isolation or permission
        /// check: equal roots, aliases and filesystem links can still address the same save.
        /// A future startup adapter must validate ownership and freeze its choice before any I/O.
        /// Null alone means no override; an empty or whitespace override is a configuration error.
        /// Settings and the editor's full-file test override remain separate responsibilities.
        /// </remarks>
        public static string ResolvePath(string persistentDataPath, bool demo, string saveRoot = null)
        {
            string root = persistentDataPath;
            if (saveRoot != null)
            {
                if (string.IsNullOrWhiteSpace(saveRoot) || !Path.IsPathFullyQualified(saveRoot))
                    throw new ArgumentException("An explicit save root must be a fully qualified directory.",
                        nameof(saveRoot));

                // Full qualification above prevents dependence on the working directory or drive.
                root = Path.GetFullPath(saveRoot);
            }

            return demo
                ? Path.Combine(root, "demo", SaveStore.DefaultFileName)
                : Path.Combine(root, SaveStore.DefaultFileName);
        }
    }
}
