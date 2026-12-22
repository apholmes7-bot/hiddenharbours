using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HiddenHarbours.Tests.EditMode
{
    // Shared text index for the tile-reference guard and the source-content budget.
    public static class AssetGuidIndex
    {
        // Bound concurrent file opens on large checkouts, preserving first-match order.
        internal const int MaxReaders = 8;

        public static Dictionary<string, string> Build(IEnumerable<string> roots)
        {
            var index = new Dictionary<string, string>();
            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                var entries = Directory.GetFiles(root, "*.meta", SearchOption.AllDirectories)
                    .AsParallel().AsOrdered().WithDegreeOfParallelism(MaxReaders)
                    .Where(path => path.EndsWith(".meta", System.StringComparison.Ordinal))
                    .Select(path => new { Path = path, Guid = GuidOfMeta(path) });
                foreach (var entry in entries)
                {
                    string meta = entry.Path;
                    string guid = entry.Guid;
                    if (guid != null && !index.ContainsKey(guid))
                        index[guid] = meta.Substring(0, meta.Length - ".meta".Length).Replace('\\', '/');
                }
            }
            return index;
        }

        static string GuidOfMeta(string path)
        {
            using (var reader = new StreamReader(path))
            {
                for (int i = 0; i < 8; i++)
                {
                    string line = reader.ReadLine();
                    if (line == null) break;
                    if (line.StartsWith("guid: ", System.StringComparison.Ordinal))
                        return line.Substring(6).Trim().ToLowerInvariant();
                }
            }
            return null;
        }

    }
}
