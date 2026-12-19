using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using IconGenerator.Converters;

namespace IconGenerator.Tabler;

/// <summary>
/// Everything the generator needs from upstream Tabler, downloaded on demand.
/// Nothing is committed to this repository: pass a version (or "latest") and the
/// sprite, the icon metadata and the alias map are fetched for exactly that release.
/// </summary>
public sealed class TablerIconsPackage
{
    private const string Registry = "https://registry.npmjs.org";
    private const string Unpkg = "https://unpkg.com";
    private const string RawGitHub = "https://raw.githubusercontent.com/tabler/tabler-icons";

    private TablerIconsPackage(
        string version,
        string sprite,
        string filledSprite,
        IReadOnlyDictionary<string, TablerIconMeta> icons,
        IReadOnlyDictionary<string, string> outlineAliases,
        IReadOnlyDictionary<string, string> filledAliases)
    {
        Version = version;
        Sprite = sprite;
        FilledSprite = filledSprite;
        Icons = icons;
        OutlineAliases = outlineAliases;
        FilledAliases = filledAliases;
    }

    /// <summary>The resolved version, never "latest".</summary>
    public string Version { get; }

    /// <summary>Contents of <c>dist/tabler-sprite.svg</c>: the outline icons.</summary>
    public string Sprite { get; }

    /// <summary>
    /// Contents of <c>dist/tabler-sprite-filled.svg</c>. Upstream moved the filled
    /// icons out of the main sprite, so both have to be read.
    /// </summary>
    public string FilledSprite { get; }

    /// <summary>Metadata keyed by the upstream kebab-case name, e.g. "a-b-2".</summary>
    public IReadOnlyDictionary<string, TablerIconMeta> Icons { get; }

    /// <summary>Retired outline names mapped to their current name.</summary>
    public IReadOnlyDictionary<string, string> OutlineAliases { get; }

    /// <summary>Retired filled names mapped to their current name.</summary>
    public IReadOnlyDictionary<string, string> FilledAliases { get; }

    public static async Task<TablerIconsPackage> DownloadAsync(string version)
    {
        using var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.Add(new("TabBlazor-IconGenerator", "1"));

        var resolved = await ResolveVersionAsync(http, version);
        Console.WriteLine($"Using @tabler/icons {resolved}");

        Console.WriteLine("Downloading sprites...");
        var spriteBase = $"{Unpkg}/@tabler/icons-sprite@{resolved}/dist";
        var sprite = await http.GetStringAsync($"{spriteBase}/tabler-sprite.svg");
        var filledSprite = await DownloadFilledSpriteAsync(http, spriteBase);

        Console.WriteLine("Downloading icon metadata...");
        var iconsJson = await http.GetStringAsync($"{Unpkg}/@tabler/icons@{resolved}/icons.json");
        var icons = JsonSerializer.Deserialize<Dictionary<string, TablerIconMeta>>(iconsJson)
                    ?? throw new InvalidOperationException("icons.json could not be parsed.");

        // aliases.json lives in the repository, not in the npm package.
        Console.WriteLine("Downloading aliases...");
        var aliases = await DownloadAliasesAsync(http, resolved);

        aliases.TryGetValue("outline", out var outline);
        aliases.TryGetValue("filled", out var filled);

        Console.WriteLine(
            $"Got {icons.Count} icons, {outline?.Count ?? 0} outline and {filled?.Count ?? 0} filled aliases.");

        return new TablerIconsPackage(
            resolved,
            sprite,
            filledSprite,
            icons,
            outline ?? new Dictionary<string, string>(),
            filled ?? new Dictionary<string, string>());
    }

    private static async Task<string> DownloadFilledSpriteAsync(HttpClient http, string spriteBase)
    {
        // Releases before ~3.20 shipped the filled icons inside the main sprite.
        try
        {
            return await http.GetStringAsync($"{spriteBase}/tabler-sprite-filled.svg");
        }
        catch (HttpRequestException)
        {
            Console.WriteLine("  no separate filled sprite in this release");
            return null;
        }
    }

    private static async Task<string> ResolveVersionAsync(HttpClient http, string version)
    {
        if (!string.IsNullOrWhiteSpace(version) &&
            !version.Equals("latest", StringComparison.OrdinalIgnoreCase))
        {
            return version.TrimStart('v');
        }

        var json = await http.GetStringAsync($"{Registry}/@tabler/icons/latest");
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("version").GetString()
               ?? throw new InvalidOperationException("Could not resolve the latest @tabler/icons version.");
    }

    private static async Task<Dictionary<string, Dictionary<string, string>>> DownloadAliasesAsync(
        HttpClient http, string version)
    {
        // Prefer the tag matching the release so a regenerated file is reproducible;
        // very old releases predate aliases.json, so fall back to main and then to none.
        foreach (var reference in new[] { $"v{version}", "main" })
        {
            try
            {
                var json = await http.GetStringAsync($"{RawGitHub}/{reference}/aliases.json");
                return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json)
                       ?? new Dictionary<string, Dictionary<string, string>>();
            }
            catch (HttpRequestException)
            {
                Console.WriteLine($"  no aliases.json at {reference}");
            }
        }

        return new Dictionary<string, Dictionary<string, string>>();
    }
}

public sealed class TablerIconMeta
{
    [JsonPropertyName("name")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Name { get; set; }

    [JsonPropertyName("category")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Category { get; set; }

    [JsonPropertyName("tags")]
    [JsonConverter(typeof(FlexibleStringListConverter))]
    public List<string> Tags { get; set; } = new();

    [JsonPropertyName("styles")] public Dictionary<string, TablerIconStyle> Styles { get; set; } = new();

    public TablerIconStyle StyleOrDefault(bool filled)
    {
        var key = filled ? "filled" : "outline";
        return Styles.TryGetValue(key, out var style) ? style : Styles.Values.FirstOrDefault();
    }
}

public sealed class TablerIconStyle
{
    /// <summary>The Tabler release this style first appeared in, e.g. "3.60".</summary>
    [JsonPropertyName("version")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Version { get; set; }

    /// <summary>Webfont codepoint, e.g. "f25f".</summary>
    [JsonPropertyName("unicode")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Unicode { get; set; }
}
