using System.Reflection;
using Microsoft.Extensions.Options;

namespace TabBlazor;

public class FlagService
{
    public FlagService(IOptions<TablerOptions> options)
    {
        var sources = options.Value.FlagSources;
        GeneratedFlags = sources.Count > 0
            ? sources.SelectMany(s => ReadFlags(s.Type)).ToList()
            : ScanAssemblies(options.Value);

        CountryFlagTypes = GeneratedFlags.Select(e => e.FlagType).Where(f => f.Country != null).ToList();
    }

    private List<GeneratedFlag> GeneratedFlags { get; set; }
    private List<IFlagType> CountryFlagTypes { get; set; }
    public List<GeneratedFlag> AllFlags => GeneratedFlags;

    private static IEnumerable<GeneratedFlag> ReadFlags([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type) =>
        type.GetProperties(BindingFlags.Static | BindingFlags.Public)
            .Where(e => e.PropertyType == typeof(IFlagType))
            .Select(prop => new GeneratedFlag { Name = prop.Name, FlagType = (IFlagType)prop.GetValue(null) });

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Fallback when FlagSources is empty. Apps that trim their own assemblies set FlagSources.")]
    [UnconditionalSuppressMessage("Trimming", "IL2067", Justification = "Fallback when FlagSources is empty. Apps that trim their own assemblies set FlagSources.")]
    private static List<GeneratedFlag> ScanAssemblies(TablerOptions options)
    {
#pragma warning disable CS0618
        var assemblies = options.AssemblyScanFilter();
#pragma warning restore CS0618
        return assemblies.SelectMany(a => a.GetTypes()).SelectMany(t => ReadFlags(t)).ToList();
    }

    public IFlagType GetFlagType(int numericCode)
    {
        return CountryFlagTypes.FirstOrDefault(e => e.Country.Numeric == numericCode);
    }

    public IFlagType GetFlagType(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return null;
        }

        if (countryCode.Length == 2)
        {
            return CountryFlagTypes.FirstOrDefault(e => e.Country.Alpha2.ToLower() == countryCode.ToLower());
        }

        if (int.TryParse(countryCode, out var numeric))
        {
            return GetFlagType(numeric);
        }

        return CountryFlagTypes.FirstOrDefault(e => e.Country?.Alpha3.ToLower() == countryCode.ToLower());
    }
}