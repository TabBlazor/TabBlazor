using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using TabBlazor;

namespace IconGenerator
{
    public static class Utilities
    {
        public static string ExtractIconElements(IEnumerable<XElement> elements)
        {
            var elementsString = string.Join("", elements.Select(e => e));
            elementsString = elementsString.Replace(@"""", "'");
            elementsString = elementsString.Replace(Environment.NewLine, "");

            return elementsString;
        }

        public static string ExtractIconElements(string svgContent)
        {
            var svg = XElement.Parse(svgContent);
            svg.RemoveAllNamespaces();
            var elements = svg.Elements();
            return ExtractIconElements(elements);
        }

        public static string ExtractFlagElements(XElement svg)
        {
            var rewriteIds = ReWriteIds(svg);
            var elementsString = string.Join("", svg.Elements().ToList().Select(e => e));
            elementsString = elementsString.Replace(@"""", "'");
            elementsString = elementsString.Replace(Environment.NewLine, "");
            foreach (var rewriteId in rewriteIds)
            {
                elementsString = elementsString.Replace("'#" + rewriteId.Key + "'", "'#" + rewriteId.Value + "'");
            }

            return elementsString;
        }

        private static Dictionary<string, string> ReWriteIds(XElement svg)
        {
            var idList = new Dictionary<string, string>();
            var idElements = svg.Descendants().Where(e => e.Attribute("id") != null).ToList();

            foreach (var idElement in idElements)
            {
                var id = idElement.Attribute("id").Value;
                string newId;

                if (idList.ContainsKey(id))
                {
                    newId = idList[id];
                }
                else
                {
                    newId = Guid.NewGuid().ToString("N");
                    idList.Add(id, newId);
                }

                idElement.Attribute("id").Value = newId;
            }

            return idList;
        }

        /// <summary>
        /// Writes the icon class: one property per icon, then <c>[Obsolete]</c> shims for
        /// names the provider has retired, so a rename upstream does not break callers.
        /// </summary>
        public static void WriteIconClass(
            string outputDirectory,
            string className,
            string source,
            IEnumerable<GeneratedIcon> icons,
            IEnumerable<IconAlias> aliases = null)
        {
            var file = new StringBuilder();
            AppendHeader(file, source, className);

            file.AppendLine("using System;");
            file.AppendLine("using TabBlazor;");
            file.AppendLine();
            file.AppendLine("namespace Tabler.Docs");
            file.AppendLine("{");
            file.AppendLine($"    public static class {className}");
            file.AppendLine("    {");

            foreach (var icon in icons)
            {
                file.AppendLine($"        {icon.DotNetProperty}");
            }

            var aliasList = (aliases ?? Enumerable.Empty<IconAlias>()).ToList();
            if (aliasList.Count > 0)
            {
                file.AppendLine();
                file.AppendLine("        // Names retired upstream, kept so existing code keeps compiling.");

                foreach (var alias in aliasList)
                {
                    file.AppendLine(
                        $"        [Obsolete(\"{alias.OldName} was renamed to {alias.NewName}. Use {alias.NewProperty}.\")]");
                    file.AppendLine(
                        $"        public static IIconType {alias.OldProperty} => {alias.NewProperty};");
                }
            }

            file.AppendLine("    }");
            file.AppendLine("}");

            WriteFile(Path.Combine(outputDirectory, className + ".cs"), file.ToString());
        }

        /// <summary>
        /// Writes the search metadata for a set of icons as packed rows.
        /// See <see cref="IconMetadataTable"/> for the row layout.
        /// </summary>
        public static void WriteIconMetadata(
            string outputDirectory,
            string className,
            string source,
            IEnumerable<GeneratedIcon> icons)
        {
            var file = new StringBuilder();
            AppendHeader(file, source, className);

            file.AppendLine("using System;");
            file.AppendLine("using System.Collections.Generic;");
            file.AppendLine("using Tabler.Docs.Icons;");
            file.AppendLine();
            file.AppendLine("namespace Tabler.Docs");
            file.AppendLine("{");
            file.AppendLine($"    public static class {className}");
            file.AppendLine("    {");
            file.AppendLine("        // PropertyName|name|category|version|tag,tag,tag");
            file.AppendLine("        private static readonly string[] Packed =");
            file.AppendLine("        {");

            foreach (var icon in icons)
            {
                file.AppendLine($"            \"{PackRow(icon)}\",");
            }

            file.AppendLine("        };");
            file.AppendLine();
            file.AppendLine(
                "        private static readonly Lazy<IReadOnlyDictionary<string, IconMetadata>> lookup =");
            file.AppendLine("            new(() => IconMetadataTable.Parse(Packed));");
            file.AppendLine();
            file.AppendLine("        public static IReadOnlyDictionary<string, IconMetadata> ByPropertyName => lookup.Value;");
            file.AppendLine("    }");
            file.AppendLine("}");

            WriteFile(Path.Combine(outputDirectory, className + ".cs"), file.ToString());
        }

        private static string PackRow(GeneratedIcon icon)
        {
            var tags = icon.Tags?.Select(Clean).Where(t => t.Length > 0).Distinct() ?? Enumerable.Empty<string>();

            return string.Join("|",
                Clean(icon.GetSafeName()),
                Clean(icon.Name),
                Clean(icon.Category),
                Clean(icon.Version),
                string.Join(",", tags));
        }

        /// <summary>Strips the characters the packed format and C# string literals reserve.</summary>
        private static string Clean(string value)
        {
            if (string.IsNullOrEmpty(value)) { return ""; }

            return value
                .Replace("|", " ")
                .Replace(",", " ")
                .Replace("\\", "")
                .Replace("\"", "")
                .Replace("\r", "")
                .Replace("\n", "")
                .Trim();
        }

        public static void WriteFlagsClass(string outputDirectory, string className, string source,
            IEnumerable<GeneratedFlag> flags)
        {
            var file = new StringBuilder();
            AppendHeader(file, source, className);

            file.AppendLine("using TabBlazor;");
            file.AppendLine();
            file.AppendLine("namespace Tabler.Docs");
            file.AppendLine("{");
            file.AppendLine($"    public static class {className}");
            file.AppendLine("    {");

            foreach (var flag in flags)
            {
                file.AppendLine($"        {flag.DotNetProperty}");
            }

            file.AppendLine("    }");
            file.AppendLine("}");

            WriteFile(Path.Combine(outputDirectory, className + ".cs"), file.ToString());
        }

        private static void AppendHeader(StringBuilder file, string source, string className)
        {
            file.AppendLine("// <auto-generated>");
            file.AppendLine($"//     Generated by Icons/IconGenerator from {source}.");
            file.AppendLine("//     Run: dotnet run --project Icons/IconGenerator -- <generator>");
            file.AppendLine("//     Do not edit by hand; your changes will be overwritten.");
            file.AppendLine("// </auto-generated>");
            file.AppendLine();
        }

        private static void WriteFile(string path, string contents)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            // StringBuilder.AppendLine follows the host, so the monthly CI run on
            // Linux would otherwise rewrite every line of these files. The repository
            // stores them with CRLF, and .gitattributes leaves line endings alone.
            contents = contents.Replace("\r\n", "\n").Replace("\n", "\r\n");

            File.WriteAllText(path, contents, new UTF8Encoding(true));
            Console.WriteLine($"Wrote {path}");
        }
    }

    /// <summary>A name the provider has retired, and the name that replaced it.</summary>
    public sealed record IconAlias(string OldName, string NewName, string OldProperty, string NewProperty);
}
