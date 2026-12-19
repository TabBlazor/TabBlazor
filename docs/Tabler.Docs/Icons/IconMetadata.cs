using System;
using System.Collections.Generic;

namespace Tabler.Docs.Icons
{
    /// <summary>
    /// Search metadata for a single generated icon, keyed by the .NET property name
    /// that exposes it (for example <c>A_b_2</c>).
    /// </summary>
    public sealed class IconMetadata
    {
        public IconMetadata(string name, string category, string version, IReadOnlyList<string> tags)
        {
            Name = name;
            Category = category;
            Version = version;
            Tags = tags ?? Array.Empty<string>();
        }

        /// <summary>The upstream kebab-case name, e.g. "a-b-2".</summary>
        public string Name { get; }

        /// <summary>Upstream category, e.g. "System". Empty when the provider has none.</summary>
        public string Category { get; }

        /// <summary>The provider release this icon first appeared in, e.g. "3.60".</summary>
        public string Version { get; }

        /// <summary>Synonyms the icon can be searched by, e.g. "a11y" for Accessible.</summary>
        public IReadOnlyList<string> Tags { get; }

        public bool Matches(string term)
        {
            if (string.IsNullOrWhiteSpace(term)) { return true; }

            if (Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                Category.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foreach (var tag in Tags)
            {
                if (tag.Contains(term, StringComparison.OrdinalIgnoreCase)) { return true; }
            }

            return false;
        }
    }
}
