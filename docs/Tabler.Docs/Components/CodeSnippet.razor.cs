using ColorCode;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TabBlazor.Services;
using Tabler.Docs.Services;

namespace Tabler.Docs.Components
{
    public partial class CodeSnippet : ComponentBase
    {
        [Inject] ICodeSnippetService CodeSnippetService { get; set; }
        [Inject] private TablerService TablerService { get; set; }
        [CascadingParameter] DocsExample DocsExample { get; set; }
        [Parameter] public string Title { get; set; }
        
        /// <summary>Lets the example use the full width of the preview. For tables and other wide content.</summary>
        [Parameter] public bool Wide { get; set; }

        public string ClassName { get; set; }
        [Parameter] public Type Component { get; set; }
        [Parameter] public RenderFragment Description { get; set; }
        [Parameter] public bool ShowExample { get; set; } = true;

        /// <summary>Content to show in the preview, instead of <see cref="Component"/>.</summary>
        [Parameter] public RenderFragment ChildContent { get; set; }

        /// <summary>
        /// Code to show as-is, instead of the source of <see cref="Component"/>. For listings that are
        /// not a Razor file in this project (CSS, a package command, a snippet for the reader to copy).
        /// </summary>
        [Parameter] public string Source { get; set; }

        /// <summary>Language of <see cref="Source"/>: css, html, csharp, shell. Default: css.</summary>
        [Parameter] public string SourceLanguage { get; set; } = "css";

        protected string Code;

        private string plainCode;
        private string copyStatus;
        private int copyCount;
        private bool showApi;

        /// <summary>
        /// Stable, slugified id for this example, assigned by the parent <see cref="DocsExample"/>.
        /// Used in the deep link to this example.
        /// </summary>
        public string Anchor { get; internal set; }

        protected override async Task OnInitializedAsync()
        {
            ClassName ??= Component?.ToString();

            DocsExample.AddCodeSnippet(this);

            if (!string.IsNullOrWhiteSpace(Source))
            {
                plainCode = Source.Trim();
                Code = new HtmlClassFormatter().GetHtmlString(plainCode, LanguageFor(SourceLanguage));
            }
            else if (!string.IsNullOrWhiteSpace(ClassName) && string.IsNullOrEmpty(Code))
            {
                var formatter = new HtmlClassFormatter();
            
                var html = await CodeSnippetService.GetCodeSnippet(ClassName);
                html = Regex.Replace(html, @"<ExampleOptions>.*?</ExampleOptions>\s*", "", RegexOptions.Singleline);
                plainCode = html.Trim();
                var cSharp = "";

                var index = html.IndexOf("@code {");
                if (index > 0)
                {
                    cSharp = html.Substring(index);
                    html = html.Substring(0, index);
                }

                html = html.Trim();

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
                    code += "<div class='mt-3'>" + formatter.GetHtmlString(cSharp.TrimEnd(), Languages.CSharp) + "</div>";
                }

                code = HighlightRazor(code);

                Code = code;
                
            }
        }

        private static ILanguage LanguageFor(string language) => language?.ToLowerInvariant() switch
        {
            "html" or "razor" => Languages.Html,
            "csharp" or "cs" => Languages.CSharp,
            "shell" or "powershell" => Languages.PowerShell,
            _ => Languages.Css
        };

        private string LanguageLabel => string.IsNullOrWhiteSpace(Source) ? "Razor" : SourceLanguage?.ToLowerInvariant() switch
        {
            "html" => "HTML",
            "razor" => "Razor",
            "csharp" or "cs" => "C#",
            "shell" or "powershell" => "Shell",
            _ => "CSS"
        };

        private static string Pressed(bool pressed) => pressed ? "true" : "false";

        private void SetPhonePreview(bool phone)
        {
            DocsExample.PhonePreview = phone;
        }

        private void ToggleTheme()
        {
            DocsExample.InvertedPreview = !DocsExample.InvertedPreview;
        }

        private async Task CopyCode()
        {
            var currentCopy = ++copyCount;
            try
            {
                await TablerService.CopyToClipboard(plainCode);
                copyStatus = "Copied";
            }
            catch (JSException)
            {
                copyStatus = "Copy failed";
            }

            StateHasChanged();
            await Task.Delay(2000);

            if (currentCopy == copyCount)
            {
                copyStatus = null;
            }
        }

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
    }
}
