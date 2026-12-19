using System;
using System.Collections.Generic;

namespace Tabler.Docs.Icons
{
    /// <summary>
    /// Parses the packed metadata rows emitted by Icons/IconGenerator.
    /// </summary>
    /// <remarks>
    /// The generated files hold one string literal per icon rather than an object
    /// initializer: it keeps the assembly (and the WASM download) small, and it makes
    /// a regenerated file read as a one-line-per-icon diff.
    /// Row layout: <c>PropertyName|name|category|version|tag,tag,tag</c>.
    /// </remarks>
    public static class IconMetadataTable
    {
        private static readonly char[] FieldSeparator = { '|' };
        private static readonly char[] TagSeparator = { ',' };

        public static IReadOnlyDictionary<string, IconMetadata> Parse(string[] rows)
        {
            var result = new Dictionary<string, IconMetadata>(rows.Length, StringComparer.OrdinalIgnoreCase);

            foreach (var row in rows)
            {
                var fields = row.Split(FieldSeparator);
                if (fields.Length < 5) { continue; }

                var tags = fields[4].Length == 0
                    ? Array.Empty<string>()
                    : fields[4].Split(TagSeparator);

                result[fields[0]] = new IconMetadata(fields[1], fields[2], fields[3], tags);
            }

            return result;
        }
    }
}
