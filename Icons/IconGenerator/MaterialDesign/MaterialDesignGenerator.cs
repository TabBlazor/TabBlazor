
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Xml.Linq;
using TabBlazor;

namespace IconGenerator.MaterialDesign
{
    public static class MaterialDesignGenerator
    {

        public static async Task<IEnumerable<GeneratedIcon>> GenerateIcons(string outputDirectory = null)
        {
            outputDirectory ??= RepoPaths.DocsIcons;
            var icons = new List<GeneratedIcon>();
            var url = "https://raw.githubusercontent.com/Templarian/MaterialDesign-SVG/master/meta.json";
            var client = new HttpClient();

            var metajson = await client.GetStringAsync(url);
            var iconsMeta = JsonSerializer.Deserialize<List<MaterialDesignIcon>>(metajson);

            foreach (var iconMeta in iconsMeta)
            {
                var icon = new GeneratedIcon
                {
                    Name = iconMeta.Name,
                    Author = iconMeta.Author,
                    // Aliases are alternative names, so they search like tags.
                    Tags = (iconMeta.Tags ?? new List<string>())
                        .Concat(iconMeta.Aliases ?? new List<string>())
                        .ToList(),
                    Version = iconMeta.Version ?? "",
                    Unicode = iconMeta.CodePoint ?? ""
                };

                var iconUrl = $"https://unpkg.com/@mdi/svg/svg/{iconMeta.Name}.svg";
                var svgContent = await client.GetStringAsync(iconUrl);
                icon.IconType = new MDIcon(Utilities.ExtractIconElements(svgContent));
                icons.Add(icon);
                Console.WriteLine($"Icon '{icon.Name}' added");
            }

            const string source = "@mdi/svg via Templarian/MaterialDesign-SVG";
            Utilities.WriteIconClass(outputDirectory, "MDIcons", source, icons);
            Utilities.WriteIconMetadata(outputDirectory, "MDIconsMetadata", source, icons);

            return icons;
        }


    }

    public class MaterialDesignIcon
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("codepoint")]
        public string CodePoint { get; set; }

        [JsonPropertyName("tags")]
        public List<string> Tags { get; set; }

        [JsonPropertyName("aliases")]
        public List<string> Aliases { get; set; }

        [JsonPropertyName("author")]
        public string Author { get; set; }

        [JsonPropertyName("version")]
        public string Version { get; set; }
    }

}
