using System;
using System.IO;

namespace IconGenerator
{
    /// <summary>
    /// Locates the repository from wherever the generator happens to run, so the
    /// output paths work on any clone and on CI.
    /// </summary>
    public static class RepoPaths
    {
        private const string SolutionFile = "TabBlazor.slnx";

        public static string Root { get; } = FindRoot();

        /// <summary>docs/Tabler.Docs/Icons — where the generated icon classes live.</summary>
        public static string DocsIcons => Path.Combine(Root, "docs", "Tabler.Docs", "Icons");

        /// <summary>docs/Tabler.Docs/Flags — where the generated flag class lives.</summary>
        public static string DocsFlags => Path.Combine(Root, "docs", "Tabler.Docs", "Flags");

        private static string FindRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException(
                $"Could not find {SolutionFile} above {AppContext.BaseDirectory}. " +
                "Run the generator from inside the repository, or pass --output.");
        }
    }
}
