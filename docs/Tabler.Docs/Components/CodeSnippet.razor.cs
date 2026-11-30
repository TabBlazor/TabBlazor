using ColorCode;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Tabler.Docs.Services;

namespace Tabler.Docs.Components
{
    public partial class CodeSnippet : ComponentBase
    {
        [Inject] ICodeSnippetService CodeSnippetService { get; set; }
        [CascadingParameter] DocsExample DocsExample { get; set; }
        [Parameter] public string Title { get; set; }
        [Parameter] public bool SetBackground { get; set; }
        public string ClassName { get; set; }
        [Parameter] public Type Component { get; set; }
        [Parameter] public RenderFragment Description { get; set; }
        [Parameter] public bool ShowExample { get; set; } = true;

        /// <summary>
        /// Code to show as-is, instead of the source of <see cref="Component"/>. For listings that are
        /// not a Razor file in this project (CSS, a package command, a snippet for the reader to copy).
        /// </summary>
        [Parameter] public string Source { get; set; }

        /// <summary>Language of <see cref="Source"/>: css, html, csharp, shell. Default: css.</summary>
        [Parameter] public string SourceLanguage { get; set; } = "css";

        protected string Code;

        /// <summary>
        /// Stable, slugified id for this example, assigned by the parent <see cref="DocsExample"/>.
        /// Used both as the heading element id and in the deep link to this example.
        /// </summary>
        public string Anchor { get; internal set; }

        /// <summary>
        /// True once the code listing has been fetched, i.e. once this example has its final height.
        /// </summary>
        internal bool Loaded { get; private set; }

        private string AnchorHref => DocsExample.AnchorHref(this);

        protected override async Task OnInitializedAsync()
        {
            ClassName ??= Component?.ToString();

            DocsExample.AddCodeSnippet(this);

            if (!string.IsNullOrWhiteSpace(Source))
            {
                Code = new HtmlClassFormatter().GetHtmlString(Source.Trim(), LanguageFor(SourceLanguage));
            }
            else if (!string.IsNullOrWhiteSpace(ClassName) && string.IsNullOrEmpty(Code))
            {
                var formatter = new HtmlClassFormatter();
            
                var html = await CodeSnippetService.GetCodeSnippet(ClassName);
                var cSharp = "";

                var index = html.IndexOf("@code {");
                if (index > 0)
                {
                    cSharp = html.Substring(index);
                    html = html.Substring(0, index);
                }

                html = html.TrimEnd();

                var razorMap = new Dictionary<string, string>();
                var n = 0;
                var preserved = Regex.Replace(html, @"@[A-Za-z_][A-Za-z0-9_]*", m =>
                {
                    var key = $"__RZ{n++}__";
                    razorMap[key] = m.Value;
                    return key;
                });

                var code = formatter.GetHtmlString(preserved, Languages.Html);

                foreach (var kvp in razorMap)
                {
                    code = code.Replace(kvp.Key, $"<span class=\"razor\">{kvp.Value}</span>");
                }

                if (!string.IsNullOrWhiteSpace(cSharp))
                {
                    code += "<div class='mt-1'>" + formatter.GetHtmlString(cSharp.TrimEnd(), Languages.CSharp) + "</div>";
                }

                code = HighlightRazor(code);

                Code = code;
                
            }

            Loaded = true;
            DocsExample.NotifySnippetLoaded();
        }

        private static ILanguage LanguageFor(string language) => language?.ToLowerInvariant() switch
        {
            "html" or "razor" => Languages.Html,
            "csharp" or "cs" => Languages.CSharp,
            "shell" or "powershell" => Languages.PowerShell,
            _ => Languages.Css
        };

        private string HighlightRazor(string code)
        {
            var keywords = new List<string> { "@code", "@inject" };
           
            var result = code;
            foreach (var keyword in keywords)
            {
                // var rx = new Regex($@"^{keyword}\s");
                // result = rx.Replace(result, @"<span class=""razor"">{keyword}</span>");
                result = result.Replace(keyword, $@"<span class=""razor"">{keyword}</span>");
            }

         
            return result;

        }

        private string ExampleBackground()
        {
            return SetBackground ? "example-bg" : "";
        }

        public void Dispose()
        {
            DocsExample.RemoveCodeSnippet(this);
        }

    }
}
