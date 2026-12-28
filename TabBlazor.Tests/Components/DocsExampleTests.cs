using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Tabler.Docs.Components;
using Tabler.Docs.Components.Buttons;
using Tabler.Docs.Components.Modals;
using Tabler.Docs.Services;

namespace TabBlazor.Tests.Components
{
    public class DocsExampleTests : TabBlazorTestContext
    {
        public DocsExampleTests()
        {
            Services.AddSingleton<ICodeSnippetService, FakeSnippetService>();
            Services.AddSingleton<AppService>();
        }

        private static RenderFragment Snippet(string title) => builder =>
        {
            builder.OpenComponent<CodeSnippet>(0);
            builder.AddAttribute(1, nameof(CodeSnippet.Title), title);
            builder.AddAttribute(2, nameof(CodeSnippet.Component), typeof(ButtonsBasic));
            builder.AddAttribute(3, nameof(CodeSnippet.ShowExample), false);
            builder.CloseComponent();
        };

        private IRenderedComponent<DocsExample> RenderDocsExample(string relativeUrl, params string[] titles)
        {
            Services.GetRequiredService<NavigationManager>().NavigateTo(relativeUrl);

            return Render<DocsExample>(p => p
                .Add(e => e.Title, "Buttons")
                .AddChildContent(builder =>
                {
                    foreach (var title in titles)
                    {
                        Snippet(title)(builder);
                    }
                }));
        }

        private static string[] ExampleLinks(IRenderedComponent<DocsExample> cut) =>
            cut.FindAll(".docs-examples a").Select(a => a.GetAttribute("href")).ToArray();

        private static string ShownExample(IRenderedComponent<DocsExample> cut) =>
            cut.Find("section.docs-section").GetAttribute("aria-label");

        [Fact]
        public void Links_the_list_entries_to_the_examples()
        {
            var cut = RenderDocsExample("docs/buttons", "Basic Setup", "Colors");

            Assert.Equal(new[] { "docs/buttons?example=basic-setup", "docs/buttons?example=colors" }, ExampleLinks(cut));
        }

        [Fact]
        public void Makes_anchors_unique_when_titles_repeat()
        {
            var cut = RenderDocsExample("docs/buttons", "Sizes", "Sizes", "Sizes");

            Assert.Equal(
                new[] { "docs/buttons?example=sizes", "docs/buttons?example=sizes-2", "docs/buttons?example=sizes-3" },
                ExampleLinks(cut));
        }

        [Fact]
        public void Slugifies_punctuation_and_diacritics()
        {
            var cut = RenderDocsExample("docs/buttons", "Grouping & Sortering (på svenska)");

            Assert.Equal("docs/buttons?example=grouping-sortering-pa-svenska", Assert.Single(ExampleLinks(cut)));
        }

        [Theory]
        [InlineData("docs/buttons", "Basic Setup")]
        [InlineData("docs/buttons?example=colors", "Colors")]
        [InlineData("docs/buttons?demo-tab=2&example=colors", "Colors")]
        [InlineData("docs/buttons#colors", "Colors")]
        [InlineData("docs/buttons?example=nope", "Basic Setup")]
        [InlineData("docs/buttons#nope", "Basic Setup")]
        public void Shows_only_the_example_in_the_url(string url, string expected)
        {
            var cut = RenderDocsExample(url, "Basic Setup", "Colors", "Sizes");

            Assert.Equal(expected, ShownExample(cut));
            Assert.Single(cut.FindAll("section.docs-section"));
            Assert.Equal(expected, cut.Find(".docs-examples a[aria-current=true]").TextContent);
        }

        [Fact]
        public void Shows_another_example_when_the_url_changes()
        {
            var cut = RenderDocsExample("docs/buttons", "Basic Setup", "Colors");

            Services.GetRequiredService<NavigationManager>().NavigateTo("docs/buttons?example=colors");

            cut.WaitForAssertion(() => Assert.Equal("Colors", ShownExample(cut)));
        }

        [Fact]
        public void Links_to_the_previous_and_next_example()
        {
            var cut = RenderDocsExample("docs/buttons?example=colors", "Basic Setup", "Colors", "Sizes");

            Assert.Equal("docs/buttons?example=basic-setup", cut.Find(".docs-pager [rel=prev]").GetAttribute("href"));
            Assert.Equal("docs/buttons?example=sizes", cut.Find(".docs-pager [rel=next]").GetAttribute("href"));
            Assert.Contains("2 of 3", cut.Find(".docs-pager").TextContent);
        }

        [Fact]
        public void Hides_the_pager_with_one_example()
        {
            var cut = RenderDocsExample("docs/buttons", "Colors");

            Assert.Empty(cut.FindAll(".docs-pager"));
        }

        [Fact]
        public void Changes_the_width_and_the_theme_of_the_preview()
        {
            var cut = Render<DocsExample>(p => p
                .AddChildContent<CodeSnippet>(snippet => snippet
                    .Add(e => e.Title, "Colors")
                    .Add(e => e.Component, typeof(ButtonsBasic))));
            Assert.Equal("light", cut.Find(".docs-stage").GetAttribute("data-bs-theme"));

            cut.Find("button[aria-label='Dark preview']").Click();
            cut.Find("button[aria-label='Phone width']").Click();

            Assert.Equal("dark", cut.Find(".docs-stage").GetAttribute("data-bs-theme"));
            Assert.Contains("docs-stage-phone", cut.Find(".docs-stage").ClassList);
            Assert.Equal("true", cut.Find("button[aria-label='Phone width']").GetAttribute("aria-pressed"));
        }

        [Fact]
        public void Shows_the_options_of_an_example_outside_the_preview_and_the_code()
        {
            Services.AddSingleton<ICodeSnippetService, OptionsSnippetService>();

            var cut = Render<DocsExample>(p => p
                .AddChildContent<CodeSnippet>(snippet => snippet
                    .Add(e => e.Title, "Options")
                    .Add(e => e.Component, typeof(ModalsOptions))));

            Assert.Equal(8, cut.FindAll(".docs-options input[type=checkbox]").Count);
            Assert.Empty(cut.FindAll(".docs-stage input"));
            Assert.Contains("Show Modal", cut.Find(".docs-stage").TextContent);
            Assert.DoesNotContain("Checkbox", cut.Find(".highlight").TextContent);
            Assert.Contains("Button", cut.Find(".highlight").TextContent);
        }

        private class OptionsSnippetService : FakeSnippetService, ICodeSnippetService
        {
            Task<string> ICodeSnippetService.GetCodeSnippet(string className) =>
                Task.FromResult("<ExampleOptions>\r\n    <Checkbox />\r\n</ExampleOptions>\r\n\r\n<Button />");
        }

        [Fact]
        public void Shows_child_content_in_the_preview_instead_of_a_component()
        {
            var cut = Render<DocsExample>(p => p
                .AddChildContent<CodeSnippet>(snippet => snippet
                    .Add(e => e.Title, "Install")
                    .Add(e => e.Source, "dotnet add package")
                    .AddChildContent("<p>Hello</p>")));

            Assert.Equal("Hello", cut.Find(".docs-stage p").TextContent);
        }

        [Fact]
        public void Copies_the_plain_code_and_reports_it()
        {
            var cut = RenderDocsExample("docs/buttons", "Colors");

            cut.Find("button[aria-label='Copy Colors code']").Click();

            var invocation = Assert.Single(JSInterop.Invocations["tabBlazor.copyToClipboard"]);
            Assert.Equal("Source code view is disabled", invocation.Arguments[0]);
            Assert.Equal("Copied", cut.Find(".docs-dock-bar [role=status]").TextContent);
        }

        [Theory]
        [InlineData(false, 0)]
        [InlineData(true, 1)]
        public void Gives_only_a_wide_example_the_full_width(bool wide, int expectedWideStages)
        {
            var cut = Render<DocsExample>(p => p
                .AddChildContent<CodeSnippet>(snippet => snippet
                    .Add(e => e.Title, "Colors")
                    .Add(e => e.Component, typeof(ButtonsBasic))
                    .Add(e => e.Wide, wide)));

            Assert.Equal(expectedWideStages, cut.FindAll(".docs-stage-wide").Count);
        }

        [Fact]
        public void Reports_a_failed_copy()
        {
            JSInterop.SetupVoid("tabBlazor.copyToClipboard", _ => true).SetException(new JSException("denied"));
            var cut = RenderDocsExample("docs/buttons", "Colors");

            cut.Find("button[aria-label='Copy Colors code']").Click();

            Assert.Equal("Copy failed", cut.Find(".docs-dock-bar [role=status]").TextContent);
        }

        [Fact]
        public void Offers_the_api_only_with_a_component_type()
        {
            RenderFragment snippet = Snippet("Colors");
            var withoutType = Render<DocsExample>(p => p.Add(e => e.Pretitle, "Get started").AddChildContent(snippet));
            var withType = Render<DocsExample>(p => p.Add(e => e.ComponentType, typeof(Button)).AddChildContent(snippet));

            Assert.Equal("Get started", withoutType.Find(".page-pretitle").TextContent);
            Assert.Empty(withoutType.FindAll("button.docs-tab"));
            Assert.Equal("Components", withType.Find(".page-pretitle").TextContent);

            withType.FindAll("button.docs-tab").Single(tab => tab.TextContent == "Component API").Click();

            Assert.Contains("BackgroundColor", withType.Find(".docs-api").TextContent);
            Assert.Empty(withType.FindAll(".highlight"));
            Assert.DoesNotContain("GetType", withType.Find(".docs-api").TextContent);
        }
    }
}
