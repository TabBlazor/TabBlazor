using System;
using System.Linq;
using System.Threading.Tasks;
using IconGenerator.MaterialDesign;
using IconGenerator.Tabler;

namespace IconGenerator
{
    internal static class Program
    {
        private const string Usage = """
            Usage: dotnet run --project Icons/IconGenerator -- <generator> [options]

            Generators:
              tabler-icons     Regenerate docs/Tabler.Docs/Icons/TablerIcons.cs and
                               TablerIconsMetadata.cs from a @tabler/icons release.
              tabler-flags     Regenerate docs/Tabler.Docs/Flags/Flags.cs from tabler/tabler.
              material-icons   Regenerate docs/Tabler.Docs/Icons/MDIcons.cs from @mdi/svg.
                               Slow: it downloads every icon separately.

            Options:
              --version <v>    Tabler release to generate, or "latest" (default).
              --output <dir>   Write somewhere other than the repository defaults.
            """;

        private static async Task<int> Main(string[] args)
        {
            if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
            {
                Console.WriteLine(Usage);
                return args.Length == 0 ? 1 : 0;
            }

            var generator = args[0];
            var version = GetOption(args, "--version") ?? "latest";
            var output = GetOption(args, "--output");

            try
            {
                switch (generator)
                {
                    case "tabler-icons":
                        var generated = await TablerGenerator.GenerateIcons(version, output);
                        // Picked up by .github/workflows/update-icons.yml.
                        Console.WriteLine($"TABLER_ICONS_VERSION={generated}");
                        return 0;

                    case "tabler-flags":
                        await TablerGenerator.GenerateFlags(output);
                        return 0;

                    case "material-icons":
                        await MaterialDesignGenerator.GenerateIcons(output);
                        return 0;

                    default:
                        Console.Error.WriteLine($"Unknown generator '{generator}'.");
                        Console.WriteLine();
                        Console.WriteLine(Usage);
                        return 1;
                }
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private static string GetOption(string[] args, string name)
        {
            var index = Array.IndexOf(args, name);

            if (index < 0 || index + 1 >= args.Length)
            {
                return null;
            }

            return args[index + 1];
        }
    }
}
