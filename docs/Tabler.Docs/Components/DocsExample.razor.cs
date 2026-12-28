using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using TabBlazor.Services;
using Tabler.Docs.Services;

namespace Tabler.Docs.Components
{
    public partial class DocsExample : ComponentBase, IDisposable
    {
        [Inject] public TablerService TablerService { get; set; }
        [Inject] private NavigationManager navigationManager { get; set; }
        [Inject] private AppService appService { get; set; }
        [Inject] private IJSRuntime jsRuntime { get; set; }

        [Parameter] public string Title { get; set; }
        [Parameter] public string Pretitle { get; set; } = "Components";
        [Parameter] public RenderFragment ChildContent { get; set; }
        [Parameter] public RenderFragment Description { get; set; }
        [Parameter] public Type ComponentType { get; set; }

        public List<CodeSnippet> CodeSnippets = new List<CodeSnippet>();

        private const string ExampleParameter = "example";

        private ElementReference exampleList;
        private CodeSnippet shownSnippet;
        private bool allRegistered;
        private string pagePath;

        internal bool PhonePreview { get; set; }
        internal bool InvertedPreview { get; set; }

        internal bool DarkPreview => appService.Settings.DarkMode != InvertedPreview;

        /// <summary>
        /// The example named in the URL (<c>?example=colors</c>, or <c>#colors</c> in older links), else the first one.
        /// </summary>
        internal CodeSnippet Selected
        {
            get
            {
                var anchor = GetRequestedAnchor(navigationManager.Uri);
                var requested = CodeSnippets.FirstOrDefault(snippet => string.Equals(snippet.Anchor, anchor, StringComparison.OrdinalIgnoreCase));
                return requested ?? (string.IsNullOrEmpty(anchor) || allRegistered ? CodeSnippets.FirstOrDefault() : null);
            }
        }

        protected override void OnInitialized()
        {
            pagePath = new Uri(navigationManager.Uri).AbsolutePath;
            navigationManager.LocationChanged += OnLocationChanged;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                allRegistered = true;
                StateHasChanged();
                await jsRuntime.InvokeVoidAsync("import", "./_content/Tabler.Docs/js/docs-example.js");
            }

            var selected = Selected;
            if (selected == shownSnippet)
            {
                return;
            }

            shownSnippet = selected;
            await TablerService.CenterActiveNavItem(exampleList);
        }

        private void OnLocationChanged(object sender, LocationChangedEventArgs e)
        {
            if (new Uri(e.Location).AbsolutePath == pagePath)
            {
                StateHasChanged();
            }
        }

        /// <summary>
        /// Link to a single example, e.g. <c>docs/buttons?example=colors</c>. A query and not a fragment: Blazor does
        /// not tell .NET about a click that changes only the fragment.
        /// </summary>
        private string ExampleHref(CodeSnippet codeSnippet)
        {
            var path = navigationManager.ToBaseRelativePath(new Uri(navigationManager.Uri).GetLeftPart(UriPartial.Path));
            return $"{path}?{ExampleParameter}={codeSnippet.Anchor}";
        }

        public void AddCodeSnippet(CodeSnippet codeSnippet)
        {
            codeSnippet.Anchor = CreateUniqueAnchor(codeSnippet.Title);
            CodeSnippets.Add(codeSnippet);
            StateHasChanged();
        }

        private string CreateUniqueAnchor(string title)
        {
            var baseAnchor = Slugify(title);
            var anchor = baseAnchor;
            var suffix = 2;

            while (CodeSnippets.Any(snippet => string.Equals(snippet.Anchor, anchor, StringComparison.OrdinalIgnoreCase)))
            {
                anchor = $"{baseAnchor}-{suffix++}";
            }

            return anchor;
        }

        private static string Slugify(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "example";
            }

            var normalized = value.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(normalized.Length);

            foreach (var character in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (char.IsLetterOrDigit(character))
                {
                    builder.Append(char.ToLowerInvariant(character));
                }
                else if (builder.Length > 0 && builder[builder.Length - 1] != '-')
                {
                    builder.Append('-');
                }
            }

            var slug = builder.ToString().Trim('-');
            return string.IsNullOrEmpty(slug) ? "example" : slug;
        }

        private static string GetRequestedAnchor(string uri)
        {
            var location = new Uri(uri);
            return HttpUtility.ParseQueryString(location.Query)[ExampleParameter]
                ?? Uri.UnescapeDataString(location.Fragment.TrimStart('#'));
        }

        public void Dispose()
        {
            navigationManager.LocationChanged -= OnLocationChanged;
        }
    }
}
