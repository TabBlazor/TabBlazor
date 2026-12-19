using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using Nager.Country;
using TabBlazor;

namespace IconGenerator.Tabler;

public static class TablerGenerator
{
    private const string FilledPrefix = "filled-";
    private const string SymbolIdPrefix = "tabler-";

    /// <summary>
    /// Downloads a Tabler release and regenerates TablerIcons.cs and TablerIconsMetadata.cs.
    /// </summary>
    /// <param name="version">A version such as "3.60.0", or "latest".</param>
    /// <param name="outputDirectory">Where to write; defaults to docs/Tabler.Docs/Icons.</param>
    /// <returns>The version that was generated.</returns>
    public static async Task<string> GenerateIcons(string version = "latest", string outputDirectory = null)
    {
        var package = await TablerIconsPackage.DownloadAsync(version);
        outputDirectory ??= RepoPaths.DocsIcons;

        var symbols = ReadSprite(package.Sprite, false)
            .Concat(ReadSprite(package.FilledSprite, true))
            .ToList();

        var aliasTargets = BuildAliasTargets(package);
        var symbolNames = new HashSet<string>(symbols.Select(s => s.Name), StringComparer.Ordinal);

        // A retired name is a shim only when the name that replaced it is really
        // here; otherwise keep whatever the sprite still carries under the old name.
        var shimmed = new HashSet<string>(
            aliasTargets.Where(a => symbolNames.Contains(a.Value)).Select(a => a.Key),
            StringComparer.Ordinal);

        var icons = new List<GeneratedIcon>(symbols.Count);
        var missingMetadata = new List<string>();

        foreach (var symbol in symbols)
        {
            if (shimmed.Contains(symbol.Name)) { continue; }

            // Metadata is keyed by the base name: "filled-accessible" is the filled
            // style of "accessible", not an entry of its own.
            var metadataKey = StripFilled(symbol.Name);

            package.Icons.TryGetValue(metadataKey, out var meta);
            if (meta == null) { missingMetadata.Add(symbol.Name); }

            var style = meta?.StyleOrDefault(symbol.Filled);

            icons.Add(new GeneratedIcon
            {
                Name = symbol.Name,
                Author = "Paweł Kuna",
                Category = meta?.Category ?? "",
                Tags = meta?.Tags ?? new List<string>(),
                Version = style?.Version ?? "",
                Unicode = style?.Unicode ?? "",
                IconType = new TabBlazor.TablerIcon(symbol.Elements, symbol.Filled)
            });
        }

        icons = icons.OrderBy(e => e.Name, StringComparer.Ordinal).ToList();

        var aliases = BuildAliases(aliasTargets, icons);

        Console.WriteLine(
            $"{icons.Count} icons ({icons.Count(i => i.IconType.Filled)} filled), " +
            $"{aliases.Count} alias shims, {missingMetadata.Count} without metadata.");

        if (missingMetadata.Count > 0)
        {
            Console.WriteLine($"  no metadata for: {string.Join(", ", missingMetadata.Take(10))}" +
                              (missingMetadata.Count > 10 ? ", ..." : ""));
        }

        var source = $"@tabler/icons {package.Version}";
        Utilities.WriteIconClass(outputDirectory, "TablerIcons", source, icons, aliases);
        Utilities.WriteIconMetadata(outputDirectory, "TablerIconsMetadata", source, icons);

        return package.Version;
    }

    private sealed record SpriteSymbol(string Name, bool Filled, string Elements);

    private static IEnumerable<SpriteSymbol> ReadSprite(string spriteXml, bool filledSprite)
    {
        if (string.IsNullOrWhiteSpace(spriteXml)) { yield break; }

        var spriteSvg = XDocument.Parse(spriteXml).Root;
        spriteSvg.RemoveAllNamespaces();

        foreach (var symbol in spriteSvg.Descendants().Where(e => e.Name.LocalName == "symbol"))
        {
            var id = symbol.Attribute("id")?.Value;
            if (id == null || !id.StartsWith(SymbolIdPrefix, StringComparison.Ordinal)) { continue; }

            var name = id.Substring(SymbolIdPrefix.Length);

            // The filled sprite keeps the filled- prefix in its ids, and releases
            // before the sprite was split carried those ids in the main sprite.
            var filled = filledSprite || HasFilledPrefix(name);

            yield return new SpriteSymbol(name, filled, Utilities.ExtractIconElements(symbol.Elements()));
        }
    }

    /// <summary>
    /// Retired name to current name, as full sprite names. aliases.json lists the
    /// styles separately but only records a filled entry when the outline name did
    /// not change with it, so outline renames are mirrored onto the filled icons.
    /// </summary>
    private static Dictionary<string, string> BuildAliasTargets(TablerIconsPackage package)
    {
        var targets = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var (oldName, newName) in package.OutlineAliases)
        {
            targets[oldName] = newName;
            targets[FilledPrefix + oldName] = FilledPrefix + newName;
        }

        foreach (var (oldName, newName) in package.FilledAliases)
        {
            targets[FilledPrefix + oldName] = FilledPrefix + newName;
        }

        return targets;
    }

    /// <summary>
    /// Turns retired names into shims. One is emitted only when its target is a real
    /// icon in this release and the property name is still free.
    /// </summary>
    private static List<IconAlias> BuildAliases(
        Dictionary<string, string> aliasTargets,
        List<GeneratedIcon> icons)
    {
        var liveNames = new HashSet<string>(icons.Select(i => i.Name), StringComparer.Ordinal);
        var taken = new HashSet<string>(icons.Select(i => i.GetSafeName()), StringComparer.Ordinal);
        var aliases = new List<IconAlias>();

        foreach (var (oldName, newName) in aliasTargets.OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            if (!liveNames.Contains(newName)) { continue; }

            var oldProperty = GeneratedIcon.GetSafeName(oldName);
            if (!taken.Add(oldProperty))
            {
                Console.WriteLine($"  skipping alias {oldName}: {oldProperty} is already taken");
                continue;
            }

            aliases.Add(new IconAlias(oldName, newName, oldProperty, GeneratedIcon.GetSafeName(newName)));
        }

        return aliases;
    }

    private static bool HasFilledPrefix(string name)
        => name.StartsWith(FilledPrefix, StringComparison.OrdinalIgnoreCase);

    private static string StripFilled(string name)
        => HasFilledPrefix(name) ? name.Substring(FilledPrefix.Length) : name;

    public static async Task<List<GeneratedFlag>> GenerateFlags(string outputDirectory = null)
    {
        outputDirectory ??= RepoPaths.DocsFlags;

        var generatedFlags = new List<GeneratedFlag>();
        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.UserAgent.Add(new("TabBlazor-IconGenerator", "1"));

        var countryProvider = new CountryProvider();
        var countries = countryProvider.GetCountries();

        const string repo = "tabler/tabler";
        var contentsUrl = $"https://api.github.com/repos/{repo}/contents/src/img/flags";
        var contentsJson = await httpClient.GetStringAsync(contentsUrl);

        var entries = JsonSerializer.Deserialize<List<GitHubEntry>>(contentsJson);

        foreach (var file in entries.Where(e => e.Name.EndsWith(".svg")))
        {
            Console.WriteLine(file.Name);

            var countryAbbrevation = file.Name.Substring(0, file.Name.Length - 4);
            var generatedFlag = new GeneratedFlag();

            var country =
                countries.FirstOrDefault(e => e.Alpha2Code.ToString().ToLower() == countryAbbrevation.ToLower());

            generatedFlag.Name = country != null ? country.CommonName : countryAbbrevation;

            var content = await httpClient.GetStringAsync(file.DownloadUrl);
            var flagSvg = XDocument.Parse(content).Root;

            int width;
            int height;

            var viewBox = flagSvg.Attribute("viewBox")?.Value;

            if (viewBox != null)
            {
                var arr = viewBox.Split(' ');
                width = int.Parse(arr[2]);
                height = int.Parse(arr[3]);
            }
            else
            {
                width = int.Parse(flagSvg.Attribute("width").Value);
                height = int.Parse(flagSvg.Attribute("height").Value);
            }

            flagSvg.RemoveAllNamespaces();

            generatedFlag.FlagType = new TablerFlag(Utilities.ExtractFlagElements(flagSvg), width, height);

            if (country != null)
            {
                generatedFlag.FlagType.Country = new(country.CommonName, country.Alpha2Code.ToString(),
                    country.Alpha3Code.ToString(), country.NumericCode);
            }

            generatedFlags.Add(generatedFlag);
        }

        Utilities.WriteFlagsClass(outputDirectory, "Flags", "tabler/tabler src/img/flags", generatedFlags);

        return generatedFlags;
    }
}
