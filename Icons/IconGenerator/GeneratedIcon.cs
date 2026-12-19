using System;
using System.Collections.Generic;
using System.Linq;
using TabBlazor;

namespace IconGenerator
{
    public class GeneratedIcon
    {
        /// <summary>The upstream kebab-case name, e.g. "a-b-2".</summary>
        public string Name { get; set; }

        public string Author { get; set; }

        /// <summary>Upstream search synonyms. Empty when the provider offers none.</summary>
        public List<string> Tags { get; set; } = new();

        /// <summary>Upstream category, e.g. "System". Empty when the provider has none.</summary>
        public string Category { get; set; } = "";

        /// <summary>The provider release this icon first appeared in, e.g. "3.60".</summary>
        public string Version { get; set; } = "";

        /// <summary>Webfont codepoint, e.g. "f25f". Empty when the provider has none.</summary>
        public string Unicode { get; set; } = "";

        public IIconType IconType { get; set; }

        public string DotNetProperty =>
            $"public static IIconType {GetSafeName()} => new {IconType.ClassName}(@\"{IconType?.Elements}\", {IconType.Filled.ToString().ToLower()});";

        public string GetSafeName() => GetSafeName(Name);

        /// <summary>
        /// Turns an upstream kebab-case name into a legal .NET property name:
        /// "a-b-2" becomes "A_b_2", "123" becomes "_123".
        /// </summary>
        public static string GetSafeName(string name)
        {
            var safeName = name.Replace("-", "_");

            if (char.IsDigit(safeName.ToCharArray().First()))
            {
                safeName = "_" + safeName;
            }
            else
            {
                safeName = FirstCharacterToUpperCase(safeName);
            }

            return safeName;
        }

        private static string FirstCharacterToUpperCase(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) { return text; }

            if (text.Length == 1)
            {
                return char.ToUpper(text[0]).ToString();
            }

            return char.ToUpper(text[0]) + text.Substring(1);
        }
    }
}
